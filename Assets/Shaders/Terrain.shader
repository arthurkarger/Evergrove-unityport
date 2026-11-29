Shader "Evergrove/Terrain" {
 Properties { _GrassTex("Grass",2D)="white" {} }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Name "TerrainForward" Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;};
 struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;half4 color:COLOR;};
 V vert(A a){V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.pos=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);o.color=a.color;return o;}
 half4 frag(V i):SV_Target{
  half3 n=normalize(i.normal);Light l=GetMainLight(TransformWorldToShadowCoord(i.world));
  half grain=SAMPLE_TEXTURE2D(_GrassTex,sampler_GrassTex,i.world.xz*.36).g;
  half textureFactor=lerp(1,lerp(.82,1.13,grain),i.color.a);
  half3 baseColor=i.color.rgb*textureFactor;
  half diffuse=saturate(dot(n,l.direction));half shade=lerp(.72,1,l.shadowAttenuation);
  return half4(baseColor*(half3(.57,.64,.63)+l.color*.43*diffuse*shade),1);
 }
 ENDHLSL
 }
 }
}
