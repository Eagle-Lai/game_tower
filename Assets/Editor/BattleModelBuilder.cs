using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FTProject.EditorTools
{
    public static class BattleModelBuilder
    {
        const string Menu = "Tools/塔防/3D/";
        [MenuItem(Menu + "Next level in 3D")]
        static void Toggle()
        {
            BattleStage.Requested = !BattleStage.Requested;
            Debug.Log("Next battle: " + (BattleStage.Requested ? "3D" : "2D"));
        }

        [MenuItem(Menu + "Next level in 3D", true)]
        static bool ValidateToggle()
        {
            UnityEditor.Menu.SetChecked(Menu + "Next level in 3D", BattleStage.Requested);
            return Application.isPlaying;
        }

        const string TestMenu = Menu + "Play Boot with isolated save";
        const string StorageKey = "FT.Balance.TestStorageContext";
        const string OwnerKey = "FT.Battle3D.BootTest";
        const string PreviousKey = OwnerKey + ".Previous";
        const string Boot = "Assets/Scenes/Boot.unity";

        [MenuItem(TestMenu, true)]
        static bool CanPlayTest()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                BuildPipeline.isBuildingPlayer || SaveManager.IsTestStorage ||
                !string.IsNullOrEmpty(SessionState.GetString(OwnerKey, ""))) return false;
            for (int i = 0; i < EditorSceneManager.sceneCount; ++i)
                if (EditorSceneManager.GetSceneAt(i).isDirty) return false;
            return true;
        }

        [MenuItem(TestMenu)]
        static void PlayTest()
        {
            if (!CanPlayTest()) return;
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Boot);
            if (!scene) throw new FileNotFoundException(Boot);
            string id = "b3d-boot-" + Guid.NewGuid().ToString("N");
            var prior = EditorSceneManager.playModeStartScene;
            SessionState.SetString(PreviousKey, prior ? AssetDatabase.GetAssetPath(prior) : "");
            SessionState.SetString(OwnerKey, id);
            SessionState.SetString(StorageKey, id);
            try
            {
                if (!SaveManager.IsTestStorage) throw new InvalidOperationException("Test storage not active.");
                EditorSceneManager.playModeStartScene = scene;
                EditorApplication.EnterPlaymode();
            }
            catch
            {
                RestoreTest();
                throw;
            }
        }

        [InitializeOnLoadMethod]
        static void WatchTest()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode) RestoreTest();
            };
        }

        static void RestoreTest()
        {
            string id = SessionState.GetString(OwnerKey, "");
            if (string.IsNullOrEmpty(id)) return;
            if (SessionState.GetString(StorageKey, "") == id) SessionState.EraseString(StorageKey);
            if (AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) == Boot)
            {
                string prior = SessionState.GetString(PreviousKey, "");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(prior)
                    ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(prior);
            }
            SessionState.EraseString(OwnerKey);
            SessionState.EraseString(PreviousKey);
        }

        static void Folders(string path)
        {
            string folder = Path.GetDirectoryName(path).Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            Folders(folder);
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
        }

        public static Material Palette()
        {
            string path = ResTable.Get(BattleModelCatalog.Material).EditorPath;
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) return existing;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ResTable.Get(BattleModelCatalog.Surface).EditorPath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ResTable.Get("B3D_Palette").EditorPath);
            if (!shader || !texture || ShaderUtil.ShaderHasError(shader))
                throw new InvalidDataException("Battle shader or palette missing");
            var ti = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
            ti.sRGBTexture = true;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
            Folders(path);
            var material = new Material(shader) { mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(ti.assetPath),
                enableInstancing = true, name = "BattlePalette" };
            material.SetTexture("_FinishMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BattleFinishBaker.Path));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        [MenuItem(Menu + "Build selected FBX")]
        static void BuildSelected()
        {
            foreach (var selected in Selection.objects)
            {
                string path = AssetDatabase.GetAssetPath(selected);
                if (!path.StartsWith(BattleModelCatalog.Art + "Models/", StringComparison.Ordinal) ||
                    !path.EndsWith(".fbx", StringComparison.Ordinal)) continue;
                Build(Path.GetFileNameWithoutExtension(path));
            }
        }

        static Transform Add(Transform parent, string name, float height, float z = 0f)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = new Vector3(0, height, z);
            return child;
        }

        public static string Build(string key)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Play mode");
            var addr = ResTable.Get(key);
            var path = ResTable.Get(key + "_Mesh").EditorPath;
            if (!addr.EditorPath.StartsWith(BattleModelCatalog.Prefabs, StringComparison.Ordinal))
                throw new InvalidOperationException(key);
            if (path.EndsWith(".asset", StringComparison.Ordinal))
                throw new InvalidOperationException("Use Tools/塔防/3D/六塔模型与界面 for generated tower meshes.");
            var material = Palette();
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (!importer) throw new FileNotFoundException(path);
            if (importer.importAnimation || importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importLights = importer.importCameras = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.None;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.SaveAndReimport();
            }
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.name = key;
                var model = go.AddComponent<BattleModel>();
                model.Parts = go.GetComponentsInChildren<MeshRenderer>();
                if (model.Parts.Length == 0 || go.GetComponentInChildren<Camera>() || go.GetComponentInChildren<Light>())
                    throw new InvalidDataException(path);
                var b = model.Parts[0].bounds;
                int triangles = 0;
                foreach (var r in model.Parts)
                {
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    if (mesh.subMeshCount != 1 || mesh.uv.Length != mesh.vertexCount || mesh.normals.Length != mesh.vertexCount)
                        throw new InvalidDataException(path + " invalid UVs, normals or materials");
                    triangles += (int)mesh.GetIndexCount(0) / 3;
                    r.sharedMaterial = material;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    b.Encapsulate(r.bounds);
                }
                var root = go.transform;
                Transform Find(string n) => root.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == n);
                if (key.StartsWith("B3D_Enemy_", StringComparison.Ordinal))
                {
                    model.Visual = Find("Visual");
                    if (!model.Visual) throw new InvalidDataException(key + " Visual");
                    model.HitAnchor = Add(root, "HitAnchor", b.center.y);
                    model.HpAnchor = Add(root, "HpAnchor", b.max.y + .17f);
                    model.ShadowAnchor = Add(root, "ShadowAnchor", 0);
                    model.Head = Find("Head");
                    model.Tail = Find("Tail");
                    model.LeftWing = Find("LeftWing"); model.RightWing = Find("RightWing");
                    model.LeftLeg = Find("LeftLeg"); model.RightLeg = Find("RightLeg");
                    model.Segments = root.GetComponentsInChildren<Transform>()
                        .Where(t => t.name.StartsWith("Segment", StringComparison.Ordinal)).OrderBy(t => t.name).ToArray();
                }
                else if (key.StartsWith("B3D_Tower_", StringComparison.Ordinal))
                {
                    model.YawPivot = Find("YawPivot");
                    if (!model.YawPivot || !Find("Base")) throw new InvalidDataException(key + " YawPivot/Base");
                    model.UiAnchor = Add(root, "UiAnchor", b.max.y + .08f);
                    bool normal = key.Contains("Normal");
                    int rank = key[key.Length - 1] - '0';
                    model.FxOrigin = Add(model.YawPivot, "FxOrigin", normal ? new[] { .357f, .509f, .585f }[rank] : b.max.y,
                        normal ? .411f : .02f);
                    if (key.Contains("Retard"))
                    {
                        Add(root, "AuraOrigin", .01f);
                        Add(model.YawPivot, "CrystalPivot", new[] { .405f, .602f, .778f }[rank]);
                    }
                }
                Folders(addr.EditorPath);
                var output = PrefabUtility.SaveAsPrefabAsset(go, addr.EditorPath);
                var reloaded = AssetDatabase.LoadAssetAtPath<GameObject>(addr.EditorPath);
                if (!output || !reloaded || !reloaded.GetComponent<BattleModel>() ||
                    reloaded.GetComponentsInChildren<MeshRenderer>().Any(r => r.sharedMaterial != material))
                    throw new InvalidDataException(addr.EditorPath);
                return string.Join("\t", key, path, AssetDatabase.AssetPathToGUID(path), addr.EditorPath,
                    AssetDatabase.AssetPathToGUID(addr.EditorPath), addr.Bundle, b.min.ToString("F5"),
                    b.max.ToString("F5"), triangles, model.Parts.Length, string.Join(",", model.Parts.Select(r => r.name)));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
