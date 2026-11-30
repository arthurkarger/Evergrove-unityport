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
   if(beach?(Coast(p.x,p.z)<1.1f||Coast(p.x,p.z)>2.5f||Inland(p.x,p.z)<4f):b<3f)return false;
   if(!Walkable(p)||NpcNearPoint(p,1.4f))return false;
   foreach(var obstacle in blockers)if(p.x>obstacle.min.x-.7f&&p.x<obstacle.max.x+.7f&&p.z>obstacle.min.z-.7f&&p.z<obstacle.max.z+.7f)return false;
   foreach(var plot in farm.Values)if(GatherDistance(CellPoint(new Vector2Int(plot.x,plot.z)),p)<1.4f)return false;
   return true;
  }
  Vector3 EventPoint(int i,bool beach){
   var rng=new System.Random(EventHash(day,100+i));
   for(int attempt=0;attempt<2500;attempt++){
    float x=(float)rng.NextDouble()*120-60,z=(float)rng.NextDouble()*112-56;
    var p=new Vector3(x,Ground(x,z),z);
    if(!EventPointValid(p,beach))continue;
    bool close=false;for(int j=0;j<i;j++)if(eventPoints[j]!=Vector3.zero&&GatherDistance(p,eventPoints[j])<4f){close=true;break;}
    if(!close)return p;
   }
   return Vector3.zero;
  }
  void ResetEventDay(){
   eventDay=day;eventMask=0;eventPoints=new Vector3[8];
   var kind=EventForDay(day);
   if(kind==IslandEvent.Wreck||kind==IslandEvent.Bottle)eventPoints[0]=EventPoint(0,true);
   if(kind==IslandEvent.Merchant){if(VillageArrivalPoint(out var p))eventPoints[0]=p;else eventPoints[0]=EventPoint(0,false);}
   if(kind==IslandEvent.Bottle)eventPoints[1]=EventPoint(1,false);
   if(kind==IslandEvent.Glow)for(int i=0;i<4;i++)eventPoints[i]=EventPoint(i,false);
   if(EventForDay(day-1)==IslandEvent.Meteors)for(int i=4;i<8;i++)eventPoints[i]=EventPoint(i,false);
   SaveRoots();
  }
  string EventModel(int i){
   if(i>=4)return "event_star";
   switch(EventForDay(day)){
    case IslandEvent.Wreck:return i==0?"event_wreck":null;
    case IslandEvent.Merchant:return i==0?"event_merchant":null;
    case IslandEvent.Glow:return "event_mushroom";
    case IslandEvent.Bottle:return i==0?"event_bottle":i==1?"event_treasure":null;
   }return null;
  }
  bool EventVisible(int i){
   if(eventPoints==null||eventPoints.Length!=8||eventPoints[i]==Vector3.zero||EventClaimed(i))return false;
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
    string color=model=="event_star"?"f7ce71":model=="event_mushroom"?"67daca":model=="event_bottle"?"80b7a0":"aa7850";
    var type=model=="event_mushroom"||model=="event_bottle"?PrimitiveType.Capsule:model=="event_star"?PrimitiveType.Sphere:PrimitiveType.Cube;
    Vector3 size=model=="event_merchant"?new Vector3(1.5f,1.3f,.8f):model=="event_wreck"?new Vector3(1.8f,.7f,.8f):new Vector3(.35f,.32f,.35f);
    GatherPrimitive(type,t,Vector3.up*size.y*.5f,size,Quaternion.identity,color);
   }
   if(model=="event_star"||model=="event_mushroom"){
    foreach(var r in t.GetComponentsInChildren<Renderer>()){
     var ms=r.sharedMaterials;
     for(int j=0;j<ms.Length;j++)if(ms[j]!=null&&ms[j].HasProperty("_EmissionColor")){
      var m=new Material(ms[j]);owned.Add(m);m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",model=="event_star"?new Color(.6f,.35f,.08f):new Color(.06f,.5f,.35f));ms[j]=m;
     }r.sharedMaterials=ms;
    }
   }
   return t;
  }
  void UpdateEvents(float dt){
   if(!rootsReady)return;
   if(eventDay!=day||eventPoints==null||eventPoints.Length!=8)ResetEventDay();
   if(eventRenderedDay!=day){
    foreach(var t in eventObjects)if(t!=null)Destroy(t.gameObject);
    Array.Clear(eventObjects,0,eventObjects.Length);eventRenderedDay=day;meteorTimer=3;
    if(EventForDay(day)!=IslandEvent.None)NotifyGather("Evento: "+eventLabels[(int)EventForDay(day)]);
    else if(EventForDay(day-1)==IslandEvent.Meteors)NotifyGather("Fragmentos estelares caíram na ilha!");
   }
   for(int i=0;i<8;i++){
    bool active=EventVisible(i);string model=active?EventModel(i):null;
    if(model!=null&&eventObjects[i]==null)eventObjects[i]=MakeEventObject(i,model);
    if(eventObjects[i]!=null&&eventObjects[i].gameObject.activeSelf!=active)eventObjects[i].gameObject.SetActive(active);
   }
   UpdateMeteorTrail(dt);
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
   if(inventoryOpen||craftOpen||journalOpen||fishingState!=0||buildOpen||npcDialogue!=null)return -1;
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
    var q=eventPoints[1];string hint=(q.z>=0?"norte":"sul")+"-"+(q.x>=0?"leste":"oeste");
    NotifyGather("Mapa encontrado! Tesouro no "+hint+". Siga as pistas do mapa.");
   }else{
    int coins=model=="event_wreck"?125:model=="event_treasure"?240:0;
    leaves=(int)Math.Min(int.MaxValue,(long)leaves+coins);
    NotifyGather(model=="event_star"?"Fragmento estelar coletado!":model=="event_mushroom"?"Cogumelo luminoso coletado!":model=="event_wreck"?"Destroços: ferro + 125 folhas":"Tesouro: floreira + 240 folhas!");
   }
   if(eventObjects[i]!=null)eventObjects[i].gameObject.SetActive(false);
   PlayGather(pickupClip);SaveRoots();return true;
  }
  void DrawEventHUD(){
   if(inventoryOpen||craftOpen||journalOpen||fishingState!=0)return;
   var kind=EventForDay(day);string message=kind==IslandEvent.None?"":eventLabels[(int)kind];
   if(EventForDay(day-1)==IslandEvent.Meteors)message+=(message==""?"":" • ")+"Fragmentos estelares";
   if(kind==IslandEvent.Bottle&&EventClaimed(0)&&!EventClaimed(1)&&eventPoints!=null&&eventPoints[1]!=Vector3.zero){
    float d=GatherDistance(player.position,eventPoints[1]);var delta=eventPoints[1]-player.position;
    string dir=Mathf.Abs(delta.x)>Mathf.Abs(delta.z)?(delta.x>0?"leste":"oeste"):(delta.z>0?"norte":"sul");
    message="Tesouro: "+dir+" • "+(d<5?"muito perto":d<15?"perto":"longe");
   }
   if(message!=""){var s=Screen.safeArea;float k=UiScale;var r=new Rect(s.xMin/k+18,(Screen.height-s.yMax)/k+180,260,32);UiBox(r,UiPanelColor,8);UiLabel(r,message,uiSmall);}
   int i=NearbyEvent();if(i<0)return;var a=EventActionRect(i);UiTile(a,true);
   string model=EventModel(i);string action=model=="event_merchant"?"Mercador":model=="event_wreck"||model=="event_treasure"?"Vasculhar":"Pegar";UiLabel(a,(Application.isMobilePlatform?"":"E • ")+action,uiDarkCenter);
  }
  Rect EventShopRow(Rect p,int i)=>new Rect(p.x+20,p.y+82+i*65,p.width-40,58);
  void DrawEventShop(){
   var p=FishingShopPanel();UiScrim();UiPanel(p);UiLabel(new Rect(p.x+20,p.y+12,p.width-260,42),"Mercador ambulante",uiHeading);
   UiLabel(new Rect(p.xMax-218,p.y+12,165,42),leaves+" folhas",uiLabel);UiClose(new Vector2(p.xMax-30,p.y+28));
   string[] names={"Sementes de morango ×3 • 65 folhas","Iscas especiais ×5 • 80 folhas","Floreira ×1 • 90 folhas","Trocar fragmento estelar • +150 folhas"};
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
    else{int cost=i==0?65:i==1?80:90;if(leaves<cost){eventShopMessage="Folhas insuficientes.";return;}
     if(i==1){if(fishingBait>994){eventShopMessage="Limite de iscas.";return;}fishingBait+=5;}
     else if(!AddItem(i==0?41:35,i==0?3:1)){eventShopMessage="Mochila cheia.";return;}leaves-=cost;}
    SyncBag();SaveRoots();PlayGather(pickupClip);eventShopMessage="Negócio concluído!";return;
   }
  }
 }
}
