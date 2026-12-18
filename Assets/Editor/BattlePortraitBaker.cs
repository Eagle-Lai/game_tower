using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FTProject.EditorTools
{
    /// <summary>Render the shipping prefabs in a disposable scene. UI assets never depend on battle meshes.</summary>
    public static class BattlePortraitBaker
    {
        const string Art = TacticalForgePrefabBuilder.Art;
        const string Revision = Art + "/Portraits/portrait-source-version.txt";
        const string Views = "Assets/Prefabs/UI/";
        const string PortraitFormat = "battle-model-v004-towers-v010\n";

        static string Kind(int type) => TowerCodexItem.IconSuffix(type).ToLowerInvariant();
        public static string PortraitPath(int type, int grade) =>
            Art + "/TowerPortraits/tower-" + Kind(type) + (grade == 1 ? "" : "-lv" + grade) + ".png";
        public static string BuildPath(int type) => Art + "/TowerBuildIcons/tower-" + Kind(type) + ".png";
        static string HudPath(int type) => "Assets/_UIAssets/UI/UI_TowerIcon_" + TowerCodexItem.IconSuffix(type) + ".png";

        public static string[] Enemies()
        {
            var rows = new cfg.TBEnemyData(SimpleJSON.JSONNode.Parse(File.ReadAllText("Assets/ConfigJson/tbenemydata.json")));
            return rows.DataList.OrderBy(x => x.Id).Select(x => x.ResName).Distinct().ToArray();
        }

        static string[] Towers()
        {
            var rows = new cfg.TBTowerInfo(SimpleJSON.JSONNode.Parse(File.ReadAllText("Assets/ConfigJson/tbtowerinfo.json")));
            var distinct = rows.DataList.GroupBy(t => (t.Level, t.Type)).OrderBy(g => g.Key.Level).ThenBy(g => g.Key.Type);
            var result = new List<string>();
            foreach (var group in distinct)
            {
                var name = group.Select(x => x.ResName).Distinct().Single();
                int type = result.Count % TowerPresentation.KindCount + 1;
                int grade = result.Count / TowerPresentation.KindCount + 1;
                if (group.Key != (grade, type) || name != "Tower_" + TowerCodexItem.IconSuffix(type) + (grade-1))
                    throw new InvalidDataException("Unexpected tower mapping " + name);
                result.Add(name);
            }
            if (result.Count != TowerPresentation.GradeCount * TowerPresentation.KindCount)
                throw new InvalidDataException("Missing tower grade");
            return result.ToArray();
        }

        static GameObject Source(string key)
        {
            var path = ResTable.Get(BattleModelCatalog.Key(key)).EditorPath;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab || !prefab.TryGetComponent<BattleModel>(out var model) || model.Parts.Length == 0 ||
                model.Parts.Any(r => !r || !r.sharedMaterial ||
                    !(r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh)))
                throw new InvalidDataException("Incomplete portrait source " + path);
            return prefab;
        }

        [MenuItem("Tools/塔防/3D/同步图鉴与建造图标")]
        public static void Sync() => Sync(false);
        public static void SyncTowers() => Sync(true);
        static void Sync(bool towersOnly)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                BuildPipeline.isBuildingPlayer || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Run the portrait bake in Edit Mode outside Prefab Mode.");
            if (!BattleModelBuilder.Palette().GetTexture("_FinishMap"))
                throw new InvalidDataException("Bake and bind the shared finish map before rendering portraits.");
            var enemies = Enemies();
            var towers = Towers();
            if (enemies.Length == 0) throw new InvalidDataException("Empty enemy table");
            // Complete the render and validate the outputs before replacing existing art.
            var images = new Dictionary<string, byte[]>();
            using (var studio = new Studio())
            {
                if (!towersOnly) foreach (string key in enemies)
                    images.Add(Art + "/Portraits/" + key + ".png", studio.Render(Source(key), 512));
                for (int i = 0; i < towers.Length; i++)
                {
                    int type = i % TowerPresentation.KindCount + 1;
                    int grade = i / TowerPresentation.KindCount + 1;
                    var asset = Source(towers[i]);
                    images.Add(PortraitPath(type,grade), studio.Render(asset, 512));
                    if (grade != 1) continue;
                    images.Add(BuildPath(type), studio.Render(asset, 512, true));
                    images.Add(HudPath(type), studio.Render(asset, 96, true));
                }
            }

            var changed = images.Where(p => !File.Exists(p.Key) || !File.ReadAllBytes(p.Key).SequenceEqual(p.Value)).ToArray();
            if (changed.Length > 0)
            {
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var pair in changed)
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(pair.Key));
                        File.WriteAllBytes(pair.Key, pair.Value);
                        AssetDatabase.ImportAsset(pair.Key, ImportAssetOptions.ForceUpdate);
                    }
                }
                finally { AssetDatabase.StopAssetEditing(); }
            }
            foreach (var path in images.Keys)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer) throw new InvalidDataException(path);
                bool portrait = path.Contains("/Portraits/") || path.Contains("/TowerPortraits/");
                int androidSize = path.Contains("/Portraits/") ? 256 : 512;
                var android = importer.GetPlatformTextureSettings("Android");
                if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single &&
                    importer.alphaIsTransparency && importer.mipmapEnabled == portrait &&
                    (!portrait || android.overridden && android.maxTextureSize == androidSize &&
                     android.format == TextureImporterFormat.ETC2_RGBA8 && importer.filterMode == FilterMode.Trilinear && Mathf.Approximately(importer.mipMapBias,-.65f) && importer.npotScale == TextureImporterNPOTScale.None)) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = portrait;
                if (portrait) importer.mipMapBias = -.65f;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.filterMode = portrait ? FilterMode.Trilinear : FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 512;
                android.name = "Android";
                android.overridden = true;
                android.maxTextureSize = androidSize;
                android.format = TextureImporterFormat.ETC2_RGBA8;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
            Bind(enemies,towersOnly);
            if (!File.Exists(Revision) || File.ReadAllText(Revision) != PortraitFormat)
            {
                File.WriteAllText(Revision, PortraitFormat);
                AssetDatabase.ImportAsset(Revision);
            }
            Debug.Log($"[Battle art] {enemies.Length} enemies, {towers.Length} towers, {images.Count} portraits and icons, {changed.Length} images changed.");
        }

        static Sprite SpriteAt(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) throw new InvalidDataException("No sprite at " + path);
            return sprite;
        }

        public static Sprite[] TowerSprites()
        {
            var sprites = new List<Sprite>();
            for (int grade = 1; grade <= TowerPresentation.GradeCount; grade++)
                for (int type = 1; type <= TowerPresentation.KindCount; type++)
                    sprites.Add(SpriteAt(PortraitPath(type, grade)));
            return sprites.ToArray();
        }

        static void Update(string name, Action<GameObject> bind)
        {
            string path = Views + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bind(root);
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                if (!ok) throw new IOException("Cannot save " + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void Bind(string[] enemies,bool towersOnly)
        {
            var portraits = enemies.Select(key => new MonsterCodexPortrait {
                resource = key, sprite = SpriteAt(Art + "/Portraits/" + key + ".png")
            }).ToList();
            // Ground only the enlarged portrait. Keep grid and briefing art centred.
            foreach (var portrait in portraits)
            {
                var sprite = portrait.sprite;
                portrait.bottomMargin = (sprite.pivot.y + sprite.vertices.Min(p => p.y) * sprite.pixelsPerUnit) / sprite.rect.height;
            }
            var briefing = AssetDatabase.LoadAssetAtPath<GameObject>(Views + "TacticalBriefingEnemyItem.prefab");
            if (!briefing) throw new InvalidDataException("Missing briefing item");
            var towers = TowerSprites();
            if (!towersOnly) Update("MonsterCodexView", root => root.GetComponent<MonsterCodexView>().ConfigurePortraits(portraits));
            if (!towersOnly) Update("LevelDetailView", root => root.GetComponent<LevelDetailView>().ConfigureEnemyPortraits(briefing, portraits));
            Update("TowerCodexItem", root =>
            {
                var card = root.GetComponent<TowerCodexItem>();
                card.ConfigurePortraits(towers);
                card.ApplyPortrait(1);
            });
            Update("TowerInfoView", root => root.GetComponent<TowerInfoView>().ConfigurePortraits(towers));
            Update("SellConfirmView", root => root.GetComponent<SellConfirmView>().ConfigurePortraits(towers));
            Update("HudView", root =>
            {
                SixTowerBaker.ExpandHud(root);
                for (int type = 1; type <= TowerPresentation.KindCount; type++)
                {
                    string kind = TowerCodexItem.IconSuffix(type);
                    root.transform.Find("TowerBuildMenu/BuildBtn_" + kind + "/Icon").GetComponent<Image>().sprite = SpriteAt(BuildPath(type));
                    var button = root.GetComponentsInChildren<Button>(true).Single(b => b.name == "Btn_Tower_" + kind);
                    button.transform.Find("Image").GetComponent<Image>().sprite = SpriteAt(HudPath(type));
                }
            });
        }

        sealed class Studio : IDisposable
        {
            readonly Scene scene;
            readonly Camera camera;

            public Studio()
            {
                scene = EditorSceneManager.NewPreviewScene();
                var go = new GameObject("Battle portrait studio", typeof(Camera));
                SceneManager.MoveGameObjectToScene(go, scene);
                camera = go.GetComponent<Camera>();
                camera.scene = scene;
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.allowHDR = false;
                camera.aspect = 1;
            }

            public byte[] Render(GameObject prefab, int size, bool build = false)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                try
                {
                    var model = instance.GetComponent<BattleModel>();
                    bool tower = model.YawPivot;
                    float yaw = prefab.name.Contains("Normal") ? -39 :
                        prefab.name.Contains("Power") ? 54 : prefab.name.Contains("Retard") ? 24 :
                        prefab.name.Contains("Flame") ? 29 : prefab.name.Contains("Mortar") ? 48 : 32;
                    if (tower && !prefab.name.EndsWith("0"))
                    {
                        // Open the viewing angle between paired mouths and wings.
                        yaw = prefab.name.Contains("Normal") ? -24 :
                            prefab.name.Contains("Power") ? 31 : prefab.name.Contains("Mortar") ? 29 :
                            prefab.name.Contains("Retard") ? 18 : 14;
                    }
                    instance.transform.rotation = Quaternion.Euler(0, tower ? 180 : model.LeftWing && !model.LeftLeg ? 147 : !model.Head && model.Segments.Length == 0 ? 151 : 126, 0);
                    if (tower) model.YawPivot.localRotation = Quaternion.Euler(0, yaw, 0);
                    camera.transform.rotation = Quaternion.Euler(tower ? (build ? 29 : 26) : 15, 0, 0);
                    var bounds = model.Parts[0].bounds;
                    foreach (var part in model.Parts) bounds.Encapsulate(part.bounds);
                    camera.transform.position = bounds.center - camera.transform.forward * 10;
                    camera.orthographicSize = bounds.extents.magnitude * 1.04f;
                    float coverage = build ? .94f : !tower ? .91f :
                        prefab.name.EndsWith("0") ? .78f : prefab.name.EndsWith("1") ? .87f : .94f;
                    Frame(prefab.name, coverage, tower && !build);
                    var result = Read(size);
                    try { return result.EncodeToPNG(); }
                    finally { Object.DestroyImmediate(result); }
                }
                finally { Object.DestroyImmediate(instance); }
            }

            // Measure actual visible pixels. Rotated wing tips and long tails leave very different
            // margins if the ortho camera is fitted to axis-aligned renderer bounds alone.
            void Frame(string name, float coverage, bool alignBase)
            {
                const int width = 192;
                var probe = Read(width);
                Color32[] pixels;
                try { pixels = probe.GetPixels32(); }
                finally { Object.DestroyImmediate(probe); }
                int left = width, bottom = width, right = -1, top = -1;
                for (int i = 0; i < pixels.Length; ++i)
                {
                    if (pixels[i].a <= 12) continue;
                    int x = i % width, y = i / width;
                    left = Math.Min(x,left);
                    right = Math.Max(x,right);
                    bottom = Math.Min(y,bottom);
                    top = Math.Max(y,top);
                }
                if (right < left || top < bottom) throw new InvalidDataException("Empty portrait " + name);
                float unit = camera.orthographicSize / width;
                camera.transform.position += unit * ((left + right + 1 - width) * camera.transform.right +
                    (bottom + top + 1 - width) * camera.transform.up);
                camera.orthographicSize = unit * (Math.Max(right - left, top - bottom) + 1) / coverage;
                if (alignBase)
                {
                    float height = unit * (top-bottom+1);
                    camera.transform.position += camera.transform.up * (.94f * camera.orthographicSize - height);
                }
            }

            Texture2D Read(int size)
            {
                var previous = RenderTexture.active;
                var rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.Default, size == 96 ? 8 : 4);
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                try
                {
                    camera.targetTexture = rt;
                    camera.Render();
                    RenderTexture.active = rt;
                    texture.ReadPixels(new Rect(0, 0, size, size), 0, 0, false);
                    return texture;
                }
                catch
                {
                    Object.DestroyImmediate(texture);
                    throw;
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }

            public void Dispose() => EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
