using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Append-only item IDs; existing inventories and furniture IDs remain unchanged.
  const int PaintPathFirst=CottageLast+1,PaintPathLast=PaintPathFirst+2;
  static bool PaintPathItem(int id)=>id>=PaintPathFirst&&id<=PaintPathLast;
  static readonly string[] PaintPathNames={"Caminho de terra florida","Tijolos com musgo","Tijolos naturais"};
  static readonly string[] PaintPathKeys={"path_flower_dirt","path_moss_brick","path_natural_brick"};
  [Serializable] sealed class PaintedPathSave {public int x,z,style;}
  readonly Dictionary<Vector2Int,int> paintedPaths=new Dictionary<Vector2Int,int>();
  Texture2D paintedPathMap;
  int paintedPathOffset,paintedPathSize;
  bool paintedPathArtReady;
  bool farmGroundDirty;
  // R = path style; G = dry/wet soil; B = fertilizer. No extra terrain texture.
  int PaintedPathAt(Vector2Int cell)=>paintedPaths.TryGetValue(cell,out int style)?style:0;
  bool PaintCellInBounds(Vector2Int cell)=>Mathf.Abs(cell.x)<paintedPathOffset-1&&Mathf.Abs(cell.y)<paintedPathOffset-1&&Mathf.Abs(cell.x)+.5f<=Extent&&Mathf.Abs(cell.y)+.5f<=Extent;
  void InitPaintPathMap(){
   paintedPathOffset=Mathf.CeilToInt(Extent)+2;paintedPathSize=paintedPathOffset*2+1;
   paintedPathMap=new Texture2D(paintedPathSize,paintedPathSize,TextureFormat.RGBA32,false,true){name="Painted ground cells",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
   paintedPathMap.SetPixels32(new Color32[paintedPathSize*paintedPathSize]);paintedPathMap.Apply(false,false);owned.Add(paintedPathMap);
   Shader.SetGlobalTexture("_EvergrovePathMap",paintedPathMap);RefreshPaintPathGlobals();ClearPaintPathPreview();
  }
  void RefreshPaintPathGlobals(){Shader.SetGlobalVector("_EvergrovePathParams",new Vector4(paintedPathOffset,1f/paintedPathSize,paintedPaths.Count>0?1:0,farm.Count>0?1:0));}
  void ClearPaintPathPreview(){Shader.SetGlobalVector("_EvergrovePathPreview",Vector4.zero);}
  int pathRadius;
  int BrushCost(int id,Vector2Int center){
   int count=0;
   for(int x=-pathRadius;x<=pathRadius;x++)for(int z=-pathRadius;z<=pathRadius;z++){
    if(x*x+z*z>pathRadius*pathRadius)continue;
    var cell=center+new Vector2Int(x,z);
    if(PaintedPathAt(cell)==id-PaintPathFirst+1)continue;
    if(!CanPaintPath(id,cell))return 0;
    count++;
   }
   return count<=ItemCount(id)?count:0;
  }
  void ShowPaintPathPreview(){
   if(BrushCost(buildSelected,buildCell)==0)return;
   EnsurePaintPathArt();Shader.SetGlobalVector("_EvergrovePathPreview",new Vector4(buildCell.x,buildCell.y,buildSelected-PaintPathFirst+1,pathRadius+1));
  }
  bool CanPaintPath(int id,Vector2Int cell){
   if(!PaintPathItem(id)||!PaintCellInBounds(cell)||ItemCount(id)<=0||PaintedPathAt(cell)==id-PaintPathFirst+1||farm.ContainsKey(cell))return false;
   Vector3 p=CellPoint(cell);
   if(CaveReserved(p,.55f)||GoldenRuinReserved(p,.55f)||LighthouseReserved(p,.55f)||BridgeReserved(p,.55f)||blockers.ContainsExpandedXZ(p,.15f))return false;
   for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
    float a=cell.x+x*.48f,b=cell.y+z*.48f;
    if(Bank(a,b)<2.5f||Mathf.Abs(Ground(a,b)-p.y)>.35f)return false;
   }
   return true;
  }
  void SetPaintPathCell(Vector2Int cell,int style,bool upload){
   if(!PaintCellInBounds(cell))return;
   if(style==0)paintedPaths.Remove(cell);else paintedPaths[cell]=style;
   WriteGroundCell(cell);
   if(upload){paintedPathMap.Apply(false,false);RefreshPaintPathGlobals();}
  }
  void WriteGroundCell(Vector2Int cell){
   if(paintedPathMap==null||!PaintCellInBounds(cell))return;
   farm.TryGetValue(cell,out var plot);
   byte soil=plot==null?(byte)0:plot.wet?(byte)255:(byte)128;
   paintedPathMap.SetPixel(cell.x+paintedPathOffset,cell.y+paintedPathOffset,new Color32((byte)(PaintedPathAt(cell)*85),soil,plot!=null&&plot.fertilized?(byte)255:(byte)0,255));
  }
  void MarkFarmGround(Vector2Int cell){WriteGroundCell(cell);farmGroundDirty=true;}
  void FlushFarmGround(){
   if(!farmGroundDirty||paintedPathMap==null)return;
   farmGroundDirty=false;paintedPathMap.Apply(false,false);RefreshPaintPathGlobals();
  }
  void CommitPaintPath(int id,Vector2Int cell){
   int cost=BrushCost(id,cell);if(cost==0)return;
   EnsurePaintPathArt();SetCount(id,ItemCount(id)-cost);
   for(int x=-pathRadius;x<=pathRadius;x++)for(int z=-pathRadius;z<=pathRadius;z++)
    if(x*x+z*z<=pathRadius*pathRadius)SetPaintPathCell(cell+new Vector2Int(x,z),id-PaintPathFirst+1,false);
   paintedPathMap.Apply(false,false);RefreshPaintPathGlobals();
   SyncBag();SaveRoots();PlayGather(pickupClip);
  }
  void ErasePaintPath(Vector2Int cell){
   if(PaintedPathAt(cell)==0){NotifyGather("Não há caminho para apagar");return;}
   SetPaintPathCell(cell,0,true);SaveRoots();NotifyGather("Caminho removido");
  }
  PaintedPathSave[] CapturePaintedPaths(){
   var result=new PaintedPathSave[paintedPaths.Count];int i=0;
   foreach(var kv in paintedPaths)result[i++]=new PaintedPathSave{x=kv.Key.x,z=kv.Key.y,style=kv.Value};
   return result;
  }
  void RestorePaintedPaths(PaintedPathSave[] data){
   if(data==null||data.Length==0)return;
   foreach(var entry in data){
    if(entry==null||entry.style<1||entry.style>3)continue;
    var cell=new Vector2Int(entry.x,entry.z);
    if(!PaintCellInBounds(cell)||farm.ContainsKey(cell)||Bank(cell.x,cell.y)<2.5f)continue;
    SetPaintPathCell(cell,entry.style,false);
   }
   if(paintedPaths.Count>0){EnsurePaintPathArt();paintedPathMap.Apply(false,false);RefreshPaintPathGlobals();}
  }
  // Deterministic periodic value noise. No external image service or physical geometry.
  static uint PaintHash(int x,int y,int seed){unchecked{uint h=(uint)x*374761393u+(uint)y*668265263u+(uint)seed*2246822519u;h=(h^(h>>13))*1274126177u;return h^(h>>16);}}
  static float PaintRand(int x,int y,int seed)=>(PaintHash(x,y,seed)&65535u)/65535f;
  static int PaintMod(int x,int n)=>(x%n+n)%n;
  static float PaintNoise(float u,float v,int freq,int seed){
   float x=u*freq,y=v*freq;int ix=Mathf.FloorToInt(x),iy=Mathf.FloorToInt(y);
   float fx=x-ix,fy=y-iy;fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy);
   int x0=PaintMod(ix,freq),x1=PaintMod(ix+1,freq),y0=PaintMod(iy,freq),y1=PaintMod(iy+1,freq);
   return Mathf.Lerp(Mathf.Lerp(PaintRand(x0,y0,seed),PaintRand(x1,y0,seed),fx),Mathf.Lerp(PaintRand(x0,y1,seed),PaintRand(x1,y1,seed),fx),fy);
  }
  static Color PaintTint(Color c,float shade)=>new Color(Mathf.Clamp01(c.r*shade),Mathf.Clamp01(c.g*shade),Mathf.Clamp01(c.b*shade),1);
  static Color PaintSurfacePixel(int style,float u,float v,out float height){
   float broad=PaintNoise(u,v,5,29),fine=PaintNoise(u,v,28,47),grain=PaintNoise(u,v,112,91);
   if(style==1){
    // Clean, compacted sandy soil: warm muted tones and very subtle fine grain.
    float soft=PaintNoise(u,v,3,118);
    float dust=.985f+(fine-.5f)*.032f+(grain-.5f)*.012f;
    height=.50f+(soft-.5f)*.025f+(fine-.5f)*.008f;
    return PaintTint(Color.Lerp(new Color(.76f,.64f,.49f),new Color(.84f,.73f,.57f),soft),dust);
   }
   // Staggered masonry in world-space: repeatable horizontal joints and alternating rows.
   float row=v*4;int iy=Mathf.FloorToInt(row);float fy=row-iy;
   float col=u*2+((iy&1)==0?0:.5f);int ix=Mathf.FloorToInt(col);float fx=col-ix;
   float jitter=(fine-.5f)*.016f;
   float dx=Mathf.Min(fx,1-fx)*.5f,dy=Mathf.Min(fy,1-fy)*.25f;
   float edge=Mathf.Min(dx,dy)+jitter;
   float stone=Smooth(.006f,.019f,edge);
   float rnd=PaintRand(PaintMod(ix,2),PaintMod(iy,4),style*71);
   Color pale=style==2?new Color(.77f,.69f,.51f):new Color(.75f,.69f,.61f);
   Color dark=style==2?new Color(.49f,.40f,.28f):new Color(.51f,.45f,.39f);
   Color brick=Color.Lerp(dark,pale,.25f+rnd*.65f);
   float chip=Smooth(.50f,.87f,PaintNoise(u,v,19,style*131))*Smooth(.015f,.055f,edge);
   brick=PaintTint(brick,.90f+broad*.13f+fine*.14f+(grain-.5f)*.075f-chip*.065f);
   Color grout=PaintTint(new Color(.79f,.74f,.62f),.92f+fine*.12f);
   float moss=style==2?Smooth(.46f,.72f,PaintNoise(u,v,17,65))*(1-Smooth(.014f,.060f,edge))*.86f:0;
   height=stone*(.62f+fine*.065f+grain*.026f-chip*.035f)+.14f+(.09f*moss);
   return Color.Lerp(Color.Lerp(grout,brick,stone),PaintTint(new Color(.45f,.52f,.25f),.86f+grain*.27f),moss);
  }
  void InitPaintPathIcons(){
   const int n=96;
   for(int style=1;style<=3;style++){
    var pixels=new Color32[n*n];
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
     float u=(x+.5f)/n,v=(y+.5f)/n;
     Color c=PaintSurfacePixel(style,u,v,out _);
     float edge=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
     if(style==1){float f=Smooth(.035f,.17f,edge+(PaintNoise(u,v,13,21)-.5f)*.1f);c=Color.Lerp(new Color(.47f,.60f,.29f),c,f);}
     else if(style==2)c=Color.Lerp(new Color(.46f,.54f,.25f),c,Smooth(.045f,.15f,edge));
     else c=Color.Lerp(new Color(.78f,.72f,.61f),c,Smooth(.06f,.10f,edge));
     c.a=Smooth(.015f,.055f,edge);pixels[y*n+x]=c;
    }
    var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){name=PaintPathKeys[style-1],filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
    // Keep CPU pixels until InitRootsArt measures the alpha bounds and releases them.
    tex.SetPixels32(pixels);tex.Apply(false,false);gatherIcons[PaintPathKeys[style-1]]=tex;owned.Add(tex);
   }
  }
  void EnsurePaintPathArt(){
   if(paintedPathArtReady)return;
   const int n=512;
   for(int style=1;style<=3;style++){
    var albedo=new Color32[n*n];var normals=new Color32[n*n];var heights=new float[n*n];
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){int i=y*n+x;albedo[i]=PaintSurfacePixel(style,(x+.5f)/n,(y+.5f)/n,out heights[i]);}
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
     float dx=heights[y*n+((x+1)%n)]-heights[y*n+((x+n-1)%n)];
     float dz=heights[((y+1)%n)*n+x]-heights[((y+n-1)%n)*n+x];
     // Encoded world-aligned tangent perturbation, with periodic finite differences.
     Vector3 normal=new Vector3(-dx*(style==1?.85f:3.8f),-dz*(style==1?.85f:3.8f),1).normalized;
     normals[y*n+x]=new Color(normal.x*.5f+.5f,normal.y*.5f+.5f,normal.z*.5f+.5f,1);
    }
    var a=new Texture2D(n,n,TextureFormat.RGBA32,true,false){name=PaintPathKeys[style-1]+" albedo",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat,anisoLevel=2};
    var b=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name=PaintPathKeys[style-1]+" normal",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat,anisoLevel=2};
    a.SetPixels32(albedo);a.Apply(true,true);b.SetPixels32(normals);b.Apply(true,true);owned.Add(a);owned.Add(b);
    Shader.SetGlobalTexture("_EvergrovePathAlbedo"+style,a);Shader.SetGlobalTexture("_EvergrovePathNormal"+style,b);
   }
   paintedPathArtReady=true;
  }
 }
}
