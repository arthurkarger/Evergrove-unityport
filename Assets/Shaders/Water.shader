Shader "Evergrove/Water" {
 Properties {
 _Deep("Deep",Color)=(.025,.18,.25,1)
 _Shallow("Shallow",Color)=(.16,.52,.44,1)
 _BankTex("Signed bank distance",2D)="gray" {}
 _MapExtent("Map half width",Float)=49
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
 Pass {
 Name "Water" Tags {"LightMode"="UniversalForward"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Back
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ EVERGROVE_WATER_MEDIUM EVERGROVE_WATER_HIGH EVERGROVE_WATER_ULTRA
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #if defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
 #endif
 TEXTURE2D(_BankTex); SAMPLER(sampler_BankTex);
 CBUFFER_START(UnityPerMaterial)
 half4 _Deep;half4 _Shallow;float _MapExtent;
 CBUFFER_END
 float4 _EvergroveWeather;
 float4 _EvergroveFish[6];
 float4 _EvergroveFishingRipple;
 struct A {float4 pos:POSITION;};
 struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
 V vert(A a){V o;o.world=TransformObjectToWorld(a.pos.xyz);o.pos=TransformWorldToHClip(o.world);return o;}
 #include "WaterCommon.hlsl"
 half4 frag(V i):SV_Target {
  float2 p=i.world.xz;float rain=_EvergroveWeather.x,wind=_EvergroveWeather.y;
  float t=_Time.y*(1+wind*.45);
  float2 bankPoint=clamp(p,-_MapExtent,_MapExtent);
  float2 bankData=SAMPLE_TEXTURE2D(_BankTex,sampler_BankTex,bankPoint/(2*_MapExtent)+.5).rg;
  float bank=(bankData.r-.5)*16-length(p-bankPoint);
  float coastal=bankData.g;
  clip(.045-bank);
  float depth=max(0,-bank);
  float depthMix=smoothstep(.18,4.6,depth);
  float surfZone=coastal*(1-smoothstep(2.6,6.5,depth));
  float phase=EverSurfPhase(depth,p,_Time.y);
  float surfDist=min(phase,1-phase);
  // Long directional swells and a crossing shorter wave. No geometry subdivision.
  float v1=dot(p,float2(.49,1.06))-t*.85;
  float v2=dot(p,float2(-1.43,.72))+t*1.24;
  float w1=sin(v1),w2=sin(v2);
  float2 slope=float2(.060,.13)*cos(v1)+float2(-.043,.022)*cos(v2);
  float detail=.5;
  #if defined(EVERGROVE_WATER_MEDIUM) || defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   float v3=dot(p,float2(2.10,2.78))-t*1.65;
   slope+=float2(.025,.035)*cos(v3);
   detail=EverNoise(p*.52+float2(t*.08,-t*.06));
  #endif
  #if defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   float v4=dot(p,float2(-4.6,3.45))+t*2.4+detail*1.7;
   float v5=dot(p,float2(7.1,1.8))-t*2.8;
   slope+=float2(-.018,.014)*cos(v4)+float2(.013,.004)*cos(v5);
   // The bank gradient aligns the breaking-wave slope with the local curved shore.
   float2 uv=bankPoint/(2*_MapExtent)+.5;
   float eps=.20/(2*_MapExtent);
   float gx=SAMPLE_TEXTURE2D(_BankTex,sampler_BankTex,uv+float2(eps,0)).r-bankData.r;
   float gz=SAMPLE_TEXTURE2D(_BankTex,sampler_BankTex,uv+float2(0,eps)).r-bankData.r;
   float2 shoreNormal=float2(gx,gz);
   shoreNormal*=rsqrt(max(dot(shoreNormal,shoreNormal),.0000001));
   slope+=shoreNormal*sin(phase*6.2831853)*surfZone*.115;
  #endif
  #if defined(EVERGROVE_WATER_ULTRA)
   float v6=dot(p,float2(11.4,-8.5))+t*3.2;
   slope+=float2(.009,-.007)*cos(v6);
  #endif
  float amp=(.70+wind*.95)*lerp(.60,1,coastal);
  float3 normal=normalize(float3(-slope.x*amp,1,-slope.y*amp));
  float3 view=normalize(GetWorldSpaceViewDir(i.world));
  Light sun=GetMainLight();
  float3 h=SafeNormalize(view+sun.direction);
  float fresnel=.02+.98*pow(1-saturate(dot(normal,view)),5);
  // Water absorption: warm sandy shallows, then desaturated green-blue, then deep sea.
  half3 shallow=_Shallow.rgb;
  half3 deep=_Deep.rgb;
  half3 c=lerp(shallow,deep,depthMix);
  c*=.95+.045*w1+.028*w2;
  c+=half3(.015,.045,.05)*sin(phase*6.2831853)*surfZone;
  float alpha=lerp(.42,.96,smoothstep(.02,4.5,depth));
  #if defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   // Distort only shallow submerged terrain, and fade before shoreline silhouettes.
   float2 screenUV=GetNormalizedScreenSpaceUV(i.pos);
   float refractWeight=smoothstep(.15,.55,depth)*(1-smoothstep(1.6,3.8,depth));
   float2 refractOffset=mul((float3x3)UNITY_MATRIX_V,float3(normal.x,0,normal.z)).xy*.030*refractWeight;
   float2 sampleUV=clamp(screenUV+refractOffset,.002,.998);
   half3 under=SampleSceneColor(sampleUV);
   half3 filtered=under*half3(.72,.96,.89)+c*.10;
   float transmit=(1-depthMix)*.64*refractWeight;
   c=lerp(c,filtered,transmit);
   alpha=max(alpha,transmit*.95);
  #endif
  // Fish are drawn below the surface highlights, never as objects floating above it.
  float fishMask=0;
  [unroll] for(int k=0;k<6;k++){
   float4 f=_EvergroveFish[k];float2 d=p-f.xy;
   if(dot(f.zw,f.zw)>.01 && dot(d,d)<1.6){
    float2 q=float2(dot(d,f.zw),dot(d,float2(-f.w,f.z)));
    q.y+=sin(q.x*8+t*4+k)*.025;
    float body=1-smoothstep(.83,1.06,length((q-float2(.07,0))/float2(.48,.205)));
    float tail=(1-smoothstep(.025,.06,abs(q.y)-(.055+saturate((-q.x-.32)*3)*.15)))*smoothstep(-.79,-.72,q.x)*(1-smoothstep(-.38,-.29,q.x));
    fishMask=max(fishMask,max(body,tail));
   }
  }

  c=lerp(c,half3(.012,.042,.048),fishMask*.86);
  // A smooth sky reflection is analytic, not a costly planar camera or SSR.
  float3 reflected=reflect(-view,normal);
  half3 sky=lerp(half3(.53,.67,.73),half3(.19,.38,.51),saturate(reflected.y));
  c=lerp(c,sky,fresnel*.64);
  float spec=pow(saturate(dot(normal,h)),44);
  #if defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   spec=spec*.45+pow(saturate(dot(normal,h)),100)*(.40+.6*detail);
  #endif
  #if defined(EVERGROVE_WATER_ULTRA)
   spec+=pow(saturate(dot(normal,h)),180)*.32;
  #endif
  c+=sun.color*spec*.25*_EvergroveWeather.z*(1-rain*.7);
  // Moving caustic web in clear shallows. Low skips it entirely.
  #if defined(EVERGROVE_WATER_MEDIUM) || defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   float caustic=EverFoamWeb(p*.94+float2(t*.13,-t*.09));
   #if defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
    caustic=max(caustic*.75,EverFoamWeb(p*1.68+float2(-t*.08,t*.11))*.55);
   #endif
   c+=half3(.10,.18,.12)*caustic*(1-smoothstep(.08,2.2,depth))*(1-rain*.8)*(1-fishMask*.8);
  #endif
  // Thin irregular offshore breakers, then an expanding lacy wash close to sand.
  float crest=(1-smoothstep(.018,.082,surfDist))*surfZone;
  float crestBreak=.78;
  float foamWeb=.0;
  #if defined(EVERGROVE_WATER_MEDIUM) || defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   crestBreak=smoothstep(.16,.62,EverNoise(p*.96+float2(t*.12,0)));
   foamWeb=EverFoamWeb(p*2.2+float2(t*.18,-t*.10));
  #endif
  #if defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   foamWeb=max(foamWeb,EverFoamWeb(p*3.3+float2(-t*.13,t*.19))*.58);
  #endif
  float swash=EverSwash(p,_Time.y,wind);
  float laceZone=(1-smoothstep(.15,.94,depth))*coastal;
  float wash=laceZone*foamWeb*(.40+.45*swash);
  float edge=(1-smoothstep(.035,.17,depth))*coastal*(.55+.35*swash);
  float inlandEdge=(1-smoothstep(.015,.14,depth))*(1-coastal)*.18;
  float foam=saturate(crest*crestBreak*(.55+wind*.30)+wash+edge+inlandEdge);
  c=lerp(c,half3(.82,.90,.85),foam*.86);
  // Cheap expanding raindrop rings in world-space cells, no extra particles on water.
  if(rain>.015){
   float2 cell=floor(p*2.5),uv=frac(p*2.5);
   float h=EverHash(cell),age=frac(_Time.y*(1.5+rain*.55)+h);
   float2 center=float2(.25+.5*EverHash(cell+4),.25+.5*EverHash(cell+9));
   float radius=age*.27;
   float ring=(1-smoothstep(.012,.045,abs(length(uv-center)-radius)))*smoothstep(0,.12,age)*(1-age)*(1-age);
   c+=half3(.10,.14,.17)*ring*rain*smoothstep(.15,.48,h);
  }

  c*=lerp(.39,1,_EvergroveWeather.z)*lerp(1,.78,rain);
  c+=_EvergroveWeather.w*.17;
  float4 splash=_EvergroveFishingRipple;
  if(splash.w>.001){
   float d=length(p-splash.xy);
   float ring=1-smoothstep(.025,.075,abs(d-(.08+splash.z*.75)));
   float ring2=(1-smoothstep(.025,.07,abs(d-max(.02,splash.z*.75-.17))))*smoothstep(.18,.38,splash.z);
   c=lerp(c,half3(.76,.93,.91),max(ring,ring2*.5)*splash.w*.65);
  }

  alpha=max(alpha,fishMask*.95);
  alpha=max(alpha,foam*.92);
  float edgeOfMap=max(abs(p.x),abs(p.y));
  float offshore=smoothstep(_MapExtent-4,_MapExtent-.5,edgeOfMap);
  alpha=lerp(alpha,1,max(offshore,smoothstep(3.5,6,depth)));
  return half4(max(c,0),saturate(alpha));
 }
 ENDHLSL
 }
 }
}
