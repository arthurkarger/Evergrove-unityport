#ifndef EVERGROVE_WATER_COMMON
#define EVERGROVE_WATER_COMMON
float EverHash(float2 p){p=frac(p*float2(.1031,.11369));p+=dot(p,p.yx+19.19);return frac((p.x+p.y)*p.x);}
float EverNoise(float2 p){float2 f=frac(p),c=floor(p);f=f*f*(3-2*f);return lerp(lerp(EverHash(c),EverHash(c+float2(1,0)),f.x),lerp(EverHash(c+float2(0,1)),EverHash(c+1),f.x),f.y);}
float EverSurfPhase(float depth,float2 p,float time){
 float warp=.055*sin(p.x*.31+p.y*.27)+.035*sin(p.x*.59-p.y*.24);
 return frac(depth/2.8+time*.30+warp);
}
float EverSwash(float2 p,float time,float wind){
 float cycle=EverSurfPhase(0,p,time);
 return pow(saturate(.5+.5*cos(cycle*6.2831853)),2.2);
}
float EverSwashReach(float2 p,float time,float wind){return .045+(.52+.18*wind)*EverSwash(p,time,wind);}
float EverFoamWeb(float2 p){
 // Domain-warped cellular bands approximate irregular bubbles without texture fetches.
 float2 q=p+float2(sin(p.y*2.1+p.x*.57),sin(p.x*1.8-p.y*.69))*.23;
 float2 cell=floor(q),f=frac(q);
 float2 r=float2(EverHash(cell),EverHash(cell+float2(23,7)));
 float u=abs(sin((q.x+.20*sin(q.y*3.4)+.11*r.x)*3.14159265));
 float v=abs(sin((q.y+.19*sin(q.x*3.1)+.10*r.y)*3.14159265));
 float d=min(u,v);
 return 1-smoothstep(.06,.22,d);
}
#endif
