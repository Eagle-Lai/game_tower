Shader "FT/BattleSurface"
{
    Properties
    {
        _MainTex ("Palette", 2D) = "white" {}
        _FinishMap ("Baked coat, lacquer, metal", 2D) = "gray" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Flash ("Impact", Range(0,1)) = 0
        _VertexTint ("Use Vertex Colors", Float) = 0
        _Unlit ("Unlit", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct app
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                half flash : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 paint : TEXCOORD3;
                float3 local : TEXCOORD4;
            };
            sampler2D _MainTex, _FinishMap;
            fixed _VertexTint, _Unlit;
            UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
            UNITY_DEFINE_INSTANCED_PROP(float, _Flash)
            UNITY_INSTANCING_BUFFER_END(Props)
            v2f vert(app v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.paint = v.color;
                o.local = v.vertex.xyz;
                o.color = UNITY_ACCESS_INSTANCED_PROP(Props, _Tint) * lerp(fixed4(1,1,1,1),v.color,_VertexTint);
                o.flash = UNITY_ACCESS_INSTANCED_PROP(Props, _Flash);
                return o;
            }
            // The tower artist supplies coverage in UV.y. The other battle meshes use
            // palette UVs and keep their original lighting and material assignments.
            half3 Enamel(half3 paint, half finish, half visibility, half3 n, half3 eye)
            {
                half3 sun = half3(-.48h,.79h,-.37h);
                half facing = saturate(dot(n,eye));
                half direct = dot(n,sun);
                half rim = 1-facing;
                half sky = saturate(n.y*.58h+.48h);
                half metal = smoothstep(.485h,.54h,finish)*(1-smoothstep(.605h,.685h,finish));
                half glass = smoothstep(.68h,.89h,finish);
                half smoothCoat = smoothstep(.17h,.40h,finish);
                half3 light = lerp(half3(.44,.37,.51),half3(.68,.75,.88),sky);
                light += smoothstep(-.42,.83,direct)*half3(.60,.49,.31);
                half3 color = paint * light;
                // Broad reflected sky above a dark horizon, with a narrow warm sun
                // reflection. The gold is tinted in the shadows, ivory at the edges.
                half3 r = reflect(-eye,n);
                half band = smoothstep(-.11,.11,r.y)-smoothstep(.23,.65,r.y);
                half strip = smoothstep(.83,.94,r.y + r.x*.19);
                half highlight = saturate(dot(n,normalize(sun+eye)));
                half h4 = highlight*highlight;
                h4 *= h4;
                half h8 = h4*h4;
                half h32 = h8*h8;
                h32 *= h32;
                half3 reflection = lerp(half3(.69,.89,1),half3(1,.83,.43),metal);
                color *= 1 + metal*(.28*band-.24*(1-smoothstep(-.22,.04,r.y)));
                color += reflection * smoothCoat * (.054*band + .078*strip + .064*h8);
                color += half3(1,.968,.84) * smoothCoat * (.46*h32 + .15*strip*metal);
                half border = rim*rim*rim;
                color += reflection * border * sky * (.28+.36*glass);
                color *= 1-.34*smoothstep(.87,.995,rim);
                half3 shadow = lerp(half3(.43,.37,.48),half3(1,1,1),visibility);
                color *= shadow;
                color = lerp(color, paint*1.06 + .18*h8 + border*.22, glass*.79);
                half3 over = max(0,color-.86);
                color -= over*over/(over+.145);
                #ifndef UNITY_COLORSPACE_GAMMA
                    color = GammaToLinearSpace(color);
                #endif
                return color;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                if (i.color.a < .99)
                    clip(i.color.a - frac(dot(floor(i.vertex.xy),float2(.25,.5))) - .1);
                if (_Unlit > .5) return fixed4(i.color.rgb,1);
                if (i.uv.x < -.5)
                {
                    half3 enamelColor = Enamel(i.paint.rgb, i.paint.a, i.uv.y, normalize(i.normal), UNITY_MATRIX_V[2].xyz);
                    return fixed4(lerp(enamelColor * i.color.rgb, 1, i.flash), 1);
                }
                // Legacy meshes have no paint. Unit RGB is baked pigment and occlusion.
                // Alpha identifies the finish independently of placement opacity.
                half painted = 1 - step(.97h,i.paint.a);
                half3 pigment = i.paint.rgb;
                half finish = painted*i.paint.a;
                half fur = 1-smoothstep(.06h,.14h,finish);
                half enamel = smoothstep(.22h,.49h,finish);
                half glow = smoothstep(.65h,.86h,finish);
                float3 p = i.local;
                float2 uv = float2(p.x+.73*p.y,p.z-.41*p.y);
                // Mips average the combed undercoat, lacquer and burnished brass at board scale.
                half3 finishMap = tex2D(_FinishMap, uv * 2.45).rgb - .5h;
                half grain = lerp(lerp(finishMap.g, finishMap.r, fur), finishMap.b, enamel);
                pigment *= 1 + grain * (.28h + .16h * fur) * (1-glow);
                #ifndef UNITY_COLORSPACE_GAMMA
                    pigment = GammaToLinearSpace(pigment);
                #endif
                pigment = lerp(tex2D(_MainTex, i.uv).rgb,pigment,painted);
                half3 n = normalize(i.normal);
                half3 view = UNITY_MATRIX_V[2].xyz;
                half3 sun = half3(-.48h,.81h,-.33h);
                half top = saturate(n.y*.5h+.5h);
                half diffuse = saturate(dot(n,sun)*.78h+.22h);
                half3 light = half3(.43h,.44h,.54h)+top*.17h+diffuse*half3(.55h,.51h,.44h);
                light = lerp(light,half3(.58h,.58h,.64h)+.14h*n.y+saturate(.31h+.72h*dot(sun,n))*half3(.64h,.59h,.48h),painted);
                half3 lit = pigment*lerp(light,half3(1.08h,1.05h,1.03h),glow);
                half rim = 1 - saturate(dot(n,view));
                half gloss = saturate(dot(n,normalize(sun+view)));
                gloss *= gloss;
                gloss *= gloss;
                gloss *= gloss;
                half shine = gloss*gloss*lerp(.037h,.43h,enamel)*(1-.8h*glow);
                half edge = rim*rim*rim*(.09h+.19h*enamel+.055h*fur*painted+.17h*glow)*top;
                lit += shine*half3(1,.95h,.77h) + edge*half3(.81h,.93h,1);
                // Roll off the brightest channels on white coats and gold, preserving detail.
                half3 excess = max(0,lit-.82h);
                lit -= excess*excess/(excess+.18h);
                half frost = saturate((i.color.b-1)*4);
                lit = lit*i.color.rgb + half3(.19h,.69h,.93h)*frost*(.12h+.57h*rim*rim);
                return fixed4(lerp(lit,1,i.flash),1);
            }
            ENDCG
        }
    }
}
