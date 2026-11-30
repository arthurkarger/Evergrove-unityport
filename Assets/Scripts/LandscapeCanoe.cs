using System;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int CanoeId=86,CanoeRecipePrice=850;
  const float CanoeSeaLimit=15f,CanoeSpeed=4.6f;
  bool canoeRecipe;
  int canoeStage; // 1 boarding, 2 navigation, 3 fade out, 4 fade in
  bool CanoeActive=>canoeStage!=0;
  bool SelectedCanoe=>!WebDemo&&activeQuick>=0&&activeQuick<QuickSize&&bagIds[BagSize+activeQuick]==CanoeId&&ItemCount(CanoeId)>0;
  Transform canoeRoot,canoePaddle,canoeSplash;
  readonly Transform[] canoeDrops=new Transform[10];
  Vector3 canoeSafeShore,canoeLaunch, canoeReturn, canoeWater, canoeSplashPoint;
  float canoeClock,canoeFade,canoeStroke,canoeSplashClock;
  Quaternion canoeHeading;
  void InitCanoeIcon(){ItemArt("canoe",p=>{p.Poly("805331",8,75,16,43,72,12,91,12,91,35,33,85,13,91);p.Poly("d49b5d",17,73,25,47,76,19,83,19,83,31,29,76,18,81);p.Poly("91613c",28,60,71,29,75,31,31,69);p.Line(44,47,62,58,7,"e0bb80");p.Line(55,12,37,91,5,"a06e40");p.Ell(37,86,7,12,"c18a50",12);});}
  void BuyCanoeRecipe(){
   if(WebDemo)return;
   if(canoeRecipe){fishingShopMessage="Receita aprendida";return;}
   if(leaves<CanoeRecipePrice){fishingShopMessage="Folhas insuficientes.";return;}
   leaves-=CanoeRecipePrice;canoeRecipe=true;fishingShopMessage="Receita de canoa aprendida!";SaveRoots();PlayGather(pickupClip);
  }
  bool CanoeWaterValid(Vector3 p){
   if(Mathf.Abs(p.x)>OceanExtent-22||Mathf.Abs(p.z)>OceanExtent-22)return false;
   if(Bank(p.x,p.z)>-.40f)return false;
   // A raised deck can be crossed underneath; low decks and piers block the boat.
   if(BridgeReserved(p,.35f)&&(!BridgeDeckAt(p,out float deck)||deck<WaterY+.85f))return false;
   return true;
  }
  bool FindCanoeWater(Vector3 shore,out Vector3 water){
   water=shore;float best=float.MaxValue;
   var facing=player.forward;facing.y=0;
   for(float radius=.65f;radius<=3.5f;radius+=.35f)for(int i=0;i<32;i++){
    float a=i*Mathf.PI*2/32;var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
    var p=shore+dir*radius;
    if(!CanoeWaterValid(p))continue;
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
   canoeStage=1;canoeClock=0;canoeStroke=0;canoeFade=0;
   canoeRoot.position=new Vector3(water.x,WaterSurfaceHeight(water.x,water.z),water.z);
   CancelFishing();inventoryOpen=craftOpen=journalOpen=false;actionQueued=false;running=false;moveFinger=runFinger=-1;stick=Vector2.zero;
   player.rotation=canoeHeading;StartCanoeSplash(water);SaveRoots();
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
  void StartCanoeSplash(Vector3 p){
   if(canoeSplash==null){
    canoeSplash=Pivot("Canoe splash pool",landscape,Vector3.zero);
    for(int i=0;i<canoeDrops.Length;i++)canoeDrops[i]=GatherPrimitive(PrimitiveType.Sphere,canoeSplash,Vector3.zero,new Vector3(.08f,.11f,.08f),Quaternion.identity,"d2f3f5");
   }
   canoeSplashPoint=p;canoeSplashClock=.55f;canoeSplash.gameObject.SetActive(true);PlayGather(pickupClip);
  }
  void UpdateCanoeSplash(float dt){
   if(canoeSplash==null||canoeSplashClock<=0)return;
   canoeSplashClock=Mathf.Max(0,canoeSplashClock-dt);float t=1-canoeSplashClock/.55f;
   canoeSplash.position=new Vector3(canoeSplashPoint.x,WaterSurfaceHeight(canoeSplashPoint.x,canoeSplashPoint.z),canoeSplashPoint.z);
   for(int i=0;i<canoeDrops.Length;i++){
    float a=i*2.39996f,r=(.25f+t*.75f)*(1+(i%3)*.12f);
    canoeDrops[i].localPosition=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(t*Mathf.PI)*(.36f+(i%3)*.14f),Mathf.Sin(a)*r);
    canoeDrops[i].localScale=Vector3.one*(.09f*(1-t*.8f));
   }
   if(canoeSplashClock<=0)canoeSplash.gameObject.SetActive(false);
  }
  void CanoePose(float dt,float moving){
   canoeStroke+=dt*(1.7f+moving*4.2f);
   if(canoeRoot!=null){
    var p=canoeRoot.position;p.y=WaterSurfaceHeight(p.x,p.z)+.025f+.018f*Mathf.Sin(canoeStroke);canoeRoot.position=p;
    canoeRoot.rotation=canoeHeading*Quaternion.Euler(0,0,Mathf.Sin(canoeStroke)*moving*3f);
    if(canoePaddle!=null)canoePaddle.localRotation=Quaternion.Euler(20*Mathf.Sin(canoeStroke)*moving,0,32+22*Mathf.Cos(canoeStroke)*moving);
   }
   avatar.localPosition=Vector3.zero;avatar.localRotation=Quaternion.identity;
   leftLeg.localRotation=Quaternion.Euler(-38,0,-6);rightLeg.localRotation=Quaternion.Euler(-38,0,6);
   leftArm.localRotation=Quaternion.Euler(-22+Mathf.Sin(canoeStroke)*20*moving,0,14);
   rightArm.localRotation=Quaternion.Euler(-42-Mathf.Sin(canoeStroke)*25*moving,0,-20);
  }
  Vector2 ReadCanoeInput(out bool exit){
   exit=Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Space);
   Vector2 keys=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),
    (Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
   stick=Vector2.zero;bool seen=false;
   for(int i=0;i<Input.touchCount;i++){
    var t=Input.GetTouch(i);
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){if(t.fingerId==moveFinger)moveFinger=-1;continue;}
    if(t.phase==TouchPhase.Began){
     if(Vector2.Distance(t.position,GatherActionCenter())<53*UiScale){exit=true;continue;}
     if(moveFinger<0&&CanStartMove(t.position)){moveFinger=t.fingerId;dynamicOrigin=t.position;}
    }
    if(t.fingerId==moveFinger){seen=true;stick=Vector2.ClampMagnitude((t.position-ActiveMoveCenter())/(62*UiScale),1);}
   }
   if(!seen)moveFinger=-1;if(stick.magnitude<.12f)stick=Vector2.zero;
   return Vector2.ClampMagnitude(keys+stick,1);
  }
  void StartCanoeReturn(Vector3 shore){
   canoeReturn=shore;canoeStage=3;canoeFade=0;moveFinger=-1;stick=Vector2.zero;
  }
  void UpdateCanoe(){
   float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);UpdateCanoeSplash(dt);canoeClock+=dt;
   if(canoeStage==1){
    float t=Mathf.Clamp01(canoeClock/.62f);CanoePose(dt,0);var seat=canoeRoot.position+Vector3.up*.25f;
    player.position=Vector3.Lerp(canoeLaunch,seat,Mathf.SmoothStep(0,1,t))+Vector3.up*Mathf.Sin(t*Mathf.PI)*.65f;
    leftArm.localRotation=Quaternion.Euler(-65*Mathf.Sin(t*Mathf.PI),0,20);rightArm.localRotation=Quaternion.Euler(-65*Mathf.Sin(t*Mathf.PI),0,-20);
    if(t>=1){canoeStage=2;canoeClock=0;StartCanoeSplash(canoeRoot.position);}return;
   }
   if(canoeStage==3){
    canoeFade=Mathf.MoveTowards(canoeFade,1,dt*2.0f);if(canoeFade<1)return;
    player.position=CanoeShoreValid(canoeReturn)?canoeReturn:canoeSafeShore;
    player.position=new Vector3(player.position.x,WalkingGround(player.position)+.025f,player.position.z);
    if(canoeRoot!=null)Destroy(canoeRoot.gameObject);canoeRoot=null;canoePaddle=null;
    if(canoeSplash!=null)canoeSplash.gameObject.SetActive(false);
    canoeStage=4;canoeSafeShore=player.position;CameraPose(true);AnimateLivingPlayer(0,.05f);SaveRoots();return;
   }
   if(canoeStage==4){canoeFade=Mathf.MoveTowards(canoeFade,0,dt*2f);if(canoeFade<=0){canoeStage=0;moveFinger=-1;stick=Vector2.zero;NotifyGather("Canoa guardada na mochila.");SaveRoots();}return;}
   if(canoeRoot==null){StartCanoeReturn(canoeSafeShore);return;}
   var input=ReadCanoeInput(out bool exit);var p=canoeRoot.position;
   if(exit){
    if(FindCanoeShore(p,4.5f,false,out var shore)){StartCanoeReturn(shore);return;}
    NotifyGather("Aproxime-se da margem para desembarcar.");
   }
   Vector3 dir=new Vector3(input.x,0,input.y);if(dir.sqrMagnitude>.01f)canoeHeading=Quaternion.Slerp(canoeHeading,Quaternion.LookRotation(dir),1-Mathf.Exp(-dt*8));
   var delta=dir*CanoeSpeed*dt;var target=p+delta;
   if(CanoeWaterValid(target))p=target;
   else{
    var x=p+new Vector3(delta.x,0,0);if(CanoeWaterValid(x))p=x;
    var z=p+new Vector3(0,0,delta.z);if(CanoeWaterValid(z))p=z;
   }
   canoeRoot.position=p;CanoePose(dt,input.magnitude);player.position=canoeRoot.position+Vector3.up*.25f;player.rotation=canoeHeading;
   if(Coast(p.x,p.z)<-CanoeSeaLimit||Mathf.Abs(p.x)>OceanExtent-30||Mathf.Abs(p.z)>OceanExtent-30){
    FindCanoeShore(p,35f,true,out var shore);StartCanoeReturn(shore);return;
   }
   gatherNoticeTimer=Mathf.Max(0,gatherNoticeTimer-dt);UpdateWeather(dt);UpdateRoots(dt);if(demoFinished)return;UpdateLivingWorld(dt);UpdateNpcs(dt);
  }
  void DrawCanoeHUD(){
   float k=UiScale;var safe=Screen.safeArea;
   var panel=new Rect(safe.center.x/k-172,(Screen.height-safe.yMax)/k+15,344,44);UiBox(panel,UiPanelColor,10);
   UiLabel(panel,"Canoa • Navegação",uiHeading);
   if(canoeStage==2){
    if(TouchControls){
     var a=GatherGuiPoint(ActiveMoveCenter());if(!dynamicStick||moveFinger>=0){Circle(a,74,new Color(.10f,.19f,.15f,.36f));Circle(a+new Vector2(stick.x,-stick.y)*47,27,new Color(.95f,.97f,.91f,.78f));}
     var b=GatherGuiPoint(GatherActionCenter());UiControl(b,46,"canoe",42,true);UiLabel(new Rect(b.x-72,b.y+49,144,30),"Desembarcar",uiSmall);
     DrawPauseEntry();
    }else UiLabel(new Rect(panel.x-50,panel.yMax+6,panel.width+100,30),"WASD • Navegar / E • Desembarcar",uiSmall);
    if(gatherNoticeTimer>0)UiLabel(new Rect(panel.x-70,panel.yMax+38,panel.width+140,30),gatherNotice,uiRun);
   }
   if(canoeFade>0)UiBox(new Rect(0,0,Screen.width/k,Screen.height/k),new Color(0,0,0,canoeFade),0);
  }
  void ResetCanoe(){
   canoeRecipe=false;canoeStage=0;canoeFade=0;canoeClock=0;canoeSplashClock=0;
   if(canoeRoot!=null)Destroy(canoeRoot.gameObject);if(canoeSplash!=null)Destroy(canoeSplash.gameObject);
   canoeRoot=canoePaddle=canoeSplash=null;
  }
 }
}
