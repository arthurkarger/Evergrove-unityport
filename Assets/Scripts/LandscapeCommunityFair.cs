using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  Transform fairRoot,fairVendor,pooledVendor;
  int fairDate=-1,fairSeason;
  float fairScan;
  int fairCompletedWeek,fairOpenedDay,fairStockWeek,fairSoldMask,fairChallengeWeek,fairChallengeBase,fairRewardWeek;
  bool fairSiteSaved,fairCompact;
  Vector3 fairSite;
  int FairWeek=>day/7;
  bool FairPending=>FairWeek>0&&fairCompletedWeek<FairWeek;
  bool FairAttendance=>fairRoot!=null&&!Stormy;
  bool FairChallenge=>FairWeek>0&&FairWeek%2==0;
  int FairChallengeKind=>(Mathf.Max(2,FairWeek)/2-1)%3;
  int FairChallengeTarget=>FairChallengeKind==2?4:3;
  int FairChallengeTotal()=>FairChallengeKind==0?TotalFishCaught():FairChallengeKind==1?TotalBugsCaught():harvested;
  string FairChallengeName=>FairChallengeKind==0?"Pesca":FairChallengeKind==1?"Insetos":"Colheita";
  string FairChallengeStatus()=>!FairChallenge?"":fairRewardWeek==FairWeek?" • Prêmio recebido": " • "+FairChallengeName+" "+(fairChallengeWeek==FairWeek?Mathf.Clamp(FairChallengeTotal()-fairChallengeBase,0,FairChallengeTarget):0)+"/"+FairChallengeTarget;
  string FairNotice(){
   if(FairPending){if(Stormy)return "Feira adiada pela tempestade";if(fairRoot!=null)return "Feira aberta"+FairChallengeStatus();return "Feira pendente • próxima abertura 9h"+FairChallengeStatus();}
   int next=(FairWeek+1)*7;return day==next-1?"Amanhã: feira comunitária!":"Próxima feira: dia "+next;
  }
  void FairChallengeTick(){if(!FairAttendance||!FairChallenge||fairChallengeWeek!=FairWeek||fairRewardWeek==FairWeek)return;if(FairChallengeTotal()-fairChallengeBase<FairChallengeTarget||leaves>int.MaxValue-250)return;leaves+=250;fairRewardWeek=FairWeek;SaveRoots();NotifyGather("Desafio da feira concluído! +250 folhas");}
  bool FairSold(int row)=>(fairSoldMask&(1<<row))!=0;
  void FairCloseDay(){if(fairOpenedDay!=day||!FairPending)return;FairChallengeTick();fairCompletedWeek=FairWeek;fairOpenedDay=0;CloseFair();SaveRoots();}
  void FairBeforeDayAdvance(){if(fairOpenedDay==day&&!Stormy)FairCloseDay();else if(fairRoot!=null)CloseFair();}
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
  int FairItem(int row)=>row==3?CreativeFirst+new[]{6,15,16,20,27,23,19,17}[(FairWeek+fairSeason*2)%8]:fairStock[row,fairSeason];
  int FairPrice(int row)=>row==0?25:row==1?95:row==2?185:270;
  bool FairNear=>fairVendor!=null&&GatherDistance(player.position,fairVendor.position)<2.3f&&!HomeInside&&!buildOpen&&!titleOpen;
  Rect FairButton(){var q=GatherGuiPoint(cam.WorldToScreenPoint(fairVendor.position+Vector3.up*1.9f));return new Rect(q.x-82,q.y-24,164,42);}
  // Only the stall footprints must be empty. Existing paths are useful for visitors.
  bool FairPad(Vector3 p,float radius,bool dynamic){
   if(Mathf.Abs(p.x)>=Extent-2||Mathf.Abs(p.z)>=Extent-2||Bank(p.x,p.z)<1.8f+radius||BridgeReserved(p,radius)||LighthouseReserved(p,radius)||GoldenRuinReserved(p,radius)||blockers.IntersectsCircle(p,radius))return false;
   for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
    var q=p+new Vector3(x*radius,0,z*radius);
    if(Bank(q.x,q.z)<1.2f||Mathf.Abs(Ground(q.x,q.z)-Ground(p.x,p.z))>.32f||farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(q.x),Mathf.RoundToInt(q.z))))return false;
   }
   foreach(var c in placedCrafts)if(GatherDistance(c.position,p)<radius+1.1f)return false;
   if(dynamic&&(NpcNearPoint(p,radius+.3f)||!HomeInside&&GatherDistance(player.position,p)<radius+.5f))return false;
   return true;
  }
  bool FairClear(Vector3 p,bool compact,bool dynamic){
   if(!FairPad(p+new Vector3(compact?0:-2,0,0),1.15f,dynamic))return false;
   if(!compact&&!FairPad(p+new Vector3(2,0,0),1.15f,dynamic))return false;
   if(!FairPad(p+new Vector3(compact?-1.6f:-3.35f,0,1.25f),.45f,dynamic))return false;
   int open=0;for(int i=0;i<12;i++){float a=i*Mathf.PI/6;var q=p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*2.8f;if(Mathf.Abs(q.x)<Extent-1&&Mathf.Abs(q.z)<Extent-1&&Walkable(q)&&ResidentPlotClear(q))open++;}
   return open>=3;
  }
  bool FindFairSite(out Vector3 p,out bool compact){
   p=fairSite;compact=fairCompact;
   if(fairSiteSaved&&FairClear(p,compact,false))return FairClear(p,compact,true);
   // Fixed deterministic site, changed only if building or terrain makes it unusable.
   // Prefer a full market near homes; allow a single-stall market in dense villages.
   for(int pass=0;pass<2;pass++){
    compact=pass==1;
    for(int j=0;j<96;j++){
     var lot=houseLots[j%houseLots.Count];float a=(j*137.5f+worldMap*17)*Mathf.Deg2Rad;
     float radius=4.5f+(j%12)*1.5f;
     var q=lot.position+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius;
     q.x=Mathf.Round(q.x);q.z=Mathf.Round(q.z);q.y=Ground(q.x,q.z);
     if(!FairClear(q,compact,true))continue;p=q;return true;
    }
   }
   return false;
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
   if(fairRoot!=null&&fairDate!=day)CloseFair();
   if(!FairPending){if(fairRoot!=null)CloseFair();return;}
   int season=SeasonIndex(FairWeek*7);bool special=(FairWeek*7-1)%SeasonDays==13;
   // All weekly fairs open in daylight; seasonal festivals stay open later.
   int closing=special?21:18;
   if(Stormy){if(fairRoot!=null)CloseFair();fairOpenedDay=0;return;}
   if(EventHour>=closing||EventHour<6){FairCloseDay();return;}
   if(buildOpen||EventHour<9){if(fairRoot!=null)CloseFair();return;}
   if(fairRoot!=null&&fairDate==day){FairChallengeTick();return;}
   if(houseLots.Count==0)return;
   if(!FindFairSite(out var p,out var compact))return;
   {
    p.y=Ground(p.x,p.z);fairSite=p;fairSiteSaved=true;fairCompact=compact;
    fairOpenedDay=day;
    if(fairStockWeek!=FairWeek){fairStockWeek=FairWeek;fairSoldMask=0;}
    if(FairChallenge&&fairChallengeWeek!=FairWeek){fairChallengeWeek=FairWeek;fairChallengeBase=FairChallengeTotal();}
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
    Stand(CreativeFirst+new[]{12,13,9,13}[season],compact?0:-2,0);
    if(!compact)Stand(CreativeFirst+10,2,0);
    if(!compact&&special&&(season==2||season==3)&&FairPad(p+new Vector3(0,0,1.65f),.65f,true)){
     var accent=Pivot("Seasonal display",fairRoot,new Vector3(0,0,1.65f));
     LoadHouseMesh(accent,season==2?"harvest_pumpkins":"winter_snowfolk","CreativeArt/");
     var b=new Bounds(accent.position+Vector3.up*.4f,new Vector3(1,.8f,.8f));blockers.Add(b);fairObstacles.Add(b);
    }
    if(!compact&&special&&season==1&&FairPad(p+new Vector3(0,0,2),.35f,true))Stand(CreativeFirst+1,0,2);
    if(pooledVendor==null){
     pooledVendor=Pivot("Visiting stallholder",landscape,Vector3.zero);
     var visual=Pivot("Merchant visual",pooledVendor,Vector3.zero);
     LoadApprovedBody(visual,"ResidentArtV2/merchant",new NpcActor{root=pooledVendor,visual=visual});
    }
    fairVendor=pooledVendor;fairVendor.SetParent(fairRoot,false);fairVendor.localPosition=new Vector3(compact?-1.6f:-3.35f,0,1.25f);fairVendor.gameObject.SetActive(true);
    var vendorBounds=new Bounds(fairVendor.position+Vector3.up*.65f,new Vector3(.54f,1.3f,.54f));blockers.Add(vendorBounds);fairObstacles.Add(vendorBounds);
    ClearResidentChat(false);SaveRoots();NotifyGather("Feira comunitária aberta!"+FairChallengeStatus());
    return;
   }
  }
 }
}
