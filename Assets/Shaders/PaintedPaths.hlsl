#ifndef EVERGROVE_PAINTED_PATHS_INCLUDED
#define EVERGROVE_PAINTED_PATHS_INCLUDED
TEXTURE2D(_EvergrovePathMap); SAMPLER(sampler_EvergrovePathMap);
float4 _EvergrovePathParams; // integer offset, inverse size, any painted paths, any farmland
float4 _EvergrovePathPreview; // x,z, style, enabled
float2 EverGroundUV(float2 cell){return (cell+_EvergrovePathParams.x+.5)*_EvergrovePathParams.y;}
bool EverFarmActive(){return _EvergrovePathParams.w>.5;}
float2 EverFarmState(float2 cell){
 float2 uv=EverGroundUV(cell);
 if(any(uv<=0)||any(uv>=1))return 0;
 return SAMPLE_TEXTURE2D(_EvergrovePathMap,sampler_EvergrovePathMap,uv).gb;
}
float EverPathStyle(float2 cell){
 if(_EvergrovePathPreview.w>.5 && distance(cell,_EvergrovePathPreview.xy)<=_EvergrovePathPreview.w-.99)return _EvergrovePathPreview.z;
 float2 uv=(cell+_EvergrovePathParams.x+.5)*_EvergrovePathParams.y;
 if(any(uv<=0)||any(uv>=1))return 0;
 return floor(SAMPLE_TEXTURE2D_LOD(_EvergrovePathMap,sampler_EvergrovePathMap,uv,0).r*3+.5);
}
// Reconstruct a continuous dirt verge from the same editable/saveable cell map.
float EverDirtCoverage(float2 p,float2 cell,float style){
 float2 offset=p-cell;
 float2 direction=step(0,offset)*2-1;
 float2 w=smoothstep(0,1,abs(offset));
 float a=1-step(.5,abs(style-1));
 float b=1-step(.5,abs(EverPathStyle(cell+float2(direction.x,0))-1));
 float c=1-step(.5,abs(EverPathStyle(cell+float2(0,direction.y))-1));
 float d=1-step(.5,abs(EverPathStyle(cell+direction)-1));
 float field=lerp(lerp(a,b,w.x),lerp(c,d,w.x),w.y);
 float ripple=.043*sin(p.x*3.2+p.y*2.1)+.025*sin(p.y*6.7-p.x*.9);
 return smoothstep(.30,.70,field+ripple);
}
bool EverPathsActive(){return _EvergrovePathParams.z>.5||_EvergrovePathPreview.w>.5;}
#endif
