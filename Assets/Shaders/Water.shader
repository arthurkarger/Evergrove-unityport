Shader "Evergrove/Water" {
 Properties {
 _Deep("Deep",Color)=(.035,.27,.39,1)
 _Shallow("Shallow",Color)=(.12,.61,.60,1)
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
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BankTex); SAMPLER(sampler_BankTex);
 CBUFFER_START(UnityPerMaterial)
 half4 _Deep;half4 _Shallow;float _MapExtent;
 CBUFFER_END
 // World-space silhouettes: xz position and inverse-length heading.
 float4 _EvergroveWeather;
 float4 _EvergroveFish[6];
 float4 _EvergroveFishingRipple; // xz, age, strength
 struct A {float4 pos:POSITION;};
 struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
 V vert(A a){V o;o.world=TransformObjectToWorld(a.pos.xyz);o.pos=TransformWorldToHClip(o.world);return o;}
 float hash21(float2 p){p=frac(p*float2(.1031,.11369));p+=dot(p,p.yx+19.19);return frac((p.x+p.y)*p.x);}
 float noise2(float2 p){float2 f=frac(p),c=floor(p);f=f*f*(3-2*f);return lerp(lerp(hash21(c),hash21(c+float2(1,0)),f.x),lerp(hash21(c+float2(0,1)),hash21(c+1),f.x),f.y);}
 half4 frag(V i):SV_Target{
  float2 p=i.world.xz;float rain=_EvergroveWeather.x,wind=_EvergroveWeather.y;
  float t=_Time.y*(1+wind*.65);
  // Extend the signed distance beyond the finite shoreline texture.
  float2 bankPoint=clamp(p,-_MapExtent,_MapExtent);
  float2 bankData=SAMPLE_TEXTURE2D(_BankTex,sampler_BankTex,bankPoint/(2*_MapExtent)+.5).rg;
  float bank=(bankData.r-.5)*16;
  float coastal=bankData.g;
  bank-=length(p-bankPoint);
  clip(.045-bank);
  float depth=max(0,-bank);
  float2 flow=float2(t*.16,-t*.11);
  float a=noise2(p*.72+flow),b=noise2(p*1.55-flow*1.6);
  float w1=sin(dot(p,float2(.7,1.12))+t*.68+a*2.5);
  float w2=sin(dot(p,float2(-1.9,.65))-t*.85+b*2.1);
  float w3=sin(dot(p,float2(2.7,1.8))+t*1.15+a*1.6);
  float amp=.85+wind*1.2;
  float3 normal=normalize(float3((.075*w1+.032*w2+.014*w3)*amp,1,(.063*w2-.046*w1)*amp));
  float3 view=normalize(GetWorldSpaceViewDir(i.world));
  Light sun=GetMainLight();
  float3 h=normalize(view+sun.direction);
  float fresnel=pow(1-saturate(dot(normal,view)),3);
  float depthMix=smoothstep(.2,4.2,depth);
  half3 c=lerp(_Shallow.rgb,_Deep.rgb,depthMix)*(.91+.09*a+.065*w2);
  // Long, coast-following crests travel from offshore toward the sand.
  float surfPhase=frac(bank/2.35-_Time.y*.31+noise2(p*.23)*.20);
  float surfDist=min(surfPhase,1-surfPhase);
  float surfZone=coastal*(1-smoothstep(2.3,6.2,depth));
  float crest=1-smoothstep(.035,.17,surfDist);
  float swell=sin(surfPhase*6.2831853);
  c+=half3(.035,.075,.083)*swell*surfZone*(.65+wind*.55);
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
  c=lerp(c,half3(.018,.075,.084),fishMask*.82);
  c=lerp(c,half3(.45,.69,.76),.13*fresnel);
  float shine=pow(saturate(dot(normal,h)),38)*(.22+.78*b);
  c+=sun.color*shine*.26;
  float ripple=pow(saturate(1-abs(w1-w2)*2.5),7)*smoothstep(.55,.81,b);
  c+=half3(.065,.11,.12)*ripple*(.35+.65*(1-depthMix));
  float caustic=pow(saturate(1-abs(a-b)*3),8)*.23*(1-depthMix);
  c+=half3(.12,.23,.16)*caustic;
  float foamDist=.12+.065*sin(t*1.15+a*6);
  float foam=(1-smoothstep(.035,.16,abs(depth-foamDist)))*smoothstep(.20,.62,b);
  foam=max(foam,(1-smoothstep(.025,.095,abs(depth-(.43+.08*w1))))*smoothstep(.58,.83,a)*.45);
  // Broken whitecaps and a softer trailing wash; lakes keep their original ripples.
  float breakers=crest*surfZone*smoothstep(.12,.58,noise2(p*1.8+float2(_Time.y*.09,0)))*(.65+wind*.32);
  float wash=(1-smoothstep(.06,.36,surfDist))*surfZone*.18;
  foam=max(foam*(1-coastal*.55),saturate(breakers+wash));
  c=lerp(c,half3(.78,.91,.88),foam*.86);
  // Cheap expanding raindrop rings in world-space cells, no extra particles on water.
  if(rain>.015){
   float2 cell=floor(p*2.5),uv=frac(p*2.5);
   float h=hash21(cell),age=frac(_Time.y*(1.5+rain*.55)+h);
   float2 center=float2(.25+.5*hash21(cell+4),.25+.5*hash21(cell+9));
   float radius=age*.27;
   float ring=(1-smoothstep(.012,.045,abs(length(uv-center)-radius)))*smoothstep(0,.12,age)*(1-age)*(1-age);
   c+=half3(.10,.14,.17)*ring*rain*smoothstep(.15,.48,h);
  }
  c*=lerp(.46,1,_EvergroveWeather.z)*lerp(1,.78,rain);
  c+=_EvergroveWeather.w*.17;
  float4 splash=_EvergroveFishingRipple;
  if(splash.w>.001){
   float d=length(p-splash.xy);
   float ring=1-smoothstep(.025,.075,abs(d-(.08+splash.z*.75)));
   float ring2=(1-smoothstep(.025,.07,abs(d-max(.02,splash.z*.75-.17))))*smoothstep(.18,.38,splash.z);
   c=lerp(c,half3(.76,.93,.91),max(ring,ring2*.5)*splash.w*.65);
  }
  float alpha=lerp(.57,.87,smoothstep(.0,3.5,depth));
  alpha=max(alpha,fishMask*.96);
  alpha=max(alpha,foam*.85);
  // Hide the finite seabed beneath opaque offshore water before its edge.
  float edge=max(abs(p.x),abs(p.y));
  float offshore=smoothstep(_MapExtent-4.0,_MapExtent-.5,edge);
  alpha=lerp(alpha,1,max(offshore,smoothstep(3.5,6.0,depth)));
  return half4(c,alpha);
 }
 ENDHLSL
 }
 }
}