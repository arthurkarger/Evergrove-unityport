Shader "Evergrove/Terrain" {
 Properties { _ShowPath("Legacy paths",Float)=1  _GrassTex("Grass detail",2D)="white" {} _BankTex("Shoreline data",2D)="gray" {} _MapExtent("Map half width",Float)=49 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Name "TerrainForward" Tags {"LightMode"="UniversalForward"}
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #pragma multi_compile _ _ADDITIONAL_LIGHTS
 #pragma multi_compile _ EVERGROVE_WATER_MEDIUM EVERGROVE_WATER_HIGH EVERGROVE_WATER_ULTRA
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "WaterCommon.hlsl"
 TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
 TEXTURE2D(_BankTex); SAMPLER(sampler_BankTex);
 float _MapExtent; float _ShowPath;
 float4 _EvergroveWeather; float _EvergroveNight;
 float4 _EvergroveSeason; float4 _EvergroveSeasonClimate; TEXTURE2D(_SeasonGround); SAMPLER(sampler_SeasonGround);
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 color:COLOR;};
 struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;half4 color:COLOR;};
 V vert(A a){V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.pos=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normalOS);o.color=a.color;return o;}
 float hash21(float2 p){p=frac(p*float2(.1031,.11369));p+=dot(p,p.yx+19.19);return frac((p.x+p.y)*p.x);}
 float noise2(float2 p){float2 f=frac(p),c=floor(p);f=f*f*(3-2*f);return lerp(lerp(hash21(c),hash21(c+float2(1,0)),f.x),lerp(hash21(c+float2(0,1)),hash21(c+1),f.x),f.y);}
 float pathDist(float2 p){
  float z=clamp(p.y,-19,16),x=clamp(p.x,-22,7);
  float a=length(p-float2(-3+.75*sin((z+1)*.17),z));
  float b=length(p-float2(x,2+.65*sin((x+3)*.23)));
  return min(a,b);
 }
 half4 frag(V i):SV_Target{
  float2 p=i.world.xz;
  float macro=noise2(p*.34),fine=noise2(p*8.7),grain=noise2(p*34);
  half tex=SAMPLE_TEXTURE2D(_GrassTex,sampler_GrassTex,p*.94).g;
  half grass=saturate(i.color.a);
  half path=0;
  UNITY_BRANCH if(_ShowPath>0&&grass>.7){float pd=pathDist(p)+(.15*(noise2(p*3.5)-.5));path=(1-smoothstep(.72,1.11,pd))*smoothstep(.7,.98,grass)*_ShowPath;}
  half3 baseColor=i.color.rgb;
  baseColor*=lerp(.94+grain*.12,.84+macro*.23+fine*.12+(tex-.5)*.10,grass);
  float3 normal=normalize(i.normal);
  half3 n=normal;
  float slope=1-saturate(normal.y);
  baseColor=lerp(baseColor,half3(.41,.28,.15)*(.85+fine*.22),smoothstep(.16,.42,slope)*grass*.52);
  UNITY_BRANCH if(path>0){
   float2 pebbleCell=floor(p*7.5),pebbleLocal=frac(p*7.5)-.5;
   float pebble=(1-smoothstep(.09,.22,length(pebbleLocal)))*step(.86,hash21(pebbleCell));
   half3 dirt=half3(.49,.33,.17)*(.86+fine*.24+grain*.14);
   dirt+=half3(.12,.10,.06)*pebble;
   baseColor=lerp(baseColor,dirt,path);
  }
  UNITY_BRANCH if(grass>0&&path<1){
  float2 cell=floor(p*5.4),f=frac(p*5.4)-.5;
  float r=hash21(cell);
  float marks=(1-smoothstep(.035,.08,abs(f.x+f.y*.4)))*(1-smoothstep(.11,.30,abs(f.y)))*step(.74,r);
  baseColor+=half3(.052,.075,.018)*marks*grass*(1-path);
  float2 bladeCell=floor(p*3.7),bladeLocal=frac(p*3.7)-.5;
  float blades=(1-smoothstep(.03,.065,abs(bladeLocal.x+bladeLocal.y*.55)))*(1-smoothstep(.10,.25,abs(bladeLocal.y)))*step(.59,hash21(bladeCell));
  baseColor+=half3(.023,.044,.009)*blades*grass*(1-path);
  }
  half4 seasons=_EvergroveSeason;
  half3 detail=0;
  UNITY_BRANCH if(seasons.z>0||_EvergroveSeasonClimate.x>0)detail=SAMPLE_TEXTURE2D(_SeasonGround,sampler_SeasonGround,p*.44).rgb;
  half vegetation=grass*(1-path*.65);
  baseColor=lerp(baseColor,baseColor*half3(.93,1.15,.84),seasons.x*vegetation*.55);
  baseColor=lerp(baseColor,baseColor*half3(1.10,.83,.61),seasons.y*vegetation*.40);
  half autumnMask=vegetation*seasons.z;
  // Red and russet autumn grass, with natural variation and preserved paths.
  // Seasonal texture and litter are evaluated only when they affect this frame.
  UNITY_BRANCH if(seasons.z>0){
  half3 autumnGrass=lerp(half3(.48,.075,.035),half3(.72,.24,.085),saturate(macro*.70+detail.g*.30));
  baseColor=lerp(baseColor,autumnGrass*(.72+detail.g*.60+macro*.22),autumnMask*.91);
  // Stationary fallen leaves: irregular little silhouettes, without extra objects.
  float2 leafCell=floor(p*2.9),leafLocal=frac(p*2.9)-.5;
  float seed=hash21(leafCell),angle=seed*6.2831853;
  leafLocal-=float2(hash21(leafCell+float2(7,13))-.5,hash21(leafCell+float2(19,3))-.5)*.52;
  float2 leafUV=float2(dot(leafLocal,float2(cos(angle),sin(angle))),dot(leafLocal,float2(-sin(angle),cos(angle))));
  float leafShape=1-smoothstep(.83,1.04,abs(leafUV.x)/.25+pow(abs(leafUV.y)/.13,1.6));
  float leafDensity=step(lerp(.88,.52,seasons.z),hash21(leafCell+float2(13,9)));
  half leafMask=leafShape*leafDensity*seasons.z*grass*(1-path)*(1-_EvergroveSeasonClimate.x);
  half3 fallen=lerp(half3(.34,.048,.016),half3(.91,.36,.075),seed);
  fallen*=1-.23*(1-smoothstep(.008,.025,abs(leafUV.y)));
  baseColor=lerp(baseColor,fallen,leafMask*.92);
  }
  half snowCover=saturate(_EvergroveSeasonClimate.x);
  half snowMask=0;
  UNITY_BRANCH if(snowCover>0){snowMask=smoothstep(0,.20,snowCover)*smoothstep(.12,.78,grass)*smoothstep(.33,.84,normal.y)*(1-path*.37)*smoothstep(.45,.68,macro*.48+detail.b*.30+snowCover*.60);
  baseColor=lerp(baseColor,half3(.76,.84,.91)*(.86+detail.r*.20+grain*.07),snowMask);}
  Light l=GetMainLight(TransformWorldToShadowCoord(i.world));
  half diff=saturate(dot(n,l.direction));
  half night=saturate(_EvergroveNight);
  half3 lighting=lerp(half3(.44,.49,.50),half3(.11,.20,.35),night)+l.color*diff*l.distanceAttenuation*lerp(.28,.84,l.shadowAttenuation);
  // Real URP point lights: the same moving sources also illuminate Lit meshes.
  #if defined(_ADDITIONAL_LIGHTS)
   uint extraCount=GetAdditionalLightsCount();
   for(uint j=0u;j<extraCount;j++){
    Light extra=GetAdditionalLight(j,i.world);
    lighting+=extra.color*extra.distanceAttenuation*saturate(dot(n,extra.direction));
   }
  #endif
  float rain=_EvergroveSeasonClimate.z*(1-snowMask*.65);
  baseColor*=lerp(1,.76,rain);
  // Rain darkens the existing ground without creating standing water.
  // Only the beach receives a thin animated swash, matched to the ocean wave phase.
  if(grass<.28){
   float2 bankData=SAMPLE_TEXTURE2D(_BankTex,sampler_BankTex,p/(2*_MapExtent)+.5).rg;
   float bank=(bankData.r-.5)*16;
   float coast=bankData.g;
   UNITY_BRANCH if(coast>0&&bank>-.09&&bank<1.2){
   float pulse=EverSwash(p,_Time.y,_EvergroveWeather.y);
   float reach=.045+(.52+.18*_EvergroveWeather.y)*pulse;
   float sandMask=coast*smoothstep(-.09,.04,bank)*(1-smoothstep(.65,1.2,bank));
   float waterFilm=(1-smoothstep(reach-.12,reach+.04,bank))*sandMask;
   float wetSand=(1-smoothstep(.30,1.0,bank))*sandMask;
   baseColor*=1-wetSand*.22;
   baseColor=lerp(baseColor,lerp(half3(.22,.42,.35),half3(.085,.19,.32),night),waterFilm*.35);
   float edge=(1-smoothstep(.025,.085,abs(bank-reach)))*sandMask*pulse;
   float lace=0;
   #if defined(EVERGROVE_WATER_MEDIUM) || defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
    UNITY_BRANCH if(waterFilm*pulse>0)lace=EverFoamWeb(p*2.2+float2(_Time.y*.18,-_Time.y*.10))*waterFilm*pulse*.48;
   #endif
   #if defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
    UNITY_BRANCH if(edge>0)edge*=.58+.42*EverNoise(p*1.6+float2(_Time.y*.12,0));
   #endif
   baseColor=lerp(baseColor,half3(.77,.86,.79),saturate(edge*.78+lace));
   }
  }
  half lum=dot(baseColor,half3(.25,.60,.15));
  baseColor=lerp(baseColor,lerp(baseColor,lum*half3(.65,.93,1.30),.57),night);
  return half4(baseColor*lighting+baseColor*_EvergroveWeather.w*.28,1);
 }
 ENDHLSL
 }
 Pass {
  Name "DepthOnly" Tags {"LightMode"="DepthOnly"}
  ZWrite On ColorMask R
  HLSLPROGRAM
  #pragma vertex DepthVert
  #pragma fragment DepthFrag
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  float4 DepthVert(float4 p:POSITION):SV_POSITION { return TransformObjectToHClip(p.xyz); }
  half4 DepthFrag():SV_Target { return 0; }
  ENDHLSL
 }

 }
}