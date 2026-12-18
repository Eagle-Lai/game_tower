using System.Collections.Generic;
using UnityEngine;

namespace FTProject
{
    /// <summary>Level lifetime, strictly below GameFlowManager. Only reads the XY simulation.</summary>
    [DefaultExecutionOrder(600)]
    public sealed partial class BattleStage : MonoBehaviour, AOT.IBattleSurface
    {
        public static BattleStage Current { get; private set; }
        public static bool Active => Current != null;
        public float Cell { get; private set; }

        readonly Dictionary<string, BattleModel> _models = new Dictionary<string, BattleModel>();
        readonly Dictionary<BaseEnemy, AOT.BattleActor> _enemies = new Dictionary<BaseEnemy, AOT.BattleActor>();
        readonly Dictionary<BaseTower, AOT.BattleActor> _towers = new Dictionary<BaseTower, AOT.BattleActor>();
        internal readonly AOT.BattleActorPool Actors = new AOT.BattleActorPool();
        Transform _board, _units, _defenses;
        GameObject _background;
        Camera _camera;
        bool _backgroundActive;
        Color _sky;
        CameraClearFlags _clear;
        Material _flat;
        readonly BattleGarden _garden = new BattleGarden();
        BattleMesh _grid, _path, _preview, _selection, _fx, _bars;
        bool _disposed;

        static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        internal static BattleStage OpenStage(Transform parent, float cell, IEnumerable<string> keys)
        {
            Close();
            if (!parent || !Camera.main) throw new System.InvalidOperationException("Incomplete Main scene");
            var stage = Child(parent, "Presentation3D").gameObject.AddComponent<BattleStage>();
            stage.Cell = cell;
            try
            {
                stage.Prepare(keys);
                var bg = parent ? parent.Find("Background") : null;
                if (bg)
                {
                    stage._background = bg.gameObject;
                    stage._backgroundActive = bg.gameObject.activeSelf;
                    bg.gameObject.SetActive(false);
                }
                stage._camera = Camera.main;
                stage._sky = stage._camera.backgroundColor;
                stage._clear = stage._camera.clearFlags;
                stage._camera.clearFlags = CameraClearFlags.SolidColor;
                stage._camera.backgroundColor = new Color32(72, 103, 58, 255);
                Current = stage;
                return stage;
            }
            catch
            {
                stage.DisposeStage();
                Destroy(stage.gameObject);
                throw;
            }
        }

        void Prepare(IEnumerable<string> keys)
        {
            // Typed synchronous requests made once, before restoration. The view owns no
            // asynchronous callbacks or Preload bundle refs. DisposeStage releases exactly these keys.
            foreach (string key in keys)
            {
                var go = ResLoader.Instance.Load<GameObject>(key);
                var model = go ? go.GetComponent<BattleModel>() : null;
                _models.Add(key, model);
                if (!model || model.Parts == null || model.Parts.Length == 0 ||
                    (key.StartsWith("B3D_Enemy_") && (!model.Visual || !model.HpAnchor || !model.HitAnchor)) ||
                    (key.StartsWith("B3D_Tower_") && (!model.YawPivot || !model.FxOrigin)))
                    throw new System.InvalidOperationException(key + " " + ResTable.Get(key).EditorPath);
            }

            var shader = ResLoader.Instance.Load<Shader>(BattleModelCatalog.Surface);
            if (!shader || !shader.isSupported) throw new System.InvalidOperationException(BattleModelCatalog.Surface);
            _flat = new Material(shader) { name = "Battle overlays" };
            _flat.SetFloat("_VertexTint", 1);
            _flat.SetFloat("_Unlit", 1);
            _board = Child(transform, "Board");
            _units = Child(transform, "Enemies");
            _defenses = Child(transform, "Towers");
            _garden.Prepare(_board, _flat);
            _grid = new BattleMesh(transform, "Build grid", _garden.OverlayMaterial);
            _path = new BattleMesh(transform, "Paths", _flat);
            _preview = new BattleMesh(transform, "Preview", _flat);
            _selection = new BattleMesh(transform, "Selection", _garden.OverlayMaterial);
            _fx = new BattleMesh(transform, "Fx", _flat, true);
            _bars = new BattleMesh(transform, "Overlays", _flat, true);
            PrepareEffects();
        }

        public static void Close()
        {
            if (!Current) return;
            var stage = Current;
            Current = null;
            if (CameraController.Instance) CameraController.Instance.EndBattleView();
            stage.gameObject.SetActive(false);
            stage.DisposeStage();
            Destroy(stage.gameObject);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            DisposeStage();
        }

        void DisposeStage()
        {
            if (_disposed) return;
            _disposed = true;
            if (_background) _background.SetActive(_backgroundActive);
            if (_camera)
            {
                _camera.backgroundColor = _sky;
                _camera.clearFlags = _clear;
            }
            _garden.Dispose();
            _grid?.Dispose();
            _path?.Dispose();
            _preview?.Dispose();
            _selection?.Dispose();
            DisposeEffects();
            _fx?.Dispose();
            _bars?.Dispose();
            _marks?.Dispose();
            if (_flat) Destroy(_flat);
            _enemies.Clear();
            _towers.Clear();
            foreach (var key in _models.Keys) ResLoader.Instance.Release(key);
            _models.Clear();
            ResLoader.Instance.Release(BattleModelCatalog.Surface);
        }

        public void SuppressForSimulation()
        {
            if (SaveManager.IsTestStorage) gameObject.SetActive(false);
        }

        // Preserve the original local snapshot chain and pivots. No sprites or animator required.
        internal static BaseTower CreateTower(TowerConfig config, Transform parent)
        {
            if (!Active)
            {
                var instance = ResLoader.Instance.Instantiate(config.ResName, parent);
                if (!instance) return null;
                return instance.TryGetComponent<BaseTower>(out var tower) ? tower : instance.AddComponent<BaseTower>();
            }
            if (!Current._models.ContainsKey(BattleModelCatalog.Key(config.ResName))) return null;
            var root = Child(parent, config.ResName);
            root.localScale = new Vector3(.8f, .8f, 1);
            var pivot = Child(Child(root, "barbette"), "Img_gun");
            Child(pivot, "BarrelPoint").localPosition = new Vector3(.001f, .627f, 0);
            return root.gameObject.AddComponent<BaseTower>();
        }

        internal AOT.BattleActor RentTower(TowerConfig config)
        {
            var prefab = _models[BattleModelCatalog.Key(config.ResName)];
            var instance = Actors.Rent(prefab.gameObject, _defenses);
            ((BattleModel)instance.View).PrepareTower(config);
            return instance;
        }

        public GameObject Ghost(TowerConfig config)
        {
            var ghost = Instantiate(_models[BattleModelCatalog.Key(config.ResName)], _defenses, false);
            ghost.transform.localScale = Vector3.one * Cell;
            ghost.YawPivot.localRotation = BattleModel.RestFacing;
            ghost.Paint(new Color(.62f, .94f, 1, .55f), .15f);
            return ghost.gameObject;
        }

        internal void Bind(BaseTower tower)
        {
            if (!gameObject.activeSelf) return;
            var instance = RentTower(tower.Config);
            instance.Place(BattleProjection.ToWorld(tower.Cell.Center), Cell);
            _towers.Add(tower, instance);
            ((BattleModel)instance.View).Aim(tower, 1);
        }

        internal void Unbind(BaseTower tower)
        {
            if (!_towers.TryGetValue(tower, out var instance)) return;
            _towers.Remove(tower);
            instance.Release();
        }

        internal void Bind(BaseEnemy enemy)
        {
            if (!gameObject.activeSelf) return;
            if (!_enemies.TryGetValue(enemy, out var instance))
            {
                var prefab = _models[BattleModelCatalog.Key(enemy.Config.ResName)];
                instance = Actors.Rent(prefab.gameObject, _units);
                _enemies.Add(enemy, instance);
            }
            ((BattleModel)instance.View).Spawn(enemy, Cell);
            Pulse(enemy.Position, .24f * Cell, Cyan);
        }

        internal void Recycle(BaseEnemy enemy)
        {
            if (!_enemies.TryGetValue(enemy, out var instance)) return;
            _enemies.Remove(enemy);
            instance.Release();
        }
    }
}
