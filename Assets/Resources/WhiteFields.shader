Shader "Evergrove/WhiteFields" {
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off ZWrite On
  Pass {
   Name "WhiteFields" Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma target 2.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   float4 _EvergroveWeather;
   float4 _EvergroveWhitePlayer;
   float _EvergroveNight;
   float4 _EvergroveSeason;
   struct A {float4 pos:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct V {float4 pos:SV_POSITION;half4 color:COLOR;half fog:TEXCOORD0;};
   V vert(A a) {
    V o;float3 p=TransformObjectToWorld(a.pos.xyz);float w=a.uv.y*a.uv.y;
    float wind=_EvergroveWeather.y;
    float phase=p.x*.48+p.z*.31+_Time.y*(1.4+wind*1.7);
    p.xz+=float2(sin(phase),cos(phase*.71))*w*(.08+wind*.20);
    float2 d=p.xz-_EvergroveWhitePlayer.xz;float dist2=dot(d,d);
    float bend=saturate(1-dist2*.95)*w*_EvergroveWhitePlayer.w;
    p.xz+=d*rsqrt(max(.04,dist2))*bend*.40;p.y-=bend*.19;
    o.pos=TransformWorldToHClip(p);o.fog=ComputeFogFactor(o.pos.z);o.color=a.color;return o;
   }
   half4 frag(V i):SV_Target {
    Light l=GetMainLight();half night=saturate(_EvergroveNight);
    half3 col=i.color.rgb;
    half3 ambient=lerp(half3(.54,.59,.48),half3(.12,.19,.29),night);
    half3 lit=ambient+l.color*.58;
    half green=saturate((col.g-col.r)*4);
    col=lerp(col,col*half3(1.18,.88,.68),_EvergroveSeason.z*green*.6);
    return half4(MixFog(col*lit,i.fog),1);
   }
   ENDHLSL
  }
 }
 FallBack Off
}
