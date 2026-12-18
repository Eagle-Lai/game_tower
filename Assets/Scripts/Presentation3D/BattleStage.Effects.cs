using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace FTProject
{
    // Geometry follows the combat snapshot. Transient particles live only in this stage,
    // use combat time and never consume randomness from simulation or pathfinding.
    public sealed partial class BattleStage
    {
        const float Glow = 0, Streak = 1, Smoke = 2, Flame = 3, Glint = 4, Bead = 5, Petal = 6, Wave = 7;
        static readonly Color Amber = new Color32(255, 156, 35, 255);
        static readonly Color Hot = new Color32(255, 244, 165, 255);
        static readonly Color Violet = new Color32(149, 65, 255, 255);
        static readonly Color Lime = new Color32(156, 255, 37, 255);
        static readonly Color Soot = new Color32(89, 68, 61, 255);
        static readonly Color Haze = new Color32(246, 232, 199, 255);

        // Profiles 8-10 share CourtVfx with the original sprites. Bend is signed for Plume,
        // rotation is in radians for Seal and the animated jets use the combat clock.
        const float Plume = 8, Seal = 9, SpiritFire = 10;

        readonly struct ShotColors
        {
            public readonly Color Rim, Line, Gleam;

            public ShotColors(int grade, Color native, Color highlight)
            {
                var palette = TowerGradePalette.For(grade);
                Rim = grade < 2 ? native : grade == 2 ? palette.Body : palette.Lacquer;
                Line = grade < 2 ? native : grade == 2 ? palette.Jewel : palette.Body;
                Gleam = grade < 2 ? highlight : grade == 2 ? palette.Trim : palette.Light;
            }
        }

        // The billboard basis also works for a projectile approaching the camera head-on.
        V Across(V axis)
        {
            V side = V.Cross(_eye, axis);
            return side.sqrMagnitude < .000001f ? _right : side.normalized;
        }

        V Spoke(float angle) => _right * Cos(angle) + _up * Sin(angle);

        // Each stroke tapers at the tip and at the root. Keep the spread in screen
        // space so a northbound shot reads as clearly as a horizontal one.
        void Pinions(V root, V axis, int pairs, float length, float span, ShotColors ink, float strength)
        {
            if (strength <= .001f) return;
            V side = Across(axis);
            V ahead = V.Cross(side, _eye);
            for (int i = 0; i < pairs; ++i)
            {
                float u = (float)i / pairs;
                float width = (.24f - .08f*u) * length;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    V tip = root + (ahead * (length * (.95f - u)) +
                        side * (sign * span * (.47f + u * .72f))) * Cell;
                    Ribbon(root, tip, width, width*.84f, i%2 == 0 ? ink.Rim : ink.Line,
                        strength*(1-.32f*u), Plume, sign);
                    if (i == 0) Stamp(tip, length*.21f, ink.Gleam, strength*.76f, Glint);
                }
            }
        }

        void GroundWave(V point, float size, Color color, float alpha, float profile = Wave, float angle = 0)
        {
            if (_particles == null || size <= 0 || alpha <= .001f) return;
            var x = V.right * (Cell * size);
            var z = V.forward * (Cell * size);
            _particles.Particle(point-x-z,point+x-z,point+x+z,point-x+z,Opacity(color,alpha),profile,angle);
        }

        Mesh _rocket, _shell, _drop;
        Material _coat, _fireMaterial;
        Shader _fireShader;
        Texture2D _noise;
        BattleMesh _particles;
        V _right, _up, _eye;
        float _seconds;
        int _puffIndex;

        struct Puff
        {
            public V position;
            public Color tint;
            public float remaining;
        }
        readonly Puff[] _wake = new Puff[192];

        void PrepareEffects()
        {
            _rocket = ResLoader.Instance.Load<Mesh>(BattleModelCatalog.Rocket);
            _shell = ResLoader.Instance.Load<Mesh>(BattleModelCatalog.Shell);
            _drop = ResLoader.Instance.Load<Mesh>(BattleModelCatalog.Drop);
            _coat = ResLoader.Instance.Load<Material>(BattleModelCatalog.Material);
            _fireShader = ResLoader.Instance.Load<Shader>(BattleModelCatalog.Effects);
            if (!_fireShader || !_fireShader.isSupported)
            {
                Debug.LogWarning("[Battle3D] Courtyard particle shader unavailable.");
                return;
            }

            var pixels = new Color32[64 * 64];
            var random = new System.Random(2719);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256), 255);
            _noise = new Texture2D(64, 64, TextureFormat.RGBA32, false, true)
            {
                name = "Fire turbulence", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat
            };
            _noise.SetPixels32(pixels);
            _noise.Apply(false, true);
            _fireMaterial = new Material(_fireShader) { name = "Courtyard embers" };
            _fireMaterial.SetTexture("_Noise", _noise);
            _particles = new BattleMesh(transform, "Fire, trails and sparks", _fireMaterial, true);
        }

        void DisposeEffects()
        {
            _particles?.Dispose();
            if (_noise) Destroy(_noise);
            if (_fireMaterial) Destroy(_fireMaterial);
            if (_fireShader) ResLoader.Instance.Release(BattleModelCatalog.Effects);
            if (_coat) ResLoader.Instance.Release(BattleModelCatalog.Material);
            if (_rocket) ResLoader.Instance.Release(BattleModelCatalog.Rocket);
            if (_shell) ResLoader.Instance.Release(BattleModelCatalog.Shell);
            if (_drop) ResLoader.Instance.Release(BattleModelCatalog.Drop);
        }

        void ClearEffects()
        {
            _particles?.Clear();
            _particles?.Flush();
            _seconds = _puffIndex = 0;
            System.Array.Clear(_wake, 0, _wake.Length);
        }

        // Preserve the readable silhouette and all grade cues in a busy lane.
        // Trim only secondary embers and haze, never projectiles or target markers.
        bool _crowded;

        bool CrowdedVolley()
        {
            int concurrent = 0;
            for (int i=0; i<_events.Length; ++i)
            {
                if (_events[i].life > 0 && _events[i].mode != AttackMode.None) ++concurrent;
            }
            foreach (var tower in _towers.Keys)
            {
                if (tower && (tower.FlameTime > 0 || tower.Flight.Active)) ++concurrent;
            }
            return concurrent >= 12;
        }

        void BeginEffects(float dt)
        {
            _seconds += dt;
            _crowded = CrowdedVolley();
            _particles?.Clear();
            var cameraTransform = _camera.transform;
            _right = cameraTransform.right;
            _up = cameraTransform.up;
            _eye = -cameraTransform.forward;
            for (int i = 0; i < _wake.Length; ++i)
            {
                if (_wake[i].remaining <= 0) continue;
                float age = 1 - _wake[i].remaining / .31f;
                var point = _wake[i].position + V.up * (age * .29f * Cell);
                point += _right * (Sin(i * 3.8f) * .062f * age * Cell);
                Color tint = Color.Lerp(_wake[i].tint,Haze,.32f+age*1.43f);
                Stamp(point,.107f+age*.17f,tint,(_crowded ? .29f : .5f)*(1-age),Smoke,i+age);
                _wake[i].remaining -= dt;
            }
        }

        static Color Opacity(Color color, float a)
        {
            color.a = Clamp01(a);
            return color;
        }

        // Sizes are in cells. A single dynamic mesh draws all sprites and tapered sheets.
        void Stamp(V p, float radius, Color c, float alpha, float profile = Glow, float phase = 0)
        {
            if (_particles == null || alpha <= .001f || radius <= 0) return;
            if (_crowded && (profile == Glow || profile == Smoke)) alpha *= .7f;
            var x = _right * (radius * Cell);
            var y = _up * (radius * Cell);
            _particles.Particle(p-x-y, p+x-y, p+x+y, p-x+y, Opacity(c, alpha), profile, phase);
        }

        void Ribbon(V from, V to, float baseWidth, float tipWidth, Color c, float alpha,
            float profile = Streak, float phase = 0)
        {
            if (_particles == null || alpha <= .001f) return;
            var side = V.Cross(_eye, to - from).normalized * Cell;
            var a = side * baseWidth;
            var b = side * tipWidth;
            _particles.Particle(from-a, from+a, to+b, to-b, Opacity(c, alpha), profile, phase);
        }

        void Solid(Mesh shape, V p, V heading, float scale = 1)
        {
            if (!shape || !_coat) return;
            var facing = heading.sqrMagnitude > .000001f ? Quaternion.LookRotation(heading) : Quaternion.identity;
            Graphics.DrawMesh(shape, Matrix4x4.TRS(p, facing, V.one * (scale * Cell)), _coat,
                gameObject.layer, _camera, 0, null, ShadowCastingMode.Off, false);
        }

        // Distribute particles deterministically. Each has a different lifespan and drift.
        static float Fraction(float f) => f - Floor(f);
        static float Seed(float n) => Fraction(Sin(n * 11.137f + .728f) * 4619.32f);

        // Run only on a paid build or an upgrade. Loading a formation stays quiet.
        internal void RaiseTower(BaseTower tower, bool upgrade)
        {
            if (_towers.TryGetValue(tower, out var instance)) instance.View.Arrive(upgrade);
        }

        static Color Accent(AttackMode mode)
        {
            switch (mode)
            {
                case AttackMode.Gatling: return Ice;
                case AttackMode.Missile: return new Color32(255, 126, 89, 255);
                case AttackMode.Glue: return Lime;
                case AttackMode.Tesla: return new Color32(208, 144, 255, 255);
                case AttackMode.Flame: return Amber;
                default: return Green;
            }
        }

        void GroundLight(V p, float radius, Color tone, float opacity)
        {
            if (_particles == null) return;
            var x = V.right * (Cell * radius);
            var z = V.forward * (Cell * radius);
            p.y = .064f * Cell;
            _particles.Particle(p-x-z, p+x-z, p+x+z, p-x+z, Opacity(tone, opacity), Glow, 0);
        }

        void Flourish(BattleModel view, AttackMode mode, int level)
        {
            float age = view.Arrival;
            bool ornate = view.Upgrading;
            float lift = 1-(1-age)*(1-age);
            float a = Sin(PI*age);
            V center = view.transform.position;
            var grade = TowerGradePalette.For(level);
            Color tint = level > 1 ? grade.Body : Accent(mode);
            Color accent = level > 1 ? grade.Trim : Gold;
            Color sparkle = level > 1 ? grade.Light : Hot;
            GroundLight(center, .89f, tint, .8f*a);
            // Offset the petal tips vertically. The lower ones pass behind the structure,
            // then separate and float up, leaving the board clear after the reveal.
            int count = ornate ? 14 : 8;
            for (int i=0; i<count; ++i)
            {
                float angle = i*2*PI/count + lift*2.36f;
                V radial = new V(Cos(angle), 0, Sin(angle));
                float reach = (.39f + .23f*lift) * (.89f + Seed(i)*.26f);
                float height = .08f + age*age * (ornate ? 1.22f : .73f) * (.61f + Seed(i+4)*.57f);
                V p = center + (radial*reach + V.up*height)*Cell;
                V curl = V.Cross(V.up, radial) * (.12f + .12f*Sin(angle)) + V.up*(.14f+.17f*age);
                Color color = (i&1)==0 ? accent : tint;
                if (level >= 3 && i%4 == 1) color = grade.Lacquer;
                Ribbon(p, p+curl*(Cell*a), .054f*a, .096f*a, color, a, Petal, angle);
                Stamp(p, .085f, color, a);
                if (ornate) Stamp(p + curl*Cell*.39f, .12f, sparkle, a, Glint);
            }
            V peak = center + V.up*(Cell*(.28f+lift*.69f)) + _eye*(Cell*.27f);
            Stamp(peak, .41f, sparkle, a*a*.68f, Glint);
        }

        void Ornament(in TowerVisualState tower, BattleModel view, V muzzle, float time)
        {
            var mode = tower.Config.Attack;
            if (view.Arrival < 1) Flourish(view, mode, tower.Config.Level);
            // Rare reflected glints are staggered by cell. Never draw a persistent
            // range-like circle, and keep the core of the combat effect distinct.
            float strength = Clamp01((Sin(1.78f*time)-.917f)*12);
            switch (mode)
            {
                case AttackMode.Tesla:
                    V core = muzzle + _eye*(.20f*Cell);
                    Stamp(core, .34f, Violet, .37f+.13f*Sin(5*time));
                    Stamp(core+_up*(.082f*Cell), .126f, Ice, .46f+strength*.48f, Glint);
                    for (int i=0; i<2; i++)
                    {
                        float t = time*2.3f + i*PI;
                        V p = muzzle + new V(Cos(t)*.324f, .117f*Sin(t*2), Sin(t)*.324f)*Cell;
                        Stamp(p, .074f, Ice, .78f, Glint);
                    }
                    break;
                case AttackMode.Flame:
                    if (tower.FlameTime > 0) return;
                    for (int i=0; i<view.OutletCount; ++i)
                        Stamp(view.Outlet(i), .134f, Orange, .42f+.15f*Sin(time*5+i));
                    float ember = Fraction(time*.75f);
                    V tip = muzzle + (view.YawPivot.forward*.105f+V.up*.27f)*(Cell*ember);
                    Stamp(tip, .036f, Gold, Sin(PI*ember)*.78f);
                    break;
                case AttackMode.Glue:
                    float bead = Fraction(time*.93f);
                    V dew = muzzle + (V.up*(.32f*bead-.029f) + _right*(.064f*Sin(bead*4)))*Cell;
                    Stamp(dew, .039f+.028f*bead, Lime, .73f*Sin(bead*PI), Bead);
                    break;
                case AttackMode.Mortar:
                    if (!tower.Flight.Active)
                        for (int i=0;i<view.OutletCount;i++)
                            Stamp(view.Outlet(i), .15f, Amber, .33f+.13f*Sin(time*4+i));
                    break;
                default:
                    if (strength > 0 && !tower.IsTracking)
                        Stamp(muzzle + _up*(.055f*Cell), .126f, Hot, strength, Glint);
                    break;
            }
        }

        void DragonBreath(in TowerVisualState t, BattleModel view, V dir, float offset,
            float radius, float halfAngle, float interval)
        {
            if (_particles == null) return;
            int level = t.Config.Level;
            var ink = new ShotColors(level,Amber,Hot);
            float time = _seconds + offset;
            float spread = Sin(halfAngle*Deg2Rad)*radius/Cell;
            float beat = 1-Clamp01(t.FlameTime/Max(.001f,interval));
            V root = BattleProjection.ToWorld(t.Position);
            V mouth = view.FxOrigin.position;
            if (view.OutletCount == 2) mouth = (mouth+view.Outlet(1))*.5f;
            V Ray(float lane) => Quaternion.AngleAxis(lane*halfAngle,V.up)*dir;
            V front = root+dir*radius+V.up*(.20f*Cell);
            GroundLight(V.Lerp(mouth,front,.53f),spread,Orange,.53f+.18f*(1-beat));
            for (int i=0; i<(_crowded ? 3 : 7); ++i)
            {
                float u=Fraction(time*(1+Seed(i)*.45f)+i*.618f);
                V ray=Ray((Seed(i+10)-.5f)*1.53f);
                V p=root+ray*(radius*(.55f+.39f*u))+V.up*((.25f+u*u*.63f)*Cell);
                Stamp(p,.18f+u*.29f,Soot,Sin(PI*u)*.46f,Smoke,time+i);
            }

            if (level == 1)
                SingleBreath(view.Outlet(0),root,dir,radius,halfAngle,time,beat,spread,ink);
            else
                CrownBreath(view,root,dir,radius,halfAngle,time,beat,level,ink);

            for (int i=0; i<(_crowded ? 6 : 16)+level*2; ++i)
            {
                float u = Fraction(time*(1.4f+1.28f*Seed(i))+i*.382f);
                V ray = Ray((Seed(i+8)-.5f)*1.86f);
                V tip = root+ray*radius+V.up*(Cell*(.27f+.55f*Seed(i+21)));
                V p = V.Lerp(view.Outlet(i%view.OutletCount),tip,u)+V.up*(.22f*Cell*u*u);
                float a = Sin(PI*u);
                Ribbon(p,p+(ray+V.up*u)*(.14f*Cell),.031f,.009f,i%3==0 ? ink.Gleam : Hot,a);
                Stamp(p,.061f,i%3==0 ? ink.Line : Amber,a);
            }
        }

        void SingleBreath(V source,V root,V dir,float radius,float halfAngle,float time,
            float beat,float spread,ShotColors ink)
        {
            V Ray(float lane) => Quaternion.AngleAxis(lane*halfAngle,V.up)*dir;
            V front = root+dir*radius+V.up*(.26f*Cell);
            // Low, pitched sheets give the flame a base when a downward jet is
            // nearly parallel to the camera. The leading edge follows the cone arc.
            for (int i=-2; i<=2; ++i)
            {
                float sway = Sin(time*16+5.3f*i);
                float lane = i*.383f+.038f*sway;
                V ray = Ray(lane);
                V tip = root+ray*(radius*(.968f+.032f*sway));
                V side = V.Cross(V.up,ray);
                V low = root+ray*(radius*.35f)+V.up*(.16f*Cell);
                V near = side*(.108f*Cell);
                V far = side*(spread*Cell*(.395f-.071f*Abs(i)));
                V lip = tip+V.up*(.065f*Cell);
                _particles.Particle(low-near,low+near,lip+far,lip-far,
                    Opacity(Color.white,.68f),Flame,time*1.69f+i);
                tip += V.up*((.26f+.103f*Sin(19*time+2.2f*i))*Cell);
                V start = source-dir*(.063f*Cell);
                Ribbon(start,tip,.115f,spread*(.54f-.066f*Abs(i)),Color.white,
                    i == 0 ? .96f : .82f,Flame,time*(1.7f+.08f*i)+1.6f*i);
            }

            // Detached vortices roll up at the front. A dark orange skirt and
            // white-hot smaller core give the moving tongues a readable silhouette.
            int tongues = _crowded ? 5 : 9;
            for (int i=0; i<tongues; ++i)
            {
                float u = Fraction(time*(1.68f+.41f*Seed(i))+i*.618f);
                float lane = (2f*i/(tongues-1)-1)*.856f;
                V ray = Ray(lane);
                V edge = root+ray*radius+V.up*(.13f*Cell);
                V p = V.Lerp(source,edge,.32f+.59f*u);
                V drift = V.Cross(V.up,ray)*(.129f*Sin(i*4.1f+u*5));
                V length = (ray*(.26f-.21f*u)+V.up*(.21f+.39f*u)+drift)*Cell;
                float pulse = Sin(u*PI);
                Ribbon(p,p+length,.162f,.141f,Color.white,.96f*pulse,Flame,time*2.1f+i);
                if (i%2 == 0)
                {
                    Stamp(p,.179f,Orange,pulse*.38f);
                    Ribbon(p,p+length*.63f,.094f,.067f,Amber,pulse*.87f,SpiritFire,time*2.1f+i);
                }
            }

            V throat = source-dir*(.052f*Cell);
            float reach = .73f+.053f*Sin(time*23)+.082f*(1-beat);
            Ribbon(throat,V.Lerp(source,front,reach),.156f,.21f,ink.Rim,
                .94f,SpiritFire,time*2.15f);
            Ribbon(source,V.Lerp(source,front,reach*.57f),.082f,.033f,ink.Gleam,.92f);
            Stamp(source,.224f,ink.Gleam,.63f+.16f*(1-beat));
            V flare = V.Lerp(source,front,.14f+.69f*beat);
            Stamp(flare,.19f+.12f*beat,ink.Line,.5f*Sin(PI*beat));
        }

        // The two high grades have different silhouettes even when viewed in
        // monochrome. The open centre of the twin jets becomes a moving fire wall.
        void CrownBreath(BattleModel view,V root,V dir,float radius,float halfAngle,
            float time,float beat,int level,ShotColors ink)
        {
            bool imperial = level == 3;
            V right = V.Cross(V.up,dir);
            V Ray(float lane) => Quaternion.AngleAxis(lane*halfAngle,V.up)*dir;
            // A low bed of orange fire stays inside the actual cone. The sheets
            // follow its curved edge even for a jet pointed into the camera.
            int slices = imperial ? 7 : 5;
            for (int i=0;i<slices;++i)
            {
                float a = 2f*i/slices-1;
                float b = 2f*(i+1)/slices-1;
                V low = root+V.up*(.099f*Cell);
                V outerA = Ray(a)*radius, outerB = Ray(b)*radius;
                float strength = !imperial && i==2 ? .39f : .89f;
                _particles.Particle(low+outerA*.30f,low+outerB*.30f,low+outerB,low+outerA,
                    Opacity(Color.white,strength),Flame,time*1.93f+i*1.83f);
            }

            // Sweep an incandescent front along the ground, followed by rising
            // tongues. The two sides stay separate on the twin-headed dragon.
            int tips = imperial ? 9 : 6;
            for (int i=0;i<tips;++i)
            {
                float lane = (2f*i/(tips-1)-1)*.87f;
                V ray = Ray(lane);
                float phase = time*9.1f-i*.84f;
                float roll = .5f+.5f*Sin(phase);
                V foot = root+ray*(radius*(.78f+.078f*roll))+V.up*(.071f*Cell);
                V tip = foot+(V.up*(.29f+.32f*roll)+ray*.17f+right*(.103f*Cos(phase)))*Cell;
                Ribbon(foot,tip,.193f,.154f,Color.white,.88f,Flame,time*2.17f+i);
                if (imperial || i%2 == 1)
                    Ribbon(foot,V.Lerp(foot,tip,.74f),.105f,.076f,imperial ? Gold : Orange,
                        .96f,FireStream,time*2.5f+i);
            }

            // Real mouth sockets: left/right or centre/left/right. Flow runs from
            // the throat to the tip along one continuous curved strip per jet.
            for (int lane=-1;lane<=1;++lane)
            {
                if (!imperial && lane==0) continue;
                int port = imperial ? (lane==0 ? 0 : lane<0 ? 1 : 2) : (lane<0 ? 0 : 1);
                V source = view.Outlet(Min(port,view.OutletCount-1))-dir*(.042f*Cell);
                float roll = time*8.54f+lane*2.12f;
                V ray = Ray(lane*(imperial ? .69f : .591f)+.053f*Sin(roll));
                V tip = root+ray*(radius*.973f)+V.up*((.196f+.095f*Cos(roll))*Cell);
                float height = lane==0 ? .397f : .174f+.102f*Cos(roll);
                V bend = (right*(lane*(.128f+.07f*Sin(roll)))+V.up*height)*Cell;
                float size = lane==0 ? .427f : .297f;
                Color mantle = lane==0 ? Orange : ink.Rim;
                Band(source,tip,bend,.18f,size,mantle,1,time*2.12f+lane,FireStream,8);
                Band(source,tip,bend*.87f,.095f,size*.56f,imperial ? Gold : ink.Line,
                    .99f,time*2.3f+lane,FireStream,8);
                Stamp(source,.22f,ink.Gleam,.42f+.28f*(1-beat));

                // Fire curls peel off each shoulder, rising and thinning as
                // they approach the front. The purple crest is intentionally wide.
                int count = _crowded ? 3 : 5;
                for (int j=0;j<count;++j)
                {
                    float u = Fraction(time*1.9f+(float)j/count+lane*.19f);
                    V p = BowPoint(source,tip,bend,u);
                    float sway = Sin(roll-u*8);
                    V curl = (V.up*(.19f+.23f*u)+right*(.172f*sway)+ray*.139f)*Cell;
                    float alpha = Sin(PI*u);
                    Ribbon(p,p+curl,.132f,.118f,mantle,alpha,FireStream,time*2.6f+j);
                    Stamp(p+curl*.72f,.071f,ink.Gleam,alpha,Glint);
                }
                if (!imperial)
                {
                    // Twin serpentine crests with a cold violet lip over hot amber fire.
                    V high = bend+V.up*(.155f*Cell);
                    Band(source,tip,high,.091f,.141f,Violet,.97f,roll*.22f,FireStream);
                    float u = Fraction(time*2.13f+lane*.21f);
                    V crest = BowPoint(source,tip,high,u);
                    Stamp(crest,.17f,Ice,.8f*Sin(PI*u),Glint);
                }
            }
            if (!imperial) return;

            // Two staggered waves of fire rise across the fan. Keeping the near
            // edge and both endpoints inside the cone avoids implying extra range.
            for (int wave=0;wave<2;++wave)
            {
                float travel = Fraction(time*1.41f+wave*.5f);
                float power = Sin(PI*travel);
                float depth = radius*(.51f+.44f*travel);
                V last = V.zero;
                int count = _crowded ? 6 : 10;
                for (int i=0;i<=count;++i)
                {
                    float lane = (2f*i/count-1)*.902f;
                    V ray = Ray(lane);
                    V foot = root+ray*depth+V.up*(Cell*.092f);
                    float flare = .72f+.21f*Sin(time*14+i*1.72f)+.21f*Abs(lane);
                    V top = foot+(V.up*(flare*(.42f+.37f*travel))+right*(.091f*lane))*Cell;
                    Ribbon(foot,top,.228f,.192f,ink.Rim,power,FireStream,time*2.41f+i);
                    Ribbon(foot,V.Lerp(foot,top,.77f),.155f,.128f,Gold,power,FireStream,time*2.41f+i);
                    if (i>0) Ribbon(last,foot,.072f,.072f,ink.Line,power);
                    last = foot;
                }
            }
        }

        public void DrawTower(AOT.IBattleActor tower, float range, float halfAngle, float interval)
        {
            var view = (BattleModel)tower;
            DrawTowerBody(view.PoseState, view, range, halfAngle, interval);
        }

        void DrawTowerBody(in TowerVisualState t, BattleModel view, float range, float halfAngle, float interval)
        {
            var offset = Fraction(t.Position.x*.731f+t.Position.y*.217f)*7;
            if (t.Config.Attack == AttackMode.Flame && t.FlameTime > 0)
                DragonBreath(t,view,view.YawPivot.forward,offset,range,halfAngle,interval);
            Ornament(t,view,view.FxOrigin.position,_seconds+offset);
        }

        void DrawTowerEffects(in TowerVisualState t, BattleModel view, float dt, BattleModel previewTarget = null)
        {
            DrawTowerBody(t,view,t.Config.RadiusWorld,t.Config.Raw.ConeDegrees*.5f,t.Config.CooldownSec);
            if (!t.Flight.Active) return;
            if (t.Config.Attack == AttackMode.Mortar) ShellFlight(t,view);
            else SkyArrowFlight(t,view,dt,previewTarget);
        }

        public void Slime(V point)
        {
            for (int i = 0; i < 3; ++i)
            {
                float u = Fraction(_seconds*1.35f + .337f*i);
                V p = point + _eye*(.28f*Cell) + _right*((i-1)*.178f*Cell);
                p += _up * ((.135f - u*u*.302f) * Cell);
                Stamp(p, .075f + .021f * Sin(PI*u), Lime, .88f * Sin(PI*u), Bead);
            }
        }

        void Sparks(V anchor, float age, float radius, int count, Color tint)
        {
            if (_crowded) count = (count+1)/2;
            for (int i = 0; i < count; ++i)
            {
                float a = i * 2.4f + anchor.x;
                V axis = Spoke(a);
                float u = Clamp01(age * (1 + .68f * Seed(i)));
                float distance = radius * (.53f + Seed(i+1) * .47f) * Cell;
                V p = anchor + distance * (axis * (1-(1-u)*(1-u)) - V.up * (u*u*.48f));
                Ribbon(p, p + (axis - V.up * u) * (.22f * distance), .032f, .012f, tint, 1-u);
                Stamp(p, .048f, Hot, 1-u);
            }
        }

        void DrawAttack(Feedback item, float age)
        {
            switch (item.mode)
            {
                case AttackMode.Gatling:
                    RotaryFlash(item, age);
                    break;
                case AttackMode.Glue:
                    GlueSplash(item, age);
                    break;
                case AttackMode.Tesla:
                    Thunderbolt(item, age);
                    break;
                case AttackMode.Missile:
                case AttackMode.Mortar:
                    if (item.radius > 0) Burst(item, age);
                    else Ignition(item, age);
                    break;
            }
        }
    }
}
