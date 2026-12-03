using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int CreativeFirst=PaintPathLast+1,CreativeLast=CreativeFirst+28;
  static bool CreativeItem(int id)=>id>=CreativeFirst&&id<=CreativeLast;
  static readonly string[] creativeKeys={"ch_festoon","ch_garden_lantern","ch_hanging_lantern","ch_candle_ring","ch_vine","ch_curved_hedge","ch_flower_arch","ch_ornamental_tree","ch_blossom_shrub","ch_produce_stall","ch_showcase","ch_shop_awning","ch_florist_cart","ch_coffee_kiosk","ch_swing","ch_hammock","ch_picnic_table","ch_garden_chair","ch_birdbath","ch_pergola","ch_gazebo","ch_fieldstone_wall","ch_footbridge","ch_lotus_fountain","ch_mailbox","ch_signpost","ch_sorting_bin","ch_plaza_clock","ch_community_board"};
  static readonly string[] creativeNames={"Cordão de luzes âmbar","Lanterna de alameda","Lanterna de gancho","Velas de cera de abelha","Treliça com trepadeira","Sebe em curva","Arco de flores silvestres","Árvore de jardim florida","Arbusto de flores rosadas","Barraca de hortaliças","Vitrine de cerâmica","Toldo listrado","Carrinho de flores","Barraca de café","Balanço de corda","Rede de jardim","Mesa de piquenique comprida","Cadeira de ripas verdes","Bebedouro de pássaros","Pérgola de cedro","Gazebo octogonal","Muro de pedra arredondada","Ponte ornamental arqueada","Fonte de lótus","Caixa de correio verde","Placa de jardim","Lixeira de praça","Relógio de praça","Mural da comunidade"};
  static readonly Vector2[] creativeHalf={new Vector2(1.105f,0.120f),new Vector2(0.180f,0.180f),new Vector2(0.570f,0.180f),new Vector2(0.330f,0.330f),new Vector2(0.485f,0.245f),new Vector2(1.112f,0.713f),new Vector2(1.076f,0.215f),new Vector2(0.877f,0.879f),new Vector2(0.667f,0.642f),new Vector2(0.971f,0.621f),new Vector2(0.865f,0.500f),new Vector2(0.971f,0.621f),new Vector2(0.865f,0.500f),new Vector2(0.971f,0.621f),new Vector2(1.360f,0.780f),new Vector2(1.360f,0.780f),new Vector2(0.890f,0.720f),new Vector2(0.325f,0.397f),new Vector2(0.490f,0.490f),new Vector2(1.360f,0.910f),new Vector2(1.650f,1.650f),new Vector2(0.888f,0.193f),new Vector2(0.955f,0.470f),new Vector2(0.850f,0.850f),new Vector2(0.312f,0.224f),new Vector2(0.390f,0.120f),new Vector2(0.380f,0.380f),new Vector2(0.370f,0.185f),new Vector2(0.757f,0.295f)};
  [Serializable] sealed class ReliefPoint {public int x,z,steps;}
  static readonly Dictionary<Vector2Int,int> relief=new Dictionary<Vector2Int,int>();
  readonly List<Mesh> reliefTerrain=new List<Mesh>(),reliefGrass=new List<Mesh>();
  static readonly HashSet<Vector2Int> waterways=new HashSet<Vector2Int>();
  readonly HashSet<Vector2Int> waterTileOrigins=new HashSet<Vector2Int>();
  Material villageWaterMaterial;
  static float CanalDistance(float x,float z){
   if(waterways.Count==0)return 100;
   int cx=Mathf.RoundToInt(x*.5f),cz=Mathf.RoundToInt(z*.5f);float d=100;
   for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
    var node=new Vector2Int(cx+i,cz+j);if(!waterways.Contains(node))continue;
    float dx=x-node.x*2,dz=z-node.y*2;d=Mathf.Min(d,dx*dx+dz*dz);
   }
   return d>=100?100:Mathf.Sqrt(d)-1.55f;
  }
  static float CanalGround(float x,float z){
   float natural=NaturalGround(x,z)+Relief(x,z);
   if(waterways.Count==0)return natural;
   float d=CanalDistance(x,z);
   if(d>=1)return natural;
   float datum=WaterDatum(x,z);float bed=d<0?datum+Mathf.Max(-1.25f,d*.8f):Mathf.Lerp(datum,natural,Mathf.SmoothStep(0,1,d));
   return Mathf.Min(bed,natural);
  }
  void RefreshChannel(Vector2Int node){
   int size=shorelineMap.width;float toPixel=size/(2*Extent);float x=node.x*2,z=node.y*2;
   int x0=Mathf.Max(0,Mathf.FloorToInt((x-4+Extent)*toPixel)),x1=Mathf.Min(size-1,Mathf.CeilToInt((x+4+Extent)*toPixel));
   int z0=Mathf.Max(0,Mathf.FloorToInt((z-4+Extent)*toPixel)),z1=Mathf.Min(size-1,Mathf.CeilToInt((z+4+Extent)*toPixel));
   for(int j=z0;j<=z1;j++)for(int i=x0;i<=x1;i++){
    float a=(i+.5f)/toPixel-Extent,b=(j+.5f)/toPixel-Extent;
    float coast=Coast(a,b),inland=Inland(a,b),v=Mathf.Clamp01(Mathf.Min(coast,inland)/16+.5f);
    shorelineMap.SetPixel(i,j,new Color(v,Smooth(.05f,1.4f,inland-coast),v,1));
   }
   int tile=LightweightRendering?8:16,n=LightweightRendering?12:32;
   for(int j=Mathf.FloorToInt((z-3)/tile);j<=Mathf.FloorToInt((z+3)/tile);j++)
    for(int i=Mathf.FloorToInt((x-3)/tile);i<=Mathf.FloorToInt((x+3)/tile);i++){
     var origin=new Vector2Int(i*tile,j*tile);
     if(!waterTileOrigins.Contains(origin))WaterTile(villageWaterMaterial,origin.x,origin.y,origin.x+tile,origin.y+tile,n,n,true);
    }
  }
  int landscapeTool;
  static int ReliefAt(int x,int z)=>relief.TryGetValue(new Vector2Int(x,z),out var value)?value:0;
  static float Relief(float x,float z){
   if(relief.Count==0)return 0;
   x*=.5f;z*=.5f;int a=Mathf.FloorToInt(x),b=Mathf.FloorToInt(z);
   float u=Mathf.SmoothStep(0,1,x-a),v=Mathf.SmoothStep(0,1,z-b);
   return .32f*Mathf.Lerp(Mathf.Lerp(ReliefAt(a,b),ReliefAt(a+1,b),u),Mathf.Lerp(ReliefAt(a,b+1),ReliefAt(a+1,b+1),u),v);
  }
  ReliefPoint[] CaptureRelief(){
   var points=new List<ReliefPoint>(relief.Count);
   foreach(var pair in relief)points.Add(new ReliefPoint{x=pair.Key.x,z=pair.Key.y,steps=pair.Value});
   return points.ToArray();
  }
  void RestoreRelief(ReliefPoint[] saved,Vector2Int[] channels){
   if(channels!=null){
    foreach(var node in channels)if(Math.Abs((long)node.x)*2<Extent-3&&Math.Abs((long)node.y)*2<Extent-3)waterways.Add(node);
    foreach(var node in waterways)RefreshChannel(node);
    if(waterways.Count>0)shorelineMap.Apply(false,false);
   }
   if(saved==null)saved=Array.Empty<ReliefPoint>();
   foreach(var p in saved)if(p!=null&&Math.Abs((long)p.x)*2<Extent&&Math.Abs((long)p.z)*2<Extent&&p.steps!=0&&p.steps>=-6&&p.steps<=6)
    relief[new Vector2Int(p.x,p.z)]=p.steps;
   if(relief.Count>0||waterways.Count>0){
    foreach(var node in waterways)UpdateCascade(node);
    RefreshRelief(Vector2.zero,true);
    foreach(var mesh in reliefGrass){var v=mesh.vertices;for(int i=0;i<v.Length;i++)v[i].y+=Ground(v[i].x,v[i].z)-NaturalGround(v[i].x,v[i].z);mesh.vertices=v;mesh.RecalculateBounds();}
   }
  }
  void RefreshRelief(Vector2 center,bool all){
   foreach(var mesh in reliefTerrain){
    var bounds=mesh.bounds;if(!all&&(bounds.max.x<center.x-3||bounds.min.x>center.x+3||bounds.max.z<center.y-3||bounds.min.z>center.y+3))continue;
    var v=mesh.vertices;var normals=mesh.normals;var colors=mesh.colors;
    for(int i=0;i<v.Length;i++){
     float x=v[i].x,z=v[i].z;
     if(!all&&(Mathf.Abs(x-center.x)>3.5f||Mathf.Abs(z-center.y)>3.5f))continue;
     v[i].y=Ground(x,z);colors[i]=TerrainColor(x,z);normals[i]=new Vector3(Ground(x-.1f,z)-Ground(x+.1f,z),.2f,Ground(x,z-.1f)-Ground(x,z+.1f)).normalized;
    }
    mesh.vertices=v;mesh.normals=normals;mesh.colors=colors;mesh.RecalculateBounds();
   }
  }
  Rect ReliefButton(int index){var r=BuildExit();r.y+=58*(index+1);return r;}
  static readonly string[] reliefLabels={"Paisagismo","Elevar","Rebaixar","Nivelar","Escavar água","Aterrar água","Rampa"};
  bool ReliefAllowed(Vector2Int node){
   var p=new Vector3(node.x*2,0,node.y*2);
   if(HighlandAccess(p.x,p.z,3)||HighlandFace(p.x,p.z)||Mathf.Abs(p.x)>Extent-4||Mathf.Abs(p.z)>Extent-4||(Coast(p.x,p.z)<5||NaturalInland(p.x,p.z)<(landscapeTool==4||landscapeTool==5?.1f:5f))||blockers.IntersectsCircle(p,3.4f)||NpcNearPoint(p,3.4f)||GatherDistance(player.position,p)<3.4f||BridgeReserved(p,3.4f)||GoldenRuinReserved(p,3.4f)||LighthouseReserved(p,3.4f))return false;
   foreach(var lot in houseLots)if(GatherDistance(HouseDoor(lot),p)<5)return false;
   foreach(var craft in placedCrafts)if(GatherDistance(craft.position,p)<4)return false;
   for(int x=-3;x<=3;x++)for(int z=-3;z<=3;z++)if(PaintedPathAt(new Vector2Int(node.x*2+x,node.y*2+z))!=0)return false;
   foreach(var drop in gatherDrops)if(drop.root!=null&&GatherDistance(drop.point,p)<3.4f)return false;
   foreach(var plot in farm.Keys)if((new Vector2(plot.x-p.x,plot.y-p.z)).sqrMagnitude<12)return false;
   return true;
  }
  void Sculpt(){
   var node=new Vector2Int(Mathf.RoundToInt(buildCell.x*.5f),Mathf.RoundToInt(buildCell.y*.5f));
   if(!ReliefAllowed(node)){NotifyGather("Local indisponível");return;}
   if(landscapeTool==6){
    Vector2Int dir=buildRotation==0?Vector2Int.up:buildRotation==1?Vector2Int.right:buildRotation==2?Vector2Int.down:Vector2Int.left;
    var mid=node+dir;var end=mid+dir;
    if(CanalDistance(node.x*2,node.y*2)<1||!ReliefAllowed(mid)||!ReliefAllowed(end)||CanalDistance(mid.x*2,mid.y*2)<1||CanalDistance(end.x*2,end.y*2)<1){NotifyGather("Local indisponível");return;}
    int baseSteps=ReliefAt(node.x,node.y);SetRelief(mid,Mathf.Clamp(baseSteps+1,-6,6));SetRelief(end,Mathf.Clamp(baseSteps+2,-6,6));
    buildGridCenter=new Vector2Int(int.MinValue,int.MinValue);RefreshBuildVisuals();SaveRoots();return;
   }
   if(landscapeTool>=4){
    bool dig=landscapeTool==4;if(waterways.Contains(node)==dig)return;
    Vector2 center=new Vector2(node.x*2,node.y*2);
    var affected=new Dictionary<Mesh,Vector3[]>();
    foreach(var m in reliefGrass){var b=m.bounds;if(b.max.x<center.x-3||b.min.x>center.x+3||b.max.z<center.y-3||b.min.z>center.y+3)continue;
     var v=m.vertices;for(int i=0;i<v.Length;i++)v[i].y-=Ground(v[i].x,v[i].z);affected[m]=v;}
    if(dig)waterways.Add(node);else waterways.Remove(node);
    foreach(var entry in affected){var v=entry.Value;for(int i=0;i<v.Length;i++)v[i].y+=Ground(v[i].x,v[i].z);entry.Key.vertices=v;entry.Key.RecalculateBounds();}
    RefreshChannel(node);CascadeNeighbours(node);shorelineMap.Apply(false,false);RefreshRelief(center,false);
    buildGridCenter=new Vector2Int(int.MinValue,int.MinValue);RefreshBuildVisuals();SaveRoots();return;
   }
   if(CanalDistance(node.x*2,node.y*2)<0f)return;
   int old=ReliefAt(node.x,node.y),value=landscapeTool==3?0:Mathf.Clamp(old+(landscapeTool==1?1:-1),-6,6);
   if(value==old)return;
   // Keep dry land above the water plane until a water brush is selected.
   if(Ground(node.x*2,node.y*2)+(value-old)*.32f<WaterY+.15f)return;
   SetRelief(node,value);
   buildGridCenter=new Vector2Int(int.MinValue,int.MinValue);RefreshBuildVisuals();SaveRoots();
  }
  void SetRelief(Vector2Int node,int value){
   int old=ReliefAt(node.x,node.y);
   if(value==old)return;
   if(value==0)relief.Remove(node);else relief[node]=value;
   foreach(var mesh in reliefGrass){
    var bounds=mesh.bounds;float x=node.x*2,z=node.y*2;
    if(bounds.max.x<x-2||bounds.min.x>x+2||bounds.max.z<z-2||bounds.min.z>z+2)continue;
    OffsetGrass(mesh,node,value-old);
   }
   CascadeNeighbours(node);RefreshRelief(new Vector2(node.x*2,node.y*2),false);
  }
  static void OffsetGrass(Mesh mesh,Vector2Int node,int delta){
   var verts=mesh.vertices;
   for(int i=0;i<verts.Length;i++){float u=Mathf.Max(0,1-Mathf.Abs(verts[i].x*.5f-node.x)),v=Mathf.Max(0,1-Mathf.Abs(verts[i].z*.5f-node.y));
    if(u>0&&v>0)verts[i].y+=delta*.32f*Mathf.SmoothStep(0,1,u)*Mathf.SmoothStep(0,1,v)*Mathf.SmoothStep(0,1,CanalDistance(verts[i].x,verts[i].z));}
   mesh.vertices=verts;mesh.RecalculateBounds();
  }
 }
}
