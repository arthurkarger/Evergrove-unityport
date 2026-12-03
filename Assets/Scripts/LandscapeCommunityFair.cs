using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  Transform fairRoot,fairVendor,pooledVendor;
  int fairDate=-1,fairSeason;
  float fairScan;
  bool festival,fairShopping;
  readonly List<Bounds> fairObstacles=new List<Bounds>();
  static readonly string[] fairNames={"Festival da Primavera","Festival de Verão","Festival da Colheita","Festival das Luzes"};
  static readonly string[] greetings={"As primeiras flores abriram para a feira.","Guardei um lugar no piquenique das lanternas.","A colheita rendeu abóboras para toda a praça.","Veja como as luzes brilham na neve."};
  string FairGreeting=>festival?greetings[fairSeason]:"Hoje o mercador trouxe produtos da estação.";
  static readonly int[,] fairStock={
   {42,41,40,49},
   {CreativeFirst+8,CreativeFirst+3,CreativeFirst+9,CreativeFirst+1},
   {CreativeFirst+12,CreativeFirst+16,CreativeFirst+13,CreativeFirst},
   {CreativeFirst+6,CreativeFirst+15,CreativeFirst+27,CreativeFirst+20}
  };
  int FairItem(int row)=>fairStock[row,fairSeason];
  int FairPrice(int row)=>row==0?25:row==1?95:row==2?185:270;
  bool FairNear=>fairVendor!=null&&GatherDistance(player.position,fairVendor.position)<2.3f&&!HomeInside&&!buildOpen&&!titleOpen;
  Rect FairButton(){var q=GatherGuiPoint(cam.WorldToScreenPoint(fairVendor.position+Vector3.up*1.9f));return new Rect(q.x-82,q.y-24,164,42);}
  bool FairClear(Vector3 p){
   for(int x=-4;x<=4;x++)for(int z=-3;z<=3;z++){
    Vector3 q=p+new Vector3(x,0,z);
    if(Mathf.Abs(q.x)>=Extent-1||Mathf.Abs(q.z)>=Extent-1||Bank(q.x,q.z)<3.5f||Path(q.x,q.z)||BridgeReserved(q,.65f)||LighthouseReserved(q,.7f)||GoldenRuinReserved(q,.7f)||blockers.IntersectsCircle(q,.72f)||NpcNearPoint(q,.75f)||GatherDistance(player.position,q)<1||Mathf.Abs(Ground(q.x,q.z)-p.y)>.22f)return false;
    var cell=new Vector2Int(Mathf.RoundToInt(q.x),Mathf.RoundToInt(q.z));if(farm.ContainsKey(cell)||PaintedPathAt(cell)!=0)return false;
   }
   foreach(var c in placedCrafts)if(Mathf.Abs(c.position.x-p.x)<5.5f&&Mathf.Abs(c.position.z-p.z)<4.8f)return false;
   foreach(var drop in gatherDrops)if(drop.root!=null&&Mathf.Abs(drop.point.x-p.x)<4.6f&&Mathf.Abs(drop.point.z-p.z)<3.6f)return false;
   foreach(var h in houseLots)if(GatherDistance(HouseDoor(h),p)<6.5f)return false;
   return true;
  }
  void CloseFair(){
   foreach(var b in fairObstacles)blockers.Remove(b);fairObstacles.Clear();
   if(fairRoot!=null){
    villageStops.RemoveAll(s=>s.root==null||s.root.IsChildOf(fairRoot));
    foreach(var a in npcActors.Values)if(a.visit!=null&&(a.visit.root==null||a.visit.root.IsChildOf(fairRoot))){a.visit=null;a.scheduleGoalSet=false;a.moving=false;a.route=null;}
    if(fairVendor!=null){fairVendor.SetParent(landscape,true);fairVendor.gameObject.SetActive(false);}
    fairRoot.gameObject.SetActive(false);Destroy(fairRoot.gameObject);fairRoot=null;fairVendor=null;
   }
   if(fairShopping)CloseEventShop();fairDate=-1;
  }
  void UpdateCommunityFair(float dt){
   fairScan-=dt;if(fairScan>0)return;fairScan=fairRoot==null?8:2;
   int season=SeasonIndex(day);bool special=(day-1)%SeasonDays==13;
   bool evening=special&&(season==1||season==3);
   if(buildOpen||Stormy||day%7!=0||EventHour<(evening?16:9)||EventHour>=(evening?21:18)){if(fairRoot!=null)CloseFair();return;}
   if(fairDate==day&&fairSeason==season)return;
   if(fairRoot!=null)CloseFair();
   if(houseLots.Count==0)return;
   // Probe around inhabited lots, deterministically, so a reload finds the same clearing when available.
   for(int j=0;j<32;j++){
    var lot=houseLots[(day+j)%houseLots.Count];float angle=(day*19+j*137.5f)*Mathf.Deg2Rad;
    var p=lot.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(6+j%5*2);
    p.x=Mathf.Round(p.x);p.z=Mathf.Round(p.z);p.y=Ground(p.x,p.z);
    if(!FairClear(p))continue;
    fairDate=day;fairSeason=season;festival=special;
    fairRoot=Pivot(special?fairNames[season]:"Feira comunitária",landscape,p);
    void Stand(int item,float x,float z){
     var point=p+new Vector3(x,0,z);point.y=Ground(point.x,point.z);
     var t=Pivot("Temporary village stall",fairRoot,point-p);
     RenderVillageDecor(item,t);IndexVillageStop(item,t);
     var h=DecorHalf(item,0);var bounds=new Bounds(point+Vector3.up*.5f,new Vector3(h.x*2,1,h.y*2));
     fairObstacles.Add(bounds);blockers.Add(bounds);
     if(item==CreativeFirst||item==CreativeFirst+1)CreateVillageLamp(t);
    }
    Stand(CreativeFirst+new[]{12,13,9,13}[season],-2,0);
    Stand(CreativeFirst+(special?new[]{6,16,12,0}[season]:10),2,0);
    if(special&&(season==2||season==3)){
     var accent=Pivot("Seasonal display",fairRoot,new Vector3(0,0,1.65f));
     LoadHouseMesh(accent,season==2?"harvest_pumpkins":"winter_snowfolk","CreativeArt/");
     var b=new Bounds(accent.position+Vector3.up*.4f,new Vector3(1,.8f,.8f));blockers.Add(b);fairObstacles.Add(b);
    }
    if(special&&season==1)Stand(CreativeFirst+1,0,2);
    if(pooledVendor==null){
     pooledVendor=Pivot("Visiting stallholder",landscape,Vector3.zero);
     var visual=Pivot("Merchant visual",pooledVendor,Vector3.zero);
     LoadApprovedBody(visual,"ResidentArtV2/merchant",new NpcActor{root=pooledVendor,visual=visual});
    }
    fairVendor=pooledVendor;fairVendor.SetParent(fairRoot,false);fairVendor.localPosition=new Vector3(-3.35f,0,1.25f);fairVendor.gameObject.SetActive(true);
    var vendorBounds=new Bounds(fairVendor.position+Vector3.up*.65f,new Vector3(.54f,1.3f,.54f));blockers.Add(vendorBounds);fairObstacles.Add(vendorBounds);
    return;
   }
  }
 }
}
