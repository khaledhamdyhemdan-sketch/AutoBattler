Shader "Chronicles/LoomGlow" {
 SubShader {
  Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
  Pass {
   Blend SrcAlpha One
   Cull Off ZWrite Off ZTest LEqual
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Data { float4 pos:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
   struct OutData { float4 pos:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
   OutData vert(Data v) {
    OutData o;
    o.pos=UnityObjectToClipPos(v.pos);
    o.color=v.color; o.uv=v.uv;
    return o;
   }
   half4 frag(OutData i):SV_Target {
    half d=abs(i.uv.x*2-1);
    half core=1-smoothstep(0.0,0.19,d);
    half haze=(1-d)*(1-d);
    return half4(lerp(i.color.rgb,half3(1,1,1),core*.55),i.color.a*(.65*core+.55*haze));
   }
   ENDCG
  }
 }
}
