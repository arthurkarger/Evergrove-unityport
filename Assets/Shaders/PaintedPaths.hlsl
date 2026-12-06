#ifndef EVERGROVE_PAINTED_PATHS_INCLUDED
#define EVERGROVE_PAINTED_PATHS_INCLUDED
TEXTURE2D(_EvergrovePathMap); SAMPLER(sampler_EvergrovePathMap);
float4 _EvergrovePathParams; // integer offset, inverse size, any painted cells, reserved
float4 _EvergrovePathPreview; // x,z, style, enabled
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
// Farm data uses the same world cell coordinates, but an independent state map.
TEXTURE2D(_EvergroveFarmMap); SAMPLER(sampler_EvergroveFarmMap);
float4 _EvergroveFarmParams;
bool EverFarmActive(){return _EvergroveFarmParams.z>.5;}
float2 EverFarmState(float2 cell){
 float2 uv=(cell+_EvergroveFarmParams.x+.5)*_EvergroveFarmParams.y;
 if(any(uv<=0)||any(uv>=1))return 0;
 return SAMPLE_TEXTURE2D_LOD(_EvergroveFarmMap,sampler_EvergroveFarmMap,uv,0).rg;
}
float EverFarmCoverage(float2 p,float2 cell,float2 state){
 if(state.x<.15)return 0;
 // Square beds with softened corners; contiguous beds do not expose seams.
 float2 f=p-cell+.5;
 float2 dir=step(.5,f)*2-1;
 float2 dist=.5-abs(f-.5);
 float edge=1;
 if(EverFarmState(cell+float2(dir.x,0)).x<.15)edge=min(edge,smoothstep(.015,.07,dist.x));
 if(EverFarmState(cell+float2(0,dir.y)).x<.15)edge=min(edge,smoothstep(.015,.07,dist.y));
 return edge;
}
#endif
