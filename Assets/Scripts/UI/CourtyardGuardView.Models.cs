using UnityEngine;
using FTProject.AOT;
using static FTProject.CourtyardGuard;
using static FTProject.DefenseLayout;

namespace FTProject
{
    public sealed partial class CourtyardGuardView
    {
        IBattleControls controls;
        BattleStage stage;
        Camera fieldCamera;
        bool modelsReady;
        readonly Gun[] occupants = new Gun[10];
        readonly BattleActor[] towers3D = new BattleActor[10];
        readonly TowerConfig[] configs = new TowerConfig[10];
        readonly float[] lastFire = new float[10];
        readonly bool[] arrivals = new bool[10];

        void PrepareModels()
        {
            try
            {
                fieldCamera = Camera.main;
                if (!fieldCamera || controls == null || enemyModels == null || enemyModels.Length != 4)
                    throw new System.InvalidOperationException("E-GUARD");
                foreach (var enemy in enemyModels)
                    if (!enemy || !enemy.HasMotion)
                        throw new System.InvalidOperationException("E-GUARD-MOTION");
                stage = (BattleStage)controls.Open(hud, Rows, Cols, null, 3 * Cols + Cols - 1, 3 * Cols + 3, -1);
                modelsReady = true;
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                ReleaseModels();
            }
        }

        void ReleaseModels()
        {
            modelsReady = false;
            ReleaseEnemies();
            System.Array.Clear(occupants, 0, occupants.Length);
            System.Array.Clear(towers3D, 0, towers3D.Length);
            controls?.Close();
            stage = null;
        }

        Vector2 ToPanel(Vector3 world)
        {
            var safe = Screen.safeArea;
            var p = ((Vector2)fieldCamera.WorldToScreenPoint(world) - safe.center) / Mathf.Max(.001f, Scale(safe));
            return new Vector2(640 + p.x, 360 - p.y);
        }

        void LateUpdate()
        {
            if (game == null || !modelsReady || ModePort.Busy) return;
            controls.Frame(Vector3.zero, 1, false, false);
            float dt = Mathf.Max(0, game.Clock - lastEnemyClock);
            float effectDelta = dt;
            if (dt == 0 && game.Phase != Stage.Fighting && !game.Paused && !game.Choosing && Application.isFocused)
                effectDelta = Time.unscaledDeltaTime;
            stage.BeginFrame(effectDelta);
            SyncTowers(effectDelta);
            RenderEnemies(dt, effectDelta);
            stage.DrawGuardEffects(game, towers3D);
            stage.EndFrame();
            RefreshHud();
        }

        void OnDetonated(Shot shot)
        {
            bool mortar = shot.Type == AttackMode.Mortar;
            controls.Audio.Play(BattleSounds.Impact(shot.Type));
            var hit = mortar ? DefenseLayout.World(shot.Aim, .084f) : DefenseLayout.World(shot.Target.P, .45f);
            stage.Impact(shot.Type, hit, shot.Grade, Blast * DefenseLayout.X);
        }

        void SyncTowers(float dt)
        {
            int drop = dragging ? PickSlot() : -1;
            for (int i = 0; i < game.Board.Length; ++i)
            {
                var gun = game.Board[i];
                var at = Slot(i);
                if (occupants[i] != gun || gun != null && configs[i].Level != gun.Level)
                {
                    towers3D[i]?.Release();
                    occupants[i] = gun;
                    towers3D[i] = null;
                    if (gun != null)
                    {
                        configs[i] = Configs.GetTowerByTypeAndLevel((int)gun.Type, gun.Level);
                        towers3D[i] = stage.RentTower(configs[i]);
                        if (arrivals[i]) towers3D[i].View.Arrive(gun.Level > 1);
                        lastFire[i] = lastEnemyClock;
                    }
                }
                if (i == Focus || i == drop || game.Match(i))
                {
                    var color = i == Focus ? BattleStage.Gold : i == drop ? BattleStage.Cyan :
                        Focus < 0 || game.Pair(Focus, i) ? new Color(.55f, 1, .31f) : Color.white;
                    stage.ModeEffects.Ring(at + Vector3.up * .03f, .55f, .052f, color);
                }
                arrivals[i] = false;
                if (gun == null) continue;
                var model = towers3D[i];
                model.Place(at, 1);
                if (dragging && i == origin && BattleProjection.Pick(fieldCamera, rawPointer, true, out var floor))
                    model.Root.position = BattleProjection.ToWorld(floor, .24f);
                var aim = new Vector2(gun.Aim.x * X, -gun.Aim.y * Z);
                if (gun.FiredAt > lastFire[i])
                {
                    // Gatling bullets in this mode can miss. Their visible trace follows the simulated bullet.
                    stage.Fire(model.View, aim, gun.FireCount - 1, DefenseLayout.World(gun.HitPoint, .45f),
                        gun.Type != AttackMode.Gatling);
                    lastFire[i] = gun.FiredAt;
                }
                float elapsed = game.Clock - gun.FiredAt;
                float flame = game.Phase == Stage.Fighting && gun.Type == AttackMode.Flame ? Mathf.Max(0, .22f - elapsed) : 0;
                model.View.Track(aim, elapsed < 1.8f, false, dt, flame);
                stage.DrawTower(model.View, flame > 0 ? game.FlameReach(gun) : 0, Mathf.Acos(FlameCosine)*Mathf.Rad2Deg, .22f);
                stage.Shadow(at + Vector3.up * .012f, .55f, .47f, .55f);
                if (Focus == i && rangeVisible)
                {
                    float range = game.Range(gun);
                    stage.GuardRing(at, range * RangeX, range * RangeY, BattleStage.Cyan);
                    if (gun.Type == AttackMode.Mortar) stage.GuardRing(at, Blind, Blind, BattleStage.Orange);
                }
            }
        }
    }
}
