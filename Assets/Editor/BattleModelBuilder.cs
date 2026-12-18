using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FTProject.EditorTools
{
    public static class BattleModelBuilder
    {
        const string Menu = "Tools/塔防/3D/";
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

        const string Chicken = "B3D_Enemy_Chicken";
        const string Larva = "B3D_Enemy_Larva";

        // Maya takes share Death (0–18) and start Run at 20. Each rig has its own
        // last frame, distance per cycle and socket heights from the original model.
        static readonly Dictionary<string, (int runEnd, float stride, float hitHeight, float hpHeight)> Rigs = new()
        {
            [Chicken] = (32, .48f, .3175f, .805f),
            [Larva] = (36, .28f, .20549998f, .581f),
            ["B3D_Enemy_Crawler"] = (34, 0.3f, 0.210545f, 0.59109f),
            ["B3D_Enemy_Bat"] = (32, 0.62f, 0.169f, 0.508f),
            ["B3D_Enemy_Scarab"] = (36, 0.33f, 0.203f, 0.576f),
            ["B3D_Enemy_Rat"] = (34, 0.33f, 0.13516f, 0.44032001f),
            ["B3D_Enemy_Chick"] = (32, 0.2976f, 0.19684999f, 0.56369996f),
            ["B3D_Enemy_Caterpillar"] = (40, 0.25f, 0.20549998f, 0.581f),
            ["B3D_Enemy_Hen"] = (34, 0.44f, 0.3175f, 0.805f),
            ["B3D_Enemy_EvilEye"] = (36, 0.72f, 0.2002545f, 0.570509f),
            ["B3D_Enemy_PurpleScarab"] = (34, 0.36f, 0.203f, 0.576f),
            ["B3D_Enemy_Pig"] = (36, 0.43f, 0.23099998f, 0.63199997f),
            ["B3D_Enemy_Duck"] = (36, 0.33f, 0.2525f, 0.675f),
            ["B3D_Enemy_MeatBug"] = (38, 0.21f, 0.20549998f, 0.581f),
            ["B3D_Enemy_Goose"] = (38, 0.39f, 0.35549998f, 0.881f),
            ["B3D_Enemy_MohawkBat"] = (32, 0.64f, 0.1765f, 0.523f),
            ["B3D_Enemy_Ox"] = (40, 0.53f, 0.34499997f, 0.85999995f),
            ["B3D_Enemy_Bull"] = (36, 0.59f, 0.34499997f, 0.85999995f),
            ["B3D_Enemy_Rooster"] = (34, 0.42f, 0.329f, 0.828f),
            ["B3D_Enemy_CaveCaterpillar"] = (42, 0.24f, 0.20549998f, 0.581f),
            ["B3D_Enemy_Turkey"] = (40, 0.41f, 0.354779f, 0.879558f),
            ["B3D_Enemy_DreadEye"] = (38, 0.7f, 0.2002545f, 0.570509f),
            ["B3D_Enemy_Cow"] = (39, 0.5f, 0.34499997f, 0.85999995f),
            ["B3D_Enemy_Bear"] = (38, 0.53f, 0.253f, 0.676f),
            ["B3D_Enemy_Bunny"] = (36, 0.44f, 0.28754997f, 0.74509996f),
            ["B3D_Enemy_DarkBunny"] = (34, 0.47f, 0.28754997f, 0.74509996f),
            ["B3D_Enemy_Wasp"] = (28, 0.44f, 0.169f, 0.508f),
            ["B3D_Enemy_Ram"] = (35, 0.49f, 0.2795035f, 0.729007f),
            ["B3D_Enemy_Wolf"] = (34, 0.59f, 0.274f, 0.718f),
            ["B3D_Enemy_Piggy"] = (34, 0.36f, 0.19173f, 0.55346f),
            ["B3D_Enemy_Hog"] = (36, 0.46f, 0.23099998f, 0.63199997f),
            ["B3D_Enemy_Boar"] = (36, 0.49f, 0.2695f, 0.709f),
            ["B3D_Enemy_RoyalBoar"] = (38, 0.45f, 0.292f, 0.754f),
            ["B3D_Enemy_CaveRat"] = (32, 0.32f, 0.13516f, 0.44032001f),
            ["B3D_Enemy_Ghost"] = (44, 0.78f, 0.2905f, 0.751f),
            ["B3D_Enemy_Porcupine"] = (37, 0.28f, 0.17452998f, 0.51905996f),
            ["B3D_Enemy_RatKing"] = (35, 0.31f, 0.15934f, 0.48868f),
            ["B3D_Enemy_Pug"] = (32, 0.33f, 0.175902f, 0.521804f),
            ["B3D_Enemy_Husky"] = (34, 0.55f, 0.2603f, 0.69060004f),
            ["B3D_Enemy_MosquitoParasite"] = (34, 0.52f, 0.20549998f, 0.581f),
            ["B3D_Enemy_Watchdog"] = (36, 0.5f, 0.2603f, 0.69060004f),
            ["B3D_Enemy_Cerberus"] = (36, 0.54f, 0.274f, 0.718f),
            ["B3D_Enemy_Sheep"] = (38, 0.42f, 0.32599998f, 0.82199997f),
            ["B3D_Enemy_Goat"] = (34, 0.44f, 0.27265498f, 0.71531f),
            ["B3D_Enemy_Burro"] = (38, 0.65f, 0.3905f, 0.95100003f),
            ["B3D_Enemy_Horse"] = (36, 0.82f, 0.360866f, 0.89173204f),
            ["B3D_Enemy_GreenParasite"] = (36, 0.2f, 0.20549998f, 0.581f),
            ["B3D_Enemy_FancyParasite"] = (40, 0.22f, 0.210545f, 0.59109f),
            ["B3D_Enemy_IceParasite"] = (42, 0.19f, 0.210545f, 0.59109f),
            ["B3D_Enemy_VolcanoParasite"] = (36, 0.23f, 0.210545f, 0.59109f),
            ["B3D_Enemy_Monkey"] = (32, 0.44f, 0.25123f, 0.67246f),
            ["B3D_Enemy_Pony"] = (34, 0.58f, 0.2995185f, 0.769037f),
            ["B3D_Enemy_Donkey"] = (38, 0.62f, 0.3905f, 0.95100003f),
            ["B3D_Enemy_Ogre"] = (38, 0.51f, 0.38349998f, 0.937f),
            ["B3D_Enemy_SlugQueen"] = (44, 0.2f, 0.210545f, 0.59109f),
            ["B3D_Enemy_Gobbler"] = (38, 0.43f, 0.354779f, 0.879558f),
            ["B3D_Enemy_ForestTurkey"] = (36, 0.42f, 0.354779f, 0.879558f),
            ["B3D_Enemy_Troll"] = (36, 0.49f, 0.38349998f, 0.937f),
            ["B3D_Enemy_CrystalLizard"] = (36, 0.32f, 0.17943099f, 0.528862f),
            ["B3D_Enemy_FlyingDemon"] = (38, 0.84f, 0.2905f, 0.751f),
            ["B3D_Enemy_InfectedRat"] = (34, 0.34f, 0.17943099f, 0.528862f),
            ["B3D_Enemy_Juggernaut"] = (40, 0.46f, 0.3965f, 0.963f),
            ["B3D_Enemy_Swine"] = (37, 0.44f, 0.23099998f, 0.63199997f),
            ["B3D_Enemy_Porky"] = (39, 0.41f, 0.253f, 0.676f),
            ["B3D_Enemy_MinerBoar"] = (37, 0.46f, 0.2695f, 0.709f),
            ["B3D_Enemy_PirateBoar"] = (35, 0.5f, 0.2695f, 0.709f),
            ["B3D_Enemy_WolfHound"] = (33, 0.55f, 0.2603f, 0.69060004f),
            ["B3D_Enemy_Warg"] = (36, 0.66f, 0.31103998f, 0.79208f),
            ["B3D_Enemy_Tiger"] = (35, 0.66f, 0.23624998f, 0.6425f),
            ["B3D_Enemy_Panther"] = (33, 0.69f, 0.23624998f, 0.6425f),
            ["B3D_Enemy_Lion"] = (37, 0.61f, 0.2712505f, 0.712501f),
            ["B3D_Enemy_SabretoothTiger"] = (36, 0.63f, 0.23624998f, 0.6425f),
            ["B3D_Enemy_BattlePanther"] = (35, 0.62f, 0.26565f, 0.7013f),
            ["B3D_Enemy_ScarabMounted"] = (38, 0.31f, 0.24249998f, 0.655f),
            ["B3D_Enemy_BugQueen"] = (38, 0.36f, 0.33396f, 0.83792f),
            ["B3D_Enemy_BullMounted"] = (41, 0.51f, 0.34499997f, 0.85999995f),
            ["B3D_Enemy_BlackBoar"] = (35, 0.53f, 0.2695f, 0.709f),
            ["B3D_Enemy_Butcher"] = (37, 0.47f, 0.3965f, 0.963f),
            ["B3D_Enemy_BlackWolf"] = (33, 0.63f, 0.274f, 0.718f),
            ["B3D_Enemy_Nightmare"] = (34, 0.8f, 0.41399997f, 0.99799997f),
            ["B3D_Enemy_Mimic"] = (36, 0.43f, 0.265f, 0.7f),
            ["B3D_Enemy_BlueScorpion"] = (36, 0.26f, 0.2714755f, 0.712951f),
            ["B3D_Enemy_RedScorpion"] = (34, 0.29f, 0.2714755f, 0.712951f),
            ["B3D_Enemy_WinterWolfTypeA"] = (35, 0.55f, 0.274f, 0.718f),
            ["B3D_Enemy_WinterWolfTypeB"] = (36, 0.53f, 0.274f, 0.718f),
            ["B3D_Enemy_WinterBoar"] = (38, 0.48f, 0.2695f, 0.709f),
            ["B3D_Enemy_WinterOgre"] = (40, 0.49f, 0.38349998f, 0.937f),
            ["B3D_Enemy_MechanicalParasiteTypeA"] = (36, 0.2f, 0.20549998f, 0.581f),
            ["B3D_Enemy_MechanicalParasiteTypeB"] = (34, 0.23f, 0.20549998f, 0.581f),
            ["B3D_Enemy_Dreadnought"] = (42, 0.45f, 0.3965f, 0.963f),
            ["B3D_Enemy_WildRooster"] = (32, 0.44f, 0.329f, 0.828f),
            ["B3D_Enemy_BearMounted"] = (41, 0.48f, 0.281f, 0.732f),
            ["B3D_Enemy_PossessedRat"] = (31, 0.35f, 0.13516f, 0.44032001f),
            ["B3D_Enemy_PossessedWatchdog"] = (34, 0.58f, 0.274f, 0.718f),
            ["B3D_Enemy_PossessedBlackBoar"] = (34, 0.54f, 0.29549998f, 0.761f),
            ["B3D_Enemy_PossessedBlackBear"] = (36, 0.58f, 0.281f, 0.732f),
            ["B3D_Enemy_Maneater"] = (35, 0.52f, 0.38349998f, 0.937f),
            ["B3D_Enemy_MimicChest"] = (40, 0.48f, 0.265f, 0.7f),
            ["B3D_Enemy_Punisher"] = (36, 0.5f, 0.3965f, 0.963f),
            ["B3D_Enemy_WhiteWolf"] = (34, 0.61f, 0.274f, 0.718f),
            ["B3D_Enemy_WinterWarg"] = (38, 0.62f, 0.31103998f, 0.79208f),
            ["B3D_Enemy_WinterBear"] = (40, 0.52f, 0.253f, 0.676f),
            ["B3D_Enemy_Cannibal"] = (34, 0.54f, 0.38349998f, 0.937f),
            ["B3D_Enemy_Drake"] = (34, 0.36f, 0.2525f, 0.675f),
            ["B3D_Enemy_AdvancedHen"] = (36, 0.39f, 0.329f, 0.828f),
            ["B3D_Enemy_MossQueen"] = (40, 0.34f, 0.33396f, 0.83792f),
            ["B3D_Enemy_Zombie"] = (42, 0.36f, 0.362f, 0.894f)
        };

        internal static IEnumerable<string> RiggedEnemies => Rigs.Keys;

        [MenuItem(Menu + "重建鸡的骨骼与动作")]
        static void BuildChicken() => Debug.Log(Build(Chicken));

        [MenuItem(Menu + "重建幼虫的骨骼与动作")]
        static void BuildLarva() => Debug.Log(Build(Larva));

        // The Animation window discovers clips through the Animator on the prefab root.
        // Keep the same FBX references as BattleMotion and preserve state IDs on rebuild.
        static AnimatorController PreviewController(string key, AnimationClip[] clips)
        {
            string path = BattleModelCatalog.Art + "Animations/" + key + "_Preview.controller";
            Folders(path);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            foreach (var child in machine.states)
            {
                var state = child.state;
                if (clips.Any(clip => clip.name == state.name)) continue;
                machine.RemoveState(state);
                if (state && AssetDatabase.IsSubAsset(state)) Object.DestroyImmediate(state, true);
            }
            for (int i = 0; i < clips.Length; i++)
            {
                var clip = clips[i];
                var state = machine.states.FirstOrDefault(child => child.state.name == clip.name).state;
                if (!state)
                    state = machine.AddState(clip.name, new Vector3(300 + i % 2 * 250, 120 + i / 2 * 80, 0));
                state.motion = clip;
                if (i == (int)BattleMotion.Action.Run) machine.defaultState = state;
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
            return controller;
        }

        static void ImportRig(ModelImporter importer, int runEnd)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            importer.importLights = importer.importCameras = false;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.SaveAndReimport();

            var take = importer.defaultClipAnimations.Single();
            // Reuse named slices so their FBX file IDs survive a shorter or reordered list.
            var existing = importer.clipAnimations;
            ModelImporterClipAnimation Clip(BattleMotion.Action action, int start, int end, bool loop = false)
            {
                var name = action.ToString();
                var clip = existing.FirstOrDefault(c => c.name == name) ?? new ModelImporterClipAnimation();
                clip.takeName = take.takeName;
                clip.name = name;
                clip.firstFrame = start;
                clip.lastFrame = end;
                clip.loopTime = loop;
                clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
                return clip;
            }
            importer.clipAnimations = new[]
            {
                Clip(BattleMotion.Action.Run, 20, runEnd, true),
                Clip(BattleMotion.Action.Death, 0, 18)
            };
            importer.SaveAndReimport();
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
            bool rigged = Rigs.TryGetValue(key, out var rig);
            if (rigged) ImportRig(importer, rig.runEnd);
            else if (importer.importAnimation || importer.materialImportMode != ModelImporterMaterialImportMode.None)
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
                model.Parts = go.GetComponentsInChildren<Renderer>();
                if (rigged)
                {
                    var animator = go.GetComponent<Animator>();
                    if (!animator || !animator.avatar || model.Parts.Any(p => !(p is SkinnedMeshRenderer)))
                        throw new InvalidDataException("Missing enemy rig in " + path);
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().ToArray();
                    model.Motion = go.AddComponent<BattleMotion>();
                    model.Motion.RunStride = rig.stride;
                    model.Motion.Clips = Enum.GetNames(typeof(BattleMotion.Action))
                        .Select(name => clips.Single(c => c.name == name && c.length > 0)).ToArray();
                    animator.runtimeAnimatorController = PreviewController(key, model.Motion.Clips);
                }
                if (model.Parts.Length == 0 || go.GetComponentInChildren<Camera>() || go.GetComponentInChildren<Light>())
                    throw new InvalidDataException(path);
                var b = model.Parts[0].bounds;
                int triangles = 0;
                foreach (var r in model.Parts)
                {
                    var mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh;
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
                    // Preserve original socket heights. Skinned bounds cover the entire animation set.
                    model.HitAnchor = Add(root, "HitAnchor", rigged ? rig.hitHeight : b.center.y);
                    model.HpAnchor = Add(root, "HpAnchor", rigged ? rig.hpHeight : b.max.y + .17f);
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
                    reloaded.GetComponentsInChildren<Renderer>().Any(r => r.sharedMaterial != material))
                    throw new InvalidDataException(addr.EditorPath);
                return string.Join("\t", key, path, AssetDatabase.AssetPathToGUID(path), addr.EditorPath,
                    AssetDatabase.AssetPathToGUID(addr.EditorPath), addr.Bundle, b.min.ToString("F5"),
                    b.max.ToString("F5"), triangles, model.Parts.Length, string.Join(",", model.Parts.Select(r => r.name)));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
