Shader "Evergrove/Mote" {
 Properties { _MoteColor("Color",Color)=(1,1,1,1) _BioGlow("Bioluminescent core",Float)=0 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma multi_compile_instancing
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #ifdef UNITY_INSTANCING_ENABLED
 UNITY_INSTANCING_BUFFER_START(Mote)
 UNITY_DEFINE_INSTANCED_PROP(half4,_MoteColor)
 UNITY_DEFINE_INSTANCED_PROP(half,_BioGlow)
 UNITY_INSTANCING_BUFFER_END(Mote)
 #else
 CBUFFER_START(UnityPerMaterial)
 half4 _MoteColor; half _BioGlow;
 CBUFFER_END
 #endif
 struct A{float4 pos:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 tint:COLOR0;half glow:TEXCOORD1;};
 V vert(A a){UNITY_SETUP_INSTANCE_ID(a);V o;o.tint=UNITY_ACCESS_INSTANCED_PROP(Mote,_MoteColor);o.glow=UNITY_ACCESS_INSTANCED_PROP(Mote,_BioGlow);o.pos=TransformObjectToHClip(a.pos.xyz);o.uv=a.uv;return o;}
 half4 frag(V i):SV_Target{
  half r=length(i.uv-.5);
  half alpha=1-smoothstep(.10,.50,r);
  if(i.glow>.5){
   half core=1-smoothstep(.035,.13,r);
   half halo=1-smoothstep(.08,.50,r);
   half3 col=lerp(i.tint.rgb,half3(.75,.96,1),core);
   return half4(col,i.tint.a*max(core,halo*halo*.30));
  }
  return half4(i.tint.rgb,i.tint.a*alpha);
 }
 ENDHLSL
 }
 }
}