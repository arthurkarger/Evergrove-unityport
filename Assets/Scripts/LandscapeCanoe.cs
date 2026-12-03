using System;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int CanoeId=86,CanoeRecipePrice=850;
  const float CanoeSeaLimit=15f,CanoeSpeed=4.6f;
  bool canoeRecipe,canoeFishingUnlocked;
  const int CanoeFishingPrice=500;
  bool CanCanoeFish=>canoeRecipe&&canoeFishingUnlocked&&!WebDemo;
  int canoeStage; // 1 boarding, 2 navigation, 3 fade out, 4 fade in
  bool CanoeActive=>canoeStage!=0;
  bool SelectedCanoe=>!WebDemo&&activeQuick>=0&&activeQuick<QuickSize&&bagIds[BagSize+activeQuick]==CanoeId&&ItemCount(CanoeId)>0;
  Transform canoeRoot,canoePaddle,canoeSplash;
  ParticleSystem canoeSpray;
  AudioClip canoeSplashSound;
  Vector3 canoeSafeShore,canoeLaunch,canoeReturn,canoeWater,canoeVelocity;
  float canoeClock,canoeFade,canoeStroke,canoeHeave,canoeHeaveVelocity,canoeRoll,canoeRollVelocity,canoePitch,canoeWakeTimer,canoeBowSprayTimer;
  int canoeWakeIndex,canoeBoardImpact;
  bool canoePaddleWet;
  Quaternion canoeHeading;
  readonly Vector4[] canoeWakePoints=new Vector4[8],canoeWakeDirections=new Vector4[8];
  readonly float[] canoeWakeTimes=new float[8];
  void InitCanoeIcon(){ItemArt("canoe",p=>{p.Poly("805331",8,75,16,43,72,12,91,12,91,35,33,85,13,91);p.Poly("d49b5d",17,73,25,47,76,19,83,19,83,31,29,76,18,81);p.Poly("91613c",28,60,71,29,75,31,31,69);p.Line(44,47,62,58,7,"e0bb80");p.Line(55,12,37,91,5,"a06e40");p.Ell(37,86,7,12,"c18a50",12);});}
  void BuyCanoeRecipe(){
   if(WebDemo)return;
   if(canoeRecipe){fishingShopMessage="Receita aprendida";return;}
   if(leaves<CanoeRecipePrice){fishingShopMessage="Folhas insuficientes.";return;}
   leaves-=CanoeRecipePrice;canoeRecipe=true;fishingShopMessage="Receita de canoa aprendida!";SaveRoots();PlayGather(pickupClip);
  }
  bool CanoeWaterValid(Vector3 p){
   if(Mathf.Abs(p.x)>OceanExtent-22||Mathf.Abs(p.z)>OceanExtent-22)return false;
   if(HighlandFace(p.x,p.z)||Bank(p.x,p.z)>-.40f)return false;
   // A raised deck can be crossed underneath; low decks and piers block the boat.
   if(BridgeReserved(p,.35f)&&(!BridgeDeckAt(p,out float deck)||deck<WaterDatum(p.x,p.z)+.85f))return false;
   return true;
  }
  bool FindCanoeWater(Vector3 shore,out Vector3 water){
   water=shore;float best=float.MaxValue;
   var facing=player.forward;facing.y=0;
   for(float radius=.65f;radius<=3.5f;radius+=.35f)for(int i=0;i<32;i++){
    float a=i*Mathf.PI*2/32;var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
    var p=shore+dir*radius;
    if(!CanoeWaterValid(p))continue;
    bool crossed=false;for(int j=1;j<5;j++){var q=Vector3.Lerp(shore,p,j/5f);if(blockers.IntersectsCircle(q,.23f)){crossed=true;break;}}
    if(crossed)continue;
    float score=radius-.45f*Vector3.Dot(dir,facing);if(score>=best)continue;
    best=score;water=p;
   }
   return best<float.MaxValue;
  }
  bool CanoeShoreValid(Vector3 p)=>ValidSavedPoint(p)&&Bank(p.x,p.z)>.98f&&Walkable(p)&&!NpcNearPoint(p,.8f)&&!BridgeReserved(p,.32f);
  bool FindCanoeShore(Vector3 water,float limit,bool coastOnly,out Vector3 shore){
   shore=canoeSafeShore;
   // Ring search for nearest safe shore, including sandy beaches. No placement on buildings.
   for(float rad=.8f;rad<=limit;rad+=.65f){
    float best=float.MaxValue;Vector3 candidate=shore;
    int samples=Mathf.Clamp(Mathf.CeilToInt(rad*7),20,160);
    for(int i=0;i<samples;i++){
     float a=i*Mathf.PI*2/samples;var p=water+new Vector3(Mathf.Cos(a)*rad,0,Mathf.Sin(a)*rad);
     if((coastOnly&&Coast(p.x,p.z)>8f)||!CanoeShoreValid(p))continue;
     p.y=WalkingGround(p)+.025f;float score=Mathf.Abs(Ground(p.x,p.z)-WaterY);
     if(score<best){best=score;candidate=p;}
    }
    if(best<float.MaxValue){shore=candidate;return true;}
   }
   return false;
  }
  void LaunchCanoe(){
   if(CanoeActive||!SelectedCanoe||HomeInside||!CanoeShoreValid(player.position)){NotifyGather("Use a canoa na margem.");return;}
   if(!FindCanoeWater(player.position,out var water)){NotifyGather("Use a canoa na margem.");return;}
   var model=Resources.Load<GameObject>("BoatArt/canoe");
   if(model==null){NotifyGather("Modelo da canoa indisponível.");return;}
   canoeSafeShore=player.position;canoeLaunch=player.position;canoeWater=water;
   var dir=water-player.position;dir.y=0;canoeHeading=Quaternion.LookRotation(dir);
   canoeRoot=Pivot("Player canoe",landscape,water);canoeRoot.rotation=canoeHeading;
   BoatModel(model,canoeRoot);
   var paddleModel=Resources.Load<GameObject>("BoatArt/canoe_paddle");canoePaddle=Pivot("Canoe paddle",canoeRoot,new Vector3(.48f,.38f,0));
   if(paddleModel!=null)BoatModel(paddleModel,canoePaddle);
   canoeStage=1;canoeClock=0;canoeStroke=0;canoeFade=0;canoeVelocity=Vector3.zero;
   canoeHeave=.55f;canoeHeaveVelocity=0;canoeRoll=0;canoeRollVelocity=0;canoePitch=0;canoeBoardImpact=0;canoePaddleWet=false;
   canoeWakeTimer=0;canoeBowSprayTimer=0;ClearCanoeWake();
   canoeRoot.position=new Vector3(water.x,WaterSurfaceHeight(water.x,water.z),water.z);
   CancelFishing();inventoryOpen=craftOpen=journalOpen=false;actionQueued=false;running=false;moveFinger=runFinger=-1;stick=Vector2.zero;
   canoeRoot.position+=Vector3.up*canoeHeave;player.rotation=canoeHeading;SaveRoots();
  }
  void BoatModel(GameObject prefab,Transform parent){
   var model=Instantiate(prefab,parent,false);
   foreach(var col in model.GetComponentsInChildren<Collider>(true))col.enabled=false;
   foreach(var rr in model.GetComponentsInChildren<MeshRenderer>(true)){
    var ms=rr.sharedMaterials;for(int i=0;i<ms.Length;i++){
     string raw=ms[i]!=null?ms[i].name:"";ms[i]=AvatarMaterial(raw.Length>=7&&raw[0]=='C'?raw.Substring(1,6):"a4794e");
    }rr.sharedMaterials=ms;
   }
  }
  void ClearCanoeWake(){
   canoeWakeIndex=0;Array.Clear(canoeWakePoints,0,canoeWakePoints.Length);Array.Clear(canoeWakeDirections,0,canoeWakeDirections.Length);
   Shader.SetGlobalVector("_EverCanoeHull",Vector4.zero);Shader.SetGlobalVector("_EverCanoeMotion",Vector4.zero);
   Shader.SetGlobalVectorArray("_EverCanoeWake",canoeWakePoints);Shader.SetGlobalVectorArray("_EverCanoeWakeDir",canoeWakeDirections);
  }
  void PushCanoeWake(Vector3 p,Vector3 forward,float strength){
   int i=canoeWakeIndex;canoeWakeIndex=(i+1)%canoeWakePoints.Length;
   canoeWakePoints[i]=new Vector4(p.x,p.z,0,Mathf.Clamp01(strength));
   canoeWakeDirections[i]=new Vector4(forward.x,forward.z,0,0);canoeWakeTimes[i]=Time.time;
  }
  void UpdateCanoeWaterShader(){
   for(int i=0;i<canoeWakePoints.Length;i++){
    var w=canoeWakePoints[i];w.z=Mathf.Max(0,Time.time-canoeWakeTimes[i]);if(w.z>2f)w.w=0;canoeWakePoints[i]=w;
   }
   Shader.SetGlobalVectorArray("_EverCanoeWake",canoeWakePoints);Shader.SetGlobalVectorArray("_EverCanoeWakeDir",canoeWakeDirections);
   if(canoeRoot==null||canoeStage==0||canoeStage>=3){Shader.SetGlobalVector("_EverCanoeHull",Vector4.zero);Shader.SetGlobalVector("_EverCanoeMotion",Vector4.zero);return;}
   var p=canoeRoot.position;var dir=canoeHeading*Vector3.forward;
   Shader.SetGlobalVector("_EverCanoeHull",new Vector4(p.x,p.z,dir.x,dir.z));
   Shader.SetGlobalVector("_EverCanoeMotion",new Vector4(Mathf.Clamp01(canoeVelocity.magnitude/CanoeSpeed),1,0,0));
  }
  void EnsureCanoeSpray(){
   if(canoeSpray!=null)return;
   canoeSplash=Pivot("Canoe spray pool",landscape,Vector3.zero);
   canoeSpray=canoeSplash.gameObject.AddComponent<ParticleSystem>();canoeSpray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=canoeSpray.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
   main.maxParticles=LightweightRendering?96:160;main.gravityModifier=1f;main.startLifetime=.55f;main.startSpeed=0;main.startSize=.045f;
   var emission=canoeSpray.emission;emission.enabled=false;var shape=canoeSpray.shape;shape.enabled=false;
   var renderer=canoeSpray.GetComponent<ParticleSystemRenderer>();
   var sprayMaterial=new Material(VillageWaterFxMaterial());owned.Add(sprayMaterial);
   const int texSize=32;var tex=new Texture2D(texSize,texSize,TextureFormat.RGBA32,false);tex.name="Canoe droplet soft mask";
   var pixels=new Color32[texSize*texSize];
   for(int y=0;y<texSize;y++)for(int x=0;x<texSize;x++){
    float u=(x+.5f)/texSize*2-1,v=(y+.5f)/texSize*2-1;
    float alpha=1-Mathf.SmoothStep(.22f,1f,Mathf.Sqrt(u*u+v*v));
    pixels[y*texSize+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(alpha*255));
   }
   tex.SetPixels32(pixels);tex.wrapMode=TextureWrapMode.Clamp;tex.Apply(false,true);owned.Add(tex);
   sprayMaterial.mainTexture=tex;renderer.sharedMaterial=sprayMaterial;
   renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=1.5f;renderer.velocityScale=.10f;
   renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
   var size=canoeSpray.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,1),new Keyframe(.70f,.65f),new Keyframe(1,0)));
   var color=canoeSpray.colorOverLifetime;color.enabled=true;var gradient=new Gradient();
   gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.72f,.91f,.95f),1)},new[]{new GradientAlphaKey(.8f,0),new GradientAlphaKey(.65f,.55f),new GradientAlphaKey(0,1)});
   color.color=new ParticleSystem.MinMaxGradient(gradient);canoeSpray.Play();
  }
  void EmitCanoeSpray(Vector3 p,Vector3 direction,float strength,int count){
   EnsureCanoeSpray();if(!canoeSpray.isPlaying)canoeSpray.Play();
   p.y=WaterSurfaceHeight(p.x,p.z)+.035f;
   for(int i=0;i<count;i++){
    float a=UnityEngine.Random.Range(0f,Mathf.PI*2),r=UnityEngine.Random.Range(.05f,.27f);
    var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
    var v=radial*UnityEngine.Random.Range(.5f,1.9f)*strength+direction*.6f;
    v.y=UnityEngine.Random.Range(.9f,2.8f)*strength;
    var ep=new ParticleSystem.EmitParams{position=p+radial*r,velocity=v,startLifetime=UnityEngine.Random.Range(.28f,.65f),startSize=UnityEngine.Random.Range(.022f,.065f)*Mathf.Lerp(.7f,1f,strength),startColor=new Color(.81f,.95f,1,.86f)};
    canoeSpray.Emit(ep,1);
   }
  }
  void StartCanoeSplash(Vector3 p,float strength=1f){
   ReportWaterImpact(p,strength);
   PushCanoeWake(p,Vector3.zero,strength);
   EmitCanoeSpray(p,Vector3.zero,strength,Mathf.RoundToInt((LightweightRendering?22:36)*strength));
   if(canoeSplashSound==null)canoeSplashSound=MakeStep(2,7);
   if(!soundMuted&&gatherAudio!=null)gatherAudio.PlayOneShot(canoeSplashSound,Mathf.Lerp(.3f,.85f,strength));
  }
  void CanoePose(float dt,float moving){
   canoeStroke=Mathf.Repeat(canoeStroke+dt*Mathf.Lerp(0.65f,4.7f,moving),Mathf.PI*2);
   if(canoeRoot==null)return;
   var p=canoeRoot.position;var forward=canoeHeading*Vector3.forward;var right=canoeHeading*Vector3.right;
   var front=p+forward*1.10f;var back=p-forward*1.10f;var port=p-right*.43f;var starboard=p+right*.43f;
   float bow=WaterSurfaceHeight(front.x,front.z),stern=WaterSurfaceHeight(back.x,back.z);
   float left=WaterSurfaceHeight(port.x,port.z),rightY=WaterSurfaceHeight(starboard.x,starboard.z);
   canoeHeaveVelocity+=(-canoeHeave*32f-canoeHeaveVelocity*5.8f)*dt;canoeHeave+=canoeHeaveVelocity*dt;
   canoeRollVelocity+=(-canoeRoll*26f-canoeRollVelocity*5.1f)*dt;canoeRoll+=canoeRollVelocity*dt;
   float pitch=-Mathf.Atan2(bow-stern,2.2f)*Mathf.Rad2Deg;
   float roll=Mathf.Atan2(rightY-left,.86f)*Mathf.Rad2Deg;
   canoePitch=Mathf.Lerp(canoePitch,Mathf.Clamp(pitch,-11,11)-moving*1.5f,1-Mathf.Exp(-dt*8));
   p.y=(bow+stern+left+rightY)*.25f+.025f+canoeHeave;canoeRoot.position=p;
   canoeRoot.rotation=canoeHeading*Quaternion.Euler(canoePitch,0,Mathf.Clamp(roll,-12,12)+canoeRoll+Mathf.Sin(canoeStroke)*moving*3.5f);
   float phase=Mathf.Sin(canoeStroke),sweep=Mathf.Cos(canoeStroke);
   if(canoePaddle!=null){
    canoePaddle.localPosition=new Vector3(.43f+.045f*phase*moving,.62f+.11f*phase*moving,.12f+sweep*.28f*moving);
    canoePaddle.localRotation=Quaternion.Euler(-36*sweep*moving,0, -22+phase*18*moving);
    var blade=canoePaddle.TransformPoint(new Vector3(0,-.80f,0));
    bool wet=moving>.15f&&blade.y<WaterSurfaceHeight(blade.x,blade.z)+.025f;
    if(canoeStage==2&&wet&&!canoePaddleWet){StartCanoeSplash(blade,.36f);canoeRollVelocity-=5.0f*moving;}
    canoePaddleWet=wet;
   }
   avatar.localPosition=Vector3.zero;avatar.localRotation=Quaternion.Euler(5+6*sweep*moving,phase*9*moving,-phase*4*moving);
   leftLeg.localRotation=Quaternion.Euler(-58,0,-8);rightLeg.localRotation=Quaternion.Euler(-58,0,8);
   leftArm.localRotation=Quaternion.Euler(-43+18*sweep*moving,0,15+7*phase*moving);
   rightArm.localRotation=Quaternion.Euler(-65-24*sweep*moving,0,-25+8*phase*moving);
   headRig.localRotation=Quaternion.Euler(-3,phase*3*moving,0);
  }
  void UpdateCanoeWake(float dt,float moving){
   if(canoeRoot==null)return;
   var forward=canoeHeading*Vector3.forward;var stern=canoeRoot.position-forward*1.05f;
   canoeWakeTimer-=dt;canoeBowSprayTimer-=dt;
   if(moving>.12f&&canoeWakeTimer<=0){canoeWakeTimer=.24f;PushCanoeWake(stern,forward,moving);}
   if(moving>.4f&&canoeBowSprayTimer<=0){
    canoeBowSprayTimer=.12f;var bow=canoeRoot.position+forward*.98f;
    var side=canoeHeading*Vector3.right;
    EmitCanoeSpray(bow+side*.28f,side*moving,.45f*moving,2);
    EmitCanoeSpray(bow-side*.28f,-side*moving,.45f*moving,2);
   }
  }
  bool canoeFishMode;
  Vector2 CanoeFishCenter()=>GatherActionCenter()+new Vector2(-108*UiScale,0);
  void CanoeFishAction(){
   if(!CanCanoeFish){NotifyGather("Aprenda a pescar na canoa com o Pescador.");return;}
   if(!ToolUnlocked(6)){NotifyGather("Fabrique uma vara de pesca primeiro.");return;}
   if(gatherCooldown>0&&fishingState==0)return;
   canoeFishMode=true;canoeVelocity=Vector3.zero;SelectGatherTool(6);WildAction();
   if(fishingState==0)StopCanoeFishing();
  }
  void StopCanoeFishing(){
   CancelFishing();canoeFishMode=false;SelectGatherTool(0);
   if(canoePaddle!=null)canoePaddle.gameObject.SetActive(true);
  }
  Vector2 ReadCanoeInput(out bool exit){
   exit=Input.GetKeyDown(KeyCode.E);
   if(CanCanoeFish&&(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.F)))CanoeFishAction();
   Vector2 keys=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),
    (Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
   stick=Vector2.zero;bool seen=false;
   for(int i=0;i<Input.touchCount;i++){
    var t=Input.GetTouch(i);
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){if(t.fingerId==moveFinger)moveFinger=-1;continue;}
    if(t.phase==TouchPhase.Began){
     if(CanCanoeFish&&Vector2.Distance(t.position,CanoeFishCenter())<46*UiScale){CanoeFishAction();continue;}
     if(Vector2.Distance(t.position,GatherActionCenter())<53*UiScale){exit=true;continue;}
     if(moveFinger<0&&CanStartMove(t.position)){moveFinger=t.fingerId;dynamicOrigin=t.position;}
    }
    if(t.fingerId==moveFinger){seen=true;stick=Vector2.ClampMagnitude((t.position-ActiveMoveCenter())/(62*UiScale),1);}
   }
   if(!seen)moveFinger=-1;if(stick.magnitude<.12f)stick=Vector2.zero;
   return Vector2.ClampMagnitude(keys+stick,1);
  }
  void StartCanoeReturn(Vector3 shore){
   StopCanoeFishing();canoeReturn=shore;canoeStage=3;canoeFade=0;moveFinger=-1;stick=Vector2.zero;
  }
  void UpdateCanoe(){
   float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);canoeClock+=dt;
   if(canoeStage==1){
    if(canoeRoot==null){StartCanoeReturn(canoeSafeShore);return;}
    float t=Mathf.Clamp01(canoeClock/1.14f);CanoePose(dt,0);
    if(canoeBoardImpact==0&&canoeClock>=.22f){canoeBoardImpact=1;canoeHeaveVelocity-=.65f;StartCanoeSplash(canoeRoot.position,.9f);}
    var seat=canoeRoot.TransformPoint(new Vector3(0,.25f,0));
    if(t<.20f){
     float crouch=Mathf.Sin(t/.20f*Mathf.PI*.5f);player.position=canoeLaunch;
     avatar.localPosition=Vector3.down*.09f*crouch;avatar.localRotation=Quaternion.Euler(14*crouch,0,0);
     leftLeg.localRotation=Quaternion.Euler(-22*crouch,0,-4);rightLeg.localRotation=Quaternion.Euler(-22*crouch,0,4);
     leftArm.localRotation=Quaternion.Euler(32*crouch,0,12);rightArm.localRotation=Quaternion.Euler(32*crouch,0,-12);
    }else if(t<.78f){
     float u=Mathf.Clamp01((t-.20f)/.58f),arc=4*u*(1-u);
     player.position=Vector3.Lerp(canoeLaunch,seat,u)+Vector3.up*arc*.67f;
     avatar.localRotation=Quaternion.Euler(Mathf.Lerp(15,-6,u),0,0);
     leftLeg.localRotation=Quaternion.Euler(-25-35*arc,0,-8);rightLeg.localRotation=Quaternion.Euler(-35-25*arc,0,8);
     leftArm.localRotation=Quaternion.Euler(-70*arc,0,25);rightArm.localRotation=Quaternion.Euler(-70*arc,0,-25);
    }else{
     if(canoeBoardImpact==1){canoeBoardImpact=2;canoeHeaveVelocity-=1.3f;canoeRollVelocity+=16f;StartCanoeSplash(canoeRoot.position,.72f);}
     player.position=seat;player.rotation=canoeRoot.rotation;
     float settle=1-Mathf.SmoothStep(0,1,(t-.78f)/.22f);avatar.localPosition=Vector3.down*.08f*settle;
    }
    if(t>=1){canoeStage=2;canoeClock=0;}return;
   }
   if(canoeStage==3){
    canoeFade=Mathf.MoveTowards(canoeFade,1,dt*2.0f);if(canoeFade<1)return;
    Vector3 landing=canoeReturn;
    if(!CanoeShoreValid(landing)&&!FindCanoeShore(canoeRoot!=null?canoeRoot.position:canoeSafeShore,35f,false,out landing))landing=canoeSafeShore;
    if(!CanoeShoreValid(landing)&&!VillageArrivalPoint(out landing))landing=canoeSafeShore;
    player.position=landing;
    player.position=new Vector3(player.position.x,WalkingGround(player.position)+.025f,player.position.z);
    if(canoeRoot!=null)Destroy(canoeRoot.gameObject);canoeRoot=null;canoePaddle=null;
    if(canoeSpray!=null)canoeSpray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    ClearCanoeWake();player.rotation=Quaternion.Euler(0,canoeHeading.eulerAngles.y,0);
    avatar.localPosition=Vector3.zero;avatar.localRotation=Quaternion.identity;
    canoeStage=4;canoeSafeShore=player.position;CameraPose(true);AnimateLivingPlayer(0,.05f);SaveRoots();return;
   }
   if(canoeStage==4){canoeFade=Mathf.MoveTowards(canoeFade,0,dt*2f);if(canoeFade<=0){canoeStage=0;moveFinger=-1;stick=Vector2.zero;NotifyGather("Canoa guardada na mochila.");SaveRoots();}return;}
   if(canoeRoot==null){StartCanoeReturn(canoeSafeShore);return;}
   gatherCooldown=Mathf.Max(0,gatherCooldown-dt);
   var input=ReadCanoeInput(out bool exit);var p=canoeRoot.position;
   if(canoeFishMode){if(input.sqrMagnitude>.04f||exit){StopCanoeFishing();}else{input=Vector2.zero;canoeVelocity=Vector3.zero;}}
   if(canoePaddle!=null)canoePaddle.gameObject.SetActive(!canoeFishMode);
   if(exit){
    if(FindCanoeShore(p,4.5f,false,out var shore)){StartCanoeReturn(shore);return;}
    NotifyGather("Aproxime-se da margem para desembarcar.");
   }
   Vector3 dir=new Vector3(input.x,0,input.y);if(dir.sqrMagnitude>.01f)canoeHeading=Quaternion.Slerp(canoeHeading,Quaternion.LookRotation(dir),1-Mathf.Exp(-dt*8));
   canoeVelocity=Vector3.MoveTowards(canoeVelocity,dir*CanoeSpeed,dt*(dir.sqrMagnitude>.01f?6.5f:3.1f));
   var previous=p;var delta=canoeVelocity*dt;var target=p+delta;
   if(CanoeWaterValid(target))p=target;
   else{
    var x=p+new Vector3(delta.x,0,0);if(CanoeWaterValid(x))p=x;
    var z=p+new Vector3(0,0,delta.z);if(CanoeWaterValid(z))p=z;
   }
   var actual=(p-previous)/Mathf.Max(.001f,dt);actual.y=0;
   canoeVelocity=actual;float moving=Mathf.Clamp01(actual.magnitude/CanoeSpeed);
   canoeRoot.position=p;CanoePose(dt,moving);player.position=canoeRoot.TransformPoint(new Vector3(0,.25f,0));player.rotation=canoeFishMode&&fishingState>0?Quaternion.LookRotation(new Vector3(castPoint.x-player.position.x,0,castPoint.z-player.position.z)):canoeRoot.rotation;
   UpdateWildlife(dt);if(canoeFishMode&&fishingState==0)StopCanoeFishing();
   UpdateCanoeWake(dt,moving);
   if(Coast(p.x,p.z)<-CanoeSeaLimit||Mathf.Abs(p.x)>OceanExtent-30||Mathf.Abs(p.z)>OceanExtent-30){
    FindCanoeShore(p,35f,true,out var shore);StartCanoeReturn(shore);return;
   }
   gatherNoticeTimer=Mathf.Max(0,gatherNoticeTimer-dt);UpdateWeather(dt);UpdateRoots(dt);if(demoFinished)return;UpdateLivingWorld(dt);UpdateNpcs(dt);UpdateEvents(dt);TickVillageProgress();
  }
  void DrawCanoeHUD(){
   float k=UiScale;if(gameHudHidden){if(canoeFade>0)UiBox(new Rect(0,0,Screen.width/k,Screen.height/k),new Color(0,0,0,canoeFade),0);return;}var safe=Screen.safeArea;
   var panel=new Rect(safe.center.x/k-172,(Screen.height-safe.yMax)/k+15,344,44);UiBox(panel,UiPanelColor,10);
   UiLabel(panel,canoeFishMode?"Canoa • Pesca":"Canoa • Navegação",uiHeading);
   if(canoeStage==2){
    if(TouchControls){
     var a=GatherGuiPoint(ActiveMoveCenter());if(!dynamicStick||moveFinger>=0){Circle(a,74,new Color(.10f,.19f,.15f,.36f));Circle(a+new Vector2(stick.x,-stick.y)*47,27,new Color(.95f,.97f,.91f,.78f));}
     var b=GatherGuiPoint(GatherActionCenter());UiControl(b,46,"canoe",42,true);UiLabel(new Rect(b.x-72,b.y+49,144,30),"Desembarcar",uiSmall);
     if(CanCanoeFish){var fish=GatherGuiPoint(CanoeFishCenter());UiControl(fish,43,RodIcon(rodTier),40,ToolUnlocked(6));UiLabel(new Rect(fish.x-60,fish.y+45,120,30),fishingState>0?"Puxar":"Pescar",uiSmall);}
     DrawPauseEntry();
    }else UiLabel(new Rect(panel.x-50,panel.yMax+6,panel.width+100,30),CanCanoeFish?"WASD • Navegar / E • Desembarcar / Espaço • Pescar":"WASD • Navegar / E • Desembarcar",uiSmall);
    if(gatherNoticeTimer>0)UiLabel(new Rect(panel.x-70,panel.yMax+38,panel.width+140,30),gatherNotice,uiRun);
   }
   if(canoeFade>0)UiBox(new Rect(0,0,Screen.width/k,Screen.height/k),new Color(0,0,0,canoeFade),0);
  }
  void ResetCanoe(){
   canoeFishMode=false;canoeFishingUnlocked=false;canoeRecipe=false;canoeStage=0;canoeFade=0;canoeClock=0;
   if(canoeRoot!=null)Destroy(canoeRoot.gameObject);if(canoeSplash!=null)Destroy(canoeSplash.gameObject);
   canoeRoot=canoePaddle=canoeSplash=null;canoeSpray=null;canoeVelocity=Vector3.zero;ClearCanoeWake();
  }
 }
}
