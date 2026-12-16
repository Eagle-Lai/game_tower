using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

namespace FTProject
{
    public sealed partial class BattleStage
    {
        // CourtVfx profiles for the two upgraded grades only. Saturated outer
        // edges separate neighbouring strands on bright grass and on top of fire.
        const float Silk = 11, Feather = 12, Bubble = 13, FireStream = 14, Amethyst = 15;

        // 'bend' is the displacement at the midpoint, in world units.
        static V BowPoint(V start, V end, V bend, float u) =>
            V.LerpUnclamped(start,end,u) + bend*(4*u*(1-u));

        // Adjacent quads share the exact same cross section and UV at the join.
        // The highlight or turbulent flame can travel along a complete curved path.
        void Band(V start,V end,V bend,float baseWidth,float tipWidth,
            Color tint,float opacity,float phase,float profile = Silk,int steps = 7)
        {
            if (_particles == null || opacity <= .001f) return;
            if (_crowded) steps = Max(3,steps-3);
            V chord = end-start;
            V last = start;
            V edge = Across(chord+4*bend)*(baseWidth*Cell);
            float v = 0;
            var color = Opacity(tint,opacity);
            for (int i=1;i<=steps;++i)
            {
                float u = (float)i/steps;
                V next = BowPoint(start,end,bend,u);
                V right = Across(chord+bend*(4-8*u))*(Lerp(baseWidth,tipWidth,u)*Cell);
                if (V.Dot(right,edge)<0) right = -right;
                _particles.Particle(last-edge,last+edge,next+right,next-right,color,profile,phase,v,u);
                last = next;
                edge = right;
                v = u;
            }
        }

        // Paired wings hinged on the moving body, not on the world axes.
        void PhoenixWings(V center,V forward,float span,float flap,float strength,ShotColors ink)
        {
            V wing = Across(forward);
            V along = V.Cross(wing,_eye);
            int count = _crowded ? 4 : 6;
            for (int sign=-1;sign<=1;sign+=2)
            {
                V side = wing*sign;
                V wrist = center + (side*.39f+along*(.19f+.11f*flap))*(span*Cell);
                Band(center,wrist,along*(.048f*Cell),.092f,.061f,ink.Line,strength,flap,Silk,3);
                for (int i=count-1;i>=0;--i)
                {
                    float u = (float)i/(count-1);
                    V basePoint = V.Lerp(center,wrist,.83f-.69f*u);
                    V sweep = side*(1-.64f*u) + along*(.12f-.91f*u+flap*(.18f-.11f*u));
                    V tip = center+sweep*(span*Cell);
                    Ribbon(basePoint,tip,.14f*span,.128f*span, i%2==0 ? ink.Rim : Orange,
                        strength,Feather,sign);
                    if (i==0) Stamp(tip,.12f,ink.Gleam,strength,Glint);
                }
            }
        }
    }
}
