Shader "Evergrove/Water" {
 Properties {
  _Deep("Deep scattering",Color)=(.025,.18,.25,1)
  _Shallow("Shallow scattering",Color)=(.16,.52,.44,1)
  _BankTex("Signed bank distance",2D)="gray" {}
  _MapExtent("Map half width",Float)=65
 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-10"}
 Pass {
 Name "OpticalWater" Tags {"LightMode"="UniversalForward"}
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off Cull Back
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #pragma multi_compile _ EVERGROVE_WATER_MEDIUM EVERGROVE_WATER_HIGH EVERGROVE_WATER_ULTRA
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 #if defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
 #endif
 #include "WaterCommon.hlsl"
 TEXTURE2D(_BankTex); SAMPLER(sampler_BankTex);
 CBUFFER_START(UnityPerMaterial)
 half4 _Deep; half4 _Shallow; float _MapExtent;
 CBUFFER_END
 float4 _EvergroveWeather,_EvergroveFishingRipple,_EverWaterImpact;
 float4 _EverCanoeHull,_EverCanoeMotion;
 float4 _EverCanoeWake[8],_EverCanoeWakeDir[8];
 float4 _EvergroveFish[6],_EverWaterSpectrum[3],_EverWaveRates[3],_EverWaterShape;
 float _EverWaterClock,_EverWaterProbe,_EvergroveNight;
 float4 _EvergroveMoon,_EvergroveSeason,_EvergroveSeasonClimate;
 struct A {float4 pos:POSITION;float4 color:COLOR;};
 struct V {float4 pos:SV_POSITION;half fog:TEXCOORD3;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 crest:TEXCOORD2;};
 V vert(A a){
  V o;float3 p=TransformObjectToWorld(a.pos.xyz);float3 world=p;
  float3 dx=float3(1,0,0),dz=float3(0,0,1);
  float frozen=smoothstep(.22,.72,_EvergroveSeasonClimate.x)*_EvergroveSeason.w*a.color.g;
  float scale=a.color.r*_EverWaterShape.x*(.75+_EvergroveWeather.y*.85)*(1-frozen*.98);
  float q=_EverWaterShape.z,t=_EverWaterClock*_EverWaterShape.y;
  UNITY_BRANCH if(scale!=0){[unroll] for(int j=0;j<3;j++){
   float4 wave=_EverWaterSpectrum[j];float2 d=wave.xy;
   float amp=wave.z*scale,k=_EverWaveRates[j].x;
   float phase=k*dot(d,p.xz)-_EverWaveRates[j].y*t;
   float s,c;sincos(phase,s,c);
   world.xz+=q*amp*d*c;world.y+=amp*s;
   dx+=float3(-q*amp*k*d.x*d.x*s,amp*k*d.x*c,-q*amp*k*d.x*d.y*s);
   dz+=float3(-q*amp*k*d.x*d.y*s,amp*k*d.y*c,-q*amp*k*d.y*d.y*s);
  }
  }
  o.world=world;o.pos=TransformWorldToHClip(world);o.normal=normalize(cross(dz,dx));
  o.crest=float2(saturate(1-(dx.x*dz.z-dx.z*dz.x)),world.y-p.y);
  o.fog=ComputeFogFactor(o.pos.z);return o;
 }
 float2 BankData(float2 p){
  float2 b=clamp(p,-_MapExtent,_MapExtent);
  float2 data=SAMPLE_TEXTURE2D(_BankTex,sampler_BankTex,b/(2*_MapExtent)+.5).rg;
  // The normal in-island case has zero displacement from the clamped point.
  float2 outside=p-b;
  float edgeDistance=0;
  UNITY_BRANCH if(any(outside!=0))edgeDistance=length(outside);
  return float2((data.r-.5)*16-edgeDistance,data.g);
 }
 bool SceneBottom(float2 uv,out float3 world){
  float raw=SampleSceneDepth(uv);
  #if UNITY_REVERSED_Z
   bool valid=raw>0.00001;
  #else
   bool valid=raw<.99999;
   raw=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
  #endif
  world=0;
  UNITY_BRANCH if(valid)world=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP);
  return valid;
 }
 float2 RippleSlope(float2 p,float t,float rain){
  float a=dot(p,float2(4.3,7.1))-t*2.0;
  float b=dot(p,float2(-7.5,3.8))+t*2.7;
  float2 slope=float2(.052,.085)*cos(a+.48*sin(b*.31));
  slope+=float2(-.052,.026)*cos(b+.32*sin(a*.54));
  #if defined(EVERGROVE_WATER_MEDIUM) || defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   float c=dot(p,float2(12.6,9.4))-t*3.9;
   slope+=float2(.035,.025)*cos(c+.75*sin(b*.51));
  #endif
  #if defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   float d=dot(p,float2(-17.1,13.3))+t*4.1;
   slope+=float2(-.024,.018)*cos(d+.7*sin(a*.53));
   slope+=float2(.012,.017)*cos(dot(p,float2(22.4,27.3))-t*5.3);
  #endif
  #if defined(EVERGROVE_WATER_ULTRA)
   slope+=float2(.011,-.013)*cos(dot(p,float2(34.2,-31.1))+t*7.0);
  #endif
  return slope*(.70+_EvergroveWeather.y*.65+rain*.18);
 }
 float Ring(float2 p,float4 impact){
  UNITY_BRANCH if(impact.w<.001||impact.z>=1.4)return 0;
  float r=length(p-impact.xy),a=impact.z;
  float ring=1-smoothstep(.025,.07,abs(r-(.06+a*.85)));
  return ring*impact.w*saturate(1-a/1.4);
 }
 // Boat displacement is represented by a local bow wave and advecting wake
 // packets, shared by foam and the optical normal (reflection/refraction).
 void CanoeInteraction(float2 p,float sea,float t,out float2 slope,out float foam){
  slope=0;foam=0;
  UNITY_BRANCH if(_EverCanoeMotion.y<.5)return;
  float2 hullDistance=p-_EverCanoeHull.xy;
  UNITY_BRANCH if(dot(hullDistance,hullDistance)>196)return;
  float strength=_EverCanoeMotion.x;
  {
   float2 d=hullDistance;
   UNITY_BRANCH if(_EverCanoeMotion.y>.5&&dot(d,d)<49){
    float2 f=_EverCanoeHull.zw,side=float2(-f.y,f.x);
    float x=dot(d,side),z=dot(d,f);
    float bowShape=abs(x)-(.18+.36*saturate((1.40-z)/1.15));
    float bowEnvelope=smoothstep(.25,.85,z)*(1-smoothstep(1.55,2.15,z));
    float wave=(1-smoothstep(.03,.30,abs(bowShape)))*bowEnvelope;
    float contact=(1-smoothstep(.02,.14,abs(abs(x)-.48)))*(1-smoothstep(.80,1.55,abs(z)));
    slope+=side*sign(x)*wave*.27*strength;
    foam=max(foam,(wave*.58+contact*.22)*strength);
   }
  }
  [unroll] for(int k=0;k<8;k++){
   float4 w=_EverCanoeWake[k];
   UNITY_BRANCH if(w.w>.001&&w.z<2){
    float2 d=p-w.xy;float age=w.z;
    UNITY_BRANCH if(dot(d,d)<36){
     float fade=w.w*saturate(1-age/2);
     float2 f=_EverCanoeWakeDir[k].xy;
     if(dot(f,f)<.1){
      // Circular pressure waves at hull touchdown and paddle entry.
      float r=length(d);
      float phase=r-(.10+age*1.05);
      float envelope=1-smoothstep(.06,.27,abs(phase));
      slope+=d/max(.03,r)*sin(phase*18)*envelope*.17*fade;
      foam=max(foam,(1-smoothstep(.025,.10,abs(phase)))*fade*.60);
     }else{
      // Persistent V-shaped wake samples remain in world space on turns.
      float2 side=float2(-f.y,f.x);
      float x=dot(d,side),z=-dot(d,f);
      float spread=.19+z*.42+age*.28;
      float arm=abs(x)-spread;
      float window=smoothstep(-.28,.12,z)*(1-smoothstep(.65+age*.42,1.45+age*.55,z));
      float edge=1-smoothstep(.035,.19+age*.09,abs(arm));
      float band=sin(arm*18+age*4);
      slope+=side*sign(x)*band*edge*window*fade*.22;
      float broken=.70+.30*sin(x*12+z*7-t*2);
      float churn=(1-smoothstep(.04,.28,abs(x)))*window*(1-smoothstep(.1,.95,age));
      foam=max(foam,(edge*.62*broken+churn*.28)*window*fade*lerp(.75,1,sea));
     }
    }
   }
  }
  slope=clamp(slope,-.35,.35);foam=saturate(foam);
 }
 half4 frag(V i):SV_Target {
  float2 p=i.world.xz,bank=BankData(p);
  clip(.035-bank.x);
  float shore=max(0,-bank.x),sea=bank.y,rain=_EvergroveWeather.x,wind=_EvergroveWeather.y;
  float t=_EverWaterClock*_EverWaterShape.y;
  float2 uv=GetNormalizedScreenSpaceUV(i.pos);
  float3 Vw=GetWorldSpaceNormalizeViewDir(i.world);
  float vertical=min(1.52,shore*.48+.04);
  float thickness=vertical/max(.25,Vw.y);
  float3 bottom=float3(p.x,i.world.y-vertical,p.y);
  bool hit=false;
  #if defined(EVERGROVE_WATER_MEDIUM) || defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   hit=SceneBottom(uv,bottom);
   hit=hit&&bottom.y<=i.world.y+.025&&dot(i.world-bottom,Vw)>=-.025;
   if(hit){vertical=max(0,i.world.y-bottom.y);thickness=max(0,dot(i.world-bottom,Vw));}
  #endif
  float offshore=sea*smoothstep(1.8,13,shore);
  thickness=max(thickness,offshore*lerp(2.5,17,smoothstep(2,19,shore)));
  float night=saturate(_EvergroveNight);
  // Keep daytime ripples unchanged; at night reduce repetitive micro-normal highlights.
  float2 slope=RippleSlope(p,t,rain)*lerp(.62,1,sea)*lerp(1,.30,night);
  float2 canoeSlope;float canoeFoam;
  CanoeInteraction(p,sea,t,canoeSlope,canoeFoam);
  slope+=canoeSlope;
  float ripple=0;
  if(rain>.02){
   float2 cell=floor(p*2.3),local=frac(p*2.3);
   float hash=EverHash(cell),age=frac(t*1.6+hash);
   float2 center=float2(.25+.5*EverHash(cell+float2(4,4)),.25+.5*EverHash(cell+float2(9,9)));
   float2 offset=local-center;float len=length(offset);
   ripple=(1-smoothstep(.012,.035,abs(len-age*.32)))*(1-age)*rain;
   slope+=offset/max(.01,len)*ripple*.11;
  }
  float3 surfaceNormal=normalize(lerp(i.normal,float3(0,1,0),night*.40));
  float3 N=normalize(surfaceNormal+float3(-slope.x,0,-slope.y));
  float NoV=saturate(dot(N,Vw));
  float grazing=1-NoV,grazing2=grazing*grazing;
  float fresnel=.0204+.9796*grazing2*grazing2*grazing;
  float3 extinction=lerp(float3(.76,.32,.20),float3(.93,.29,.095),sea);
  float3 T=exp(-extinction*min(thickness,30));
  float day=saturate(_EvergroveWeather.z);
  float3 shallow=lerp(_Shallow.rgb,float3(.021,.098,.185),night);
  float3 abyss=lerp(_Deep.rgb,float3(.004,.017,.067),night);
  float3 scatter=lerp(shallow,abyss,smoothstep(.2,5,thickness))*lerp(1,.62,rain);
  float3 c=scatter;float alpha=saturate(1-dot(T,float3(.35,.45,.20)));
  #if defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   float2 offset=mul((float3x3)UNITY_MATRIX_V,N).xy*.027*smoothstep(.06,.5,vertical)*(1-smoothstep(2,5,thickness));
   float2 ruv=clamp(uv+offset,.002,.998);
   float3 background=scatter;
   UNITY_BRANCH if(hit){
    UNITY_BRANCH if(dot(offset,offset)>0){
     float3 refractedBottom;bool refractedHit=SceneBottom(ruv,refractedBottom);
     // Do not refract silhouettes above the water plane.
     if(!refractedHit||refractedBottom.y>i.world.y-.015||dot(i.world-refractedBottom,Vw)<0)ruv=uv;
    }
    background=SampleSceneColor(ruv);
   }
   c=background*T+scatter*(1-T);alpha=1;
  #endif
  // Retain visible swimming fish below surface reflections.
  float fish=0;
  [unroll] for(int k=0;k<6;k++){
   float4 f=_EvergroveFish[k];float2 d=p-f.xy;
   if(dot(f.zw,f.zw)>.01&&dot(d,d)<1.6){
    float2 q=float2(dot(d,f.zw),dot(d,float2(-f.w,f.z)));
    q.y+=sin(q.x*8+t*4+k)*.025;
    float body=1-smoothstep(.83,1.06,length((q-float2(.07,0))/float2(.48,.205)));
    float tail=(1-smoothstep(.025,.06,abs(q.y)-(.055+saturate((-q.x-.32)*3)*.15)))*smoothstep(-.79,-.72,q.x)*(1-smoothstep(-.38,-.29,q.x));
    fish=max(fish,max(body,tail));
   }
  }
  c=lerp(c,lerp(float3(.012,.035,.041),float3(.002,.008,.022),night),fish*.83);alpha=max(alpha,fish*.94);
  float3 R=reflect(-Vw,N);
  float3 sky=lerp(lerp(float3(.38,.55,.69),float3(.12,.29,.52),saturate(R.y)),lerp(float3(.04,.085,.20),float3(.012,.025,.095),saturate(R.y)),night)*lerp(1,.68,rain);
  #if defined(EVERGROVE_WATER_ULTRA)
   if(_EverWaterProbe>.5){float3 probe=GlossyEnvironmentReflection(R,.18,1);sky=lerp(sky,probe,.75*lerp(1,.25,night));}
  #endif
  // A restrained reflection floor preserves surface sheen from the orthographic game camera.
  float reflectWeight=saturate(fresnel+lerp(.055,.09,night));
  c=lerp(c,sky,reflectWeight);alpha=max(alpha,reflectWeight);
  Light sun=GetMainLight();
  float3 moonDir=SafeNormalize(_EvergroveMoon.xyz+float3(0,.0001,0));
  float3 L=SafeNormalize(lerp(sun.direction,moonDir,night));
  float3 H=SafeNormalize(Vw+L);
  float nh=saturate(dot(N,H)),nl=saturate(dot(N,L));
  // Preserve the solar BRDF. Moonlight needs a broad, low-energy lobe instead
  // of the narrow high-energy specular peaks that form a bright crosshatch.
  float roughness=lerp(lerp(.12,.26,rain),lerp(.32,.48,rain),night);
  float a2=roughness*roughness;
  float denom=nh*nh*(a2-1)+1;
  float D=a2/max(.00008,3.14159265*denom*denom);
  float solarGlint=min(2.2,D*.042*nl)*(1-night)*(1-rain*.65);
  float lunarGlint=min(.065,D*.012*nl)*_EvergroveMoon.w*(1-rain*.65);
  UNITY_BRANCH if(_EvergroveMoon.w>0){float shimmer=pow(saturate(dot(R,L)),12)*(.018+.022*EverNoise(p*.65+float2(t*.07,-t*.05)));lunarGlint+=shimmer*_EvergroveMoon.w;}
  c+=sun.color*solarGlint+float3(.40,.57,.85)*lunarGlint;
  alpha=max(alpha,saturate(solarGlint+lunarGlint));
  #if defined(EVERGROVE_WATER_MEDIUM) || defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   float causticWeight=day*(1-night)*(1-rain)*(1-smoothstep(.12,2.4,vertical))*(1-fish);
   UNITY_BRANCH if(causticWeight>0){
   float2 causticPos=hit?bottom.xz:p;
   float caustic=EverFoamWeb(causticPos*1.15+float2(t*.12,-t*.08));
   #if defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
    caustic*=.55+.45*EverFoamWeb(causticPos*1.7+float2(-t*.07,t*.10));
   #endif
   c+=float3(.08,.13,.105)*caustic*causticWeight*T;
   }
  #endif
  float surf=sea*(1-smoothstep(2.0,5.5,shore));
  float breaker=0;
  UNITY_BRANCH if(surf>0){float phase=EverSurfPhase(shore,p,_Time.y);breaker=(1-smoothstep(.018,.066,min(phase,1-phase)))*surf;}
  float edge=(1-smoothstep(.025,.22,shore))*lerp(.24,.85,sea);
  float intersection=hit?(1-smoothstep(.035,.22,vertical))*(1-smoothstep(.3,2.0,thickness)):0;
  float crest=smoothstep(.075,.17,i.crest.x)*smoothstep(.025,.095,i.crest.y)*sea*(.25+.65*wind);
  float lace=1;
  UNITY_BRANCH if(edge>0||intersection>0||breaker>0||crest>0||(surf>0&&shore<.85)){
  lace=.68+.32*sin(dot(p,float2(1.7,2.1))+t*.4);
  #if defined(EVERGROVE_WATER_MEDIUM) || defined(EVERGROVE_WATER_HIGH) || defined(EVERGROVE_WATER_ULTRA)
   lace=.45+.55*EverNoise(p*2.0+float2(t*.10,-t*.07));
   float shoreWeb=surf*(1-smoothstep(.12,.85,shore));
   UNITY_BRANCH if(shoreWeb>0)edge+=EverFoamWeb(p*2.5+float2(t*.15,-t*.09))*shoreWeb*.43*EverSwash(p,_Time.y,wind);
  #endif
  }
  // Dim offshore foam at night without removing shorelines or interaction rings.
  float foam=saturate(max(edge,intersection*.50)*lace+breaker*lace*(.26+.34*wind)*lerp(1,.65,night)+crest*lace*lerp(1,.18,night));
  foam=max(foam,max(Ring(p,_EvergroveFishingRipple),Ring(p,_EverWaterImpact))*.8);
  foam=max(foam,canoeFoam);
  c=lerp(c,lerp(float3(.78,.88,.85),float3(.075,.15,.24),night)*lerp(1,.83,rain),foam);
  c+=ripple*lerp(float3(.05,.075,.08),float3(.045,.08,.13),night)+_EvergroveWeather.w*.14;
  alpha=max(alpha,foam);alpha=lerp(alpha,1,offshore);
  // Only inland water freezes, with the coast channel preserving the open ocean.
  float ice=smoothstep(.22,.72,_EvergroveSeasonClimate.x)*_EvergroveSeason.w*(1-smoothstep(.10,.48,sea));
  if(ice>.001){
   float cloud=EverNoise(p*.52)*.65+EverNoise(p*3.1)*.35;
   float vein=1-smoothstep(.009,.035,abs(sin(p.x*2.1+p.y*.87+EverNoise(p*.65)*4.0))*.12);
   vein*=smoothstep(.48,.72,EverNoise(p*.8+13));
   float3 frozenColor=lerp(float3(.39,.65,.74),float3(.77,.89,.93),cloud);
   frozenColor=lerp(frozenColor,float3(.73,.86,.92),vein*.50);
   frozenColor=lerp(frozenColor,frozenColor*float3(.19,.28,.48),night);
   c=lerp(c,frozenColor,ice);alpha=lerp(alpha,.97,ice);
  }
  return half4(MixFog(max(0,c),i.fog),saturate(alpha));
 }
 ENDHLSL
 }
 }
}
