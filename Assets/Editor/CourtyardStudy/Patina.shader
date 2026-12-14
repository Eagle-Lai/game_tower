Shader "Hidden/CourtyardStudy/Patina"
{
    Properties { _Coat ("Fur", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #include "UnityCG.cginc"
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings {
                float4 vertex : SV_POSITION;
                float3 local : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 paint : COLOR;
            };
            half _Coat;
            Varyings vert(appdata_full v) {
                Varyings o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.local = v.vertex.xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.paint = v.color;
                return o;
            }
            float hash(float3 p) {
                p = frac(p*.1031);
                p += dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float grain(float3 p) {
                float3 k=floor(p);
                float3 u=frac(p);
                u=u*u*(3-2*u);
                float4 s=float4(0,1,0,1);
                float a=lerp(lerp(hash(k),hash(k+s.yxx),u.x),
                             lerp(hash(k+s.xyx),hash(k+s.yyx),u.x),u.y);
                k.z+=1;
                float b=lerp(lerp(hash(k),hash(k+s.yxx),u.x),
                             lerp(hash(k+s.xyx),hash(k+s.yyx),u.x),u.y);
                return lerp(a,b,u.z)-.5;
            }
            fixed4 frag(Varyings i) : SV_Target {
                half3 n=normalize(i.normal);
                half3 v=UNITY_MATRIX_V[2].xyz;
                half3 l=half3(-.48,.81,-.33);
                half3 pigment=i.paint.rgb;
                half finish=i.paint.a;
                half metal=smoothstep(.22,.49,finish);
                half glow=smoothstep(.61,.85,finish);
                half fur=(1-smoothstep(.06,.14,finish))*_Coat;
                float3 p=i.local;
                float wear=grain(p*18);
                float3 brush=p+float3(0,p.z*(-.27),0);
                float3 fine=lerp(p*92,brush*float3(167,176,25),fur);
                float strength=1-smoothstep(.7,2.1,length(fwidth(fine)));
                float stroke=grain(fine+wear*.64)*strength;
                float mark=wear*.125+stroke*(.17+.24*fur);
                pigment*=1+mark*(1-glow);
                pigment=lerp(pigment,half3(.24,.41,.35),metal*smoothstep(.26,.55,wear)*.58);
                half3 light=half3(.48,.49,.56)+.14*n.y+saturate(.31+.72*dot(l,n))*half3(.64,.59,.48);
                half rim=1-saturate(dot(n,v));
                half highlight=saturate(dot(n,normalize(l+v)));
                half shine=pow(highlight,22)*(.039+.38*metal);
                half3 c=pigment*light + shine*half3(1,.92,.72);
                c+=rim*rim*rim*(.10+.17*metal+.1*fur)*saturate(.55+.55*n.y)*half3(.85,.91,1);
                c=lerp(c,pigment*1.07,glow);
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                return fixed4(c,1);
            }
            ENDCG
        }
    }
}
