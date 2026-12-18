using FTProject.AOT;
using System.Collections.Generic;
using UnityEngine;
using static FTProject.CourtyardGuard;

namespace FTProject
{
    public sealed partial class CourtyardGuardView
    {
        // Same order as the four portraits: Boar, Wolf, RoyalBoar, Ogre.
        [SerializeField] BattleModel[] enemyModels;
        static readonly float[] EnemyScale = { .85f, .74f, 1.03f, 1.4f };
        readonly Dictionary<Enemy,BattleActor> liveModels = new Dictionary<Enemy,BattleActor>();
        float lastEnemyClock;
        double deathClock;

        void ReleaseEnemies(bool reuse = false)
        {
            if (reuse)
            {
                foreach (var model in liveModels.Values) model.Release();
                stage.Actors.UpdateDeaths(deathClock, clear: true);
            }
            liveModels.Clear();
            lastEnemyClock = 0;
            deathClock = 0;
        }

        BattleActor PlaceEnemy(Enemy e, float dt)
        {
            if (!liveModels.TryGetValue(e, out var model))
            {
                model = stage.Actors.Rent(enemyModels[e.Type].gameObject, stage.Units);
                liveModels.Add(e, model);
            }
            float size = EnemyScale[e.Type];
            model.Place(DefenseLayout.World(e.P), size);
            var facing = Quaternion.LookRotation(new Vector3(e.Velocity.x * DefenseLayout.X, 0,
                -e.Velocity.y * DefenseLayout.Z));
            model.Run(facing, e.Distance * DefenseLayout.X / size, dt, e.Slow > 0);
            return model;
        }

        void RetireEnemy(Enemy e, bool breach)
        {
            if (breach)
            {
                controls.Audio.Play(SoundCue.EnemyLeak);
                if (liveModels.TryGetValue(e, out var escaped))
                {
                    controls.Audio.ForgetEnemy(escaped);
                    escaped.Release();
                }
            }
            else
            {
                var model = PlaceEnemy(e, game.Clock - lastEnemyClock);
                controls.Audio.EnemySound(model, true);
                // Only count the steps after this particular lethal hit in a multi-step frame.
                stage.Actors.Die(model, deathClock + (game.Clock - lastEnemyClock), EnemyScale[e.Type]);
            }
            liveModels.Remove(e);
        }

        void RenderEnemies(float delta, float deathDelta)
        {
            lastEnemyClock = game.Clock;
            foreach (var e in game.Enemies)
            {
                if (e.Hp <= 0) continue;
                var model = PlaceEnemy(e, delta);
                var floor = model.Root.position + Vector3.up * .025f;
                float size = EnemyScale[e.Type];
                stage.Shadow(floor, size * .42f, size * .35f, .56f);
                if (e.Slow > 0) stage.Slime(model.View.Hit.position);
                if (e.DodgeEnd > game.Clock) stage.ModeEffects.Ring(floor, size * .51f, .035f, BattleStage.Gold, 2, true);
                var at = model.View.Health.position - fieldCamera.transform.forward * size;
                stage.Bar(at, .85f * size, .085f, e.Hp / e.Max,
                    e.Type == 3 ? new Color(.9f,.32f,1) : BattleStage.Danger);
            }
            deathClock += deathDelta;
            stage.Actors.UpdateDeaths(deathClock);
        }
    }
}
