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
            if (_enemies.TryGetValue(enemy, out var view))
                local = view.HitAnchor.position - view.transform.position;
            return BattleProjection.ToWorld(enemy.Position, enemy.Config.IsFlying ? .86f * Cell : 0) + local;
        }

        internal void Fire(BaseTower tower, BaseEnemy target, float blast)
        {
            if (!_towers.TryGetValue(tower, out var view)) return;
            var color = blast > 0 ? Orange : Gold;
            // Capture positions before instant damage, kill, or pooled reuse.
            Vector3 to = HitPosition(target);
            _events[_next] = new Feedback { origin = view.FxOrigin.position, end = to, color = color,
                life = .10f, duration = .10f };
            _next = (_next + 1) % _events.Length;
            if (blast > 0) Pulse(target.Position, blast, Orange);
        }

        internal void Hit(BaseEnemy enemy)
        {
            if (!_enemies.TryGetValue(enemy, out var model)) return;
            model.Impact();
            if (enemy.CurrentHp <= 0) Pulse(enemy.Position, .29f * Cell, Gold);
        }

        internal void Pulse(Vector2 p, float radius, Color color)
        {
            if (!gameObject.activeSelf || radius <= 0) return;
            _events[_next] = new Feedback { origin = BattleProjection.ToWorld(p, .088f * Cell),
                radius = radius, color = color, life = .22f, duration = .22f };
            _next = (_next + 1) % _events.Length;
        }

        internal void ClearTransient()
        {
            System.Array.Clear(_events, 0, _events.Length);
            _next = 0;
            _highlight = null;
            _state = CellHighlight.None;
            _radius = 0;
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
            _garden.SetView(BattleProjection.Pitch, TowerPlacement.Instance && TowerPlacement.Instance.IsPlacing);
            var shadows = _garden.ActorShadows;
            shadows.Clear();
            _bars.Clear();
            _fx.Clear();
            foreach (var pair in _towers)
            {
                var t = pair.Key;
                if (!t || !t.IsBuilt) continue;
                pair.Value.Aim(t, dt);
                shadows.Shadow(BattleProjection.ToWorld(t.Position, .008f * Cell) +
                    new Vector3(.088f, 0, .045f) * Cell, .54f * Cell, .49f * Cell, .63f);
                if (t.Config.IsSlowAura)
                    _fx.Ring(BattleProjection.ToWorld(t.Position, .023f * Cell),
                        t.Config.RadiusWorld, .018f * Cell, new Color32(65,149,178,255), 1, true);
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
                BattleModel view = pair.Value;
                // A paused or already manually stepped frame must retain the last footfall and impact tint.
                if (dt > 0) view.Pose(e, dt, Cell);
                var floor = BattleProjection.ToWorld(e.Position, .013f * Cell);
                float r = (e.Config.IsFlying ? .25f : .30f) * Cell * e.DeathScale;
                shadows.Shadow(floor + new Vector3(.058f, 0, -.036f)*Cell, r, r*.8f, e.Config.IsFlying ? .31f : .54f);
                if (!e.IsAlive) continue;
                if (e.Slowed) _fx.Ring(floor + Vector3.up * (.035f * Cell), .226f * Cell, .024f * Cell, Ice, 4, true);
                if (e.CurrentHp >= e.TotalHp || e.TotalHp <= 0) continue;
                float fill = Mathf.Clamp01(e.CurrentHp / e.TotalHp);
                var anchor = view.HpAnchor.position + front * (1.2f * Cell);
                AddBar(new HealthBar
                {
                    anchor = anchor, fill = fill,
                    area = new Rect(anchor.x - width * .5f - pixel, Vector3.Dot(anchor, up) - 2 * pixel,
                        width + 2 * pixel, height + 4 * pixel),
                    color = fill < .27f ? Danger : e.Slowed ? Ice : Green
                });
            }
            shadows.Flush();
            foreach (var bar in _health)
            {
                FloatingTextManager.ClearOverlapping(bar.area);
                var left = bar.anchor - Vector3.right * (width * .5f);
                var right = left + Vector3.right * width;
                var h = up * height;
                _bars.Quad(left, left + h, right + h, right, Inset);
                left += front * (.012f * Cell);
                right = left + Vector3.right * (width * bar.fill);
                _bars.Quad(left, left + h, right + h, right, bar.color);
            }
            for (int i = 0; i < _events.Length; ++i)
            {
                var item = _events[i];
                if (item.life <= 0) continue;
                float life = item.life / item.duration;
                if (item.radius > 0)
                    _fx.Ring(item.origin, item.radius * (1 - life * life), (.015f + .046f * life) * Cell, item.color, 2);
                else
                {
                    _fx.Stripe(item.origin, item.end, .04f * Cell * life, item.color);
                    _fx.Ring(item.end, .096f * Cell * life, .055f * Cell, Color.white, 4);
                }
                _events[i].life -= dt;
            }
            _bars.Flush();
            _fx.Flush();
        }
    }
}
