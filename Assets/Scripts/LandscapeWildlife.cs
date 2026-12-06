using System;
using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  readonly bool[] wildTools=new bool[2];
  readonly int[] discoveries=new int[12];
  readonly string[] rarity={"Comum","Comum","Incomum","Raro","Comum","Raro","Comum","Incomum","Comum","Incomum","Comum","Raro"};
  readonly string[] wildlifeModels={"butterfly_yellow","butterfly_blue","dragonfly","beetle","ladybug","dragonfly_gold"};
  readonly string[] wildlifeColors={"e9c563","63b8e4","74c6b8","70513c","cf5540","e6b348"};
  readonly List<WildBug> insects=new List<WildBug>();
  sealed class WildBug { public Transform root,left,right;public Vector3 home;public int kind;public float phase,simulationDebt,flowerScan;public bool hasFlower;public Vector3 flower; }
  // Bounded, per-species pool. Active simulation and save state never contain pooled bugs.
  readonly Stack<WildBug>[] wildBugPool=new Stack<WildBug>[6];
  const int MaxPooledBugsPerKind=2;
  void ReleaseWildBug(WildBug bug){
   if(bug.root==null)return;
   bug.root.gameObject.SetActive(false);
   var pool=wildBugPool[bug.kind]??(wildBugPool[bug.kind]=new Stack<WildBug>(MaxPooledBugsPerKind));
   if(pool.Count>=MaxPooledBugsPerKind){Destroy(bug.root.gameObject);return;}
   pool.Push(bug);
  }
  WildBug TakeWildBug(int kind,Vector3 p,float phase){
   var pool=wildBugPool[kind];
   while(pool!=null&&pool.Count>0){
    var b=pool.Pop();if(b.root==null)continue;
    b.home=p;b.phase=phase;b.simulationDebt=0;b.flowerScan=0;b.hasFlower=false;b.flower=Vector3.zero;
    b.root.position=p;b.root.rotation=Quaternion.identity;
    if(b.left!=null)b.left.localRotation=Quaternion.identity;
    if(b.right!=null)b.right.localRotation=Quaternion.identity;
    b.root.gameObject.SetActive(true);return b;
   }
   return null;
  }
  Transform rodModel,netModel,bobber,catchDisplay;
  readonly Transform[] rodTierModels=new Transform[3];
  void BuildRodTier(int tier){
   var t=Pivot("Rod tier "+tier,rodModel,Vector3.zero);rodTierModels[tier]=t;
   if(DetailedToolModel("rod_"+tier,t))return;
   float length=tier==2?1.62f:tier==1?1.34f:1.05f;
   string shaft=tier==2?"344957":tier==1?"426f73":"a36e44";
   string trim=tier==2?"d9b26d":tier==1?"b8d6db":"b7a17d";
   GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,0,.12f),new Vector3(.066f,.18f,.066f),Quaternion.Euler(90,0,0),tier==2?"302c2a":"735036");
   GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,0,(length+.23f)*.5f),new Vector3(.038f,(length-.23f)*.5f,.038f),Quaternion.Euler(90,0,0),shaft);
   GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,0,length-.12f),new Vector3(.023f,.12f,.023f),Quaternion.Euler(90,0,0),trim);
   GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(.065f,-.045f,.24f),new Vector3(.14f,.052f,.14f),Quaternion.Euler(0,0,90),shaft);
   GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(.12f,-.045f,.24f),new Vector3(.105f,.035f,.105f),Quaternion.Euler(0,0,90),trim);
   GatherPrimitive(PrimitiveType.Sphere,t,new Vector3(.16f,-.015f,.27f),Vector3.one*.055f,Quaternion.identity,shaft);
   for(int j=0;j<3+tier;j++){
    float z=Mathf.Lerp(.36f,length-.025f,j/(float)(2+tier));
    GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,0,z),new Vector3(.054f,.012f,.054f),Quaternion.Euler(90,0,0),trim);
   }
  }
  float catchTime;
  readonly string[] fishModels={"fish_lambari","fish_carpa","fish_perca","fish_truta","fish_sardinha","fish_atum"};
  readonly string[] fishColors={"a4b5af","e9c563","74c6b8","70513c","a4b5af","63b8e4"};
  LineRenderer fishLine;
  Vector3 castPoint,castStart,reelStart;
  const float CastDuration=.85f,ReelDuration=.68f;
  float castElapsed,reelElapsed,rippleAge=10f,fishSpawnClock,waitDuration;
  bool castReleased,reelSuccess;
  int targetFish=-1;
  Vector3 ripplePoint;
  readonly Vector4[] fishShaderData=new Vector4[6];
  static readonly int FishShaderId=Shader.PropertyToID("_EvergroveFish");
  static readonly int FishBoundsShaderId=Shader.PropertyToID("_EvergroveFishBounds");
  void PublishFishShaderData(){
   // The water shader only examines a fish within squared radius 1.6.
   // An inflated union rejects pixels that cannot contribute to any fish.
   const float pad=1.30f;
   float minX=float.MaxValue,minZ=float.MaxValue,maxX=float.MinValue,maxZ=float.MinValue;
   bool any=false;
   foreach(var f in fishShaderData){
    if(f.z==0&&f.w==0)continue;
    any=true;minX=Mathf.Min(minX,f.x);minZ=Mathf.Min(minZ,f.y);maxX=Mathf.Max(maxX,f.x);maxZ=Mathf.Max(maxZ,f.y);
   }
   Shader.SetGlobalVectorArray(FishShaderId,fishShaderData);
   Shader.SetGlobalVector(FishBoundsShaderId,any?new Vector4(minX-pad,minZ-pad,maxX+pad,maxZ+pad):new Vector4(1,1,-1,-1));
  }
  readonly SwimmingFish[] swimmingFish=new SwimmingFish[6];
  sealed class SwimmingFish { public Vector3 position,home;public float angle,phase,fleeTime;public Vector3 fleeDirection;public int kind; }
  bool wildPage,journalOpen,journalBugs;
  int fishingState,fishKind;
  float fishTimer,spawnTimer=5f; int nibbleRemaining,nibblePhase;float nibbleClock,biteSplashClock;Vector3 fishApproachDir;
  bool ToolUnlocked(int i)=>i==0||(i>0&&i<toolDurability.Length&&toolDurability[i]>0&&(i<3||i>=8||(i<6?rootTools[i-3]:wildTools[i-6])));
  int SlotTool(int i)=>wildPage&&i>=4?i+2:i;
  void RefreshWildTools(){if(rodModel!=null)rodModel.gameObject.SetActive(gatherTool==GatherTool.Rod);if(netModel!=null)netModel.gameObject.SetActive(gatherTool==GatherTool.Net);}
  bool ImportedWild(string id,Transform parent){
   var p=Resources.Load<GameObject>("Wildlife040/"+id);if(p==null)return false;
   // Preserve the FBX import rotation; the parent controls gameplay orientation.
   var o=Instantiate(p,parent,false);o.transform.localPosition=Vector3.zero;
   foreach(var col in o.GetComponentsInChildren<Collider>())col.enabled=false;
   foreach(var rr in o.GetComponentsInChildren<Renderer>()){
    var mats=rr.sharedMaterials;for(int i=0;i<mats.Length;i++){
     string n=mats[i]!=null?mats[i].name:"";string[] palette={"a36e44","e9c563","63b8e4","74c6b8","70513c","cf5540","e6b348","efe1c1","313c35","a4b5af"};
     string tint=palette[0];if(n.Length>=7&&n[0]=='C'&&System.UInt32.TryParse(n.Substring(1,6),System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out _))tint=n.Substring(1,6);else if(n.Length>=2&&n.StartsWith("C")&&int.TryParse(n.Substring(1,1),out int index)&&index<palette.Length)tint=palette[index];mats[i]=AvatarMaterial(tint);
    }rr.sharedMaterials=mats;
   }return true;
  }
  void InitWildlife(){
   rodModel=Pivot("Fishing rod",rightArm,new Vector3(0,-.32f,.055f));
   for(int i=0;i<3;i++)BuildRodTier(i);
   ApplyRodUpgrade();
   netModel=Pivot("Bug net",rightArm,new Vector3(0,-.32f,.055f));
   if(!DetailedToolModel("net",netModel)&&!ImportedWild("net",netModel)){
    GatherPrimitive(PrimitiveType.Cylinder,netModel,new Vector3(0,0,.35f),new Vector3(.05f,.35f,.05f),Quaternion.Euler(90,0,0),"a36e44");
    for(int i=0;i<12;i++){float t=i*Mathf.PI/6;GatherPrimitive(PrimitiveType.Sphere,netModel,new Vector3(Mathf.Cos(t)*.23f,Mathf.Sin(t)*.23f,.76f),Vector3.one*.105f,Quaternion.identity,"efe1c1");}
   }
   bobber=Pivot("Fishing bobber",landscape,Vector3.zero);
   if(!ImportedWild("bobber",bobber)){GatherPrimitive(PrimitiveType.Sphere,bobber,Vector3.zero,new Vector3(.16f,.20f,.16f),Quaternion.identity,"cf5540");}
   fishLine=rodModel.gameObject.AddComponent<LineRenderer>();fishLine.positionCount=12;fishLine.numCapVertices=2;fishLine.useWorldSpace=true;fishLine.startWidth=.017f;fishLine.endWidth=.009f;
   fishLine.sharedMaterial=AvatarMaterial("efe1c1");fishLine.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   RefreshWildTools();CancelFishing();
  }
  void CancelFishing(){
   fishingState=0;targetFish=-1;reelSuccess=false;castReleased=false;nibblePhase=0;nibbleClock=0;biteSplashClock=0;
   if(bobber!=null)bobber.gameObject.SetActive(false);
   if(fishLine!=null)fishLine.enabled=false;
  }
  bool FishWater(Vector3 p)=>Mathf.Abs(p.x)<Extent-.5f&&Mathf.Abs(p.z)<Extent-.5f&&Bank(p.x,p.z)<-.55f;
  float FishLength(int kind)=>kind>=6?extraFishShadow[kind-6]:kind==0?.62f:kind==1?.94f:kind==2?.78f:kind==3?1.10f:kind==4?.66f:1.22f;
  SwimmingFish NewSwimmingFish(Vector3 p){
   p.y=WaterY;return new SwimmingFish{position=p,home=p,angle=UnityEngine.Random.Range(0f,360f),phase=UnityEngine.Random.Range(0f,6.28f),kind=ExtendedFishChoice(p,ChooseFish(p))};
  }
  int SwimmingFishLimit=>Mathf.Min(swimmingFish.Length,(Stormy?4:Rainy?3:2)+(MigrationActive?2:0));
  float SwimmingFishInterval=>(Stormy?2.8f:Rainy?4f:6f)*(worldMap==2?.8f:1f)*(MigrationActive?.70f:1f);
  // A two-world-unit margin protects the entire shadow and the camera's
  // next-frame movement, not merely the projected center of the fish.
  bool FishOutsideView(Vector3 p){
   if(cam==null)return false;
   p.y=WaterY;
   Vector3 v=cam.WorldToViewportPoint(p);
   float my=2f/Mathf.Max(.01f,2f*cam.orthographicSize);
   float mx=my/Mathf.Max(.01f,cam.aspect);
   return v.z<cam.nearClipPlane-2f||v.z>cam.farClipPlane+2f||
    v.x< -mx||v.x>1f+mx||v.y< -my||v.y>1f+my;
  }
  bool FishSpawnPoint(Vector3 p){
   if(!FishWater(p)||Bank(p.x,p.z)<(CanoeActive?-15f:-5f))return false;
   foreach(var other in swimmingFish)if(other!=null&&GatherDistance(other.position,p)<4f)return false;
   return true;
  }
  bool SpawnSwimmingFish(int slot,bool initial){
   for(int n=0;n<96;n++){
    float a=UnityEngine.Random.Range(0f,Mathf.PI*2f);
    float d=UnityEngine.Random.Range(initial?3f:7f,initial?14f:25f);
    Vector3 p=player.position+new Vector3(Mathf.Cos(a)*d,0,Mathf.Sin(a)*d);p.y=WaterY;
    if(!FishSpawnPoint(p)||(!initial&&!FishOutsideView(p)))continue;
    var f=NewSwimmingFish(p);
    if(!initial){
     // Gradually swim toward the shore when the water route is unobstructed.
     Vector3 dir=player.position-p;dir.y=0;dir=dir.normalized;
     Vector3 home=p;
     // Valuable species remain near their original spawn instead of
      // immediately swimming toward the player; they can still be found nearby.
      int approachSteps=RareFishKind(f.kind)?4:f.kind==2||f.kind==8?8:16;
      for(int j=1;j<=approachSteps;j++){Vector3 q=p+dir*(j*.5f);if(!FishWater(q))break;home=q;}
     f.home=home;
    }
    swimmingFish[slot]=f;return true;
   }
   return false;
  }
  void SeedSwimmingFish(){
   // Called before the first rendered gameplay frame, never during exploration.
   CancelFishing();Array.Clear(swimmingFish,0,swimmingFish.Length);Array.Clear(fishShaderData,0,fishShaderData.Length);
   for(int i=0;i<SwimmingFishLimit;i++)SpawnSwimmingFish(i,true);
   for(int i=0;i<swimmingFish.Length;i++){
    var f=swimmingFish[i];if(f==null)continue;
    float angle=f.angle*Mathf.Deg2Rad,inv=1/FishLength(f.kind);
    fishShaderData[i]=new Vector4(f.position.x,f.position.z,Mathf.Cos(angle)*inv,Mathf.Sin(angle)*inv);
   }
   PublishFishShaderData();
   fishSpawnClock=SwimmingFishInterval;
  }
  bool SelectSwimmingFish(){
   targetFish=-1;float best=RodAttractRadius;
   for(int i=0;i<swimmingFish.Length;i++){
    var f=swimmingFish[i];if(f==null||f.fleeTime>0)continue;float d=GatherDistance(f.position,castPoint);
    if(d>=best)continue;
    // Reject fish separated from the bobber by land.
    bool connected=true;
    int steps=Mathf.Max(1,Mathf.CeilToInt(d/.35f));
    for(int j=1;j<=steps;j++)if(!FishWater(Vector3.Lerp(f.position,castPoint,(float)j/steps))){connected=false;break;}
    if(connected){best=d;targetFish=i;}
   }
   if(targetFish<0)return false;
   fishKind=swimmingFish[targetFish].kind;var approach=swimmingFish[targetFish].position-castPoint;approach.y=0;fishApproachDir=approach.sqrMagnitude>.01f?approach.normalized:-player.forward;fishApproachDir.y=0;fishApproachDir.Normalize();return true;
  }
  void UpdateSwimmingFish(float dt){
   fishSpawnClock-=dt;
   if(fishSpawnClock<=0){
    fishSpawnClock=SwimmingFishInterval*UnityEngine.Random.Range(.85f,1.25f);
    int count=0;
    for(int i=0;i<swimmingFish.Length;i++)if(swimmingFish[i]!=null)count++;
    for(int i=0;i<swimmingFish.Length;i++){
     var f=swimmingFish[i];if(f==null||i==targetFish)continue;
     // Never despawn a fish that is visible, even when weather changes.
     if(FishOutsideView(f.position)&&(GatherDistance(f.position,player.position)>27f||count>SwimmingFishLimit)){
      swimmingFish[i]=null;count--;
     }
    }
    if(count<SwimmingFishLimit){
     for(int i=0;i<swimmingFish.Length;i++)if(swimmingFish[i]==null){SpawnSwimmingFish(i,false);break;}
    }
   }
   for(int i=0;i<swimmingFish.Length;i++){
    var f=swimmingFish[i];if(f==null){fishShaderData[i]=Vector4.zero;continue;}
    bool active=i==targetFish;
    Vector3 dest=f.home+new Vector3(Mathf.Sin(Time.time*.38f+f.phase)*1.2f,0,Mathf.Cos(Time.time*.31f+f.phase)*1.2f);
    float speed=.46f;
    if(!active&&(f.kind==0||f.kind==4||f.kind==6)&&f.fleeTime<=0){
     // Loose schooling of common fish without introducing extra shadow slots.
     for(int j=0;j<i;j++){var lead=swimmingFish[j];if(lead==null||lead.kind!=f.kind||lead.fleeTime>0||j==targetFish||GatherDistance(f.position,lead.position)>7f)continue;
      var heading=new Vector3(Mathf.Cos(lead.angle*Mathf.Deg2Rad),0,Mathf.Sin(lead.angle*Mathf.Deg2Rad));
      var follow=lead.position-heading*(.9f+.25f*(i%2))+new Vector3(-heading.z,0,heading.x)*((i%2==0?1:-1)*.5f);
      if(FishWater(follow)){dest=follow;speed=.70f;}break;
     }
    }
    if(!active&&fleeTimeForFish(f,dt,out var fleeDest)){dest=fleeDest;speed=2.8f;}
    else if(!active&&running&&!CanoeActive&&GatherDistance(f.position,player.position)<3f){
     ScareSwimmingFish(f);dest=f.position+f.fleeDirection*2;speed=2.8f;
    }
    if(active&&(fishingState==1||fishingState==2)){
     if(fishingState==2){
      var side=new Vector3(-fishApproachDir.z,0,fishApproachDir.x);
      dest=castPoint+fishApproachDir*.22f+side*Mathf.Sin(Time.time*19f)*.16f;speed=2.7f;
     }else if(nibblePhase==1||nibblePhase==2){dest=castPoint+fishApproachDir*(nibblePhase==1?.12f:.85f);speed=nibblePhase==1?1.65f:1.35f;}
     else{dest=castPoint+fishApproachDir*.18f;speed=1.65f+rodTier*.25f;}
     dest.y=WaterY;
     if(!FishWater(dest))dest=new Vector3(castPoint.x,WaterY,castPoint.z);
    }
    if(active&&fishingState==4&&reelSuccess){fishShaderData[i]=Vector4.zero;continue;}
    Vector3 delta=dest-f.position;delta.y=0;
    if(delta.sqrMagnitude>.004f){
     float desired=Mathf.Atan2(delta.z,delta.x)*Mathf.Rad2Deg;
     f.angle=Mathf.MoveTowardsAngle(f.angle,desired,dt*(active?320f:95f));
     Vector3 p=Vector3.MoveTowards(f.position,dest,speed*dt);
     if(FishWater(p))f.position=p;else if(!active)f.home=f.position;
    }
    float angle=(f.angle+Mathf.Sin(Time.time*(active&&fishingState==2?19f:3f)+f.phase)*(active&&fishingState==2?25f:6f))*Mathf.Deg2Rad;
    float inv=1/FishLength(f.kind);
    fishShaderData[i]=new Vector4(f.position.x,f.position.z,Mathf.Cos(angle)*inv,Mathf.Sin(angle)*inv);
   }
   PublishFishShaderData();
   rippleAge+=dt;
   Shader.SetGlobalVector("_EvergroveFishingRipple",new Vector4(ripplePoint.x,ripplePoint.z,rippleAge,Mathf.Clamp01(1-rippleAge/1.2f)));
  }
  void FishingRipple(Vector3 p){ripplePoint=p;rippleAge=0;}
  Vector3 RodTip()=>rodModel.TransformPoint(new Vector3(0,0,RodTipLength));
  void FishingPose(float pitch,float lean,float wrist){
   rightArm.localRotation=Quaternion.Euler(pitch,0,-11);
   leftArm.localRotation=Quaternion.Euler(pitch*.55f-10,12,13);
   if(!CanoeActive){headRig.localRotation=Quaternion.Euler(Mathf.Clamp(-pitch*.10f,-2,10),0,-1);leftLeg.localRotation=Quaternion.Euler(-lean*.38f,0,-3);rightLeg.localRotation=Quaternion.Euler(lean*.42f,0,3);}
   avatar.localRotation=Quaternion.Euler(lean,0,-2);
   rodModel.localRotation=Quaternion.Euler(wrist,0,0);
  }
  void DrawFishingLine(float slack){
   Vector3 a=RodTip(),b=bobber.position;
   bool bobberAboveWater=b.y>=WaterSurfaceHeight(b.x,b.z);
   for(int i=0;i<fishLine.positionCount;i++){
    float t=i/(float)(fishLine.positionCount-1);
    Vector3 p=Vector3.Lerp(a,b,t)-Vector3.up*(Mathf.Sin(t*Mathf.PI)*slack);
    if(t>.08f&&Bank(p.x,p.z)<0&&bobberAboveWater)p.y=Mathf.Max(WaterSurfaceHeight(p.x,p.z)+.025f,p.y);
    fishLine.SetPosition(i,p);
   }
  }
  void BeginReel(bool success){
   if(!success&&targetFish>=0&&swimmingFish[targetFish]!=null)ScareSwimmingFish(swimmingFish[targetFish]);
   reelSuccess=success;reelElapsed=0;reelStart=bobber.position;fishingState=4;FishingRipple(castPoint);
   gatherCooldown=ReelDuration+.08f;
  }
  void AnimateFishing(float dt){
   if(fishingState==0){if(rodModel!=null)rodModel.localRotation=Quaternion.identity;return;}
   if(fishingState==3){
    castElapsed+=dt;float u=Mathf.Clamp01(castElapsed/CastDuration);
    if(u<.36f){
     float w=Mathf.SmoothStep(0,1,u/.36f);FishingPose(Mathf.Lerp(-12,-115,w),-7*w,-12*w);
     bobber.position=RodTip()-Vector3.up*.18f;DrawFishingLine(.025f);
    }else{
     float v=Mathf.Clamp01((u-.36f)/.64f);
     FishingPose(Mathf.Lerp(-115,-9,Mathf.SmoothStep(0,1,v)),Mathf.Sin(v*Mathf.PI)*9,Mathf.Sin(v*Mathf.PI)*12);
     if(!castReleased){castReleased=true;castStart=RodTip();}
     bobber.position=Vector3.Lerp(castStart,castPoint,v)+Vector3.up*(Mathf.Sin(v*Mathf.PI)*.95f);
     DrawFishingLine(.08f*Mathf.Sin(v*Mathf.PI));
     if(u>=1){fishingState=1;fishTimer=waitDuration;nibblePhase=0;FishingRipple(castPoint);FishingSplash(castPoint,.32f);NotifyGather("Observe a boia e espere a mordida verdadeira.");}
    }
   }else if(fishingState==1||fishingState==2){
    bool bite=fishingState==2;bool nibble=!bite&&nibblePhase==1;float idle=Mathf.Sin(Time.time*2.6f);
    FishingPose(-12+idle*2+(bite?Mathf.Sin(Time.time*20)*4:0),2+idle*.5f,bite?9:0);
    bobber.position=new Vector3(castPoint.x,WaterSurfaceHeight(castPoint.x,castPoint.z)+.10f+(bite?-.19f+.028f*Mathf.Sin(Time.time*25):nibble?-.045f*Mathf.Sin(Mathf.Clamp01(nibbleClock/.28f)*Mathf.PI):.012f*idle),castPoint.z);
    DrawFishingLine(bite?.015f:.17f);
   }else if(fishingState==4){
    reelElapsed+=dt;float u=Mathf.Clamp01(reelElapsed/ReelDuration);
    float jerk=Mathf.SmoothStep(0,1,Mathf.Min(1,u/.26f));
    FishingPose(Mathf.Lerp(-12,-105,jerk)+Mathf.SmoothStep(0,1,u)*47,-10*jerk,15*Mathf.Sin(u*Mathf.PI));
    float travel=Mathf.SmoothStep(0,1,u);
    bobber.position=Vector3.Lerp(reelStart,RodTip(),travel)+Vector3.up*Mathf.Sin(u*Mathf.PI)*.36f;
    DrawFishingLine(.02f);
    if(u>=1){
     bool success=reelSuccess;int caught=fishKind,slot=targetFish;
     CancelFishing();if(success){if(CatchFish(caught)&&slot>=0&&slot<swimmingFish.Length)swimmingFish[slot]=null;}
     WearTool(6);SaveRoots();
    }
   }
  }
  bool CastLocation(out Vector3 point){
   point=Vector3.zero;float reach=RodReach;
   if(!CanoeActive&&Bank(player.position.x,player.position.z)>reach-.2f)return false;
   // Aim directly at a reachable shadow in front of the player rather than
   // always stopping at the first water cell beside the bank.
   float bestScore=float.MinValue;bool found=false;
   foreach(var fish in swimmingFish){
    if(fish==null||!FishWater(fish.position))continue;
    Vector3 delta=fish.position-player.position;delta.y=0;float distance=delta.magnitude;
    if(distance<(CanoeActive?1.8f:1.2f)||distance>reach||Vector3.Dot(delta.normalized,player.forward)<.35f||fish.fleeTime>0)continue;
    float score=Vector3.Dot(delta.normalized,player.forward)*8f-distance*.15f;
    if(score<=bestScore)continue;
    bestScore=score;var ahead=fish.position+new Vector3(Mathf.Cos(fish.angle*Mathf.Deg2Rad),0,Mathf.Sin(fish.angle*Mathf.Deg2Rad))*.85f;var aim=FishWater(ahead)&&GatherDistance(ahead,player.position)<=reach?ahead:fish.position;point=new Vector3(aim.x,WaterY+.10f,aim.z);found=true;
   }
   if(found)return true;
   // No shadow in casting range: search the water for the deepest reachable
   // point, favoring the facing direction and longer casts.
   for(int i=0;i<13;i++){
    float angle=i==0?0:((i+1)/2)*12f*(i%2==0?-1:1);
    Vector3 dir=Quaternion.Euler(0,angle,0)*player.forward;
    for(float dist=reach;dist>=1.2f;dist-=.35f){
     Vector3 p=player.position+dir*dist;if(!FishWater(p))continue;
     float score=dist-Mathf.Abs(angle)*.08f;
     if(score>bestScore){bestScore=score;point=new Vector3(p.x,WaterY+.10f,p.z);found=true;}
     break;
    }
   }return found;
  }
  int ChooseFish(Vector3 p){
   // Rarity increases with distance at spawn, never rerolled as the player moves.
   // Near <= 9 units, remote >= 20 units, with a smooth transition.
   float distance=GatherDistance(p,player.position);
   float remote=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(9f,20f,distance));
   float uncommonFactor=Mathf.Lerp(.45f,1f,remote);
   float u=UnityEngine.Random.value;
   bool sea=Coast(p.x,p.z)<Inland(p.x,p.z);
   if(sea){
    float tuna=Mathf.Lerp(Stormy?.075f:Rainy?.05f:.035f,Stormy?.65f:Rainy?.55f:.45f,remote);
    if(MigrationActive)tuna=Mathf.Min(.82f,tuna*1.8f+.06f);
    return u<tuna?5:4;
   }
   float trout=Mathf.Lerp(Stormy?.045f:Rainy?.025f:.015f,Stormy?.45f:Rainy?.35f:.28f,remote);
   float perch=(Stormy?.23f:Rainy?.14f:.18f)*uncommonFactor;
   if(MigrationActive){trout=Mathf.Min(.65f,trout*1.8f+.05f);perch=Mathf.Min(.28f,perch*1.15f);}
   if(u<trout)return 3;
   if(u<trout+perch)return 2;
   // Preserve the balance of common river fish after removing rare weight.
   float commonRoll=(u-trout-perch)/Mathf.Max(.001f,1f-trout-perch);
   return commonRoll<(Stormy?.32f/.56f:.46f/.76f)?0:1;
  }
  void WildAction(){
   if(gatherTool==GatherTool.Net){
    swingClock=.32f;gatherCooldown=.45f;WildBug best=null;float distance=2.05f+netTier*.60f;
    foreach(var bug in insects){float d=GatherDistance(bug.root.position,player.position);if(d<distance&&bug.root.position.y-player.position.y<1.7f){distance=d;best=bug;}}
    if(best==null){NotifyGather("Aproxime-se de um inseto");return;}
    if(!CatchWild(6+best.kind))return;
    insects.Remove(best);ReleaseWildBug(best);WearTool(7);SaveRoots();return;
   }
   if(fishingState==0){
    if(!CastLocation(out castPoint)){NotifyGather("Vire-se para a água e aproxime-se da margem");return;}
    SelectSwimmingFish();if(targetFish>=0)ApplyBaitToCast();fishingState=3;castElapsed=0;castReleased=false;nibbleRemaining=UnityEngine.Random.Range(0,4);
    waitDuration=UnityEngine.Random.Range(.65f,1.25f)*(rodTier==2?.75f:rodTier==1?.88f:1f);
    Vector3 face=castPoint-player.position;face.y=0;if(face.sqrMagnitude>.01f)player.rotation=Quaternion.LookRotation(face);
    bobber.position=RodTip();bobber.gameObject.SetActive(true);fishLine.enabled=true;
    NotifyGather("Lançando a linha");gatherCooldown=.2f;return;
   }
   if(fishingState==3||fishingState==4)return;
   if(fishingState==1){NotifyGather("Você puxou cedo demais");BeginReel(false);return;}
   BeginReel(targetFish>=0&&swimmingFish[targetFish]!=null);
  }
  bool CatchWild(int id){
   if(!AddItem(12+id,1)){NotifyGather("Mochila cheia");return false;}
   bool first=discoveries[id]==0;if(discoveries[id]<int.MaxValue)discoveries[id]++;PlayGather(pickupClip);
   int bonus=0;
    if(id<6&&MigrationActive){bonus=id==3||id==5?40:15;leaves=(int)System.Math.Min(int.MaxValue,(long)leaves+bonus);}
    NotifyGather((first?"Nova descoberta: ":"Capturado: ")+itemNames[12+id]+(bonus>0?" • +"+bonus+" folhas":""));ShowWildCatch(id);SaveRoots();villageCheckClock=0;return true;
  }
  void ShowWildCatch(int id){
   if(catchDisplay!=null)Destroy(catchDisplay.gameObject);
   catchDisplay=Pivot("New catch",landscape,player.position+Vector3.up*1.65f);
   if(id<6){
    if(!ImportedWild(fishModels[id],catchDisplay)){
     GatherPrimitive(PrimitiveType.Sphere,catchDisplay,Vector3.zero,new Vector3(.5f,.20f,.16f),Quaternion.identity,fishColors[id]);
     GatherPrimitive(PrimitiveType.Cube,catchDisplay,new Vector3(-.28f,0,0),new Vector3(.18f,.18f,.035f),Quaternion.Euler(0,0,45),fishColors[id]);
    }
   }else if(!ImportedWild(wildlifeModels[id-6],catchDisplay)){
    GatherPrimitive(PrimitiveType.Sphere,catchDisplay,Vector3.zero,new Vector3(.18f,.12f,.23f),Quaternion.identity,wildlifeColors[id-6]);
    if(id!=9&&id!=10)for(int i=-1;i<=1;i+=2)GatherPrimitive(PrimitiveType.Sphere,catchDisplay,new Vector3(i*.15f,0,0),new Vector3(.25f,.04f,.20f),Quaternion.identity,wildlifeColors[id-6]);
   }
   catchTime=2.1f;
  }
  int BugKind(bool water){float r=UnityEngine.Random.value;if(water)return r<.86f?2:5;return r<.42f?0:r<.63f?1:r<.83f?4:3;}
  void SpawnWildBug(){
   for(int j=0;j<24;j++){
    float angle=UnityEngine.Random.Range(0f,Mathf.PI*2),dist=UnityEngine.Random.Range(6f,19f);Vector3 p=player.position+new Vector3(Mathf.Cos(angle)*dist,0,Mathf.Sin(angle)*dist);
    float bank=Bank(p.x,p.z);if(bank<1.3f||!Walkable(p))continue;
    bool near=false;foreach(var bug in insects)if(GatherDistance(bug.home,p)<4.8f){near=true;break;}if(near)continue;
    int kind=FlowerAttracts(p)?(UnityEngine.Random.value<.12f?5:UnityEngine.Random.value<.7f?1:0):SeasonalBugKind(p,bank);p.y=Ground(p.x,p.z)+(kind==3||kind==4?.17f:.85f);
    float phase=UnityEngine.Random.Range(0f,6.28f);
    var reused=TakeWildBug(kind,p,phase);if(reused!=null){insects.Add(reused);return;}
    var root=Pivot("Wild "+itemNames[18+kind],landscape,p);var bugNew=new WildBug{root=root,home=p,kind=kind,phase=phase};
    if(!ImportedWild(wildlifeModels[kind],root)){
     GatherPrimitive(PrimitiveType.Capsule,root,Vector3.zero,new Vector3(.075f,.13f,.075f),Quaternion.Euler(90,0,0),"70513c");
     if(kind!=3&&kind!=4){bugNew.left=Pivot("Left wing",root,Vector3.zero);bugNew.right=Pivot("Right wing",root,Vector3.zero);
      for(int k=0;k<2;k++){var wing=k==0?bugNew.left:bugNew.right;float sign=k==0?-1:1;
       GatherPrimitive(PrimitiveType.Sphere,wing,new Vector3(sign*.135f,0,.02f),new Vector3(.27f,.033f,.24f),Quaternion.identity,wildlifeColors[kind]);}
     }else GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(0,.04f,0),new Vector3(.16f,.12f,.22f),Quaternion.identity,wildlifeColors[kind]);
    }insects.Add(bugNew);return;
   }
  }
  void UpdateWildlife(float dt){
   if(catchDisplay!=null){catchTime-=dt;if(catchTime<=0){Destroy(catchDisplay.gameObject);catchDisplay=null;}else{catchDisplay.position=player.position+Vector3.up*(1.65f+.08f*Mathf.Sin(Time.time*5));catchDisplay.Rotate(Vector3.up,dt*95,Space.World);}}
   if(inventoryOpen||craftOpen||journalOpen){CancelFishing();}
   TickFishingEncounter(dt);
   AnimateFishing(dt);UpdateSwimmingFish(dt);
   // Keep the view uncluttered, including during wind events.
   if(insects.Count>BugLimit){
    int farthest=0;float far=-1;
    for(int i=0;i<insects.Count;i++){float d=GatherDistance(insects[i].root.position,player.position);if(d>far){far=d;farthest=i;}}
    if(far>5f){var bug=insects[farthest];insects.RemoveAt(farthest);ReleaseWildBug(bug);}
   }
   spawnTimer-=dt;if(spawnTimer<=0){spawnTimer=BugInterval*UnityEngine.Random.Range(.85f,1.35f);if(insects.Count<BugLimit)SpawnWildBug();}
   for(int i=insects.Count-1;i>=0;i--){var b=insects[i];if(GatherDistance(b.home,player.position)>24){insects.RemoveAt(i);ReleaseWildBug(b);continue;}
    b.simulationDebt+=dt;
     bool detailed=NeedsFullSimulation(b.home,4f);
     if(!detailed&&b.simulationDebt<.20f)continue;
     b.simulationDebt=0;
     float t=Time.time+b.phase;bool ground=b.kind==3||b.kind==4;float radius=ground?.65f:1.1f;
    Vector3 p=b.home+new Vector3(Mathf.Sin(t*.8f)*radius,0,Mathf.Cos(t*.65f)*radius);p.y=Ground(p.x,p.z)+(ground?.15f:.85f+.25f*Mathf.Sin(t*2));
    if(b.kind<=1&&detailed&&!Rainy){
     if(t>=b.flowerScan){FindFlowerPerch(b);b.flowerScan=t+10;}
     if(b.hasFlower){float cycle=Mathf.Repeat(t,12);float landing=Mathf.SmoothStep(0,1,Mathf.Clamp01((cycle-2)/3))*Mathf.SmoothStep(0,1,Mathf.Clamp01((12-cycle)/3));p=Vector3.Lerp(p,b.flower,landing);}
    }
    if(Bank(p.x,p.z)<1.05f)p=b.home;
    Vector3 dir=p-b.root.position;dir.y=0;if(dir.sqrMagnitude>.00001f)b.root.rotation=Quaternion.LookRotation(dir);
    b.root.position=p;if(b.left!=null){float flap=Mathf.Sin(t*19)*48;b.left.localRotation=Quaternion.Euler(0,0,flap);b.right.localRotation=Quaternion.Euler(0,0,-flap);}
   }
  }
  Vector2 JournalCenter()=>TouchCenter(5);
  Vector2 PageCenter()=>GatherSlotCenter(5)+new Vector2(68*UiScale,0);
  void ToggleJournal(){
   journalOpen=!journalOpen;inventoryOpen=false;craftOpen=false;CancelFishing();
   if(journalOpen){encyclopediaDiscoveredOnly=false;ResetEncyclopediaSelection();}
  }
  bool WildPointer(Vector2 screen){
   if(journalOpen)return EncyclopediaPointer(GatherGuiPoint(screen));
   if(TouchControls&&Vector2.Distance(screen,JournalCenter())<41*UiScale){ToggleJournal();return true;}
   return false;
  }
  void WildHUD(){DrawEncyclopedia();}

 }
}
