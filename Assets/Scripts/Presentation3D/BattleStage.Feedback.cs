using UnityEngine;

namespace FTProject
{
    public sealed partial class BattleStage
    {
        struct Feedback
        {
            public Vector3 origin, end;
            public Color color;
            public float radius, life, duration;
            public AttackMode mode;
            public int grade;
            public Vector3 second, third;
            public BaseEnemy target;
            public uint spawn;
        }
        readonly Feedback[] _events = new Feedback[96];
        int _next;

        struct HealthBar
        {
            public Rect area;
            public Vector3 anchor;
            public float fill;
            public Color color;
        }
        readonly System.Collections.Generic.List<HealthBar> _health = new System.Collections.Generic.List<HealthBar>(128);

        // Stacked units share screen space, so keep the more urgent bar at its own anchor.
        void AddBar(HealthBar candidate)
        {
            int replace = -1;
            for (int i = 0; i < _health.Count; ++i)
            {
                var other = _health[i];
                if (!candidate.area.Overlaps(other.area)) continue;
                if (other.fill <= candidate.fill) return;
                if (replace < 0) replace = i;
            }
            if (replace < 0) _health.Add(candidate);
            else
            {
                _health[replace] = candidate;
                for (int i = _health.Count - 1; i > replace; --i)
                    if (candidate.area.Overlaps(_health[i].area)) _health.RemoveAt(i);
            }
        }

        public Vector3 HitPosition(BaseEnemy enemy)
        {
            if (!enemy) return Vector3.zero;
            Vector3 local = Vector3.up * (Cell * .25f);
            if (_enemies.TryGetValue(enemy, out var instance))
                local = instance.View.Hit.position - instance.Root.position;
            return BattleProjection.ToWorld(enemy.Position, enemy.Config.IsFlying ? .86f * Cell : 0) + local;
        }

        internal void Fire(BaseTower tower, BaseEnemy target, AttackMode mode)
        {
            if (!_towers.TryGetValue(tower, out var instance)) return;
            EmitShot((BattleModel)instance.View, new TowerVisualState(tower), mode, HitPosition(target), target);
        }

        public void Fire(AOT.IBattleActor tower, Vector2 aim, int shot, Vector3 hit, bool effects)
        {
            var view = (BattleModel)tower;
            var pose = view.FiringPose(aim, shot);
            if (effects) EmitShot(view, pose, pose.Config.Attack, hit);
            else view.Launch(pose);
        }

        void EmitShot(BattleModel view, in TowerVisualState tower, AttackMode mode,
            Vector3 hit, BaseEnemy target = null)
        {
            view.Launch(tower);
            if (mode == AttackMode.Flame) return;
            // These are visual lifetimes only. Give the muzzle, moving light and
            // contact their own frames, even at double playback speed.
            bool follows = mode == AttackMode.Glue || mode == AttackMode.Gatling || mode == AttackMode.Tesla;
            float duration = mode == AttackMode.Glue ? .226f : mode == AttackMode.Tesla ? .34f :
                mode == AttackMode.Gatling ? .257f : mode == AttackMode.Mortar ? .32f : .24f;
            // Higher grades have a separate follow-through. Keep the initial
            // contact aligned with the original shot and never change the cooldown.
            if (tower.Config.Level > 1)
            {
                bool imperial = tower.Config.Level == 3;
                switch (mode)
                {
                    case AttackMode.Gatling: duration = imperial ? .388f : .352f; break;
                    case AttackMode.Glue: duration = imperial ? .332f : .291f; break;
                    case AttackMode.Tesla: duration = imperial ? .614f : .482f; break;
                }
            }
            Enqueue(new Feedback
            {
                mode = mode, grade = tower.Config.Level, origin = view.LaunchPosition, end = hit,
                second = view.Outlet((tower.FireCount + 1) % view.OutletCount),
                third = view.Outlet((tower.FireCount + 2) % view.OutletCount),
                target = follows ? target : null, spawn = target ? target.SpawnId : 0u
            }, duration);
        }

        internal void MissileContact(BaseEnemy enemy, int grade) => MissileContact(HitPosition(enemy), grade);

        void MissileContact(Vector3 hit, int grade) => Impact(AttackMode.Missile, hit, grade, 0);

        internal void ShellImpact(Vector2 point, float radius, int grade) =>
            Impact(AttackMode.Mortar, BattleProjection.ToWorld(point, .084f * Cell), grade, radius);

        public void Impact(AttackMode mode, Vector3 hit, int grade, float radius)
        {
            bool mortar = mode == AttackMode.Mortar;
            float duration = mortar ? (grade == 3 ? .92f : grade == 2 ? .76f : .58f) :
                (grade == 3 ? .535f : grade == 2 ? .424f : .335f);
            Enqueue(new Feedback
            {
                mode = mode, grade = grade, origin = hit, radius = mortar ? radius : .43f * Cell
            }, duration);
        }

        void Enqueue(Feedback item, float duration)
        {
            item.life = item.duration = duration;
            _events[_next] = item;
            _next = (_next + 1) % _events.Length;
        }

        internal void Hit(BaseEnemy enemy)
        {
            if (!_enemies.TryGetValue(enemy, out var model)) return;
            ((BattleModel)model.View).Impact();
            if (enemy.CurrentHp <= 0) Pulse(enemy.Position, .29f * Cell, Gold);
        }

        internal void Pulse(Vector2 p, float radius, Color color)
        {
            if (!gameObject.activeSelf || radius <= 0) return;
            Enqueue(new Feedback
            {
                origin = BattleProjection.ToWorld(p, .088f * Cell), radius = radius, color = color
            }, .22f);
        }

        public void ClearAttacks()
        {
            System.Array.Clear(_events, 0, _events.Length);
            _next = 0;
            ClearEffects();
        }

        internal void ClearTransient()
        {
            ClearAttacks();
            _highlight = null;
            _state = CellHighlight.None;
            _radius = _inner = 0;
            if (_routePoints.Count > 0)
            {
                _path.Clear();
                _path.Flush();
                _routePoints.Clear();
            }
            _marks?.Clear();
            _marks?.Flush();
            _garden.ActorShadows.Clear();
            _garden.ActorShadows.Flush();
            _fx.Clear(); _fx.Flush();
            _health.Clear();
            _bars.Clear(); _bars.Flush();
            _selection.Clear(); _selection.Flush();
            _preview.Clear(); _preview.Flush();
        }

        void LateUpdate()
        {
            float dt = GameClock.DeltaTime;
#if UNITY_EDITOR
            if (GameClock.IsManualSimulation) dt = 0;
#endif
            Sync(dt);
        }

        internal void Sync(float dt)
        {
            if (!_camera || _disposed || !gameObject.activeSelf) return;
            SetBoardView(TowerPlacement.Instance && TowerPlacement.Instance.IsPlacing);
            BeginFrame(dt);
            foreach (var pair in _towers)
            {
                var t = pair.Key;
                if (!t || !t.IsBuilt) continue;
                var state = new TowerVisualState(t);
                var model = (BattleModel)pair.Value.View;
                model.Aim(state, dt);
                Shadow(BattleProjection.ToWorld(t.Position, .008f * Cell) +
                    new Vector3(.088f, 0, .045f) * Cell, .54f * Cell, .49f * Cell, .63f);
                DrawTowerEffects(state, model, dt);
            }
            var up = _camera.transform.up;
            var front = -_camera.transform.forward;
            float pixel = _camera.orthographicSize * 2 / Mathf.Max(1, _camera.pixelHeight);
            float width = Mathf.Max(.36f * Cell, 14 * pixel);
            float height = Mathf.Max(.045f * Cell, 2.5f * pixel);
            _health.Clear();
            foreach (var pair in _enemies)
            {
                var e = pair.Key;
                if (!e || e.IsFullyRecycled) continue;
                var view = (BattleModel)pair.Value.View;
                // A paused or already manually stepped frame must retain the last footfall and impact tint.
                if (dt > 0) view.Pose(e, dt, Cell);
                var floor = BattleProjection.ToWorld(e.Position, .013f * Cell);
                float r = (e.Config.IsFlying ? .25f : .30f) * Cell * e.DeathScale;
                Shadow(floor + new Vector3(.058f, 0, -.036f)*Cell, r, r*.8f, e.Config.IsFlying ? .31f : .54f);
                if (!e.IsAlive) continue;
                if (e.Slowed) Slime(view.HitAnchor.position);
                if (e.CurrentHp >= e.TotalHp || e.TotalHp <= 0) continue;
                float fill = Mathf.Clamp01(e.CurrentHp / e.TotalHp);
                var anchor = view.HpAnchor.position + front * (1.2f * Cell);
                AddBar(new HealthBar
                {
                    anchor = anchor, fill = fill,
                    area = new Rect(anchor.x - width * .5f - pixel, Vector3.Dot(anchor, up) - 2 * pixel,
                        width + 2 * pixel, height + 4 * pixel),
                    color = fill < .27f ? Danger : e.Slowed ? new Color(.78f,1,.3f) : Green
                });
            }
            foreach (var bar in _health)
            {
                FloatingTextManager.ClearOverlapping(bar.area);
                Bar(bar.anchor, width, height, bar.fill, bar.color);
            }
            EndFrame();
        }

        void DrawFeedback(float dt, Showcase[] previews = null)
        {
            for (int i = 0; i < _events.Length; ++i)
            {
                var item = _events[i];
                if (item.life <= 0) continue;
                float life = item.life / item.duration;
                if (item.mode == AttackMode.None)
                    _fx.Ring(item.origin, item.radius * (1 - life * life), (.015f + .046f * life) * Cell, item.color, 2);
                else
                {
                    // Freeze at the last live anchor on death or pool reuse. Never
                    // let a lingering flash jump to the next spawn at the gate.
                    if (item.target && item.target.IsAlive && item.target.SpawnId == item.spawn)
                        _events[i].end = item.end = HitPosition(item.target);
                    else if (previews != null && item.grade > 0 && item.grade <= previews.Length &&
                             (item.mode == AttackMode.Glue || item.mode == AttackMode.Gatling || item.mode == AttackMode.Tesla))
                        item.end = previews[item.grade-1].actors[0].HitAnchor.position;
                    DrawAttack(item, 1-life);
                }
                _events[i].life -= dt;
            }
        }
    }
}
