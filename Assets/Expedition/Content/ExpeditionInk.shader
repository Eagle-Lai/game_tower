Shader "Expedition/Ink" {
 Properties { _Color ("Color", Color) = (1,1,1,1) }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Pass {
 ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 fixed4 _Color;
 struct output { float4 pos:SV_POSITION; fixed4 col:COLOR; };
 output vert(appdata_full v){ output o; o.pos=UnityObjectToClipPos(v.vertex); o.col=_Color*v.color;return o; }
 fixed4 frag(output i):SV_Target {return i.col;}
 ENDCG
 }
 }
}