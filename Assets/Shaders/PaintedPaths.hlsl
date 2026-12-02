#ifndef EVERGROVE_PAINTED_PATHS_INCLUDED
#define EVERGROVE_PAINTED_PATHS_INCLUDED
TEXTURE2D(_EvergrovePathMap); SAMPLER(sampler_EvergrovePathMap);
float4 _EvergrovePathParams; // integer offset, inverse size, any painted cells, reserved
float4 _EvergrovePathPreview; // x,z, style, enabled
float EverPathStyle(float2 cell){
 if(_EvergrovePathPreview.w>.5 && all(abs(cell-_EvergrovePathPreview.xy)<.1))return _EvergrovePathPreview.z;
 float2 uv=(cell+_EvergrovePathParams.x+.5)*_EvergrovePathParams.y;
 if(any(uv<=0)||any(uv>=1))return 0;
 return floor(SAMPLE_TEXTURE2D_LOD(_EvergrovePathMap,sampler_EvergrovePathMap,uv,0).r*3+.5);
}
bool EverPathsActive(){return _EvergrovePathParams.z>.5||_EvergrovePathPreview.w>.5;}
#endif
