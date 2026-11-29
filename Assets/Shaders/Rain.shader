Shader "Evergrove/Rain" {
 Properties { _Tint("Rain tint",Color)=(.82,.9,.98,1) }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off ZTest LEqual Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _Tint;
 CBUFFER_END
 float4 _EvergroveWeather;
 struct A {float4 positionOS:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0;};
 struct V {float4 pos:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0;};
 V vert(A a){V o;o.pos=TransformObjectToHClip(a.positionOS.xyz);o.color=a.color;o.uv=a.uv;return o;}
 half4 frag(V i):SV_Target{
  // Feather both axes for tapered drops, avoiding hard rectangles.
  float2 q=abs(i.uv-.5)*2;
  half alpha=(1-smoothstep(.18,.96,q.x))*(1-smoothstep(.58,1,q.y));
  half daylight=lerp(.55,1,_EvergroveWeather.z);
  return half4(i.color.rgb*_Tint.rgb*(daylight+_EvergroveWeather.w*.3),alpha*i.color.a*_Tint.a);
 }
 ENDHLSL
 }
 }
}
