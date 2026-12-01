using System;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  [Serializable] sealed class TravelerPoseFrame {
   public float time;public Vector3 position,body,head,leftArm,rightArm,leftLeg,rightLeg;public float eyes;
  }
  [Serializable] sealed class TravelerPoseAsset {
   public TravelerPoseFrame[] sleep,wake;
  }
  TravelerPoseAsset travelerPoseAsset;
  bool travelerPoseLoaded;
  bool TravelerSleeping(NpcActor a)=>a!=null&&a.data.id==TravelerId&&a.data.travelerSleeping;
  bool TravelerWaking(NpcActor a)=>a!=null&&a.data.id==TravelerId&&a.travelerWaking;
  readonly string[] travelerWakeGreeting={
   "Hã...? Ah! Desculpe, eu acabei pegando no sono.",
   "Sou o Viajante. Andei tanto que nem percebi quando cheguei aqui!",
   "Você acha que conseguiria construir uma moradia para mim?",
   "Faça um lote de casa na bancada e escolha um cantinho da ilha. Ficarei muito agradecido!"
  };
  TravelerPoseFrame TravelerKey(float t,Vector3 p,Vector3 body,Vector3 head,Vector3 la,Vector3 ra,Vector3 ll,Vector3 rl,float eyes){
   return new TravelerPoseFrame{time=t,position=p,body=body,head=head,leftArm=la,rightArm=ra,leftLeg=ll,rightLeg=rl,eyes=eyes};
  }
  TravelerPoseAsset TravelerPoses(){
   if(travelerPoseLoaded)return travelerPoseAsset;
   travelerPoseLoaded=true;
   var asset=Resources.Load<TextAsset>("HousingArt/traveler_sleep_motion");
   if(asset!=null)try{
    var parsed=JsonUtility.FromJson<TravelerPoseAsset>(asset.text);
    if(parsed!=null&&parsed.sleep!=null&&parsed.sleep.Length>=2&&parsed.wake!=null&&parsed.wake.Length>=2&&parsed.wake[parsed.wake.Length-1].time>0){travelerPoseAsset=parsed;return parsed;}
   }catch(Exception e){Debug.LogWarning("Traveler sleep motion: "+e.Message);}
   // Matching authored fallback, so the encounter remains playable before art is published.
   var p=new Vector3(-.69f,.46f,0);var b=new Vector3(0,0,-90);
   var h=new Vector3(-5,0,7);var la=new Vector3(-45,0,30);var ra=new Vector3(-68,0,-23);
   var ll=new Vector3(-24,0,-10);var rl=new Vector3(-43,0,13);
   var z=Vector3.zero;
   travelerPoseAsset=new TravelerPoseAsset{
    sleep=new[]{TravelerKey(0,p,b,h,la,ra,ll,rl,.035f),TravelerKey(1.4f,p+Vector3.up*.014f,b,h+new Vector3(2,0,0),la,ra,ll,rl,.035f),TravelerKey(2.8f,p,b,h,la,ra,ll,rl,.035f)},
    wake=new[]{TravelerKey(0,p,b,h,la,ra,ll,rl,.035f),
     TravelerKey(.30f,p+Vector3.up*.025f,new Vector3(0,0,-85),new Vector3(-16,0,12),new Vector3(-62,0,38),ra,ll,rl,.10f),
     TravelerKey(.73f,new Vector3(-.33f,.27f,0),new Vector3(12,0,-50),new Vector3(-12,0,0),new Vector3(-30,0,38),new Vector3(-53,0,-33),new Vector3(-55,0,-9),new Vector3(-60,0,9),.8f),
     TravelerKey(1.15f,new Vector3(-.10f,-.09f,0),new Vector3(18,0,-12),new Vector3(-9,0,0),new Vector3(-30,0,14),new Vector3(-35,0,-14),new Vector3(-27,0,-4),new Vector3(-32,0,4),1),
     TravelerKey(1.62f,z,new Vector3(-5,0,0),new Vector3(-9,0,0),new Vector3(-118,0,30),new Vector3(-118,0,-30),z,z,1),
     TravelerKey(2.10f,z,z,z,new Vector3(0,0,6),new Vector3(0,0,-6),new Vector3(0,0,-2),new Vector3(0,0,2),1)}
   };return travelerPoseAsset;
  }
  void TravelerJoint(Transform joint,Vector3 a,Vector3 b,float u){
   if(joint!=null)joint.localRotation=Quaternion.Slerp(Quaternion.Euler(a),Quaternion.Euler(b),u);
  }
  void ApplyTravelerPose(NpcActor a,TravelerPoseFrame[] frames,float time){
   int i=0;while(i<frames.Length-2&&time>frames[i+1].time)i++;
   var x=frames[i];var y=frames[i+1];float u=Mathf.InverseLerp(x.time,y.time,time);
   a.visual.localPosition=Vector3.Lerp(x.position,y.position,u);
   TravelerJoint(a.visual,x.body,y.body,u);TravelerJoint(a.head,x.head,y.head,u);
   TravelerJoint(a.leftArm,x.leftArm,y.leftArm,u);TravelerJoint(a.rightArm,x.rightArm,y.rightArm,u);
   TravelerJoint(a.leftLeg,x.leftLeg,y.leftLeg,u);TravelerJoint(a.rightLeg,x.rightLeg,y.rightLeg,u);
   float open=Mathf.Lerp(x.eyes,y.eyes,u);
   if(a.eyeL!=null)a.eyeL.localScale=new Vector3(1,open,1);if(a.eyeR!=null)a.eyeR.localScale=new Vector3(1,open,1);
  }
  void PoseSleepingTraveler(NpcActor a,float dt){
   a.moving=false;a.route=null;a.motionBlend=0;a.actualSpeed=0;a.idleTime+=dt;
   var frames=TravelerPoses().sleep;float duration=frames[frames.Length-1].time;
   ApplyTravelerPose(a,frames,Mathf.Repeat(a.idleTime,Mathf.Max(.1f,duration)));
  }
  void StartTravelerWake(NpcActor a){
   a.data.travelerSleeping=false;a.travelerWaking=true;a.travelerWakeTime=0;
   a.travelerWakeYaw=a.root.rotation;
   var direction=player.position-a.root.position;direction.y=0;
   a.travelerWakeTarget=direction.sqrMagnitude>.001f?Quaternion.LookRotation(direction):a.root.rotation;
   a.moving=false;a.route=null;a.scheduleSlot=-1;a.motionBlend=0;
   ApplyTravelerPose(a,TravelerPoses().wake,0);
  }
  bool AdvanceTravelerWake(NpcActor a,float dt){
   if(!TravelerWaking(a))return false;
   var frames=TravelerPoses().wake;float duration=frames[frames.Length-1].time;
   a.travelerWakeTime=Mathf.Min(duration,a.travelerWakeTime+dt);
   ApplyTravelerPose(a,frames,a.travelerWakeTime);
   a.root.rotation=Quaternion.Slerp(a.travelerWakeYaw,a.travelerWakeTarget,Mathf.SmoothStep(0,1,Mathf.Clamp01((a.travelerWakeTime-.75f)/.70f)));
   if(a.travelerWakeTime>=duration){a.travelerWaking=false;a.lastPose=null;a.idleTime=0;SaveRoots();}
   return true;
  }
  bool TravelerSleepSpot(Vector3 origin,out Vector3 result){
   // Seeded location, close enough for a first-day discovery, but different on each island.
   var rng=new System.Random(unchecked(worldMap*7919+19463));result=Vector3.zero;
   for(int i=0;i<160;i++){
    float radius=7f+(float)rng.NextDouble()*15f,angle=(float)rng.NextDouble()*Mathf.PI*2;
    var p=origin+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
    if(Bank(p.x,p.z)<2.2f||!NpcValidPoint(p,null,true)||!ResidentPlotClear(p)||NpcNearPoint(p,2))continue;
    float h=Ground(p.x,p.z);bool clear=true;
    for(int j=0;j<8;j++){
     float a=j*Mathf.PI/4;var q=p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.95f;
     if(!Walkable(q)||!ResidentPlotClear(q)||Bank(q.x,q.z)<1.2f||Mathf.Abs(Ground(q.x,q.z)-h)>.16f){clear=false;break;}
    }
    if(!clear||!RouteSegment(origin,p))continue;
    p.y=h+.025f;result=p;return true;
   }
   return VillageArrivalPoint(out result);
  }
  void EnsureFirstTraveler(){
   if(HasNpc(TravelerId)||player==null)return;
   var home=ReadyHouse(TravelerId);Vector3 p;
   if(home!=null){p=ResidentDoor(home);if(!NpcValidPoint(p,null,true)&&!VillageArrivalPoint(out p))return;}
   else if(!TravelerSleepSpot(player.position,out p))return;
   bool asleep=home==null;
   var data=new NpcSave{id=TravelerId,displayName="Viajante",position=p,yaw=(Mathf.Abs(worldMap)%360),skin="e2ad86",hair="795b3d",shirt="b28d51",shorts="51675d",dialogue=travelerWakeGreeting,travelerSleeping=asleep,met=!asleep};
   if(CreateNpc(data)){if(asleep)PoseSleepingTraveler(npcActors[TravelerId],0);SaveRoots();}
  }
 }
}
