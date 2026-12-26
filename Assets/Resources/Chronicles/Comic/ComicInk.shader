Shader "Chronicles/ComicInk" {
 // One shader for the whole battle screen. _Dst picks paint (OneMinusSrcAlpha) or
 // glow (One); _Text takes only coverage from the texture, as a font atlas has no color.
 Properties {
  _MainTex ("Texture", 2D) = "white" {}
  [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination blend", Float) = 10
  _Text ("Font atlas", Float) = 0
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass {
   Blend SrcAlpha [_Dst]
   Cull Off ZWrite Off ZTest Always
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   half _Text;
   struct Data { float4 pos:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
   struct OutData { float4 pos:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
   OutData vert(Data v) {
    OutData o;
    o.pos=UnityObjectToClipPos(v.pos);
    o.color=v.color; o.uv=v.uv;
    #ifndef UNITY_COLORSPACE_GAMMA
    o.color.rgb=GammaToLinearSpace(o.color.rgb);
    #endif
    return o;
   }
   half4 frag(OutData i):SV_Target {
    half4 t=tex2D(_MainTex,i.uv);
    t.rgb=lerp(t.rgb,half3(1,1,1),_Text);
    return t*i.color;
   }
   ENDCG
  }
 }
}
