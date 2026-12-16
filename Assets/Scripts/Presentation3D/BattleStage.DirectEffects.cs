using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace FTProject
{
    public sealed partial class BattleStage
    {
        void RotaryFlash(Feedback item, float age)
        {
            if (item.grade > 1) { RotaryVolley(item,age); return; }
            int level = item.grade;
            var ink = new ShotColors(level, Amber, Hot);
            V end = item.end + _eye*(.32f*Cell);
            V start = item.origin;
            float phase = age*1.40f;
            if (phase < 1)
            {
                V axis = (end-start).normalized;
                float flash = Clamp01(1-phase*2.05f);
                Color tone = ink.Rim;
                Stamp(start,.36f,tone,flash*.83f);
                Stamp(start,.266f,Hot,flash,Glint);
                Ribbon(start,start+axis*(Cell*(.26f+.23f*flash)),.11f,.154f,Color.white,
                    flash,Flame,phase*3);
                Pinions(start,axis,level,.29f+.093f*flash,.38f,ink,flash);
                // Short double glints suggest the spin even at high playback speed.
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    V wisp = start + Spoke(phase*7.9f+sign*PI*.5f)*(.104f*Cell);
                    Ribbon(wisp,wisp+axis*(.198f*Cell),.059f,.008f,ink.Gleam,flash);
                }

                V Trace(float u) => V.Lerp(start,end,u);
                float travel = phase*1.95f;
                V head = Trace(Clamp01(travel));
                V tail = Trace(Clamp01(travel-.56f));
                float shine = Clamp01(1.57f-travel);
                Ribbon(tail,head,.026f,.105f,tone,shine);
                Ribbon(tail,head,.011f,.046f,ink.Gleam,shine);
                Stamp(head,.107f,Hot,shine,Glint);
                if (travel > .21f)
                {
                    V echo = Trace(Clamp01(travel-.24f));
                    Ribbon(Trace(Clamp01(travel-.82f)),echo,.019f,.062f,Ice,shine*.98f);
                    Stamp(echo,.061f,Color.white,shine);
                }
            }

            float impact = (age-.35f)/.65f;
            if (impact < 0) return;
            float pulse = 1-impact;
            Stamp(end,.31f,ink.Line,pulse*.71f);
            Stamp(end,.33f,ink.Gleam,pulse,Glint);
            Sparks(end,impact,.35f,6+level,ink.Line);
        }

        void RotaryVolley(Feedback item,float age)
        {
            bool imperial = item.grade == 3;
            var ink = new ShotColors(item.grade,Amber,Hot);
            V end = item.end + _eye*(.34f*Cell);
            V axis = end-item.origin;
            V side = Across(axis);
            V ahead = V.Cross(side,_eye);
            float reach = Clamp(V.ProjectOnPlane(axis,_eye).magnitude/Cell,.6f,1.55f);
            float opening = SmoothStep(0,1,Clamp01(age*5));
            float fade = Clamp01((1-age)*3.6f);
            float fan = (.58f+.42f*opening)*Min(1,reach)*fade;
            int count = imperial ? 5 : 2;
            // The second grade crosses two silver-purple lanes, the third opens
            // a peacock fan from the three spinning sockets, closing on one hit.
            for (int i=0;i<count;++i)
            {
                float lane = 2f*i/(count-1)-1;
                V from = imperial ? (i<2 ? item.second : i==2 ? item.origin : item.third)
                                  : (i==0 ? item.origin : item.second);
                V bend = side*(lane*fan*(imperial ? .59f : .32f)*Cell);
                Color hue = i%2==0 ? ink.Rim : ink.Line;
                float flicker = .63f+.37f*Cos(35*age+i*2.8f);
                if (!imperial || i%2 == 0)
                {
                    Stamp(from,.32f,hue,flicker*fade);
                    Stamp(from,.24f,ink.Gleam,flicker*fade,Glint);
                    Ribbon(from,from+ahead*(.37f*Cell),.12f,.157f,Color.white,fade*flicker,Flame,4*age+i);
                }
                float lag = imperial ? Abs(lane)*.095f : i*.089f;
                float run = Clamp01((age-lag)*3.6f);
                if (run <= 0) continue;
                V cross = V.Lerp((item.origin+item.second)*.5f,end,.5f);
                V Trace(float u)
                {
                    if (imperial) return BowPoint(from,end,bend,u);
                    return u<.5f ? BowPoint(from,cross,bend*.71f,2*u)
                                 : BowPoint(cross,end,-bend*.71f,2*u-1);
                }
                if (imperial)
                    Band(from,Trace(run),bend*(run*run),.047f,.034f,hue,fade*.84f,age*4+i*.34f,Silk,5);
                else
                {
                    float part = Min(1,run*2);
                    Band(from,Trace(part*.5f),bend*(.71f*part*part),.061f,.046f,hue,fade,age*4,Silk,5);
                    part = Max(0,run*2-1);
                    if (part > 0)
                        Band(cross,Trace(run),-bend*(.71f*part*part),.046f,.054f,hue,fade,age*4,Silk,5);
                }
                // White-hot tips move in distinct salvos down the same paths.
                int beats = imperial ? 3 : 2;
                for (int beat=0;beat<beats;++beat)
                {
                    float u = (age-lag-beat*.205f)*3.6f;
                    if (u <= 0 || u >= 1.28f) continue;
                    V nose = Trace(Min(1,u));
                    V tail = Trace(Clamp01(u-.31f));
                    float a = fade*Clamp01((1.28f-u)*4);
                    Ribbon(tail,nose,.048f,.102f,hue,a,imperial ? Feather : Plume,lane);
                    Stamp(nose,.085f,ink.Gleam,a);
                    if (!_crowded) Stamp(nose,.126f,Hot,a,Glint);
                }
                if (imperial)
                {
                    V plume = from + (ahead*.29f+side*lane*.53f)*(Cell*fan);
                    Ribbon(from,plume,.099f,.116f,ink.Rim,fade,Feather,lane);
                }
            }
            float hit = Clamp01((age-.25f)/.75f);
            if (hit <= 0) return;
            float flash = Sin(PI*hit)*(.71f+.29f*Cos(hit*PI*6));
            Stamp(end,.31f,ink.Line,flash);
            Stamp(end,.39f,ink.Gleam,flash,Glint);
            for (int sign=-1;sign<=1;sign+=2)
            {
                V slash = (side*sign+ahead*.83f)*Cell;
                Ribbon(end-.24f*slash,end+.24f*slash,.089f,.047f,ink.Line,flash,Silk,hit*3);
            }
            Sparks(end,hit,.43f,imperial ? 11 : 7,ink.Line);
        }

        void Thunderbolt(Feedback item, float age)
        {
            if (item.grade > 1) { CrownLightning(item,age); return; }
            V origin = item.origin + _eye*(.17f*Cell);
            V end = item.end + _eye*(.326f*Cell);
            V axis = end-origin;
            V side = Across(axis);
            int level = item.grade;
            var ink = new ShotColors(level, Violet, Ice);
            // A sharp initial discharge, then a travelling knot and a dim return
            // stroke. The cyan-white centre remains visible in all three palettes.
            float wave = Clamp01(age*1.85f);
            float echo = Clamp01(1-Abs(age-.57f)*5.7f);
            float pulse = Clamp01(1-age*1.29f + echo*.41f);
            float seed = Floor(age*6)*9.72f;
            int steps = Clamp(CeilToInt(axis.magnitude/(.152f*Cell)),6,22);
            V last = origin;
            for (int i = 1; i <= steps; ++i)
            {
                float u = (float)i/steps;
                V next = V.Lerp(origin,end,u);
                if (i < steps)
                {
                    next += side*((Seed(i+seed)-.5f)*.336f*Cell);
                    next += _up*((Seed(i+seed+8)-.5f)*.118f*Cell);
                }
                float spark = Clamp01(1-Abs(u-wave)*5);
                V ext = (next-last)*.14f;
                Ribbon(last-ext,next+ext,.191f,.162f,ink.Rim,pulse);
                Ribbon(last-ext,next+ext,.084f,.076f,Ice,pulse);
                Ribbon(last-ext,next+ext,.035f+.027f*spark,.034f,Color.white,Sqrt(pulse));
                if (i < steps && (i%3 == 0 || spark > .6f))
                    Stamp(next,.069f+.089f*spark,ink.Gleam,pulse,Glint);
                last = next;
            }

            V knot = V.Lerp(origin,end,wave);
            Stamp(knot,.32f,Ice,pulse*.71f);
            Stamp(knot,.21f,Color.white,pulse,Glint);
            Stamp(origin,.46f,Violet,pulse*.91f);
            Stamp(origin,.38f,Color.white,pulse,Glint);
            Stamp(origin,.19f+.24f*age,ink.Line,pulse,Wave,age*2.3f);
            float after = 1-age;
            Stamp(end,.48f,Violet,after*.9f);
            Stamp(end,.39f,Ice,after,Glint);
            Stamp(end,.12f+.26f*age,ink.Line,after,Wave);
            Sparks(end,age,.385f,6,Ice);
            if (age > .53f) Sparks(end,(age-.53f)/.47f,.29f,3+level,ink.Line);
        }

        // A jagged arc with pinned endpoints. Spread is lost at the tips so
        // all branches, including the overhead flash, meet at the same enemy.
        void Fork(V a,V b,V bend,float seed,float width,Color tint,float power)
        {
            if (power <= .001f) return;
            V side = Across(b-a);
            V last = a;
            int count = _crowded ? 7 : 12;
            for (int i=1;i<=count;++i)
            {
                float u = (float)i/count;
                V p = BowPoint(a,b,bend,u);
                if (i<count)
                {
                    p += side*((Seed(seed+i)-.5f)*.23f*Cell);
                    p += _up*((Seed(seed+i*3)-.5f)*.089f*Cell);
                }
                V extra = (p-last)*.14f;
                Ribbon(last-extra,p+extra,width,width*.86f,tint,power,Silk,u);
                Ribbon(last-extra,p+extra,width*.44f,width*.34f,Ice,power);
                if (i%3==1) Stamp(p,width*1.53f,Ice,power,Glint);
                last = p;
            }
        }

        void CrownLightning(Feedback item,float age)
        {
            bool imperial = item.grade == 3;
            var ink = new ShotColors(item.grade,Violet,Ice);
            V source = item.origin+_eye*(.21f*Cell);
            V end = item.end+_eye*(.36f*Cell);
            V side = Across(end-source);
            float seed = Floor(age*(imperial ? 12 : 8))*11.1f;
            float surge = Clamp01(1-age*1.22f+.39f*Sin(PI*age*3)*Sin(PI*age*3));
            float fade = Clamp01((1-age)*3);
            Stamp(source,.52f,Violet,surge*.63f);
            Stamp(source,.39f,Ice,surge,Glint);
            // Split at the crystal, leaving a large dark opening between arcs.
            for (int sign=-1;sign<=1;sign+=2)
            {
                float reach = (.32f+.12f*Sin(age*PI*2.3f))*(imperial ? .64f : 1);
                V root = source+side*(sign*.201f*Cell);
                V bend = side*(sign*reach*Cell);
                Stamp(root,.113f,ink.Gleam,surge,Bead);
                Ribbon(source,root,.083f,.062f,Ice,surge);
                Fork(root,end,bend,seed+sign*5,.083f,imperial ? Gold : Violet,surge);
                float u = Fraction(age*2.56f);
                V knot = BowPoint(root,end,bend,u);
                Stamp(knot,.175f,ink.Line,surge);
                Stamp(knot,.151f,Color.white,surge,Glint);
            }
            if (imperial)
            {
                Stamp(source,.54f,Gold,fade,Seal,age*4);
                for (int i=0;i<8;++i)
                {
                    V ray = Spoke(age*4+i*PI*.25f);
                    V tip = source+ray*((.57f+.061f*Sin(age*11))*Cell);
                    Ribbon(source+ray*(.28f*Cell),tip,.075f,.109f,ink.Rim,surge,Feather,.68f);
                }
                Fork(source,end,V.zero,seed+32,.113f,Ice,surge);
                float fall = Clamp01((age-.18f)/.22f);
                float column = Clamp01((.92f-age)*3.1f);
                if (fall > 0 && column > 0)
                {
                    V sky = end+(_up*1.72f+_right*.16f)*Cell;
                    V tip = V.Lerp(sky,end,fall);
                    float pulse = .72f+.26f*Cos(age*PI*9);
                    Ribbon(sky,tip,.036f,.27f,ink.Rim,column*.86f);
                    Fork(sky,tip,-_right*(.14f*Cell),seed+49,.151f,Gold,column);
                    Fork(sky,tip,_right*(.13f*Cell),seed+15,.063f,Ice,column);
                    Ribbon(sky,tip,.037f,.073f,Color.white,pulse*column);
                    Stamp(tip,.39f,ink.Gleam,column,Glint);
                    if (fall >= 1)
                    {
                        float sink = (age-.4f)/.52f;
                        Stamp(end+_up*((1-sink)*.77f*Cell),.31f,Gold,column,Seal,-age*4);
                    }
                }
            }
            else
            {
                // A paired return flash zips back from the endpoint.
                float u = Clamp01((age-.42f)*2.2f);
                Stamp(V.Lerp(end,source,u),.28f,Ice,Sin(u*PI),Glint);
                Stamp(source,.36f+.087f*Sin(age*11),ink.Line,fade,Seal,-age*3);
            }
            Stamp(end,.39f,Violet,fade*.81f);
            Stamp(end,.41f,Ice,fade,Glint);
            Stamp(end,.36f-.17f*age,ink.Line,fade,Seal,age*4);
            Sparks(end,age,.42f,6,Ice);
            if (age>.41f) Sparks(end,(age-.41f)/.59f,.48f,imperial ? 10 : 6,ink.Line);
        }

        void GlueSplash(Feedback item, float age)
        {
            if (item.grade > 1) { LotusGlue(item,age); return; }
            V end = item.end + _eye*(.31f*Cell);
            const float land = .49f;
            if (age < land)
            {
                float u = age/land;
                V axis = end-item.origin;
                V side = Across(axis);
                V Path(float d) => V.Lerp(item.origin,end,d) + V.up*(1.12f*Cell*d*(1-d));
                V drop = Path(u);
                V tangent = axis + V.up*(1.12f*Cell*(1-2*u));
                Solid(_drop,drop,tangent,1.28f);
                Stamp(item.origin,.24f,Lime,1-u);
                Stamp(drop,.21f,Lime,.39f);
                Stamp(drop+(_eye*.13f+_up*.046f-_right*.037f)*Cell,.088f,Hot,.96f,Glint);

                // A beaded, stretching thread with a narrow wet highlight.
                V previous = drop;
                for (int j = 1; j <= 5; ++j)
                {
                    float d = Max(0,u-j*.106f);
                    V bead = Path(d);
                    float width = .079f-j*.01f;
                    Ribbon(previous,bead,width,width*.67f,Green,.97f);
                    V glint = _up*(width*Cell*.41f);
                    Ribbon(previous+glint,bead+glint,width*.35f,width*.25f,Hot,.89f);
                    Stamp(bead,.099f-j*.012f,Lime,.97f,Bead);
                    if (d == 0) break;
                    previous = bead;
                }
                float phi = u*7.6f;
                V offset = side*Cos(phi)+_up*(.52f*Sin(phi));
                V bud = drop + offset*(.174f*Cell*Sin(PI*u));
                Ribbon(drop,bud,.07f,.018f,Green,.82f);
                Stamp(bud,.064f,Lime,Sin(PI*u),Bead);
                return;
            }

            float splash = (age-land)/(1-land);
            float open = 1-(1-splash)*(1-splash);
            Stamp(end,.34f,Lime,.51f*(1-splash));
            for (int i=0; i<7; ++i)
            {
                V ray = Spoke(i*2.4f);
                V arc = ray*(.32f*open) + _up*((.143f-.31f*splash)*splash);
                V bead = end+arc*Cell;
                Ribbon(end+arc*(splash*Cell),bead,.042f,.023f,Green,1-splash);
                Stamp(bead,.091f-.05f*splash,Lime,1-splash,Bead);
            }
            Stamp(end,.138f-.074f*splash,Green,1-splash,Bead);
        }

        void LotusGlue(Feedback item,float age)
        {
            bool imperial = item.grade == 3;
            var ink = new ShotColors(item.grade,Green,Lime);
            V end = item.end+_eye*(.36f*Cell);
            // Contact stays at 110 ms. Only the blossom and bubble linger longer.
            float flight = age*item.duration/.11f;
            if (flight < 1)
            {
                V bend = V.up*(Cell*(imperial ? .422f : .304f));
                V drop = BowPoint(item.origin,end,bend,flight);
                V aim = end-item.origin+bend*(4-8*flight);
                V side = Across(aim);
                float open = Sin(PI*flight);
                Solid(_drop,drop,aim,imperial ? 1.88f : 1.57f);
                Stamp(item.origin,.29f,Lime,1-flight);
                Band(item.origin,drop,bend*(flight*flight),.029f,.099f,Green,.94f,flight);
                for (int sign=-1;sign<=1;sign+=2)
                {
                    V bow = bend*(flight*flight)+side*(sign*(.09f+.118f*open)*Cell);
                    Band(item.origin,drop,bow,.019f,.051f,ink.Rim,.89f,flight*2,Silk,5);
                    V pearl = BowPoint(item.origin,drop,bow,.58f);
                    Stamp(pearl,.083f,ink.Line,.95f,Bead);
                }
                Stamp(drop,.221f,Lime,.98f,Bubble);
                if (imperial)
                    for (int i=0;i<3;++i)
                    {
                        V bud = drop+Spoke(i*PI*2/3+flight*4)*(.234f*open*Cell);
                        Stamp(bud,.092f,Gold,open,Bead);
                    }
                return;
            }

            // The effect is attached to the live hit anchor, never the ground.
            float u = Clamp01((age*item.duration-.11f)/(item.duration-.11f));
            float openPetals = 1-(1-u)*(1-u)*(1-u);
            float fade = Clamp01((1-u)*4);
            float pulse = Sin(PI*u);
            V basePoint = imperial ? end-_up*(.163f*Cell) : end;
            int petals = imperial ? 9 : 5;
            for (int i=0;i<petals;++i)
            {
                float angle = i*2*PI/petals+.77f*openPetals;
                V axis = Spoke(angle);
                V tip = imperial ? basePoint+(_right*(Cos(angle)*.526f)+_up*(Sin(angle)*.198f+.063f))*(Cell*openPetals)
                                 : end+axis*(.457f*Cell*openPetals);
                V stem = V.Lerp(basePoint,tip,.23f);
                Ribbon(stem,tip,.093f,.151f,ink.Rim,fade,Petal,angle);
                Stamp(tip,.062f,i%2==0 ? ink.Line : Lime,fade,Bead);
                if (imperial && i%2==0)
                    Ribbon(basePoint,V.Lerp(basePoint,tip,.8f),.061f,.097f,Gold,fade,Petal,-angle);
            }
            float radius = imperial ? .393f+.045f*pulse : .215f+.046f*pulse;
            Stamp(end,radius,Green,.97f*fade,Bubble);
            if (imperial)
            {
                for (int i=0;i<3;++i)
                {
                    V jewel = end + Spoke(i*2*PI/3+u*3.7f)*(radius*Cell*.94f);
                    Stamp(jewel,.086f,ink.Line,fade,Bead);
                    Stamp(jewel,.134f,ink.Gleam,fade,Glint);
                }
            }
            for (int i=0;i<6;++i)
            {
                V tip = end+(Spoke(i*2.4f)*.40f+_up*(.31f-.56f*u))*(Cell*openPetals);
                V strand = V.Lerp(end,tip,openPetals);
                Ribbon(strand,tip,.05f,.027f,Green,fade);
                Stamp(tip,.101f-.054f*u,Lime,fade,Bead);
            }
        }
    }
}
