Shader "Evergrove/Mote" {
 Properties { _MoteColor("Color",Color)=(1,1,1,1) }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
 Pass {
 Tags {"LightMode"="UniversalForward"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _MoteColor;
 CBUFFER_END
 struct A{float4 pos:POSITION;float2 uv:TEXCOORD0;};
 struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(A a){V o;o.pos=TransformObjectToHClip(a.pos.xyz);o.uv=a.uv;return o;}
 half4 frag(V i):SV_Target{half alpha=1-smoothstep(.10,.50,length(i.uv-.5));return half4(_MoteColor.rgb,_MoteColor.a*alpha);}
 ENDHLSL
 }
 }
}