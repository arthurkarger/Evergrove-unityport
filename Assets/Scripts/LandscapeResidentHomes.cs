using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Indoor residence is persistent; outdoor actors keep a safe door position in saves.
  float ResidentHomeClock=>(day-1)*DaySeconds+dayClock;
  bool ResidentWantsHouse(NpcActor a){
   if(ReadyHouse(a.data.id)==null)return false;
   RoutineSlot(a,true,out string task);
   return IndoorRoutine(task);
  }
  static bool IndoorRoutine(string task){
   return task=="home"||task=="rest"||task=="lunch"||task=="cook";
  }
  bool ResidentOutdoor(NpcActor a)=>a!=null&&a.root!=null&&!a.data.atHome&&a.homeDoorPhase==0&&a.root.gameObject.activeSelf;
  bool ResidentInVisitedHouse(NpcActor a)=>HomeInside&&a!=null&&a.data.atHome&&a.root!=null&&a.root.parent==transform&&insideHouse.resident==a.data.id;
  Vector3 ResidentDoor(HouseLotSave lot){var p=HouseDoor(lot);p.y=WalkingGround(p)+.025f;return p;}
  Vector3 ResidentThreshold(HouseLotSave lot){return ResidentDoor(lot)-Quaternion.Euler(0,90*lot.rotation,0)*Vector3.forward*.86f;}
  void ResidentClearTasks(NpcActor a){
   a.visit=null;a.moving=false;a.route=null;a.scheduleGoalSet=false;a.fountainTarget=null;a.socialPartner=null;
   a.actualSpeed=0;a.activity="home";SetNpcWorkEffects(a,false,false);SetNpcWorkProp(a,"");
   if(detailUmbrellas.TryGetValue(a,out var umbrella)&&umbrella!=null)umbrella.gameObject.SetActive(false);
  }
  void ResidentEnterDoor(NpcActor a,HouseLotSave lot){
   ResidentClearTasks(a);a.homeDoorPhase=1;a.homeDoorProgress=0;a.homeDoorStart=a.root.position;
  }
  void ResidentFinishEntry(NpcActor a,HouseLotSave lot){
   a.homeDoorPhase=0;a.data.atHome=true;a.data.homeUntil=ResidentHomeClock+24f+(a.data.id.Length%4)*3f;
   a.root.position=ResidentDoor(lot);a.data.position=a.root.position;a.root.gameObject.SetActive(false);
   a.motionBlend=0;SaveRoots();
  }
  bool ResidentExitClear(NpcActor a,HouseLotSave lot){
   Vector3 door=ResidentDoor(lot);
   if(!Walkable(door)||!ResidentPlotClear(door)||NpcNearPoint(door,.75f,a))return false;
   return HomeInside||GatherDistance(player.position,door)>.80f;
  }
  void ResidentBeginExit(NpcActor a,HouseLotSave lot){
   ResidentClearTasks(a);a.data.atHome=false;a.homeDoorPhase=2;a.homeDoorProgress=0;
   a.root.SetParent(landscape,true);a.root.position=ResidentThreshold(lot);
   a.root.rotation=Quaternion.Euler(0,90*lot.rotation,0);a.root.gameObject.SetActive(true);
  }
  bool TickResidentHouse(NpcActor a,HouseLotSave lot,string task,float dt){
   if(a.data.visitUntil!=0)return false;
   if(lot==null){
    if(a.data.atHome){a.data.atHome=false;a.root.gameObject.SetActive(true);}
    a.homeDoorPhase=0;return false;
   }
   if(a.homeDoorPhase!=0){
    bool entering=a.homeDoorPhase==1;Vector3 target=entering?ResidentThreshold(lot):ResidentDoor(lot);
    if(!entering&&!ResidentExitClear(a,lot))return true;
    Vector3 p=a.root.position;Vector3 next=Vector3.MoveTowards(p,target,dt*1.05f);
    var dir=target-p;dir.y=0;if(dir.sqrMagnitude>.001f)a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(dir),1-Mathf.Exp(-dt*12));
    a.root.position=next;float moved=GatherDistance(p,next);a.gait=Mathf.Repeat(a.gait+moved*5.6f,Mathf.PI*2);a.motionBlend=Mathf.MoveTowards(a.motionBlend,1,dt*5);a.idleTime+=dt;
    if(NeedsFullSimulation(next,7))AnimateResidentActivity(a,true,dt);
    if(GatherDistance(next,target)<.035f){
     if(entering)ResidentFinishEntry(a,lot);
     else {a.root.position=ResidentDoor(lot);a.homeDoorPhase=0;a.scheduleDay=-1;a.scheduleSlot=-1;a.scheduleRetry=.5f;SaveRoots();}
    }
    return true;
   }
   bool wants=IndoorRoutine(task);
   if(a.data.atHome){
    if(!wants&&(FairAttendance||ResidentHomeClock>=a.data.homeUntil)&&ResidentExitClear(a,lot))ResidentBeginExit(a,lot);
    return true;
   }
   if(!wants){if(a.returningHome){a.returningHome=false;a.scheduleDay=-1;a.moving=false;a.route=null;}return false;}
   Vector3 door=ResidentDoor(lot);
   if(!a.returningHome){ResidentClearTasks(a);a.returningHome=true;a.homeRouteRetry=0;}
   if(GatherDistance(a.root.position,door)<.19f){a.returningHome=false;ResidentEnterDoor(a,lot);return true;}
   // Let the normal terrain-aware movement execute. Never teleport if a route fails.
   if(!a.moving){a.homeRouteRetry-=dt;if(a.homeRouteRetry<=0){a.homeRouteRetry=3.5f;ResidentStartMove(a,door,1.2f);}}
   return false;
  }
  void RestoreResidentHome(NpcActor a){
   if(!a.data.atHome)return;
   var lot=ReadyHouse(a.data.id);
   if(lot==null){a.data.atHome=false;return;}
   a.root.position=ResidentDoor(lot);a.root.gameObject.SetActive(false);
   a.data.homeUntil=Mathf.Clamp(a.data.homeUntil,ResidentHomeClock,ResidentHomeClock+60f);
  }
  NpcActor HomeResident(){
   if(!HomeInside||insideHouse.resident==null||!npcActors.TryGetValue(insideHouse.resident,out var a)||!ResidentInVisitedHouse(a))return null;
   return a;
  }
  void ShowVisitedResident(){
   if(!HomeInside||insideHouse.resident==null||!npcActors.TryGetValue(insideHouse.resident,out var a)||!a.data.atHome)return;
   ResidentClearTasks(a);a.root.SetParent(transform,true);
   Vector3 p=HomePosition(0,1.1f)+Vector3.up*.025f;
   foreach(var q in new[]{new Vector2(0,1.1f),new Vector2(0,0),new Vector2(-1,0),new Vector2(1,0),new Vector2(0,-1.4f)}){
    var candidate=HomePosition(q.x,q.y)+Vector3.up*.025f;
    if(HomeWalkable(candidate)&&GatherDistance(candidate,player.position)>.8f){p=candidate;break;}
   }
   a.root.position=p;a.root.rotation=Quaternion.Euler(0,180,0);a.root.gameObject.SetActive(true);
   a.homeIndoorTarget=p;a.homeIndoorWait=1.5f;a.homeIndoorRoute=null;a.homeIndoorLeaving=false;
  }
  void HideVisitedResident(){
   var a=HomeResident();if(a==null)return;
   a.root.gameObject.SetActive(false);a.root.SetParent(landscape,true);a.root.position=ResidentDoor(insideHouse);
   a.homeIndoorRoute=null;a.motionBlend=0;a.moving=false;
  }
  bool HomeResidentBlocks(Vector3 p,Vector3 previous){
   var a=HomeResident();return a!=null&&GatherDistance(p,a.root.position)<NpcSeparation&&GatherDistance(p,a.root.position)<GatherDistance(previous,a.root.position);
  }
  bool IndoorRouteClear(Vector3 a,Vector3 b){
   int n=Mathf.Max(1,Mathf.CeilToInt(GatherDistance(a,b)/.18f));
   for(int i=1;i<=n;i++)if(!HomeWalkable(Vector3.Lerp(a,b,i/(float)n)))return false;
   return true;
  }
  List<Vector3> IndoorResidentRoute(Vector3 from,Vector3 goal){
   if(IndoorRouteClear(from,goal))return new List<Vector3>{goal};
   Vector2Int key(Vector3 p)=>new Vector2Int(Mathf.RoundToInt(p.x*2),Mathf.RoundToInt(p.z*2));
   Vector3 point(Vector2Int k)=>HomePosition(k.x*.5f,k.y*.5f)+Vector3.up*.025f;
   var start=key(from);var queue=new Queue<Vector2Int>();var parent=new Dictionary<Vector2Int,Vector2Int>();
   for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
    var k=start+new Vector2Int(x,z);if(!HomeWalkable(point(k))||!IndoorRouteClear(from,point(k)))continue;
    parent[k]=k;queue.Enqueue(k);
   }
   while(queue.Count>0){
    var k=queue.Dequeue();var p=point(k);
    if(GatherDistance(p,goal)<.85f&&IndoorRouteClear(p,goal)){
     var route=new List<Vector3>{goal};while(true){route.Add(point(k));var prev=parent[k];if(prev==k)break;k=prev;}route.Reverse();return route;
    }
    foreach(var d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right}){
     var next=k+d;if(parent.ContainsKey(next)||!HomeWalkable(point(next))||!IndoorRouteClear(p,point(next)))continue;parent[next]=k;queue.Enqueue(next);
    }
   }
   return null;
  }
  void TickVisitedResident(float dt){
   var a=HomeResident();if(a==null||npcDialogue==a)return;
   bool leaving=!ResidentWantsHouse(a)&&ResidentHomeClock>=a.data.homeUntil;
   if(leaving!=a.homeIndoorLeaving){a.homeIndoorLeaving=leaving;a.homeIndoorRoute=null;a.homeIndoorWait=0;}
   a.homeIndoorWait-=dt;
   if(a.homeIndoorRoute==null&&a.homeIndoorWait<=0){
    var target=HomePosition(0,-2.65f)+Vector3.up*.025f;
    if(!leaving){
     Vector2[] spots={new Vector2(0,1.5f),new Vector2(-.7f,.5f),new Vector2(.5f,-.9f),new Vector2(0,-1.4f),new Vector2(1.2f,1.4f)};
     var spot=spots[(day+a.homeIndoorStep++)%spots.Length];target=HomePosition(spot.x,spot.y)+Vector3.up*.025f;
    }
    a.homeIndoorTarget=target;a.homeIndoorRoute=IndoorResidentRoute(a.root.position,target);a.homeIndoorIndex=0;a.homeIndoorWait=a.homeIndoorRoute==null?2f:0;
   }
   bool walking=false;
   if(a.homeIndoorRoute!=null){
    Vector3 target=a.homeIndoorRoute[a.homeIndoorIndex],p=a.root.position;
    if(GatherDistance(p,target)<.05f){
     if(++a.homeIndoorIndex>=a.homeIndoorRoute.Count){
      a.homeIndoorRoute=null;a.homeIndoorWait=leaving?1f:8f+(a.homeIndoorStep%4)*3f;
      if(leaving&&ResidentExitClear(a,insideHouse)){ResidentBeginExit(a,insideHouse);a.root.gameObject.SetActive(true);SaveRoots();return;}
     }
    }else{
     var next=Vector3.MoveTowards(p,target,dt*.85f);
     if(HomeWalkable(next)&&GatherDistance(next,player.position)>.64f){
      var dir=target-p;dir.y=0;a.root.position=next;a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(dir),1-Mathf.Exp(-dt*10));a.gait=Mathf.Repeat(a.gait+GatherDistance(p,next)*5.6f,Mathf.PI*2);walking=true;
     }
    }
   }
   a.moving=walking;a.activity="rest";a.scheduleGoalSet=!walking;a.scheduleGoal=a.root.position;a.motionBlend=Mathf.MoveTowards(a.motionBlend,walking?1:0,dt*5);a.idleTime+=dt;AnimateResidentActivity(a,walking,dt);
  }
 }
}
