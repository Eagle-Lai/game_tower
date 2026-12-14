Shader "FT/GardenShade"
{
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Shadow { float4 vertex : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Shadow vert(appdata_full v)
            {
                Shadow o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.texcoord.xy;
                return o;
            }
            fixed4 frag(Shadow i) : SV_Target
            {
                half r2 = dot(i.uv,i.uv);
                return fixed4(i.color.rgb,i.color.a*(1 - smoothstep(.29,1,r2)));
            }
            ENDCG
        }
    }
}
