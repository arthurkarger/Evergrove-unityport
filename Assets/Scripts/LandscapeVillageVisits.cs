using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  sealed class VillageStop {
   public Transform root;public string action;public Vector3 approach,seat;public bool seated,fence;
  }
  readonly List<VillageStop> villageStops=new List<VillageStop>();
  void IndexVillageStop(int id,Transform root){
   string action=null;float depth=DecorHalf(id,0).y+.76f;float seatZ=0,seatY=.48f;
   if(id==60||id==34||id==CreativeFirst+17||id==CottageFirst+40||id==CottageFirst+39)action="sit";
   else if(id==CreativeFirst+15){action="hammock";seatY=.57f;}
   else if(id==CreativeFirst+14)action="swing";
   else if(id==CreativeFirst+16||id==CottageFirst+48){action="picnic";seatZ=id==CreativeFirst+16?.58f:.33f;}
   else if(id==62||id==CreativeFirst+23||id==CreativeFirst+18)action="basin";
   else if(id==35||id==64||id==CottageFirst+15||id==CreativeFirst+8)action="tend";
   else if(id==CottageFirst+43||id>=CreativeFirst+9&&id<=CreativeFirst+13)action="shop";
   else if(VillageDecor(id))action="admire";
   if(id==36)action="admire";if(action==null)return;VillageFlutter(id,root);
   villageStops.Add(new VillageStop{root=root,action=action,fence=id==36||id==CottageFirst+25,approach=new Vector3(0,0,depth),seat=new Vector3(0,seatY,seatZ),seated=action=="sit"||action=="swing"||action=="hammock"||action=="picnic"});
  }
  bool ChooseVillageStop(NpcActor a,string task,out Vector3 goal,out Vector3 look){
   goal=look=Vector3.zero;
   if(Stormy||task=="rest"||task=="home"||task=="fish"||task=="carpentry"||task=="shore"||task=="cook")return false;
   VillageStop best=null;float high=float.NegativeInfinity;
   foreach(var stop in villageStops){
    if(stop.root==null||!stop.root.gameObject.activeInHierarchy||stop==a.previousStop)continue;
    if(task=="party"&&FairAttendance&&!stop.root.IsChildOf(fairRoot))continue;
    string kind=stop.action;
    if(task=="picnic"&&kind!="picnic"&&kind!="sit"||task=="market"&&kind!="shop")continue;
    if(task=="garden"&&kind!="tend"||task=="inspect"&&kind!="admire"||task=="fountain"&&kind!="basin"&&kind!="sit")continue;
    if(Rainy&&kind!="shop"||kind=="tend"&&a.data.id!=GardenerId||kind=="picnic"&&ResidentHour<10)continue;
    var approach=stop.root.TransformPoint(stop.approach);
    float distance=GatherDistance(a.root.position,approach);if(distance>24&&!(task=="party"&&FairAttendance))continue;
    bool claimed=false;foreach(var other in npcActors.Values)if(other!=a&&!other.data.atHome&&other.visit==stop&&other.scheduleGoalSet){claimed=true;break;}
    if(claimed||!NpcValidPoint(approach,a,true)||!ResidentPlotClear(approach))continue;
    float score=UnityEngine.Random.value*6-distance*.22f;
    if(task=="picnic"&&kind=="picnic"||task=="garden"&&kind=="tend"||task=="inspect"&&kind=="admire"||kind=="shop"&&a.data.id==CookId||task=="party"&&fairRoot!=null&&stop.root.IsChildOf(fairRoot))score+=7;
    if(score>high){high=score;best=stop;}
   }
   if(best==null){a.previousStop=null;return false;}
   goal=best.root.TransformPoint(best.approach);goal.y=WalkingGround(goal)+.025f;
   if(!ResidentStartMove(a,goal,1.05f))return false;
   a.visit=best;a.previousStop=best;
   look=best.seated&&best.action!="picnic"?goal+best.root.forward:best.root.position;return true;
  }
  Vector3 VisitOffset(NpcActor a){
   if(a.visit==null||a.visit.root==null||!a.visit.seated||a.activity!=a.visit.action||a.moving||!a.scheduleGoalSet||npcDialogue==a||ResidentChatMember(a)||GatherDistance(a.root.position,a.scheduleGoal)>.35f)return Vector3.zero;
   Vector3 hip=a.visit.root.TransformPoint(a.visit.seat);
   if(a.activity=="swing"||a.activity=="hammock")hip+=a.visit.root.forward*SeatTravel(a.activity);
   // Preserve a walkable simulation position for interaction, pathfinding and saving.
   var bone=a.visual.InverseTransformPoint((a.leftLeg.position+a.rightLeg.position)*.5f);
   return a.root.InverseTransformPoint(hip)-a.visual.localRotation*Vector3.Scale(bone,a.visual.localScale);
  }
 }
}
