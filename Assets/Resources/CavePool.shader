Shader "Evergrove/CavePool" {
 Properties {
  _RippleTex("Baked ripple texture",2D)="gray"{}
  _Shallow("Shallow water",Color)=(0.19,0.48,0.51,1)
  _Deep("Deep water",Color)=(0.035,0.15,0.23,1)
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   Name "CaveWater"
   Tags {"LightMode"="UniversalForward"}
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Back
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 2.0
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_RippleTex); SAMPLER(sampler_RippleTex);
   CBUFFER_START(UnityPerMaterial)
   half4 _Shallow; half4 _Deep;
   CBUFFER_END
   struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
   struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 ws:TEXCOORD1; half fog:TEXCOORD2; };
   Varyings vert(Attributes v) {
    Varyings o; o.ws=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.ws);o.uv=v.uv;
    o.fog=ComputeFogFactor(o.positionCS.z);return o;
   }
   half4 frag(Varyings i):SV_Target {
    float2 coord=i.ws.xz*.22;
    half a=SAMPLE_TEXTURE2D(_RippleTex,sampler_RippleTex,coord+_Time.y*float2(.024,.012)).r;
    half b=SAMPLE_TEXTURE2D(_RippleTex,sampler_RippleTex,coord*.71+_Time.y*float2(-.017,.022)).r;
    half depth=saturate((1-length(i.uv*2-1))*2.0);
    half wave=(a+b)*.5;
    half3 view=normalize(GetWorldSpaceNormalizeViewDir(i.ws));
    half fresnel=1-saturate(view.y);fresnel*=fresnel;
    half3 color=lerp(_Shallow.rgb,_Deep.rgb,depth);
    color+=half3(.13,.24,.30)*fresnel+half3(.10,.22,.24)*smoothstep(.67,.9,wave);
    color*=.89+wave*.22;
    half edge=saturate(depth*5);
    return half4(MixFog(color,i.fog),edge*lerp(.53,.85,depth));
   }
   ENDHLSL
  }
 }
 FallBack Off
}
