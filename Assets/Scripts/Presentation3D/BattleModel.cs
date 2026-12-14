using UnityEngine;

namespace FTProject
{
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
            if (_segmentOrigins == null)
            {
                _segmentOrigins = new Vector3[Segments.Length];
                for (int i = 0; i < Segments.Length; ++i) _segmentOrigins[i] = Segments[i].localPosition;
            }
            _previous = source.Position;
            _heading = Facing(source.Heading);
            transform.rotation = _heading;
            // Mesh sizes are authored in cells. Leave the simulation scale and radius untouched.
            transform.localScale = Vector3.one * (cell * .77f);
            _phase = _flash = 0;
            _lit = _slowed = false;
            for (int i = 0; i < Parts.Length; ++i) Parts[i].SetPropertyBlock(null);
            Pose(source, 0, cell);
            gameObject.SetActive(true);
        }

        static Quaternion Facing(Vector2 dir) => dir.sqrMagnitude < .000001f
            ? Quaternion.identity : Quaternion.LookRotation(BattleProjection.ToWorld(dir));

        public void Impact() => _flash = .095f;

        public void Pose(BaseEnemy source, float dt, float cell)
        {
            Vector2 position = source.Position;
            Vector2 delta = position - _previous;
            _previous = position;
            bool moving = delta.sqrMagnitude > .00000001f;
            if (moving) _heading = Facing(delta);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, _heading, dt * 850f);
            bool air = source.Config.IsFlying;
            _phase += dt * (air ? 15f : moving ? 13f : 3f) * (source.Slowed ? .6f : 1f);
            float wave = Mathf.Sin(_phase);
            float dying = 1f - source.DeathScale;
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
            if (_lit != lit || source.Slowed != _slowed)
            {
                _lit = lit;
                _slowed = source.Slowed;
                Paint(_slowed ? new Color(.66f, .94f, 1.25f) : Color.white, lit ? .51f : 0);
            }
        }

        public void Aim(BaseTower source, float dt)
        {
            if (!YawPivot) return;
            if (source.Config.IsSlowAura)
            {
                _phase += dt;
                YawPivot.localRotation = Quaternion.Euler(0, _phase * 47, 0);
                YawPivot.localPosition = Vector3.up * (.018f * Mathf.Sin(_phase * 4));
            }
            else
            {
                var desired = Facing(source.Aim);
                YawPivot.localRotation = Quaternion.RotateTowards(YawPivot.localRotation, desired, source.Config.RotateSpeed * dt);
            }
        }
    }
}
