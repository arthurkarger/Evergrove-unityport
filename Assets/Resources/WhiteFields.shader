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
    float phase=p.x*.33+p.z*.21+_Time.y*(1.05+wind*1.25);
    float gust=sin(phase)*.70+sin(phase*.46-.8)*.30;
    p.xz+=float2(gust+.15*wind,gust*.44)*w*(.075+wind*.19);
    float2 d=p.xz-_EvergroveWhitePlayer.xz;float dist2=dot(d,d);
    float bend=saturate(1-dist2*.95)*w*_EvergroveWhitePlayer.w;
    p.xz+=d*rsqrt(max(.04,dist2))*bend*.40;p.y-=bend*.19;
    o.pos=TransformWorldToHClip(p);o.fog=ComputeFogFactor(o.pos.z);o.color=a.color;
    #if !defined(UNITY_COLORSPACE_GAMMA)
    o.color.rgb=SRGBToLinear(o.color.rgb);
    #endif
    return o;
   }
   half4 frag(V i):SV_Target {
    Light l=GetMainLight();half night=saturate(_EvergroveNight);
    half3 col=i.color.rgb;
    half3 ambient=lerp(half3(.36,.40,.32),half3(.08,.13,.22),night);
    half3 lit=min(half3(.92,.95,.92),ambient+l.color*.40);
    half green=saturate((col.g-col.r)*4);
    col=lerp(col,col*half3(1.18,.88,.68),_EvergroveSeason.z*green*.6);
    return half4(MixFog(col*lit,i.fog),1);
   }
   ENDHLSL
  }
 }
 FallBack Off
}
