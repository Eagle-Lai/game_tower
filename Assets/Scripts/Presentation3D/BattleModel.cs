using UnityEngine;

namespace FTProject
{
    // A presentation frame, never a registered combatant. The codex supplies
    // the same inputs without creating a BaseTower or advancing CombatSystem.
    internal struct TowerVisualState
    {
        internal TowerConfig Config;
        internal Vector2 Position, Aim;
        internal bool IsTracking;
        internal int FireCount;
        internal float FlameTime;
        internal BaseTower.Shot Flight;

        internal TowerVisualState(BaseTower tower)
        {
            Config = tower.Config;
            Position = tower.Position;
            Aim = tower.Aim;
            IsTracking = tower.IsTracking;
            FireCount = tower.FireCount;
            FlameTime = tower.FlameTime;
            Flight = tower.Flight;
        }
    }

    /// <summary>Pure view. The owner advances from combat time, no Animator or root motion.</summary>
    public sealed class BattleModel : MonoBehaviour
    {
        public Transform Visual, YawPivot, FxOrigin, UiAnchor, HitAnchor, HpAnchor, ShadowAnchor;
        public Transform Head, LeftWing, RightWing, LeftLeg, RightLeg, Tail;
        public Transform[] Segments;
        public MeshRenderer[] Parts;

        static readonly int Tint = Shader.PropertyToID("_Tint");
        static readonly int Flash = Shader.PropertyToID("_Flash");
        static MaterialPropertyBlock _properties;
        static MaterialPropertyBlock Properties => _properties ?? (_properties = new MaterialPropertyBlock());

        Vector3[] _segmentOrigins;
        float _phase, _flash;
        bool _lit, _slowed;
        Vector2 _previous;
        Quaternion _heading;

        public void Paint(Color tint, float flash)
        {
            Properties.Clear();
            Properties.SetColor(Tint, tint);
            Properties.SetFloat(Flash, flash);
            for (int i = 0; i < Parts.Length; ++i) Parts[i].SetPropertyBlock(Properties);
        }

        public void Spawn(BaseEnemy source, float cell)
        {
            ResetActor(source.Position, source.Heading, cell);
            Pose(source, 0, cell);
            gameObject.SetActive(true);
        }

        internal void ResetActor(Vector2 position, Vector2 heading, float cell)
        {
            if (_segmentOrigins == null)
            {
                _segmentOrigins = new Vector3[Segments.Length];
                for (int i = 0; i < Segments.Length; ++i) _segmentOrigins[i] = Segments[i].localPosition;
            }
            _previous = position;
            _heading = Facing(heading);
            transform.rotation = _heading;
            // Mesh sizes are authored in cells. Leave the simulation scale and radius untouched.
            transform.localScale = Vector3.one * (cell * .77f);
            _phase = _flash = 0;
            _lit = _slowed = false;
            for (int i = 0; i < Parts.Length; ++i) Parts[i].SetPropertyBlock(null);
        }

        static Quaternion Facing(Vector2 dir) => dir.sqrMagnitude < .000001f
            ? Quaternion.identity : Quaternion.LookRotation(BattleProjection.ToWorld(dir));

        public void Impact() => _flash = .095f;

        public void Pose(BaseEnemy source, float dt, float cell)
        {
            PoseActor(source.Position, source.Config.IsFlying, source.Slowed, source.DeathScale, dt, cell);
        }

        internal void PoseActor(Vector2 position, bool air, bool slowed, float deathScale, float dt, float cell)
        {
            Vector2 delta = position - _previous;
            _previous = position;
            bool moving = delta.sqrMagnitude > .00000001f;
            if (moving) _heading = Facing(delta);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, _heading, dt * 850f);
            _phase += dt * (air ? 15f : moving ? 13f : 3f) * (slowed ? .6f : 1f);
            float wave = Mathf.Sin(_phase);
            float dying = 1f - deathScale;
            float height = air ? .86f + .06f * wave : .012f * Mathf.Abs(wave);
            transform.position = BattleProjection.ToWorld(position, cell * height * (1f - dying));
            Visual.localScale = Vector3.one * Mathf.Max(.001f, 1f - dying * dying);
            Visual.localRotation = Quaternion.Euler(0, 0, dying * 96f);
            // Front and rear paws share a pivot on long-bodied animals.
            // Keep their arc shallow so the tips stay near the ground.
            float step = moving ? wave * (LeftWing && Head ? 20f : 9f) : 0;
            if (LeftLeg) LeftLeg.localRotation = Quaternion.Euler(step, 0, 0);
            if (RightLeg) RightLeg.localRotation = Quaternion.Euler(-step, 0, 0);
            float flap = wave * (air ? 42f : 7f);
            if (LeftWing) LeftWing.localRotation = Quaternion.Euler(0, 0, flap);
            if (RightWing) RightWing.localRotation = Quaternion.Euler(0, 0, -flap);
            if (Head) Head.localRotation = Quaternion.Euler(wave * 7, 0, 0);
            if (Tail) Tail.localRotation = Quaternion.Euler(0, 24 * Mathf.Sin(_phase - 1.3f), 0);
            for (int i = 0; i < Segments.Length; ++i)
            {
                float bend = Mathf.Sin(_phase - i * .9f);
                Segments[i].localPosition = _segmentOrigins[i] + new Vector3(.018f * bend, .022f * Mathf.Abs(bend), .019f * bend);
            }
            bool lit = _flash > 0;
            _flash -= dt;
            if (_lit != lit || slowed != _slowed)
            {
                _lit = lit;
                _slowed = slowed;
                Paint(_slowed ? new Color(.65f, 1.15f, .63f) : Color.white, lit ? .51f : 0);
            }
        }

        internal static readonly Quaternion RestFacing = Quaternion.Euler(0, 138, 0);
        Transform _mechanism;
        Transform[] _outlets;
        Transform _secondWheel, _thirdWheel;
        Vector3 _secondRest, _thirdRest;
        internal int OutletCount => _outlets == null ? 1 : _outlets.Length;
        internal Vector3 Outlet(int index) => _outlets == null ? FxOrigin.position : _outlets[index].position;

        void BindOutlets()
        {
            // The six art variants share one naming convention. Resolve the transforms
            // once so a muzzle flash can never jump to a different port during recoil.
            var second = YawPivot.Find("FxOrigin2");
            if (!second) return;
            var ports = new System.Collections.Generic.List<Transform>(6) { FxOrigin, second };
            for (int i=3; i<=6; i++)
            {
                var port = YawPivot.Find("FxOrigin" + i);
                if (!port) break;
                ports.Add(port);
            }
            _outlets = ports.ToArray();
            _secondWheel = YawPivot.Find("Mechanism2");
            _thirdWheel = YawPivot.Find("Mechanism3");
            if (_secondWheel) _secondRest = _secondWheel.localPosition;
            if (_thirdWheel) _thirdRest = _thirdWheel.localPosition;
        }
        Vector3 _rest;
        float _kick, _spin, _jaw;
        internal Vector3 LaunchPosition, LastFlight, FlightHeading;
        internal float Arrival { get; private set; } = 1;
        internal bool Upgrading { get; private set; }

        internal void Arrive(bool upgrade)
        {
            Arrival = 0;
            Upgrading = upgrade;
        }

        internal void Launch(in TowerVisualState source)
        {
            // A shot always uses the true aim, even during the first turn toward a target.
            YawPivot.localRotation = Facing(source.Aim);
            Aim(source, 0);
            LaunchPosition = Outlet(source.FireCount % OutletCount);
            if (source.Config.Attack == AttackMode.Missile && OutletCount == 1)
            {
                // The original grade-I rack has a central marker between the two arrows.
                float side = source.FireCount % 2 == 0 ? -.122f : .122f;
                LaunchPosition += YawPivot.TransformVector(Vector3.right * side);
            }
            LastFlight = LaunchPosition;
            FlightHeading = YawPivot.forward;
            _kick = 1;
        }

        public void Aim(BaseTower source, float dt) => Aim(new TowerVisualState(source), dt);

        internal void Aim(in TowerVisualState source, float dt)
        {
            if (!YawPivot) return;
            bool tracking = source.IsTracking;
            var target = tracking ? Facing(source.Aim) : RestFacing;
            YawPivot.localRotation = source.FlameTime > 0 || source.Flight.Active ? target :
                Quaternion.RotateTowards(YawPivot.localRotation, target, (tracking ? 950 : 225) * dt);
            if (Arrival < 1)
            {
                Arrival = Mathf.Min(1, Arrival + dt / (Upgrading ? .68f : .46f));
                float lift = Mathf.Clamp01(Arrival * 1.9f);
                float rise = 1 - Mathf.Pow(1-lift, 3);
                float spring = Mathf.Sin(lift * Mathf.PI) * .10f;
                float height = Mathf.Lerp(Upgrading ? .84f : .44f, 1, rise) + spring;
                YawPivot.localScale = new Vector3(1-spring*.5f, height, 1-spring*.5f);
                if (lift >= 1) YawPivot.localScale = Vector3.one;
            }
            if (!_mechanism)
            {
                _mechanism = YawPivot.Find("Mechanism");
                if (!_mechanism) return;
                _rest = _mechanism.localPosition;
                BindOutlets();
                _phase = Mathf.Repeat(source.Position.x * 1.63f + source.Position.y * 2.83f, 6.28318f);
                LaunchPosition = LastFlight = FxOrigin.position;
                FlightHeading = YawPivot.forward;
            }

            var mode = source.Config.Attack;
            _phase += dt;
            _kick = Mathf.MoveTowards(_kick, 0, dt * (mode == AttackMode.Missile ? 1.65f : 3.2f));
            float kick = _kick * _kick;
            switch (mode)
            {
                case AttackMode.Gatling:
                    _spin = Mathf.Repeat(_spin + dt * 1550 * _kick, 360);
                    _mechanism.localRotation = Quaternion.Euler(0, 0, _spin);
                    var recoil = Vector3.forward * (.065f * kick);
                    _mechanism.localPosition = _rest - recoil;
                    if (_secondWheel)
                    {
                        _secondWheel.localRotation = Quaternion.Euler(0,0,-_spin);
                        _secondWheel.localPosition = _secondRest - recoil;
                    }
                    if (_thirdWheel)
                    {
                        _thirdWheel.localRotation = Quaternion.Euler(0,0,_spin + 45);
                        _thirdWheel.localPosition = _thirdRest - recoil;
                    }
                    break;
                case AttackMode.Missile:
                    _mechanism.localPosition = _rest - new Vector3(0, .454f, .891f) * (.235f * kick);
                    break;
                case AttackMode.Glue:
                    _mechanism.localRotation = Quaternion.Euler(-14 * Mathf.Sin(_kick * 6) * _kick, 0,
                        3.2f * Mathf.Sin(_phase * 2.6f));
                    _mechanism.localScale = new Vector3(1 + .07f * kick, 1 - .13f * kick, 1 + .07f * kick);
                    break;
                case AttackMode.Tesla:
                    _spin = Mathf.Repeat(_spin + dt * (62 + 420 * kick), 360);
                    _mechanism.localRotation = Quaternion.Euler(0, _spin, 0);
                    _mechanism.localPosition = _rest + Vector3.up * (.034f * Mathf.Sin(_phase * 4) + kick * .058f);
                    FxOrigin.localPosition = _mechanism.localPosition;
                    break;
                case AttackMode.Flame:
                    _jaw = Mathf.MoveTowards(_jaw, source.FlameTime > 0 ? 1 : 0, 12 * dt);
                    float breath = 1.8f + 1.8f * Mathf.Sin(_phase * 3.1f);
                    _mechanism.localRotation = Quaternion.Euler(
                        Mathf.Lerp(breath, 17 + 3 * Mathf.Sin(_phase * 25), _jaw), 0, 0);
                    if (OutletCount > 1)
                    {
                        // The jaws share one mesh. Rotate near the mouths, not the pedestal.
                        var hinge = new Vector3(0, OutletCount == 2 ? .255f : .142f, .056f);
                        _mechanism.localPosition = _rest + hinge - _mechanism.localRotation * hinge;
                    }
                    break;
                case AttackMode.Mortar:
                    _mechanism.localPosition = _rest - new Vector3(0, .819f, .574f) * (.145f * kick);
                    break;
            }
        }
    }
}
