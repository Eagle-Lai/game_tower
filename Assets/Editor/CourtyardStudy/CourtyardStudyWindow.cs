using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FTProject.EditorTools
{
    // Study C is deliberately editor-only. It uses the game's deck without starting a level.
    public sealed class CourtyardStudyWindow : EditorWindow
    {
        static readonly string[] Keys = {
            "Enemy_Wolf", "Enemy_Boar", "Enemy_Scarab", "Tower_Normal1", "Tower_Power1", "Tower_Retard1"
        };
        static readonly string[] Views = { "六件近景", "庭院全景", "转角阵形", "怪物侧面" };
        static readonly string[] Versions = { "方案 C", "现有模型" };
        int view, version;
        Texture2D frame;
        string error;

        [MenuItem("Tools/塔防/3D/松风别苑 · 方案 C 对照")]
        public static void Open() => GetWindow<CourtyardStudyWindow>("松风别苑 · 方案 C");

        void OnDisable()
        {
            if (frame) DestroyImmediate(frame);
        }

        void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            view = GUILayout.Toolbar(view, Views);
            version = GUILayout.Toolbar(version, Versions);
            bool refresh = EditorGUI.EndChangeCheck() || GUILayout.Button("重新渲染");
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("退出播放后可以切换样板。", MessageType.Info);
                return;
            }
            if (refresh || (!frame && error == null))
            {
                try
                {
                    var next = Render(view, version == 0);
                    if (frame) DestroyImmediate(frame);
                    frame = next;
                    error = null;
                }
                catch (Exception ex) { error = ex.Message; }
            }
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
            else if (frame)
            {
                var rect = GUILayoutUtility.GetRect(1, 10000, 1, 10000);
                GUI.DrawTexture(rect, frame, ScaleMode.ScaleToFit, false);
            }
        }

        public static Texture2D Render(int mode, bool modern)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || mode < 0 || mode >= Views.Length)
                throw new InvalidOperationException("Select a study in Edit mode.");
            var scene = EditorSceneManager.NewPreviewScene();
            var owned = new List<Object>();
            var previous = RenderTexture.active;
            RenderTexture target = null;
            Texture2D image = null;
            Action clear = null;
            try
            {
                GameObject Make(string n)
                {
                    var go = new GameObject(n);
                    SceneManager.MoveGameObjectToScene(go, scene);
                    return go;
                }
                Material Mat(string path)
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                    if (!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException(path);
                    var material = new Material(shader);
                    owned.Add(material);
                    return material;
                }
                var overlay = Mat(ResTable.Get(BattleModelCatalog.Surface).EditorPath);
                overlay.SetFloat("_VertexTint", 1);
                overlay.SetFloat("_Unlit", 1);
                var shade = Mat(ResTable.Get(BattleModelCatalog.Shade).EditorPath);
                const string folder = "Assets/Editor/CourtyardStudy/";
                var patina = Mat(folder + "Patina.shader");
                var fur = Mat(folder + "Patina.shader");
                fur.SetFloat("_Coat", 1);
                var palette = AssetDatabase.LoadAssetAtPath<Material>(ResTable.Get(BattleModelCatalog.Material).EditorPath);
                var maps = SimpleJSON.JSON.Parse(File.ReadAllText("Assets/ConfigJson/tblevelmap.json"));
                var map = new LevelMapConfig(new cfg.LevelMap(maps[0]));
                if (map.LevelId != 1 || !string.IsNullOrEmpty(map.Validate())) throw new InvalidDataException("Level 1");
                clear = BattleStage.DrawPreviewDeck(Make("Courtyard").transform, map, 1, overlay, AssetDatabase.LoadAssetAtPath);

                void Shadow(Vector3 p, float rx, float rz, float opacity, float yaw)
                {
                    var root = Make("Contact");
                    root.transform.position = new Vector3(p.x, .009f, p.z);
                    root.transform.rotation = Quaternion.Euler(0, yaw, 0);
                    var mesh = new Mesh();
                    owned.Add(mesh);
                    mesh.vertices = new[] { new Vector3(-rx,0,-rz), new Vector3(-rx,0,rz),
                                            new Vector3(rx,0,rz), new Vector3(rx,0,-rz) };
                    mesh.uv = new[] { new Vector2(-1,-1), new Vector2(-1,1), new Vector2(1,1), new Vector2(1,-1) };
                    mesh.colors = Enumerable.Repeat(new Color(.1f,.14f,.12f,opacity), 4).ToArray();
                    mesh.triangles = new[] { 0,1,2,0,2,3 };
                    root.AddComponent<MeshFilter>().sharedMesh = mesh;
                    root.AddComponent<MeshRenderer>().sharedMaterial = shade;
                }

                void Place(int i, float x, float z, float angle, float scale = 1)
                {
                    string path = modern ? folder + "Study_" + Keys[i] + ".fbx" : ResTable.Get("B3D_" + Keys[i]).EditorPath;
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (!asset) throw new FileNotFoundException(path);
                    var t = ((GameObject)PrefabUtility.InstantiatePrefab(asset, scene)).transform;
                    foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
                    {
                        var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                        if (!mesh || !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) || mesh.subMeshCount != 1)
                            throw new InvalidDataException(path);
                        r.sharedMaterial = modern ? (i < 2 ? fur : patina) : palette;
                    }
                    t.position = new Vector3(x,0,z);
                    t.localScale = Vector3.one * scale;
                    bool beast = i < 3;
                    (beast ? t : t.Find("YawPivot")).localRotation = Quaternion.Euler(0,angle,0);
                    float rx = beast ? (i == 0 ? .208f : .307f) : .54f;
                    float rz = beast ? (i == 2 ? .36f : .47f) : .49f;
                    Shadow(t.position + new Vector3(.085f,0,.051f)*scale, rx*scale, rz*scale, .59f, beast ? angle : 0);
                    // Extra contact at the feet in the close studies only.
                    if (modern && beast && (mode == 0 || mode == 3))
                    {
                        for (int s = -1; s <= 1; s += 2)
                        {
                            if (i == 2)
                            {
                                for (int j = -1; j <= 1; ++j)
                                    Shadow(t.TransformPoint(-s*(.461f-.034f*j*j),0,j*.297f-.002f),.045f,.043f,.46f,angle);
                            }
                            else
                            {
                                float offset = -s*(i == 0 ? .077f : .098f);
                                Shadow(t.TransformPoint(offset,0,.192f+.084f*s),.061f,.09f,.47f,angle);
                                Shadow(t.TransformPoint(offset,0,-.224f+.083f*s),.061f,.09f,.47f,angle);
                            }
                        }
                    }
                }

                int w = 1600, h = 900;
                float span = 3.92f, pitch = 42, centerY = .31f, centerZ = 0;
                switch (mode)
                {
                    case 0:
                        for (int i = 0; i < 3; i++)
                        {
                            Place(i, (i-1)*1.25f, -.61f, 124);
                            Place(i+3, (i-1)*1.25f, .58f, 143);
                        }
                        break;
                    case 1:
                        span = 16.18407f; pitch = 45; centerY = 0; centerZ = .43f;
                        for (int i = 0; i < 3; i++)
                        {
                            Place(i+3, -2+i*2, 1, 151+i*24);
                            Place(5-i, -2+i*2, -1, -30+i*18);
                        }
                        int[] line = { 0,0,1,2,2,0,1,0,0,1,2 };
                        for (int i = 0; i < line.Length; ++i) Place(line[i], -4.9f+i*.96f, 0, 90, .77f);
                        break;
                    case 2:
                        span = 7.5f; pitch = 45; centerY = .18f;
                        Place(3, -1, 0, 222); Place(4, 0, 0, 175); Place(5, 1, 0, 158);
                        Place(4, -1, 1, 202); Place(3, 1, 1, 135);
                        Place(0, -3.12f, 1, 90, .77f); Place(1, -2.29f, .96f, 118, .77f);
                        Place(0, -2, .16f, 180, .77f); Place(2, -2, -.69f, 157, .77f);
                        Place(1, -1.32f, -1, 90, .77f); Place(0, -.49f, -1, 90, .77f);
                        Place(0, .35f, -1, 90, .77f); Place(2, 1.21f, -1, 90, .77f);
                        Place(1, 2, -.83f, 54, .77f); Place(2, 2, .02f, 0, .77f);
                        Place(0, 2.26f, .88f, 45, .77f); Place(0, 3.1f, 1, 90, .77f);
                        break;
                    case 3:
                        h = 480; span = 3.86f; pitch = 22; centerY = .26f; centerZ = 1;
                        for (int i = 0; i < 3; i++) Place(i,(i-1)*1.25f,1,101);
                        break;
                }
                var cam = Make("Study camera").AddComponent<Camera>();
                cam.enabled = false;
                cam.scene = scene;
                cam.orthographic = true;
                cam.allowHDR = false;
                cam.aspect = (float)w/h;
                cam.orthographicSize = span/cam.aspect*.5f;
                cam.transform.rotation = Quaternion.Euler(pitch,0,0);
                cam.transform.position = new Vector3(0, centerY, centerZ) - cam.transform.forward*24;
                target = RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
                cam.targetTexture = target;
                cam.Render();
                RenderTexture.active = target;
                image = new Texture2D(w,h,TextureFormat.RGB24,false) { hideFlags = HideFlags.HideAndDontSave };
                image.ReadPixels(new Rect(0,0,w,h),0,0);
                image.Apply();
                cam.targetTexture = null;
                return image;
            }
            catch
            {
                if (image) DestroyImmediate(image);
                throw;
            }
            finally
            {
                RenderTexture.active = previous;
                clear?.Invoke();
                EditorSceneManager.ClosePreviewScene(scene);
                if (target) RenderTexture.ReleaseTemporary(target);
                foreach (var obj in owned) DestroyImmediate(obj);
            }
        }
    }
}
