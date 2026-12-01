Shader "Evergrove/CinematicSky"
{
 Properties {
  _Zenith("Zenith", Color) = (.15,.43,.75,1)
  _Horizon("Horizon", Color) = (.76,.86,.93,1)
  _CloudColor("Cloud", Color) = (1,1,1,1)
  _SunColor("Sun", Color) = (1,.84,.58,1)
  _SunDir("Sun direction", Vector) = (0,1,0,0)
  _CloudCover("Cloud cover", Float) = .35
  _Night("Night", Float) = 0
  _CloudTime("Cloud time", Float) = 0
 }
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
  Cull Off ZWrite Off
  Pass {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _Zenith,_Horizon,_CloudColor,_SunColor,_SunDir;
   float _CloudCover,_Night,_CloudTime;
   CBUFFER_END
   struct Attributes { float4 positionOS:POSITION; };
   struct Varyings { float4 positionCS:SV_POSITION; float3 dir:TEXCOORD0; };
   Varyings vert(Attributes v) {
    Varyings o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
    o.dir=v.positionOS.xyz; return o;
   }
   float hash21(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
   float noise2(float2 p) {
    float2 i=floor(p), f=frac(p); f=f*f*(3-2*f);
    return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);
   }
   float fbm(float2 p) {
    float v=0, a=.5;
    [unroll] for(int i=0;i<5;i++){v+=a*noise2(p);p=mul(float2x2(1.6,-1.2,1.2,1.6),p)+17.3;a*=.5;}
    return v;
   }
   half4 frag(Varyings i):SV_Target {
    float3 d=normalize(i.dir), s=normalize(_SunDir.xyz);
    float h=saturate(d.y);
    float3 col=lerp(_Horizon.rgb,_Zenith.rgb,pow(h,.55));
    float sd=saturate(dot(d,s));
    float visible=smoothstep(-.03,.04,d.y);
    float glow=pow(sd,10)*.26+pow(sd,80)*.32;
    float disc=smoothstep(.99915,.99955,sd);
    col+=_SunColor.rgb*(glow+disc*lerp(2.0,.7,_Night))*visible*(1-_CloudCover*.55);
    float2 p=d.xz/(max(.02,d.y)+.22)*2.0+float2(_CloudTime*.012,_CloudTime*.006);
    float n=fbm(p);
    float edge=lerp(.65,.33,saturate(_CloudCover));
    float cloud=smoothstep(edge,edge+.16,n)*smoothstep(.015,.20,d.y);
    float lit=saturate(.55+(n-fbm(p+s.xz*.22))*2.5+sd*.22);
    float3 cc=_CloudColor.rgb*lerp(.52,1.12,lit)+_SunColor.rgb*pow(sd,14)*.19;
    float2 stars=float2(atan2(d.z,d.x)*155,asin(clamp(d.y,-1,1))*155);
    float spark=step(.994,hash21(floor(stars)))*(1-smoothstep(.04,.22,length(frac(stars)-.5)));
    col+=spark*_Night*visible*.7*(1-_CloudCover);
    col=lerp(col,cc,cloud);
    return half4(max(col,0),1);
   }
   ENDHLSL
  }
 }
 Fallback Off
}
