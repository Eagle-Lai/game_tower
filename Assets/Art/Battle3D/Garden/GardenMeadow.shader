Shader "FT/GardenMeadow"
{
    Properties
    {
        _MainTex ("Hand painted turf", 2D) = "white" {}
        _Board ("Half extents and mesh span in cells", Vector) = (6.5,3.5,64,64)
        _StartGate ("Start (xz) and outward normal", Vector) = (-6,0,-1,0)
        _EndGate ("End (xz) and outward normal", Vector) = (6,0,1,0)
        _NorthGate ("Paifang threshold X", Float) = -2.5
        _Grid ("Placement guide", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Board, _StartGate, _EndGate;
            float _NorthGate;
            half _Grid;
            struct Varyings { float4 vertex : SV_POSITION; float2 cell : TEXCOORD0; };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(input.vertex);
                o.cell = (input.texcoord.xy - .5) * _Board.zw;
                return o;
            }

            // An interior endpoint has no outward normal and wears a small round patch.
            float gate(float2 p, float4 g)
            {
                float2 d = p - g.xy;
                float along = dot(d,g.zw);
                float across = abs(dot(d,float2(-g.w,g.z)));
                float trail = .49 + clamp(along,-.84,2.) * .32
                    - length(float2(across,min(0.,along+.64)*.46));
                return max(.51 - length(d), lerp(-2.,trail,dot(g.zw,g.zw)));
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float2 p = i.cell, ext = _Board.xy;
                float2 uv = (p + float2(.1,.57)) / (2 * ext + float2(.89,3.26)) + .5;
                // Mirrored coordinates retain a natural lawn beyond the wall at maximum zoom out.
                half3 s = tex2Dbias(_MainTex,float4(1-abs(frac(uv*.5)*2-1),0,-.42)).rgb;
                half grain = tex2D(_MainTex,abs(frac(p*.096)*2-1)).g - .81;
                half3 lawn = s * half3(.947,.942,.922);
                lawn = lerp(dot(lawn,half3(.29,.57,.14)).xxx,lawn,.80);
                float2 edge = abs(p) - ext;
                float boundary = max(p.x-ext.x-.49,p.y-ext.y-.77);
                float2 wave = p * float2(2.15,3.7);
                float roughness = (.074*sin(wave.x+wave.y) + .034*cos(wave.y*1.6-wave.x*1.96))
                    + (s.g-.78)*.51 + grain*.78;
                float approach = max(gate(p,_StartGate),gate(p,_EndGate));
                // Ochre wall path kept outside the last buildable cells.
                float threshold = .58 - length(float2(p.x-_NorthGate,p.y-ext.y-.93));
                float lane = max(min(boundary, .92-boundary),threshold);
                float soil = max(approach, lane) + roughness;
                float clearing = max(edge.x,edge.y);
                half3 deep = half3(.53,.68,.57);
                lawn *= lerp(half3(1,1,1),deep,smoothstep(-.19,3.25,clearing+roughness));
                half3 earth = half3(.892,.692,.475) + grain*.42 + (s.g-.8)*.21;
                float2 d = p - (dot(p-_StartGate.xy,p-_StartGate.xy) < dot(p-_EndGate.xy,p-_EndGate.xy)
                    ? _StartGate.xy : _EndGate.xy);
                half ripple = .023*cos(20*length((d-float2(.87,-.21))*float2(.91,1.23))+grain*7);
                earth += ripple;
                half3 result = lerp(lawn,earth,smoothstep(-.025,.087,soil));
                result *= 1 - .16 * (1-smoothstep(.01,.17,abs(soil-.030)));
                result *= 1 - .10 * smoothstep(.49,1.38,clearing);
                // Reveal build boundaries only during placement.
                float2 cell = p + ext;
                float2 distance = abs(frac(cell+.5)-.5) / max(fwidth(cell),.0001);
                half grid = 1 - smoothstep(.25,1.12,min(distance.x,distance.y));
                half junction = 1 - smoothstep(1.0,2.6,length(distance));
                half inside = 1 - smoothstep(.01,.04,clearing);
                result = lerp(result,half3(.205,.325,.189),_Grid*inside*(.38*grid+.4*junction));
                return fixed4(result,1);
            }
            ENDCG
        }
    }
}
