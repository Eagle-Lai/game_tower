Shader "FT/GardenPaint"
{
    Properties
    {
        _MainTex ("Canopies", 2D) = "white" {}
        _Foliage ("Textured crown", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Vertex
            {
                float4 vertex : POSITION;
                half3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 color : COLOR;
            };
            sampler2D _MainTex;
            half _Foliage;
            Output vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Output o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                half3 n = UnityObjectToWorldNormal(v.normal);
                half sun = saturate(dot(n,half3(-.48,.81,-.33)));
                half facing = smoothstep(-.30,.72,n.y);
                half3 light = half3(.61,.61,.675) + sun * half3(.52,.49,.42) + .05*facing;
                half3 pigment = v.color.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                pigment = GammaToLinearSpace(pigment);
                #endif
                float3 anchor = unity_ObjectToWorld._m03_m13_m23;
                half variation = frac(dot(anchor.xz,float2(.725,.358)));
                half3 leafLight = half3(.70,.72,.67) + sun*.15 + .071*facing
                                + variation * half3(.12,.047,.034);
                o.color = pigment * lerp(light,leafLight,_Foliage);
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                half4 texel = tex2D(_MainTex,i.uv);
                clip(texel.a-.47);
                return fixed4(texel.rgb*i.color,1);
            }
            ENDCG
        }
    }
}
