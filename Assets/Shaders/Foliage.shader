Shader "Evergrove/Foliage" {
 Properties {
 _BaseMap("Texture",2D)="white" {}
 _BaseColor("Tint",Color)=(1,1,1,1)
 _Wind("Wind amplitude",Float)=.045
 _GrassMode("Grass mode",Float)=0
 _CropMode("Crop vertex colors",Float)=0
 _WhiteBaseMap("Uniform white base map",Float)=0
 [Enum(UnityEngine.Rendering.CullMode)] _FoliageCull("Forward face culling",Float)=0
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
 Pass {
 Name "FoliageForward" Tags {"LightMode"="UniversalForward"}
 // Tree blades can discard back-facing triangles. Grass, crops and vines stay double-sided.
 Cull [_FoliageCull]
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma target 3.0
 #pragma multi_compile _ _ADDITIONAL_LIGHTS
 #pragma multi_compile _ _FORWARD_PLUS
 #pragma multi_compile_instancing
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "PaintedPaths.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;float _Wind;float _GrassMode;float _WhiteBaseMap;float _CropMode;
 CBUFFER_END
 float4 _EvergroveWeather; float _EvergroveNight; float4 _EvergroveSeason; float4 _EvergroveSeasonClimate;
 struct A {float4 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 pos:SV_POSITION;half fog:TEXCOORD3;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;half4 color:COLOR;};
 V vert(A a){
  UNITY_SETUP_INSTANCE_ID(a);
  V o;o.world=TransformObjectToWorld(a.pos.xyz);
  float weight=lerp(lerp(1,a.uv.y,_GrassMode),saturate(a.pos.y/.55),_CropMode); // crop roots remain anchored
  float wind=_EvergroveWeather.y;
  float phase=o.world.x*.39+o.world.z*.32+_Time.y*(1.3+wind*1.8);
  o.world.xz+=float2(sin(phase)+wind*.32,cos(phase*.8))*_Wind*weight*(.65+wind*2.6);
  o.pos=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.pos.z);o.normal=TransformObjectToWorldNormal(a.normal);o.uv=a.uv;o.color=lerp(half4(1,1,1,1),a.color,saturate(_GrassMode+_CropMode));return o;
 }
 half4 frag(V i):SV_Target{
  UNITY_BRANCH if(_GrassMode>.5&&EverPathsActive()){float2 cell=floor(i.world.xz+.5);float style=EverPathStyle(cell);if(style>1.5||EverDirtCoverage(i.world.xz,cell,style)>.45)clip(-1);}
  UNITY_BRANCH if(_GrassMode>.5&&EverFarmActive()){if(EverFarmState(floor(i.world.xz+.5)).x>.15)clip(-1);}
  half3 n=normalize(i.normal);Light l=GetMainLight(TransformWorldToShadowCoord(i.world));
  half ndl=dot(n,l.direction);
  half diff=lerp(saturate(ndl),.72,_GrassMode);
  // Grass and explicitly untextured canopies share a constant white albedo.
  half3 col=_BaseColor.rgb*i.color.rgb;
  UNITY_BRANCH if(_GrassMode<1&&_WhiteBaseMap<.5)col*=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
  half4 season=_EvergroveSeason*(1-_CropMode);
  float mottled=0;
  UNITY_BRANCH if(_GrassMode<1||season.z>0||_EvergroveSeasonClimate.x>0){
   float2 q=i.world.xz*.75+i.world.y*.37;
   mottled=sin(q.x*3.1+sin(q.y*2.2))*sin(q.y*3.7+cos(q.x*2.5));
  }
  col*=lerp(.96+mottled*.055,1,_GrassMode);
  // Only autumn needs the luminance of the pre-season color.
  half brightness=0;
  UNITY_BRANCH if(season.z>0)brightness=dot(col,half3(.25,.60,.15));
  col=lerp(col,col*half3(1.05,1.16,.88),season.x*.58);
  col=lerp(col,col*half3(1.08,.94,.80),season.y*.26);
  UNITY_BRANCH if(season.z>0){
   half autumnVariation=saturate(.5+mottled*.45);
   half3 autumn=lerp(half3(.48,.105,.026),half3(.88,.51,.085),autumnVariation)*(.65+brightness*.7);
   half3 autumnGrass=lerp(half3(.48,.075,.035),half3(.76,.245,.085),autumnVariation)*(.65+brightness*.7);
   autumn=lerp(autumn,autumnGrass,saturate(_GrassMode));
   col=lerp(col,autumn,season.z*lerp(.83,.93,_GrassMode));
  }
  half frost=0;
  UNITY_BRANCH if(_EvergroveSeasonClimate.x>0)frost=(1-_CropMode)*_EvergroveSeasonClimate.x*lerp(smoothstep(-.15,.75,n.y),.83,_GrassMode);
  col=lerp(col,col*half3(.72,.81,.72),season.w*.50);
  UNITY_BRANCH if(frost>0)col=lerp(col,half3(.77,.86,.93)*(.88+mottled*.08),frost*.92);
  half trans=saturate(-ndl)*.18;
  half top=saturate(n.y*.5+.5);
  half night=saturate(_EvergroveNight);
  half3 ambient=lerp(lerp(half3(.32,.39,.33),half3(.48,.55,.48),top),lerp(half3(.07,.13,.23),half3(.14,.24,.42),top),night);
  half3 light=ambient+l.color*(diff*.68+trans)*lerp(.43,1,l.shadowAttenuation);
  // Real URP point lights: the same moving sources also illuminate Lit meshes.
  #if defined(_ADDITIONAL_LIGHTS)
   InputData inputData=(InputData)0;
   inputData.positionWS=i.world;
   inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
   #if USE_FORWARD_PLUS
    UNITY_LOOP for(uint lightIndex=0u;lightIndex<min(URP_FP_DIRECTIONAL_LIGHTS_COUNT,MAX_VISIBLE_LIGHTS);lightIndex++){
     Light extra=GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1));
     light+=extra.color*extra.distanceAttenuation*lerp(saturate(dot(n,extra.direction))*.75+.20,.75,_GrassMode);
    }
   #endif
   uint extraCount=GetAdditionalLightsCount();
   LIGHT_LOOP_BEGIN(extraCount)
    Light extra=GetAdditionalLight(lightIndex,i.world,half4(1,1,1,1));
    light+=extra.color*extra.distanceAttenuation*lerp(saturate(dot(n,extra.direction))*.75+.20,.75,_GrassMode);
   LIGHT_LOOP_END
  #endif
  col*=lerp(1,.79,_EvergroveSeasonClimate.z*(1-frost*.65));
  // The night tint is exactly the original expression, skipped in full daylight.
  UNITY_BRANCH if(night>0){half lum=dot(col,half3(.25,.60,.15));col=lerp(col,lerp(col,lum*half3(.68,.95,1.24),.50),night);}
  return half4(MixFog(col*light+col*_EvergroveWeather.w*.24,i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}