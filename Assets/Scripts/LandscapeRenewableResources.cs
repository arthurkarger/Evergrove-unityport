using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int SaplingId=77,SaplingDrop=9;
  [Serializable] sealed class PlantedTree {
   public int x,z,plantedDay;public bool mature;
   [NonSerialized] public Transform visual;
   [NonSerialized] public Bounds reserved;
  }
  sealed class NaturalResource {
   public string id,key;public Vector2 point;public float height,angle;public bool iron;
  }
  readonly List<NaturalResource> naturalResources=new List<NaturalResource>();
  readonly List<Vector3> naturalBranches=new List<Vector3>();
  readonly List<PlantedTree> plantedTrees=new List<PlantedTree>();
  bool SelectedSapling=>activeQuick>=0&&activeQuick<QuickSize&&bagIds[BagSize+activeQuick]==SaplingId&&ItemCount(SaplingId)>0;
  static uint ResourceHash(Vector3 p){
   unchecked{uint n=(uint)Mathf.RoundToInt(p.x*100)*73856093u^(uint)Mathf.RoundToInt(p.z*100)*19349663u;n^=n>>16;n*=0x7feb352du;n^=n>>15;return n;}
  }
  // Keep the original deterministic world layout: thin only after generation,
  // never change the RNG sequence or move an existing resource.
  void PrepareRenewableResources(){
   for(int i=gatherNodes.Count-1;i>=0;i--){
    var n=gatherNodes[i];var p=n.root.position;
    if(n.tree&&BiomeAt(p.x,p.z)==Biome.Forest&&ResourceHash(p)%100u<7u){
     blockers.Remove(n.obstacle);n.root.gameObject.SetActive(false);Destroy(n.root.gameObject);gatherNodes.RemoveAt(i);continue;
    }
    naturalResources.Add(new NaturalResource{id=n.modelId,key=NodeKey(p),point=new Vector2(p.x,p.z),height=n.modelHeight,angle=n.modelAngle,iron=n.iron});
   }
   for(int i=gatherDrops.Count-1;i>=0;i--){
    var d=gatherDrops[i];if(d.kind!=1)continue;
    if(ResourceHash(d.point)%100u<38u){d.root.gameObject.SetActive(false);Destroy(d.root.gameObject);gatherDrops.RemoveAt(i);}
    else naturalBranches.Add(d.point);
   }
  }
  bool TreeGroundFree(Vector3 p,float radius,bool planting,bool ignoreLooseDrops=false){
   if(HighlandAccess(p.x,p.z,radius)||HighlandFace(p.x,p.z))return false;
   if(LighthouseReserved(p,radius)||GoldenRuinReserved(p,radius)||Bank(p.x,p.z)<1.5f||BridgeReserved(p,radius)||Mathf.Abs(p.x)>Extent-1||Mathf.Abs(p.z)>Extent-1)return false;
   if(blockers.IntersectsCircle(p,radius)||NpcNearPoint(p,radius+.25f))return false;
   Vector3 user=HomeInside?homeReturn:player.position;
   if(GatherDistance(user,p)<(planting?.65f:1.4f))return false;
   foreach(var f in farm.Values)if(GatherDistance(new Vector3(f.x,0,f.z),p)<radius+.6f)return false;
   if(!ignoreLooseDrops)foreach(var d in gatherDrops)if(d.root!=null&&GatherDistance(d.point,p)<radius+.2f)return false;
   foreach(var c in placedCrafts)if(GatherDistance(c.position,p)<radius+.65f)return false;
   foreach(var b in benchPoints)if(GatherDistance(b,p)<radius+.6f)return false;
   return true;
  }
  void RenewNaturalResources(){
   // Restoring a node never moves it or overwrites a new player-built object.
   // Existing damaged nodes heal every day, and missing ones return when clear.
   // A day can roll over while a chopped tree is still playing its fall animation.
   // Retire the depleted visual before rebuilding the same deterministic resource.
   for(int i=gatherNodes.Count-1;i>=0;i--){
    var n=gatherNodes[i];
    if(n.hp>0){n.hp=GatherNodeMaxHp;continue;}
    if(n.root!=null){n.root.gameObject.SetActive(false);Destroy(n.root.gameObject);}
    gatherNodes.RemoveAt(i);
   }
   if(removedNodes.Count==0)return;
   foreach(var r in naturalResources){
    if(!removedNodes.Contains(r.key))continue;
    var p=new Vector3(r.point.x,Ground(r.point.x,r.point.y),r.point.y);
    if(!TreeGroundFree(p,(r.id=="mineable_rock"||r.id=="copper_rock")?.65f:.55f,false,true))continue;
    if(Model(r.id,r.point,r.height,r.angle,r.iron)){removedNodes.Remove(r.key);}
   }
  }
  void RenewNaturalBranches(){
   int count=0;foreach(var d in gatherDrops)if(d.kind==1&&d.root!=null)count++;
   int cap=naturalBranches.Count;if(count>=cap)return;
   foreach(var p in naturalBranches){
    if(count>=cap)break;
    if(!TreeGroundFree(p,.35f,false))continue;
    bool near=false;foreach(var d in gatherDrops)if(d.root!=null&&GatherDistance(p,d.point)<1.0f){near=true;break;}
    if(near)continue;SpawnGatherDrop(1,p);count++;
   }
  }
  void SaplingArt(Transform root,int age){
   // Young trees use the same botanical palette, with very small geometry.
   float h=age==0?.28f:age==1?.55f:.95f;
   GatherPrimitive(PrimitiveType.Cylinder,root,new Vector3(0,h*.42f,0),new Vector3(.055f,h*.42f,.055f),Quaternion.identity,"9b7648");
   for(int i=0;i<4;i++){
    float a=i*90*Mathf.Deg2Rad;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
    var leaf=GatherPrimitive(PrimitiveType.Sphere,root,d*h*.23f+Vector3.up*h*(.65f+.06f*(i%2)),new Vector3(h*.48f,h*.18f,h*.24f),Quaternion.Euler(0,-i*90,23),"6eaa4d");
    leaf.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
  }
  void RenderSapling(PlantedTree t){
   if(t.visual!=null){t.visual.gameObject.SetActive(false);Destroy(t.visual.gameObject);blockers.Remove(t.reserved);}
   var p=CellPoint(new Vector2Int(t.x,t.z));t.visual=Pivot("Broto de árvore",landscape,p);
   t.reserved=new Bounds(p+Vector3.up*.5f,new Vector3(.65f,1,.65f));blockers.Add(t.reserved);
   SaplingArt(t.visual,Mathf.Clamp(day-t.plantedDay,0,2));
  }
  bool PlantSapling(){
   if(HomeInside||player==null)return false;
   if(ItemCount(SaplingId)<=0)return false;
   var cell=TargetCell();var p=CellPoint(cell);
   if(!TreeGroundFree(p,.65f,true)){NotifyGather("Escolha um espaço livre para plantar");return false;}
   var t=new PlantedTree{x=cell.x,z=cell.y,plantedDay=day};
   plantedTrees.Add(t);RenderSapling(t);SetCount(SaplingId,ItemCount(SaplingId)-1);SyncBag();NotifyGather("Broto plantado! Cresce em 3 dias.");PlayGather(pickupClip);SaveRoots();return true;
  }
  bool GrowPlantedTree(PlantedTree t){
   var point=new Vector2(t.x,t.z);
   // A mature tree uses the existing Blender tree variant appropriate to its biome.
   if(!Model("tree",point,3.4f,(int)(ResourceHash(new Vector3(t.x,0,t.z))%360u)))return false;
   var n=gatherNodes[gatherNodes.Count-1];n.planted=t;t.mature=true;t.visual=null;return true;
  }
  void AdvancePlantedTrees(){
   foreach(var t in plantedTrees){
    if(t.mature)continue;
    if(day-t.plantedDay<3){RenderSapling(t);continue;}
    if(t.visual!=null){t.visual.gameObject.SetActive(false);Destroy(t.visual.gameObject);blockers.Remove(t.reserved);t.visual=null;}
    if(!GrowPlantedTree(t))RenderSapling(t);
   }
  }
  void RestorePlantedTrees(PlantedTree[] saved,Dictionary<string,int> damaged){
   if(saved==null)return;
   foreach(var t in saved){
    if(t==null||Mathf.Abs((float)t.x)>Extent-1||Mathf.Abs((float)t.z)>Extent-1||plantedTrees.Exists(o=>o.x==t.x&&o.z==t.z))continue;
    t.plantedDay=Mathf.Clamp(t.plantedDay,1,day);plantedTrees.Add(t);
    if(t.mature||day-t.plantedDay>=3){
     if(GrowPlantedTree(t)){var n=gatherNodes[gatherNodes.Count-1];if(damaged.TryGetValue(NodeKey(n.root.position),out var hp))n.hp=Mathf.Clamp(hp,1,GatherNodeMaxHp);continue;}
    }
    t.mature=false;RenderSapling(t);
   }
  }
  void InitSaplingIcon(){ItemArt("tree_sapling",p=>{p.Line(50,88,50,38,7,"986d44");p.Ell(33,40,35,20,"70a94a",28);p.Ell(66,28,36,20,"8fc45a",-30);p.Ell(50,85,31,11,"a88158",0);});}
 }
}
