using System;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  enum IslandEvent { None, Meteors, Wreck, Merchant, Migration, Glow, Bottle }
  int eventDay,eventMask,eventRenderedDay=-1;
  Vector3[] eventPoints;
  readonly Transform[] eventObjects=new Transform[8];
  bool eventShopOpen;
  string eventShopMessage="";
  LineRenderer meteorTrail;
  float meteorTimer=5,meteorLife;
  // A fixed pool of visible fireflies; only the closest organisms receive actual point lights.
  const int BioFlyCount=32,BioLightCount=4;
  sealed class BioFly {
   public Transform root;
   public MeshRenderer renderer;
   public MaterialPropertyBlock block;
   public Vector3 home;
   public float phase,fade,pulse;
   public bool placed;
  }
  readonly BioFly[] bioFlies=new BioFly[BioFlyCount];
  readonly Light[] bioLights=new Light[BioLightCount];
  readonly int[] bioTargets=new int[BioLightCount];
  System.Random bioRandom;
  float bioScan,bioClock,bioFade;
  bool bioInitialized;
  static bool BioForest(float x,float z){
   var b=BiomeAt(x,z);
   return b==Biome.Forest||(ProceduralIsland&&b==Biome.Highland);
  }
  void InitBioPool(){
   if(bioInitialized||moteMesh==null)return;
   var material=Resources.Load<Material>("LandscapeMote");
   if(material==null)return;
   bioRandom=new System.Random(EventHash(day,711));
   for(int i=0;i<BioFlyCount;i++){
    var t=Pivot("Bioluminescent firefly",landscape,Vector3.zero);
    t.gameObject.AddComponent<MeshFilter>().sharedMesh=moteMesh;
    var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=material;
    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;r.enabled=false;
    var block=new MaterialPropertyBlock();block.SetFloat("_BioGlow",1);
    bioFlies[i]=new BioFly{root=t,renderer=r,block=block};
   }
   for(int i=0;i<BioLightCount;i++){
    var t=Pivot("Living blue point light",landscape,Vector3.zero);
    var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;
    l.color=new Color(.17f,.58f,1f);l.range=4.1f;l.intensity=0;
    l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForcePixel;l.enabled=false;
    bioLights[i]=l;bioTargets[i]=-1;
   }
   bioInitialized=true;
  }
  bool PlaceBioFly(BioFly fly){
   for(int a=0;a<16;a++){
    float angle=(float)bioRandom.NextDouble()*Mathf.PI*2;
    float radius=Mathf.Lerp(3.3f,19f,(float)bioRandom.NextDouble());
    Vector3 p=player.position+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
    if(Mathf.Abs(p.x)>Extent-2||Mathf.Abs(p.z)>Extent-2||Bank(p.x,p.z)<2.1f||!BioForest(p.x,p.z))continue;
    bool close=false;
    foreach(var other in bioFlies)if(other!=fly&&other.placed&&(other.home-p).sqrMagnitude<2.25f){close=true;break;}
    if(close)continue;
    p.y=Ground(p.x,p.z);
    fly.home=p;fly.phase=(float)bioRandom.NextDouble()*Mathf.PI*2;fly.fade=0;fly.placed=true;
    return true;
   }
   return false;
  }
  bool BioTarget(int id,out Vector3 p,out float strength){
   p=Vector3.zero;strength=0;
   if(id<0)return false;
   if(id<BioFlyCount){
    var f=bioFlies[id];if(f==null||!f.placed||!f.renderer.enabled)return false;
    p=f.root.position;strength=f.pulse*f.fade;
   }else{
    int index=id-BioFlyCount;
    if(index>=4||!EventVisible(index)||eventObjects[index]==null||!eventObjects[index].gameObject.activeSelf)return false;
    p=eventObjects[index].position+Vector3.up*.48f;
    strength=.82f+.12f*Mathf.Sin(bioClock*1.4f+index*2.3f);
   }
   return true;
  }
  void SelectBioLights(int limit){
   // Stable nearest-source selection, refreshed only a few times per second.
   for(int i=0;i<BioLightCount;i++){
    int best=-1;float bestScore=13f*13f;
    if(i<limit)for(int j=0;j<BioFlyCount+4;j++){
     bool used=false;for(int k=0;k<i;k++)if(bioTargets[k]==j){used=true;break;}
     if(used||!BioTarget(j,out var p,out var strength)||strength<.10f)continue;
     float score=(p-player.position).sqrMagnitude;
     if(j>=BioFlyCount)score*=.72f;
     if(bioTargets[i]==j)score*=.78f;
     if(score<bestScore){bestScore=score;best=j;}
    }
    bioTargets[i]=best;
   }
  }
  void UpdateBioluminescence(float dt){
   bool active=EventForDay(day)==IslandEvent.Glow&&EventNight&&!Stormy;
   if(!active&&!bioInitialized)return;
   if(active&&player!=null&&cam!=null)InitBioPool();
   if(!bioInitialized)return;
   bioFade=dt<=0?(active?1:0):Mathf.MoveTowards(bioFade,active?1:0,dt*1.4f);
   if(!active&&bioFade<=0){
    foreach(var f in bioFlies){f.renderer.enabled=false;f.placed=false;f.fade=0;}
    for(int i=0;i<BioLightCount;i++){bioLights[i].enabled=false;bioLights[i].intensity=0;bioTargets[i]=-1;}
    bioScan=0;return;
   }
   if(player==null||cam==null)return;
   int flyLimit=titleQuality==0?12:titleQuality==1?18:titleQuality==2?26:32;
   int lightLimit=titleQuality==0?2:titleQuality==1?3:4;
   bioClock+=dt;bioScan-=dt;bool scan=bioScan<=0;
   if(scan)bioScan=.40f;
   int placedThisScan=0;
   for(int i=0;i<BioFlyCount;i++){
    var f=bioFlies[i];
    if(f.placed&&(i>=flyLimit||GatherDistance(f.home,player.position)>25f)){
     f.placed=false;f.renderer.enabled=false;f.fade=0;
    }
    if(!f.placed&&active&&i<flyLimit&&scan&&placedThisScan<8){
     if(PlaceBioFly(f))placedThisScan++;
    }
    if(!f.placed)continue;
    float t=bioClock*.68f+f.phase;
    Vector3 p=f.home+new Vector3(Mathf.Sin(t)*.83f,.65f+Mathf.Sin(t*1.7f+f.phase)*.32f,Mathf.Cos(t*.79f)*.78f);
    p.y+=Mathf.Sin(t*.43f)*.25f;
    f.root.position=p;f.root.rotation=cam.transform.rotation;
    f.fade=dt<=0?1:Mathf.MoveTowards(f.fade,1,dt*1.1f);
    f.pulse=.36f+.64f*Mathf.Pow(.5f+.5f*Mathf.Sin(t*2.7f+f.phase),2);
    f.root.localScale=Vector3.one*(.34f+.15f*f.pulse);
    f.block.SetColor("_MoteColor",new Color(.12f,.55f,1f,bioFade*f.fade*f.pulse));
    f.renderer.SetPropertyBlock(f.block);f.renderer.enabled=true;
   }
   if(scan||dt<=0)SelectBioLights(lightLimit);
   for(int i=0;i<BioLightCount;i++){
    var l=bioLights[i];
    if(i>=lightLimit||!BioTarget(bioTargets[i],out var p,out var strength)){l.enabled=false;l.intensity=0;continue;}
    l.transform.position=p;l.intensity=2.6f*strength*bioFade;l.enabled=l.intensity>.015f;
   }
  }
  Vector2 meteorStart;
  readonly string[] eventLabels={"","Chuva de meteoros","Naufrágio na praia","Mercador ambulante","Migração de peixes","Noite bioluminescente","Garrafa misteriosa"};
  int EventHash(int d,int salt){
   uint n=unchecked((uint)weatherSeed+(uint)d*747796405u+(uint)salt*2891336453u);
   n=unchecked((n^(n>>16))*2246822519u);n=unchecked((n^(n>>13))*3266489917u);return (int)((n^(n>>16))&0x7fffffffu);
  }
  IslandEvent RawIslandEvent(int d){
   if(d<2||weatherSeed==0||EventHash(d,19)%100>=35)return IslandEvent.None;
   int roll=EventHash(d,41)%100;
   if(d>2&&WeatherForDay(d-1)==WeatherKind.Storm&&roll<48)return IslandEvent.Wreck;
   if(roll<17)return IslandEvent.Meteors;
   if(roll<36)return IslandEvent.Merchant;
   if(roll<60)return IslandEvent.Migration;
   if(roll<80)return IslandEvent.Glow;
   return IslandEvent.Bottle;
  }
  IslandEvent EventForDay(int d){
   if(DeveloperWorld&&developerEvents.TryGetValue(d,out var forced))return forced;
   IslandEvent e=RawIslandEvent(d);
   if(e!=IslandEvent.None&&e==RawIslandEvent(d-1))return IslandEvent.None;
   if((e==IslandEvent.Meteors||e==IslandEvent.Glow)&&WeatherForDay(d)==WeatherKind.Storm)return IslandEvent.Bottle;
   return e;
  }
  bool MigrationActive=>EventForDay(day)==IslandEvent.Migration;
  float EventHour=>(6+dayClock/DaySeconds*24)%24;
  bool EventNight=>EventHour>=19||EventHour<5;
  bool EventClaimed(int i)=>(eventMask&(1<<i))!=0;
  bool EventPointValid(Vector3 p,bool beach){
   float b=Bank(p.x,p.z);
   if(Mathf.Abs(p.x)>Extent-1||Mathf.Abs(p.z)>Extent-1)return false;
   if(beach?(Coast(p.x,p.z)<1.1f||Coast(p.x,p.z)>5f||Inland(p.x,p.z)<2f):b<1.4f)return false;
   if(!Walkable(p)||NpcNearPoint(p,1.4f))return false;
   foreach(var obstacle in blockers)if(p.x>obstacle.min.x-.7f&&p.x<obstacle.max.x+.7f&&p.z>obstacle.min.z-.7f&&p.z<obstacle.max.z+.7f)return false;
   foreach(var plot in farm.Values)if(GatherDistance(CellPoint(new Vector2Int(plot.x,plot.z)),p)<1.4f)return false;
   return true;
  }
  bool EventSeparated(Vector3 p,int i){
   for(int j=0;j<eventPoints.Length;j++)if(j!=i&&eventPoints[j]!=Vector3.zero&&GatherDistance(p,eventPoints[j])<3.5f)return false;
   return true;
  }
  Vector3 EventPoint(int i,bool beach){
   var rng=new System.Random(EventHash(day,100+i));
   Vector3 origin=player!=null?player.position:Vector3.zero;
   if(i==1&&EventForDay(day)==IslandEvent.Bottle&&eventPoints[0]!=Vector3.zero)origin=eventPoints[0];
   // Search nearby first, then broaden to the island. Evaluate expensive obstacle checks only on dry candidates.
   for(int attempt=0;attempt<1200;attempt++){
    float x,z;
    if(attempt<480){
     float a=(float)rng.NextDouble()*Mathf.PI*2;
     float radius=Mathf.Lerp(5,attempt<240?16:32,(float)rng.NextDouble());
     x=origin.x+Mathf.Cos(a)*radius;z=origin.z+Mathf.Sin(a)*radius;
    }else{x=(float)rng.NextDouble()*(Extent-2)*2-Extent+2;z=(float)rng.NextDouble()*(Extent-2)*2-Extent+2;}
    var p=new Vector3(x,0,z);
    if(i<4&&EventForDay(day)==IslandEvent.Glow&&attempt<900&&!BioForest(x,z))continue;
    if(!EventPointValid(p,beach)||!EventSeparated(p,i))continue;
    p.y=Ground(x,z);return p;
   }
   // Deterministic grid fallback, with nearest valid point preferred.
   Vector3 best=Vector3.zero;float dist=float.MaxValue;
   for(float z=-Extent+2;z<Extent-1;z+=2f)for(float x=-Extent+2;x<Extent-1;x+=2f){
    var p=new Vector3(x,0,z);float d=GatherDistance(origin,p);
    if(d>=dist||!EventPointValid(p,beach)||!EventSeparated(p,i))continue;
    p.y=Ground(x,z);best=p;dist=d;
   }
   return best;
  }
  bool RepairEventPoints(){
   bool changed=false;
   for(int i=0;i<8;i++){
    string model=EventModel(i);
    if(model==null||EventClaimed(i))continue;
    bool beach=model=="event_wreck"||model=="event_bottle";
    if(eventPoints[i]!=Vector3.zero&&EventPointValid(eventPoints[i],beach))continue;
    Vector3 next=EventPoint(i,beach);
    if(next==eventPoints[i])continue;
    eventPoints[i]=next;changed=true;
   }
   return changed;
  }
  void ResetEventDay(){
   eventDay=day;eventMask=0;eventPoints=new Vector3[8];
   RepairEventPoints();SaveRoots();
  }
  string EventModel(int i){
   if(i>=4)return EventForDay(day-1)==IslandEvent.Meteors?"event_star":null;
   switch(EventForDay(day)){
    case IslandEvent.Wreck:return i==0?"event_wreck":null;
    case IslandEvent.Merchant:return i==0?"event_merchant":null;
    case IslandEvent.Glow:return "event_mushroom";
    case IslandEvent.Bottle:return i==0?"event_bottle":i==1?"event_treasure":null;
   }return null;
  }
  bool EventVisible(int i){
   if(eventPoints==null||eventPoints.Length!=8||eventPoints[i]==Vector3.zero||EventClaimed(i)||EventModel(i)==null)return false;
   if(i>=4)return true;
   var e=EventForDay(day);
   if(e==IslandEvent.Glow)return EventNight;
   if(e==IslandEvent.Bottle&&i==1)return EventClaimed(0);
   if(e==IslandEvent.Merchant)return EventHour>=7&&EventHour<19;
   return true;
  }
  Transform MakeEventObject(int i,string model){
   var t=Pivot(model,landscape,eventPoints[i]);
   t.localRotation=Quaternion.Euler(0,EventHash(day,200+i)%360,0);
   if(!FarmModel(model,t)){
    string color=model=="event_star"?"f7ce71":model=="event_mushroom"?"65cfff":model=="event_bottle"?"80b7a0":"aa7850";
    var type=model=="event_mushroom"||model=="event_bottle"?PrimitiveType.Capsule:model=="event_star"?PrimitiveType.Sphere:PrimitiveType.Cube;
    Vector3 size=model=="event_merchant"?new Vector3(1.5f,1.3f,.8f):model=="event_wreck"?new Vector3(1.8f,.7f,.8f):new Vector3(.35f,.32f,.35f);
    GatherPrimitive(type,t,Vector3.up*size.y*.5f,size,Quaternion.identity,color);
   }
   if(model=="event_star"||model=="event_mushroom"){
    foreach(var r in t.GetComponentsInChildren<Renderer>()){
     var ms=r.sharedMaterials;
     for(int j=0;j<ms.Length;j++)if(ms[j]!=null&&ms[j].HasProperty("_EmissionColor")){
      var m=new Material(ms[j]);owned.Add(m);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",model=="event_star"?new Color(.6f,.35f,.08f):new Color(.12f,.65f,1.2f));ms[j]=m;
     }r.sharedMaterials=ms;
    }
   }
   return t;
  }
  void UpdateEvents(float dt){
   if(!rootsReady)return;
   bool newDay=eventDay!=day||eventPoints==null||eventPoints.Length!=8;
   if(newDay)ResetEventDay();
   if(eventRenderedDay!=day){
    if(!newDay&&RepairEventPoints())SaveRoots();
    foreach(var t in eventObjects)if(t!=null){t.gameObject.SetActive(false);Destroy(t.gameObject);}
    Array.Clear(eventObjects,0,eventObjects.Length);eventRenderedDay=day;meteorTimer=3;
    if(EventForDay(day)!=IslandEvent.None)NotifyGather("Evento: "+eventLabels[(int)EventForDay(day)]);
    else if(EventForDay(day-1)==IslandEvent.Meteors)NotifyGather("Fragmentos estelares caíram na ilha!");
   }
   for(int i=0;i<8;i++){
    bool active=EventVisible(i);string model=active?EventModel(i):null;
    if(model!=null&&eventObjects[i]==null)eventObjects[i]=MakeEventObject(i,model);
    if(eventObjects[i]!=null&&eventObjects[i].gameObject.activeSelf!=(model!=null))eventObjects[i].gameObject.SetActive(model!=null);
   }
   UpdateMeteorTrail(dt);
   UpdateBioluminescence(dt);
  }
  void UpdateMeteorTrail(float dt){
   bool active=EventForDay(day)==IslandEvent.Meteors&&EventNight&&!Stormy;
   if(!active){if(meteorTrail!=null)meteorTrail.enabled=false;meteorLife=0;return;}
   meteorTimer-=dt;
   if(meteorTimer<=0){
    meteorTimer=UnityEngine.Random.Range(5f,11f);meteorLife=1.1f;
    meteorStart=new Vector2(UnityEngine.Random.Range(.15f,.95f),UnityEngine.Random.Range(.70f,.98f));
    if(meteorTrail==null){
     var shader=Shader.Find("Sprites/Default");if(shader==null)return;
     var g=new GameObject("Shooting star");g.transform.SetParent(transform,false);meteorTrail=g.AddComponent<LineRenderer>();
     var mat=new Material(shader);owned.Add(mat);meteorTrail.sharedMaterial=mat;
     meteorTrail.positionCount=2;meteorTrail.startWidth=.005f;meteorTrail.endWidth=.025f;
     meteorTrail.startColor=new Color(1,.8f,.45f,0);meteorTrail.endColor=new Color(1,.93f,.73f,1);
     meteorTrail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;meteorTrail.receiveShadows=false;
    }
   }
   if(meteorTrail==null)return;
   meteorLife=Mathf.Max(0,meteorLife-dt);meteorTrail.enabled=meteorLife>0;
   if(meteorLife<=0)return;
   float u=1-meteorLife/1.1f;
   var a=meteorStart+new Vector2(-.22f,-.16f)*Mathf.Max(0,u-.25f);
   var b=meteorStart+new Vector2(-.22f,-.16f)*u;
   meteorTrail.SetPosition(0,cam.ViewportToWorldPoint(new Vector3(a.x,a.y,cam.nearClipPlane+.6f)));
   meteorTrail.SetPosition(1,cam.ViewportToWorldPoint(new Vector3(b.x,b.y,cam.nearClipPlane+.6f)));
  }
  int NearbyEvent(){
   if(player==null||inventoryOpen||craftOpen||journalOpen||fishingState!=0||buildOpen||npcDialogue!=null||eventShopOpen||fishingShopOpen)return -1;
   int best=-1;float distance=2.25f;
   for(int i=0;i<8;i++)if(eventObjects[i]!=null&&eventObjects[i].gameObject.activeSelf&&EventVisible(i)){
    float d=GatherDistance(player.position,eventObjects[i].position);if(d<distance){distance=d;best=i;}
   }return best;
  }
  Rect EventActionRect(int i){
   var q=GatherGuiPoint(cam.WorldToScreenPoint(eventObjects[i].position+Vector3.up*1.15f));
   return new Rect(q.x-72,q.y-24,144,42);
  }
  bool EventPointer(Vector2 p){int i=NearbyEvent();return i>=0&&EventActionRect(i).Contains(GatherGuiPoint(p))&&TryEventAction();}
  bool TryEventAction(){
   int i=NearbyEvent();if(i<0)return false;
   string model=EventModel(i);
   if(model=="event_merchant"){eventShopOpen=true;eventShopMessage="";CancelFishing();moveFinger=runFinger=-1;stick=Vector2.zero;actionQueued=false;return true;}
   int reward=model=="event_star"?50:model=="event_mushroom"?51:model=="event_wreck"?37:model=="event_treasure"?35:-1;
   int count=model=="event_wreck"?3:1;
   if(reward>=0&&!AddItem(reward,count)){NotifyGather("Mochila cheia");return true;}
   eventMask|=1<<i;
   if(model=="event_bottle"){
    if(eventPoints[1]==Vector3.zero)eventPoints[1]=EventPoint(1,false);
    NotifyGather(eventPoints[1]!=Vector3.zero?"Mapa encontrado! Siga a direção no painel.":"Mapa encontrado! + 300 folhas");
    if(eventPoints[1]==Vector3.zero){eventMask|=2;leaves=(int)Math.Min(int.MaxValue,(long)leaves+300);}
   }else{
    int coins=model=="event_wreck"?180:model=="event_treasure"?300:model=="event_star"?60:45;
    leaves=(int)Math.Min(int.MaxValue,(long)leaves+coins);
    NotifyGather(model=="event_star"?"Fragmento estelar + 60 folhas":model=="event_mushroom"?"Cogumelo luminoso + 45 folhas":model=="event_wreck"?"Destroços: 3 ferros + 180 folhas":"Tesouro: floreira + 300 folhas!");
   }
   if(eventObjects[i]!=null)eventObjects[i].gameObject.SetActive(false);
   PlayGather(pickupClip);SaveRoots();return true;
  }
  string EventDirection(Vector3 target){
   Vector3 delta=target-player.position;
   float d=GatherDistance(player.position,target);
   if(d<2.25f)return "aqui";
   string dir=Mathf.Abs(delta.x)>Mathf.Abs(delta.z)?(delta.x>0?"leste":"oeste"):(delta.z>0?"norte":"sul");
   return dir+" • "+Mathf.CeilToInt(d)+" m";
  }
  string EventTargetName(int i){
   string model=EventModel(i);
   return model=="event_star"?"Fragmento":model=="event_mushroom"?"Cogumelo":model=="event_wreck"?"Destroços":model=="event_merchant"?"Mercador":model=="event_bottle"?"Garrafa":"Tesouro";
  }
  void DrawEventHUD(){
   if(player==null||inventoryOpen||craftOpen||journalOpen||fishingState!=0||npcDialogue!=null)return;
   var kind=EventForDay(day);
   bool fragments=EventForDay(day-1)==IslandEvent.Meteors;
   string message=kind==IslandEvent.None?"":eventLabels[(int)kind];
   string detail="";
   if(kind==IslandEvent.Meteors)detail=EventNight?"Estrelas no céu • fragmentos amanhã":"Começa às 19h • fragmentos amanhã";
   if(kind==IslandEvent.Glow)detail=EventNight?"Vaga-lumes azuis nas florestas":"Começa às 19h • 45 folhas por cogumelo";
   if(kind==IslandEvent.Merchant&&(EventHour<7||EventHour>=19))detail="Atendimento das 7h às 19h";
   if(kind==IslandEvent.Migration)detail="Mais peixes raros • bônus por captura";
   int nearest=-1,remaining=0,stars=0,glow=0;float distance=float.MaxValue;
   if(eventPoints!=null&&eventPoints.Length==8){
    for(int j=0;j<8;j++){
     if(EventModel(j)==null||EventClaimed(j)||eventPoints[j]==Vector3.zero)continue;
     remaining++;if(j>=4)stars++;else if(kind==IslandEvent.Glow)glow++;
     if(!EventVisible(j))continue;
     float d=GatherDistance(player.position,eventPoints[j]);
     if(d<distance){nearest=j;distance=d;}
    }
   }
   if(fragments&&kind==IslandEvent.None)message="Fragmentos estelares";
   if(nearest>=0){
    string progress=nearest>=4?" ("+stars+" restantes)":kind==IslandEvent.Glow?" ("+glow+" restantes)":"";
    string target=EventTargetName(nearest)+progress+": "+EventDirection(eventPoints[nearest]);
    detail=detail==""?target:detail+" • "+target;
   }else if((kind==IslandEvent.Wreck||kind==IslandEvent.Bottle||kind==IslandEvent.Glow||fragments)&&remaining==0&&detail=="")detail="Coleta concluída ou sem locais disponíveis";
   if(message!=""||detail!=""){
    var s=Screen.safeArea;float k=UiScale,w=Mathf.Min(450,s.width/k-40);
    var r=new Rect(s.center.x/k-w/2,(Screen.height-s.yMax)/k+136,w,detail==""?30:56);
    UiBox(r,UiPanelColor,8);UiLabel(new Rect(r.x+5,r.y,r.width-10,27),message,uiSmall);
    if(detail!="")UiLabel(new Rect(r.x+5,r.y+26,r.width-10,26),detail,uiSmall);
   }
   int i=NearbyEvent();if(i<0)return;var a=EventActionRect(i);UiTile(a,true);
   string model=EventModel(i);string action=model=="event_merchant"?"Mercador":model=="event_wreck"||model=="event_treasure"?"Vasculhar":"Pegar";UiLabel(a,(Application.isMobilePlatform?"":"E • ")+action,uiDarkCenter);
  }
  Rect EventShopRow(Rect p,int i)=>new Rect(p.x+20,p.y+82+i*65,p.width-40,58);
  void DrawEventShop(){
   var p=FishingShopPanel();UiScrim();UiPanel(p);UiLabel(new Rect(p.x+20,p.y+12,p.width-260,42),"Mercador ambulante",uiHeading);
   UiLabel(new Rect(p.xMax-218,p.y+12,165,42),leaves+" folhas",uiLabel);UiClose(new Vector2(p.xMax-30,p.y+28));
   string[] names={"Sementes de morango ×3 • 45 folhas","Iscas especiais ×5 • 50 folhas","Fertilizante ×3 • 60 folhas","Trocar fragmento estelar • +150 folhas"};
   for(int i=0;i<4;i++){var r=EventShopRow(p,i);UiTile(r);UiLabel(new Rect(r.x+12,r.y,r.width-150,r.height),names[i],uiLabel);var b=FishingShopAction(r);UiTile(b,true);UiLabel(b,i==3?"Trocar":"Comprar",uiDarkCenter);}
   UiLabel(new Rect(p.x+20,p.yMax-50,p.width-40,35),eventShopMessage,uiSmall);
  }
  void CloseEventShop(){eventShopOpen=false;moveFinger=runFinger=-1;stick=Vector2.zero;actionQueued=false;}
  void UpdateEventShop(){
   if(Input.GetKeyDown(KeyCode.Escape)){CloseEventShop();return;}
   Vector2 s=Vector2.zero;bool click=false;
   if(!Application.isMobilePlatform&&Input.GetMouseButtonDown(0)){s=Input.mousePosition;click=true;}
   for(int i=0;i<Input.touchCount&&!click;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began){s=t.position;click=true;}}
   if(!click)return;var p=FishingShopPanel();var q=GatherGuiPoint(s);
   if(FishingShopClose(p).Contains(q)||!p.Contains(q)){CloseEventShop();return;}
   for(int i=0;i<4;i++)if(FishingShopAction(EventShopRow(p,i)).Contains(q)){
    if(i==3){if(ItemCount(50)<1){eventShopMessage="Você precisa de um fragmento.";return;}if(leaves>int.MaxValue-150){eventShopMessage="Carteira cheia.";return;}SetCount(50,ItemCount(50)-1);leaves+=150;}
    else{int cost=i==0?45:i==1?50:60;if(leaves<cost){eventShopMessage="Folhas insuficientes.";return;}
     if(i==1){if(fishingBait>994){eventShopMessage="Limite de iscas.";return;}fishingBait+=5;}
     else if(!AddItem(i==0?41:46,3)){eventShopMessage="Mochila cheia.";return;}leaves-=cost;}
    SyncBag();SaveRoots();PlayGather(pickupClip);eventShopMessage="Negócio concluído!";return;
   }
  }
 }
}
