using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FTProject.EditorTools
{
    public static class MonsterReviewSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/model_review.unity";

        [MenuItem("Tools/塔防/3D/重建怪物审查场景")]
        public static void Build()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool alreadyOpen = scene.isLoaded;
            if (EditorApplication.isPlayingOrWillChangePlaymode || (alreadyOpen && scene.isDirty))
                throw new InvalidOperationException("请先退出播放并保存 model_review 场景的改动。");

            var table = new cfg.TBEnemyData(SimpleJSON.JSONNode.Parse(File.ReadAllText("Assets/ConfigJson/tbenemydata.json")));
            var entries = table.DataList.OrderBy(row => row.Id).GroupBy(row => row.ResName)
                .Select(g => g.First()).ToArray();
            if (entries.Length == 0 || entries.Length != BattleModelBuilder.RiggedEnemies.Count())
                throw new InvalidDataException("Monster review roster does not match the codex.");

            // Resolve every dependency before touching the user's open scene.
            var prefabs = entries.Select(row =>
            {
                string key = BattleModelCatalog.Key(row.ResName);
                string path = BattleModelCatalog.Prefabs + "Enemies/" + key + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab || !prefab.TryGetComponent<BattleMotion>(out var motion) || motion.Clips?.Length != 2 ||
                    !prefab.TryGetComponent<Animator>(out var animator) || !animator.runtimeAnimatorController)
                    throw new InvalidDataException(path);
                return prefab;
            }).ToArray();
            if (!alreadyOpen)
                scene = File.Exists(ScenePath) ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)
                    : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var existing = scene.GetRootGameObjects()
                    .ToDictionary(go => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go));
                if (existing.Keys.Except(prefabs.Select(p => AssetDatabase.GetAssetPath(p))).Any())
                    throw new InvalidDataException("model_review 含有图鉴外的对象，已停止重建。");

                int columns = Mathf.CeilToInt(Mathf.Sqrt(entries.Length));
                int rows = (entries.Length + columns - 1) / columns;
                for (int i = 0; i < entries.Length; i++)
                {
                    if (!existing.TryGetValue(AssetDatabase.GetAssetPath(prefabs[i]), out var instance))
                        instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i], scene);
                    instance.transform.SetSiblingIndex(i);
                    bool flying = entries[i].IsFlying != 0;
                    instance.transform.position = new Vector3((i % columns - (columns - 1) * .5f) * 2.45f,
                        flying ? .195f : .008f, ((rows - 1) * .5f - i / columns) * 3.2f);
                    instance.transform.rotation = Quaternion.Euler(0, 132, 0);
                    instance.transform.localScale = Vector3.one * (flying ? 1.28f : 1.4f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
                }
                if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
            }
            finally
            {
                if (!alreadyOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
