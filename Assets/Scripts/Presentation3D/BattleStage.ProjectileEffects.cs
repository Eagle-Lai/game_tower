using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace FTProject
{
    public sealed partial class BattleStage
    {
        void Ignition(Feedback item, float age)
        {
            bool heavy = item.mode == AttackMode.Mortar;
            var ink = new ShotColors(item.grade,Orange,Hot);
            V aim = item.end-item.origin;
            aim.y = 0;
            aim = (aim.normalized+V.up*(heavy ? 1.48f : .45f)).normalized;
            V start = item.origin;
            float life = 1-age;
            float flash = Clamp01(1-age*2.25f);
            float size = heavy ? .49f : .336f;
            Stamp(start+V.up*(age*.33f*Cell),size*(.58f+age),Haze,life*.71f,Smoke,age);
            Stamp(start,size,ink.Line,life*life);
            Stamp(start,size*.91f,Hot,life,Glint);
            Ribbon(start,start+aim*(size*Cell*(.67f+age)),.158f,.224f,Color.white,
                flash,Flame,age*2);
            if (item.grade > 1)
            {
                float launch = Sin(PI*age);
                V side = Across(aim);
                for (int sign=-1;sign<=1;sign+=2)
                {
                    V wing = start+(side*sign*.41f-aim*.18f)*(Cell*(.63f+.5f*age));
                    Ribbon(start,wing,.10f,.151f,ink.Rim,launch,
                        item.grade==2 ? Amethyst : Feather,sign);
                }
                if (heavy) Stamp(start,.45f+.16f*age,ink.Line,launch,Seal,age*2.73f);
            }
            if (heavy)
            {
                Stamp(start+aim*(age*Cell*.22f),size*(.33f+.53f*age),ink.Gleam,life,Wave);
                Sparks(start,age,.47f,6+item.grade,ink.Line);
            }
            else
            {
                Pinions(start,-aim,item.grade,.31f+.14f*age,.42f,ink,life);
            }
        }

        // Follow the actual homing position. Only height and the launch-socket
        // offset are interpolated, even if the marked enemy turns around a corner.
        void SkyArrowFlight(in TowerVisualState t, BattleModel view, float dt, BattleModel previewTarget)
        {
            var shot = t.Flight;
            if (!previewTarget && (!shot.enemy || !shot.enemy.IsAlive || shot.spawn != shot.enemy.SpawnId)) return;
            V target = previewTarget ? previewTarget.HitAnchor.position : HitPosition(shot.enemy);
            Vector2 destination = previewTarget ? BattleProjection.ToLogic(previewTarget.transform.position) : shot.enemy.Position;
            DrawHoming(view, BattleProjection.ToWorld(t.Position), BattleProjection.ToWorld(shot.position),
                BattleProjection.ToWorld(destination), target, t.Config.Level, dt, true);
        }

        public void Missile(AOT.IBattleActor tower, V start, V position, V hit, int grade, bool effects)
        {
            DrawHoming(tower as BattleModel, start, position, new V(hit.x,0,hit.z), hit, grade, _frameDelta, effects);
        }

        void DrawHoming(BattleModel view, V start, V position, V destination, V target, int level, float dt, bool effects)
        {
            float gone = V.Distance(start,position);
            float left = V.Distance(destination,position);
            float progress = gone/Max(.001f,gone+left);
            V socket = view ? view.LaunchPosition - start : V.up * (.81f*Cell);
            V point = position + socket*(1-progress);
            point += V.up*(target.y*progress+1.22f*Cell*progress*(1-progress));
            V heading = (target-point).normalized;
            if (view)
            {
                if (effects) AdvanceTrail(view, point, dt, new ShotColors(level, Orange, Hot));
                else view.LastFlight = point;
                if (effects) heading = view.FlightHeading;
            }
            DrawMissile(point,heading,target,progress,level,effects);
        }

        void AdvanceTrail(BattleModel view, V point, float dt, ShotColors ink)
        {
            V step = point - view.LastFlight;
            if (step.sqrMagnitude > .000001f && dt > 0)
            {
                view.FlightHeading = step.normalized;
                // Deposit smoke by distance, so higher frame rates don't produce
                // a thick white wall. Limit catch-up on a long frame.
                float distance = step.magnitude;
                float gap = .123f*Cell;
                int count = Min(6,FloorToInt(distance/gap));
                if (count > 0)
                {
                    float stride = Max(gap,distance/6);
                    for (int i=0; i<count; ++i)
                    {
                        _wake[_puffIndex] = new Puff
                        {
                            position = view.LastFlight + view.FlightHeading*(i*stride-.245f*Cell),
                            tint = ink.Line, remaining = .31f
                        };
                        _puffIndex = (_puffIndex+1)%_wake.Length;
                    }
                    view.LastFlight += view.FlightHeading*(stride*count);
                }
            }
        }

        void DrawMissile(V point, V heading, V target, float progress, int level, bool effects)
        {
            var ink = new ShotColors(level, Orange, Hot);
            V side = Across(heading);
            float scale = level == 3 ? 1.51f : level == 2 ? 1.36f : 1.16f;
            Solid(_rocket,point,heading,scale);
            if (!effects) return;
            V nose = point+heading*(.219f*Cell*(scale/1.16f))+_eye*(.092f*Cell);
            Stamp(nose,.094f,Hot,.84f,Glint);
            V motor = point-heading*(.256f*Cell*(scale/1.16f));
            float flicker = Sin(_seconds*43);
            V end = motor-heading*((.56f+.093f*flicker)*Cell);
            Stamp(motor,.247f,Amber,.81f);
            Ribbon(motor,end,.145f,.094f,Color.white,1,Flame,_seconds*3);
            Ribbon(motor,V.Lerp(motor,end,.74f),.091f,.027f,ink.Line,.98f,SpiritFire,_seconds*4);
            Ribbon(motor,V.Lerp(motor,end,.53f),.063f,.013f,Hot,1);
            for (int j=0; j<5; ++j)
            {
                float age = Fraction(_seconds*4.6f+j*.2f);
                V p = motor-heading*(age*.74f*Cell)+side*(Sin(j*5+age*2)*age*.179f*Cell);
                Ribbon(p,p-heading*(.14f*Cell),.038f,.008f,ink.Line,1-age);
                Stamp(p,.054f,Hot,1-age);
            }
            if (level < 2) return;
            bool imperial = level == 3;
            V back = -V.Cross(side,_eye);
            float unfurl = SmoothStep(.35f,1,Clamp01(progress*4));
            float flap = Sin(progress*9.2f-.7f);
            if (imperial)
            {
                // A phoenix silhouette follows the heading of a single live rocket.
                PhoenixWings(motor,heading,.69f*unfurl,flap,.98f,ink);
                V tail = motor+back*(1.18f*Cell);
                Band(motor,tail,side*(.076f*flap*Cell),.179f,.062f,ink.Rim,.92f,
                    _seconds*2.2f,FireStream);
                Ribbon(motor,V.Lerp(motor,tail,.79f),.077f,.027f,Gold,.96f,Silk,_seconds*4);
            }
            for (int sign=-1;sign<=1;sign+=2)
            {
                V fin = motor+side*(.116f*sign*Cell);
                V reach = back*(imperial ? 1.21f : .94f);
                float width = imperial ? .28f+.069f*flap : .182f;
                V tail = fin + (reach+side*(width*sign))*Cell;
                V bend = side*(sign*Cell*(imperial ? -.086f : .168f+.054f*flap));
                Band(fin,tail,bend,.11f,.018f,ink.Rim,.97f,_seconds*4+sign*.15f);
                if (!imperial)
                {
                    // Wide faceted violet fins and two separated contrails.
                    V tip = fin+(side*(.286f*sign)+back*.33f)*Cell;
                    Ribbon(fin-back*(.103f*Cell),tip,.093f,.118f,ink.Rim,.98f,Amethyst);
                    Stamp(tip,.136f,ink.Gleam,.96f,Glint);
                }
                else
                    Ribbon(fin,fin+(side*(.27f*sign)+back*.77f)*Cell,.13f,.11f,Orange,.94f,Feather,-sign);
                float bead = Fraction(progress*2.41f+sign*.16f);
                Stamp(BowPoint(fin,tail,bend,bead),.105f,ink.Gleam,Sin(bead*PI),Glint);
            }
            // The closing mark is centred on the tracked unit, not on the floor.
            V lockPoint = target+_eye*(.35f*Cell);
            Stamp(lockPoint,.49f-.21f*progress,ink.Rim,.96f*Sin(PI*progress),Seal,progress*2.64f);
        }

        void SkyArrowImpact(V point,float age,int level,ShotColors ink)
        {
            float fade = Clamp01((1-age)*2.1f);
            if (level == 2)
            {
                // Opposing violet crescents slash inward and collapse to a spark.
                float close = SmoothStep(0,1,Clamp01(age*2.19f));
                for (int sign=-1;sign<=1;sign+=2)
                {
                    V cut = (_right+_up*sign)*(.36f*Cell);
                    V side = Across(cut);
                    V center = point+side*((1-close)*.19f*Cell);
                    Band(center-cut,center+cut,-side*(.21f*Cell*(1-close)),.097f,.067f,
                        ink.Rim,fade,age*3);
                    Stamp(center+cut*(close*2-1),.148f,ink.Gleam,fade,Glint);
                }
                Stamp(point,.51f,ink.Line,Sin(age*PI)*.65f);
                return;
            }
            float lift = 1-(1-age)*(1-age);
            float wing = Sin(PI*Clamp01(age*1.08f));
            V heart = point+_up*(.44f*lift*Cell);
            PhoenixWings(heart,_up,.31f+.42f*wing,1-2*lift,wing,ink);
            Ribbon(point-_up*(.17f*Cell),heart+_up*(.19f*Cell),.202f,.083f,Gold,
                fade,FireStream,age*1.8f);
            Stamp(heart,.21f,ink.Gleam,wing,Glint);
        }

        void Meteor(V p,V past,V bend,V dir,float u,int level,ShotColors ink)
        {
            V side = Across(dir);
            V back = -V.Cross(side,_eye);
            V tail = p-dir*(.16f*Cell);
            float spin = u*PI*3.6f;
            if (level == 2)
            {
                // Two opposed satellites orbit the shell, never additional shells.
                Stamp(p,.38f,Violet,.56f);
                Stamp(p,.339f,ink.Line,.97f,Seal,spin);
                for (int sign=-1;sign<=1;sign+=2)
                {
                    V delta = (side*Cos(spin)+back*(.63f*Sin(spin)))*sign;
                    V gem = p+delta*(.295f*Cell);
                    Band(gem,past,bend+side*(sign*.171f*Cell),.105f,.018f,ink.Rim,
                        .96f,u*4);
                    Ribbon(gem+back*(.156f*Cell),gem-back*(.114f*Cell),.113f,.091f,
                        ink.Line,1,Amethyst);
                    Stamp(gem,.139f,ink.Gleam,.87f,Glint);
                }
                return;
            }
            // The fire plume grows over the apex, then fans upward during descent.
            float descent = SmoothStep(0,1,Clamp01((u-.36f)*1.65f));
            Stamp(p,.39f+.137f*descent,Orange,.66f);
            Stamp(p,.318f,ink.Line,.96f,Seal,-u*5.7f);
            if (u > .058f)
            {
                Band(tail,past,bend,.345f,.154f,ink.Rim,1,u*3,FireStream,9);
                Band(tail,V.Lerp(tail,past,.81f),bend*.65f,.219f,.116f,Gold,.94f,u*3.4f,FireStream);
            }
            for (int sign=-1;sign<=1;sign+=2)
            {
                V rim = p+side*(sign*.159f*Cell);
                V flare = rim+(back*(.64f+.29f*descent)+side*(.16f*sign))*Cell;
                Band(rim,flare,side*(sign*.07f*Cell),.152f,.048f,Orange,.96f,u*4+sign,FireStream);
                Ribbon(rim,flare,.101f,.118f,ink.Rim,.89f,Feather,sign);
            }
            Stamp(p-dir*(.185f*Cell),.191f,Hot,.87f,Glint);
        }

        void Crater(V point,float radius,float age,int level,ShotColors ink)
        {
            float fade = Clamp01((1-age)*3);
            bool imperial = level == 3;
            int rays = imperial ? 10 : 7;
            float growth = 1-Pow(1-age,4);
            GroundWave(point,radius*growth,ink.Rim,fade,Seal,age*1.39f);
            if (imperial)
            {
                // Broken seams open under the original blast and stop at its rim.
                for (int i=0;i<rays;++i)
                {
                    V d = Quaternion.AngleAxis(360f*i/rays,V.up)*V.right;
                    V edge = point+d*(radius*Cell*growth*.96f);
                    V corner = V.Lerp(point,edge,.56f)+V.Cross(d,V.up)*(Cell*radius*.098f*growth);
                    Ribbon(point,corner,.097f,.064f,ink.Rim,fade,Silk,age);
                    Ribbon(corner,edge,.062f,.011f,Gold,fade,Silk,age*2);
                }
                float column = Sin(PI*Clamp01(age*1.32f));
                V top = point+V.up*(Cell*(.44f+1.49f*column));
                Ribbon(point,top,.39f,.558f,ink.Rim,column,FireStream,age*3.1f);
                Ribbon(point,top,.254f,.233f,Gold,column,FireStream,age*3.3f);
                if (column>.12f)
                    GroundWave(V.Lerp(point,top,.68f),.46f+.22f*age,Gold,column,Seal,age*4.71f);
            }

            // Build from back to front, so the close facets overlap the far ones.
            for (int i=0;i<rays;++i)
            {
                float angle = i == 0 ? 0 : ((i+1)/2)*(i%2==0 ? -1 : 1)*(2*PI/rays);
                V d = new V(Sin(angle),0,Cos(angle));
                float start = .075f+.139f*Seed(i+8);
                float t = Clamp01((age-start)/(1-start));
                if (t<=0) continue;
                float rise = SmoothStep(0,1,Min(1,t*4))*Clamp01((1-t)*2.18f);
                float h = (.51f+.38f*Seed(i+6))*rise;
                V foot = point+d*(radius*Cell*(.42f+.18f*growth));
                V tip = foot+(d*(.31f*radius*rise)+V.up*h)*Cell;
                if (imperial)
                {
                    V flame = tip+V.up*(.32f*Cell*rise);
                    Ribbon(foot,flame,.218f,.197f,i%2==0 ? ink.Rim : Orange,
                        fade,FireStream,age*2.4f+i);
                    Ribbon(foot,tip,.114f,.134f,Gold,fade,Feather,.54f);
                }
                else
                {
                    Ribbon(foot,tip,.174f,.108f,ink.Rim,fade,Amethyst);
                    Stamp(tip,.141f,ink.Gleam,rise,Glint);
                    if (!_crowded)
                        Ribbon(foot,foot+(tip-foot)*.63f+_right*(.135f*Cell*rise),.086f,.071f,
                            ink.Line,fade,Amethyst);
                }
            }
        }

        void ShellFlight(in TowerVisualState t, BattleModel view)
        {
            var shot = t.Flight;
            float u = Clamp01(1-shot.remaining/Max(.001f,t.Config.FlightSeconds));
            Shell(view.LaunchPosition, BattleProjection.ToWorld(shot.point,.052f*Cell), u,
                t.Config.Level, shot.bullet.AoeRadius, true);
        }

        // A zero radius delegates the warning outline to a mode with a non-circular blast.
        public void Shell(V origin, V ground, float progress, int grade, float radius, bool effects)
        {
            int level = grade;
            float u = Clamp01(progress);
            var ink = new ShotColors(level, Amber, Hot);
            V Arc(float s) => V.Lerp(origin,ground,s) + V.up*(5.6f*Cell*s*(1-s));
            V p = Arc(u);
            V dir = (ground-origin+V.up*(5.6f*Cell*(1-2*u))).normalized;
            Solid(_shell,p,dir,1.08f+.125f*(level-1));
            if (!effects)
            {
                if (radius > 0) _fx.Ring(ground,radius*Cell,.024f*Cell,Orange,2,true);
                return;
            }
            // Sample the actual parabola. Its trail rounds the apex with the shell.
            V last = p-dir*(.14f*Cell);
            V side = Across(dir);
            int steps = 5+level*2;
            for (int i=1; i<=steps; ++i)
            {
                float d = Max(0,u-i*.025f);
                V next = Arc(d);
                float a = 1-(float)i/(steps+1);
                Ribbon(last,next,.129f*a,.091f*a,ink.Rim,a);
                Ribbon(last,next,.064f*a,.035f*a,ink.Gleam,a);
                if (i%2 == 0)
                {
                    Stamp(next,.105f,ink.Line,a,Glint);
                    if (level > 1)
                    {
                        float sign = i%4 == 0 ? 1 : -1;
                        V plume = next+(side*(sign*.15f)-dir*.12f)*Cell;
                        Ribbon(next,plume,.056f,.088f,ink.Line,a,Plume,sign);
                    }
                }
                last=next;
                if (d <= 0) break;
            }
            V tail=p-dir*(.145f*Cell);
            Ribbon(tail,tail-dir*(.46f*Cell),.123f,.087f,Color.white,.98f,Flame,_seconds*2.2f);
            Stamp(tail,.258f,Orange,.47f);
            if (level > 1)
            {
                float lag = Min(u,level == 3 ? .39f : .26f);
                V past = Arc(u-lag);
                V bend = Arc(u-lag*.5f)-(p+past)*.5f;
                Meteor(p,past,bend,dir,u,level,ink);
            }

            // This is the only ground target. The fixed dashed line is always
            // the real damage radius, while the inner light counts down to impact.
            if (radius <= 0) return;
            GroundLight(ground,radius*.97f,Orange,.09f+.46f*u*u*u);
            _fx.Ring(ground,radius*Cell,.024f*Cell,Orange,2,true);
            GroundWave(ground,radius*Max(.094f,1-u)*1.16f,Hot,.91f);
            if (level > 1)
                GroundWave(ground,radius,ink.Rim,.94f,Seal,u*1.48f);
            if (level == 3)
                GroundWave(ground,radius*.68f,ink.Line,.69f,Seal,-u*2.24f);
            for (int mark=0; mark<4; ++mark)
            {
                float spin = u*1.48f + mark*PI*.5f;
                V corner = new V(Cos(spin),0,Sin(spin));
                V edge = ground+corner*(radius*Cell);
                Ribbon(edge,edge-corner*(.174f*Cell),.065f,.012f,ink.Gleam,.97f);
            }
        }

        void Burst(Feedback item, float age)
        {
            bool heavy = item.mode == AttackMode.Mortar;
            int level = item.grade;
            var ink = new ShotColors(level,Amber,Hot);
            float life = 1-age;
            float expansion = 1-life*life;
            float radius = item.radius/Cell;
            V point = item.origin;
            V core = point+_eye*((heavy ? .16f : .34f)*Cell);
            if (heavy)
            {
                GroundLight(point,radius*1.24f,Orange,life*.91f);
                GroundWave(point,radius*1.18f*expansion,Gold,life);
                // A swelling column, then a crown of descending incandescent chips.
                float lift = Sin(PI*Clamp01(age*1.6f));
                V plume = core + V.up*((.25f+lift*.92f)*Cell);
                Ribbon(core,plume,radius*.36f,radius*.59f,Color.white,lift,Flame,age*3);
                int pieces = 5+3*level;
                for (int i=0; i<pieces; ++i)
                {
                    float angle=i*2.4f;
                    V drift = new V(Cos(angle),0,Sin(angle))*radius*(.46f+Seed(i)*.49f);
                    float height = 1.52f+Seed(i+4)*1.48f;
                    V velocity = drift+V.up*((1-2*age)*height);
                    V chip = point+(drift*age+V.up*(height*age*life))*Cell;
                    Ribbon(chip,chip-velocity*(.083f*Cell),.057f,.017f,ink.Line,life);
                    Stamp(chip,.084f,ink.Gleam,life);
                }
            }
            else
            {
                // A short, camera-facing star on the marked enemy, never a ground blast.
                Stamp(core,.082f+.245f*expansion,ink.Line,life,Wave);
                for (int i=0; i<4+2*level; ++i)
                {
                    float angle = (i+.5f)*PI/(2+level)+age*.38f;
                    V ray = Spoke(angle);
                    V tip = core+ray*((.16f+.24f*expansion)*Cell);
                    Ribbon(core+ray*(.064f*Cell),tip,.065f,.031f,
                        i%2==0 ? ink.Line : ink.Rim,life,Plume,.55f);
                }
                if (level > 1) Stamp(core,.36f-.18f*age,ink.Gleam,life,Seal,-age*2.2f);
            }

            // Smoke sits behind a brief incandescent front and cools to scattered sparks.
            int count = heavy ? 7+level : 4;
            for (int i=0; i<count; ++i)
            {
                V dir = Spoke(i*2.4f)*(.68f+Seed(i)*.27f);
                V p = core+(dir*(.13f+age*.56f)+V.up*(age*.51f))*(radius*Cell);
                Stamp(p,radius*(.23f+.31f*age),Soot,Sin(age*PI)*.68f,Smoke,age*2+i);
                Ribbon(core,p+dir*(radius*.32f*Cell),radius*.18f,radius*.24f,Color.white,
                    Clamp01(1-age*1.7f),Flame,i+age*2);
            }
            Stamp(core,radius*(.79f+age*.33f),Orange,life*.73f);
            Stamp(core,radius*.48f,Hot,Clamp01(1-age*2.7f));
            Stamp(core,radius*.83f,Color.white,life*life,Glint);
            if (level > 1)
            {
                if (heavy) Crater(point,radius,age,level,ink);
                else SkyArrowImpact(core,age,level,ink);
            }
            Sparks(core,age,radius*(heavy ? 1.06f : .91f),heavy ? 12 : 6,ink.Line);
            if (level == 3 && age > .3f)
                Sparks(core,(age-.3f)/.7f,radius*.75f,heavy ? 9 : 5,Gold);
        }
    }
}
