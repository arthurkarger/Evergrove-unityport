Shader "Evergrove/Water" {
 Properties { _Deep("Deep",Color)=(.08,.32,.39,1) _Shallow("Shallow",Color)=(.17,.55,.57,1) }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1"}
 Pass {
 Name "Water" Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _Deep;half4 _Shallow;
 CBUFFER_END
 struct A {float4 pos:POSITION;}; struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
 V vert(A a){V o;o.world=TransformObjectToWorld(a.pos.xyz);o.pos=TransformWorldToHClip(o.world);return o;}
 half4 frag(V i):SV_Target{
  float2 p=i.world.xz;float t=_Time.y;
  float waves=sin(p.x*1.55+p.y*.87+t*.8)*.5+sin(p.y*2.1-p.x*.61-t*.63)*.5;
  float ripple=sin(p.x*4.5+p.y*2.6+sin(p.y*1.6+t*.4)*1.2+t*.8);
  half3 c=lerp(_Deep.rgb,_Shallow.rgb,.52+waves*.2);
  c+=half3(.20,.24,.23)*smoothstep(.88,.995,ripple)*.32;
  return half4(c,1);
 }
 ENDHLSL
 }
 }
}
