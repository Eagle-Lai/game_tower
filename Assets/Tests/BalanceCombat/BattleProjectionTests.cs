using NUnit.Framework;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace FTProject.Tests
{
    public sealed class BattleProjectionTests
    {
        [Test]
        public void BattlePitchIsEditableAndBounded()
        {
            var go = new GameObject("Camera parameter test");
            go.SetActive(false);
            try
            {
                var camera = go.AddComponent<CameraController>();
                Assert.AreEqual(45f, camera.BattlePitch);
                camera.BattlePitch = 65f;
                Assert.AreEqual(65f, camera.BattlePitch);
                camera.BattlePitch = -1f;
                Assert.AreEqual(BattleProjection.MinPitch, camera.BattlePitch);
                camera.BattlePitch = 92f;
                Assert.AreEqual(BattleProjection.MaxPitch, camera.BattlePitch);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void EveryCampaignGardenMatchesTheMapWithoutChangingPickingOrOwningTheSourceMesh()
        {
            var maps = SimpleJSON.JSON.Parse(System.IO.File.ReadAllText(
                Application.dataPath + "/ConfigJson/tblevelmap.json"));
            Assert.Greater(maps.Count, 0);
            var overlay = new Material(AssetDatabase.LoadAssetAtPath<Shader>(
                ResTable.Get(BattleModelCatalog.Surface).EditorPath));
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                for (int i=0; i<maps.Count; i++)
                {
                    var map = new LevelMapConfig(new cfg.LevelMap(maps[i]));
                    string label = "Level " + map.LevelId;
                    var root = new GameObject(label);
                    SceneManager.MoveGameObjectToScene(root, scene);
                    System.Action release = null;
                    const float cell = 1.37f;
                    try
                    {
                        release = BattleStage.DrawPreviewDeck(root.transform, map, cell,
                            overlay, AssetDatabase.LoadAssetAtPath);
                        var renderers = root.GetComponentsInChildren<MeshRenderer>();
                        Assert.IsEmpty(root.GetComponentsInChildren<Collider>(), label);
                        Assert.IsEmpty(root.GetComponentsInChildren<Collider2D>(), label);
                        var lawn = renderers.Single(r => r.name == "Lawn");
                        var mat = lawn.sharedMaterial;
                        Assert.IsTrue(mat.shader.isSupported, label);
                        Assert.AreEqual(0f, mat.GetFloat("_Grid"), label);
                        var asset = lawn.GetComponent<MeshFilter>().sharedMesh;
                        Assert.AreEqual(ResTable.Get(BattleModelCatalog.Garden).EditorPath,
                            AssetDatabase.GetAssetPath(asset), label);
                        var origin = new Vector2(-map.Cols*.5f, map.Rows*.5f)*cell;
                        int obstacles = 0;
                        for (int row=0; row<map.Rows; row++)
                        for (int col=0; col<map.Cols; col++)
                        {
                            var symbol = map.GetCell(row,col);
                            if (symbol!='S' && symbol!='E' && symbol!='#') continue;
                            Vector2 p = BoardGeometry.CellCenter(row,col,cell,origin);
                            if (symbol=='#')
                            {
                                obstacles++;
                                Assert.IsTrue(renderers.Any(r => r.name=="Rocks" &&
                                    Vector2.Distance(BattleProjection.ToLogic(r.transform.position),p)<.1f*cell),label);
                                continue;
                            }
                            var marker = renderers.Single(r => r.name == (symbol=='S'?"JadeSeal":"CinnabarSeal"));
                            Assert.Less(Vector2.Distance(BattleProjection.ToLogic(marker.transform.position),p),.0001f,label);
                            Vector4 gate = mat.GetVector(symbol=='S'?"_StartGate":"_EndGate");
                            Assert.Less(Vector2.Distance(new Vector2(gate.x,gate.y)*cell,p),.0001f,label);
                            bool edge = row==0 || row==map.Rows-1 || col==0 || col==map.Cols-1;
                            Assert.AreEqual(edge?1f:0f,gate.z*gate.z+gate.w*gate.w,label);
                        }
                        Assert.AreEqual(obstacles, renderers.Count(r => r.name=="Rocks" &&
                            Mathf.Abs(r.transform.localPosition.x)<.5f*map.Cols &&
                            Mathf.Abs(r.transform.localPosition.z)<.5f*map.Rows),label);
                        if (map.HasAirSpawn) Assert.IsTrue(renderers.Single(r=>r.name=="Map details").enabled,label);
                        release();
                        release = null;
                        Assert.IsTrue(mat == null, label);
                        Assert.IsTrue(asset != null, label);
                    }
                    finally { release?.Invoke(); Object.DestroyImmediate(root); }
                }
            }
            finally
            {
                Object.DestroyImmediate(overlay);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void L01GroundCoordinates()
        {
            Vector3 At(int r, int c) => BattleProjection.ToWorld(
                BoardGeometry.CellCenter(r, c, 1, new Vector2(-6.5f, 3.5f)));
            Assert.AreEqual(new Vector3(-6,0,3), At(0,0));
            Assert.AreEqual(Vector3.zero, At(3,6));
            Assert.AreEqual(new Vector3(-6,0,0), At(3,0));
            Assert.AreEqual(new Vector3(6,0,0), At(3,12));
            Assert.AreEqual(new Vector2(-6,3), BattleProjection.ToLogic(At(0,0) + Vector3.up));
        }

        [TestCase(13,7,1f,16f/9f,0f,0f,45f)]
        [TestCase(17,9,1.7f,20f/9f,2f,-.2f,45f)]
        [TestCase(16,9,.7f,4f/3f,3f,-3f,45f)]
        [TestCase(13,7,1f,16f/9f,0f,0f,35f)]
        [TestCase(17,9,1.7f,20f/9f,2f,-.2f,65f)]
        [TestCase(16,9,.7f,4f/3f,3f,-3f,80f)]
        public void PickEveryCenterWithInsets(int cols,int rows,float s,float aspect,float x,float y,float pitch)
        {
            var root = new GameObject("Projection test");
            try
            {
                var cam = root.AddComponent<Camera>();
                cam.aspect = aspect;
                var center = new Vector2(x,y);
                var origin = center + new Vector2(-cols*s*.5f,rows*s*.5f);
                var area = Rect.MinMaxRect(.08f,.16f,.94f,.84f);
                root.transform.position = BattleProjection.Fit(cam, rows, cols, s, center, area, pitch);
                Assert.That(root.transform.eulerAngles.x, Is.EqualTo(pitch).Within(.001f));
                bool Pick(Vector2 point, out int r, out int c)
                {
                    var screen = cam.WorldToScreenPoint(BattleProjection.ToWorld(point));
                    Assert.True(BattleProjection.Pick(cam, screen, true, out var logic));
                    return BoardGeometry.WorldToCell(logic, s, origin, rows, cols, out r, out c);
                }
                for (int r=0; r<rows; r++)
                for (int c=0; c<cols; c++)
                {
                    var p = BoardGeometry.CellCenter(r,c,s,origin);
                    Assert.True(Pick(p, out int row, out int col));
                    Assert.AreEqual(r,row);
                    Assert.AreEqual(c,col);
                    Assert.True(area.Contains(cam.WorldToViewportPoint(BattleProjection.ToWorld(p, 1.5f*s))));
                }
                Assert.True(Pick(origin + s*new Vector2(.999f,-.999f),out int a,out int b));
                Assert.AreEqual(0,a+b);
                Assert.True(Pick(origin + s*new Vector2(1.001f,-1.001f),out a,out b));
                Assert.AreEqual(2,a+b);
                Assert.False(Pick(origin + s*new Vector2(cols+.001f,-1),out _,out _));
                Assert.False(Pick(origin + s*new Vector2(1,-rows-.001f),out _,out _));
                root.transform.rotation = Quaternion.identity;
                Assert.False(BattleProjection.Pick(cam, Vector2.zero, true, out _));
                root.transform.rotation = Quaternion.Euler(-65f,0,0);
                Assert.False(BattleProjection.Pick(cam, Vector2.zero, true, out _));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void TouchCancelOrMultitouchLocksWholeContact()
        {
            var t = new BattleTouchSequence();
            Assert.True(t.Accept(1,7,TouchPhase.Began));
            Assert.False(t.Accept(2,7,TouchPhase.Moved));
            Assert.False(t.Accept(1,7,TouchPhase.Ended));
            t.Accept(0,0,default);
            Assert.True(t.Accept(1,12,TouchPhase.Began));
            Assert.False(t.Accept(1,13,TouchPhase.Ended));
            t.Accept(0,0,default);
            Assert.False(t.Accept(1,12,TouchPhase.Canceled));
        }

        [Test]
        public void SpecialTilesRespectLogicalPermissions()
        {
            Assert.False(BoardGeometry.IsWalkable(BoardGeometry.ParseCell('X')));
            Assert.False(BoardGeometry.IsBuildable(BoardGeometry.ParseCell('X')));
            Assert.True(BoardGeometry.IsWalkable(BoardGeometry.ParseCell('P')));
            Assert.False(BoardGeometry.IsBuildable(BoardGeometry.ParseCell('P')));
        }

        [Test]
        public void ReusedModelClearsFlashPoseAndScaleAndMovesFromGroundToAir()
        {
            var root = new GameObject("Pooled actor");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ResTable.Get("B3D_Enemy_Chicken").EditorPath);
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<BattleModel>();
                var actor = root.AddComponent<BaseEnemy>();
                EnemyConfig Config(int air) => new EnemyConfig(new cfg.EnemyData(1,1,100,"Test",1,0,
                    "Enemy_Chicken",0,1,1,1,.2f,air,"","",1));
                actor.Init(Config(0),null);
                view.Spawn(actor,1);
                Assert.AreEqual(0f,view.transform.position.y);
                view.Impact();
                view.Pose(actor,.03f,1);
                Assert.True(view.Parts[0].HasPropertyBlock());
                view.Visual.localScale = Vector3.one * .1f;
                instance.SetActive(false);
                actor.OnRecycle();
                actor.transform.position = new Vector3(2,3,0);
                actor.Init(Config(1),null);
                view.Spawn(actor,1);
                Assert.False(view.Parts[0].HasPropertyBlock());
                Assert.True(instance.activeSelf);
                Assert.AreEqual(Vector3.one,view.Visual.localScale);
                Assert.Greater(view.transform.position.y,.6f);
                Assert.AreEqual(new Vector2(2,3),BattleProjection.ToLogic(view.transform.position));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(instance); }
        }

        [Test]
        public void ModelKeysHaveDistinctPrefabAndMeshAndNoLegacyVisuals()
        {
            int count = 0;
            foreach (var kv in ResTable.All)
            {
                if (!kv.Value.EditorPath.StartsWith(BattleModelCatalog.Prefabs)) continue;
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(kv.Value.EditorPath);
                Assert.IsNotNull(model,kv.Key);
                Assert.IsNull(model.GetComponentInChildren<SpriteRenderer>());
                var view = model.GetComponent<BattleModel>();
                Assert.IsNotNull(view,kv.Key);
                var importer = AssetImporter.GetAtPath(ResTable.Get(kv.Key + "_Mesh").EditorPath) as ModelImporter;
                if (kv.Key == "B3D_Enemy_Chicken" || kv.Key == "B3D_Enemy_Larva" ||
                    (importer && importer.importAnimation && importer.clipAnimations.Length > 0))
                {
                    Assert.IsNotNull(view.Motion, kv.Key);
                    Assert.Greater(view.Motion.RunStride, 0f, kv.Key);
                    if (kv.Key == "B3D_Enemy_Chicken") Assert.AreEqual(.48f, view.Motion.RunStride);
                    if (kv.Key == "B3D_Enemy_Larva") Assert.AreEqual(.28f, view.Motion.RunStride);
                    var animator = model.GetComponent<Animator>();
                    Assert.IsNotNull(animator);
                    Assert.IsFalse(animator.applyRootMotion);
                    Assert.IsNotNull(animator.runtimeAnimatorController);
                    CollectionAssert.AreEquivalent(view.Motion.Clips, AnimationUtility.GetAnimationClips(model));
                    var expected = new[] { "Run", "Death" };
                    CollectionAssert.AreEqual(expected, System.Enum.GetNames(typeof(BattleMotion.Action)));
                    CollectionAssert.AreEqual(expected, view.Motion.Clips.Select(c => c.name).ToArray());
                    Assert.IsTrue(view.Motion.Clips[(int)BattleMotion.Action.Run].isLooping);
                    Assert.IsFalse(view.Motion.Clips[(int)BattleMotion.Action.Death].isLooping);
                    Assert.IsTrue(view.Parts.All(p => p is SkinnedMeshRenderer skin && skin.bones.Length > 0));
                }
                else Assert.IsNull(model.GetComponentInChildren<Animator>());
                Assert.IsNotEmpty(view.Parts);
                foreach (var part in view.Parts)
                {
                    Assert.IsTrue(part.sharedMaterial.shader.isSupported,kv.Key);
                    Assert.AreEqual(ResTable.Get(kv.Key+"_Mesh").EditorPath,
                        AssetDatabase.GetAssetPath(part is SkinnedMeshRenderer skinned
                            ? skinned.sharedMesh : part.GetComponent<MeshFilter>().sharedMesh));
                }
                ++count;
            }
            Assert.AreEqual(109 + TowerPresentation.KindCount * TowerPresentation.GradeCount,count);
        }
    }
}
