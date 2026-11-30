using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int HomeLotId=72, FirstHomeFurniture=66, LastHomeFurniture=71;
  const string HomeOwner="player";
  static bool HomeFurniture(int id)=>id>=FirstHomeFurniture&&id<=LastHomeFurniture;
  readonly string[] homeNames={"Cama de madeira","Cadeira","Mesa","Sofá","Estante","Luminária"};
  readonly string[] homeArt={"home_bed","home_chair","home_table","home_sofa","home_shelf","home_lamp"};
  readonly Vector2[] homeHalf={new Vector2(.72f,1.05f),new Vector2(.39f,.42f),new Vector2(.78f,.53f),new Vector2(1.02f,.52f),new Vector2(.77f,.36f),new Vector2(.30f,.30f)};
  [Serializable] sealed class HomeFurnitureSave {public int id,rotation;public float x,z;}
  HouseLotSave insideHouse;
  Transform homeRoom;
  Vector3 homeReturn;
  Quaternion homeReturnRotation;
  const float HomeY=300;
  bool homeEdit;
  int homeSelected=66,homeRotation,homeMove=-1;
  Vector2 homeCell;
  Transform homeGhost;
  bool homeTargetSet;
  readonly List<Transform> homeVisuals=new List<Transform>();
  float homeFade;
  int homeTransition;
  HouseLotSave homeNext;
  string homeMessage="";
  Color homeOldSky,homeOldEquator,homeOldGround,homeOldSunColor;float homeOldSunIntensity;Quaternion homeOldSunRotation;
  bool HomeInside=>insideHouse!=null;
  bool OwnHome=>HomeInside&&insideHouse.resident==HomeOwner;
  Vector3 HomePosition(float x,float z)=>new Vector3(x,HomeY,z);
  string HomeStyleName(int n)=>n==1?"Costeiro":n==2?"Florestal":"Campestre";
  HouseLotSave NearbyHome(){
   if(player==null||HomeInside||buildOpen||inventoryOpen||craftOpen||journalOpen||fishingState!=0)return null;
   HouseLotSave best=null;float distance=1.55f;
   foreach(var lot in houseLots){if(HouseStage(lot)!=2)continue;float d=GatherDistance(player.position,HouseDoor(lot));if(d<distance){best=lot;distance=d;}}
   return best;
  }
  Rect HomeDoorButton(){var s=Screen.safeArea;float k=UiScale;return new Rect(s.xMax/k-270,(Screen.height-s.yMax)/k+165,226,54);}
  void HomeDoorHUD(){var h=NearbyHome();if(h==null)return;UiTile(HomeDoorButton(),true);UiLabel(HomeDoorButton(),h.resident==HomeOwner?"Entrar em casa":"Visitar casa",uiDarkCenter);}
  bool HomeDoorPointer(Vector2 screen)=>HomeDoorButton().Contains(GatherGuiPoint(screen))&&TryEnterHome();
  bool TryEnterHome(){
   var lot=NearbyHome();if(lot==null||homeTransition!=0)return false;
   homeNext=lot;homeTransition=1;homeFade=0;return true;
  }
  void HomeResetInput(){moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;CancelBagDrag();}
  void EnterHomeNow(HouseLotSave lot){
   SaveRoots();homeReturn=player.position;homeReturnRotation=player.rotation;insideHouse=lot;
   CancelFishing();SelectGatherTool(0);pendingBench=false;pendingCraft=-1;HomeResetInput();
   landscape.gameObject.SetActive(false);
   homeOldSky=RenderSettings.ambientSkyColor;homeOldEquator=RenderSettings.ambientEquatorColor;homeOldGround=RenderSettings.ambientGroundColor;
   RenderSettings.ambientSkyColor=C("f3e5cd");RenderSettings.ambientEquatorColor=C("d0b99d");RenderSettings.ambientGroundColor=C("9c826c");
   if(RenderSettings.sun!=null){var sun=RenderSettings.sun;homeOldSunColor=sun.color;homeOldSunIntensity=sun.intensity;homeOldSunRotation=sun.transform.rotation;sun.color=C("fff1d9");sun.intensity=1.05f;sun.transform.rotation=Quaternion.Euler(48,-32,0);}
   Shader.SetGlobalVector("_EvergroveWeather",new Vector4(0,0,1,0));Shader.SetGlobalFloat("_EvergroveNight",0);
   homeRoom=Pivot("Private furnished interior",transform,HomePosition(0,0));
   if(lot.furniture==null)lot.furniture=new List<HomeFurnitureSave>();
   if(lot.resident!=HomeOwner&&!lot.interiorInitialized){
    lot.furniture.Add(new HomeFurnitureSave{id=66,x=-2.6f,z=1.9f});
    lot.furniture.Add(new HomeFurnitureSave{id=68,x=1.4f,z=.9f});
    lot.furniture.Add(new HomeFurnitureSave{id=67,x=1.4f,z=-.1f});
    lot.furniture.Add(new HomeFurnitureSave{id=70,x=2.5f,z=2.4f});
    lot.furniture.Add(new HomeFurnitureSave{id=71,x=-2.8f,z=-1.8f}); 
   }
   lot.interiorInitialized=true;homeEdit=false;homeMove=-1;homeTargetSet=false;homeMessage="";
   player.position=HomePosition(0,-2.6f)+Vector3.up*.025f;player.rotation=Quaternion.identity;
   HomeRenderRoom();HomeCamera(true);SaveRoots();
  }
  void ExitHomeNow(){
   if(!HomeInside)return;
   HomeClearGhost();if(homeRoom!=null){homeRoom.gameObject.SetActive(false);Destroy(homeRoom.gameObject);}
   homeRoom=null;homeVisuals.Clear();insideHouse=null;homeEdit=false;homeMove=-1;homeTargetSet=false;
   landscape.gameObject.SetActive(true);player.position=homeReturn;player.rotation=homeReturnRotation;
   RenderSettings.ambientSkyColor=homeOldSky;RenderSettings.ambientEquatorColor=homeOldEquator;RenderSettings.ambientGroundColor=homeOldGround;
   if(RenderSettings.sun!=null){var sun=RenderSettings.sun;sun.color=homeOldSunColor;sun.intensity=homeOldSunIntensity;sun.transform.rotation=homeOldSunRotation;}
   HomeResetInput();UpdateWeather(0);CameraPose(true);SaveRoots();
  }
  void HomeCamera(bool instant){
   Vector3 target=HomePosition(0,1);
   float k=instant?1:1-Mathf.Exp(-Time.unscaledDeltaTime*10);
   cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,homeEdit?5.7f:5.3f,k);
   Vector3 offset=homeEdit?new Vector3(0,14,-9):new Vector3(0,8,-13);
   cam.transform.position=Vector3.Lerp(cam.transform.position,target+offset,k);
   cam.transform.rotation=Quaternion.Slerp(cam.transform.rotation,Quaternion.LookRotation(-offset,Vector3.up),k);
   cam.backgroundColor=C("b2a393");
  }
  void HomeRenderRoom(){
   for(int i=homeRoom.childCount-1;i>=0;i--){var o=homeRoom.GetChild(i).gameObject;o.SetActive(false);Destroy(o);}
   homeGhost=null;homeVisuals.Clear();
   if(!LoadHouseMesh(homeRoom,"interior_"+insideHouse.interiorStyle)){
    GatherPrimitive(PrimitiveType.Cube,homeRoom,new Vector3(0,-.12f,0),new Vector3(8,.24f,6.5f),Quaternion.identity,"c69b6c");
    GatherPrimitive(PrimitiveType.Cube,homeRoom,new Vector3(0,1.45f,3.2f),new Vector3(8,2.9f,.2f),Quaternion.identity,"e9d8af");
    foreach(int sign in new[]{-1,1})GatherPrimitive(PrimitiveType.Cube,homeRoom,new Vector3(sign*3.95f,1.45f,0),new Vector3(.18f,2.9f,6.5f),Quaternion.identity,"d5c398");
   }
   foreach(var item in insideHouse.furniture){if(!HomeFurniture(item.id)){homeVisuals.Add(null);continue;}homeVisuals.Add(HomeRenderItem(item,homeRoom));}
   if(homeEdit&&homeTargetSet)HomeRefreshGhost();
  }
  Transform HomeRenderItem(HomeFurnitureSave item,Transform parent){
   var t=Pivot(homeNames[item.id-66],parent,new Vector3(item.x,0,item.z));t.localRotation=Quaternion.Euler(0,90*item.rotation,0);
   if(!LoadHouseMesh(t,homeArt[item.id-66])){
    Vector2 h=homeHalf[item.id-66];GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,.45f,0),new Vector3(h.x*2,.9f,h.y*2),Quaternion.identity,"bb9568");
   }
   return t;
  }
  Vector2 HomeHalf(int id,int rotation){var h=homeHalf[id-66];return rotation%2==0?h:new Vector2(h.y,h.x);}
  bool HomeValid(int id,Vector2 p,int rotation,int ignore=-1){
   if(!HomeFurniture(id))return false;
   var h=HomeHalf(id,rotation);
   if(Mathf.Abs(p.x)+h.x>3.7f||Mathf.Abs(p.y)+h.y>3f)return false;
   if(Mathf.Abs(p.x)<h.x+.82f&&p.y-h.y< -1.95f)return false;
   if(Mathf.Abs(player.position.x-p.x)<h.x+.3f&&Mathf.Abs(player.position.z-p.y)<h.y+.3f)return false;
   for(int i=0;i<insideHouse.furniture.Count;i++){
    var o=insideHouse.furniture[i];if(i==ignore||!HomeFurniture(o.id))continue;
    var oh=HomeHalf(o.id,o.rotation);
    if(Mathf.Abs(p.x-o.x)<h.x+oh.x+.06f&&Mathf.Abs(p.y-o.z)<h.y+oh.y+.06f)return false;
   }
   return true;
  }
  bool HomeWalkable(Vector3 p){
   if(Mathf.Abs(p.x)>3.55f||Mathf.Abs(p.z)>2.85f)return false;
   foreach(var o in insideHouse.furniture){if(!HomeFurniture(o.id))continue;var h=HomeHalf(o.id,o.rotation);if(Mathf.Abs(p.x-o.x)<h.x+.26f&&Mathf.Abs(p.z-o.z)<h.y+.26f)return false;}
   return true;
  }
  void HomeClearGhost(){if(homeGhost!=null){homeGhost.gameObject.SetActive(false);Destroy(homeGhost.gameObject);}homeGhost=null;}
  void HomeRefreshGhost(){
   HomeClearGhost();if(!homeTargetSet||!HomeFurniture(homeSelected))return;
   var item=new HomeFurnitureSave{id=homeSelected,x=homeCell.x,z=homeCell.y,rotation=homeRotation};
   homeGhost=HomeRenderItem(item,homeRoom);
   bool valid=HomeValid(homeSelected,homeCell,homeRotation,homeMove)&&(homeMove>=0||ItemCount(homeSelected)>0);
   var mat=AvatarMaterial(valid?"9acf91":"d66a63");
   foreach(var r in homeGhost.GetComponentsInChildren<MeshRenderer>()){var ms=r.sharedMaterials;for(int i=0;i<ms.Length;i++)ms[i]=mat;r.sharedMaterials=ms;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
  }
  void HomeSelectPoint(Vector2 screen){
   Ray ray=cam.ScreenPointToRay(screen);if(Mathf.Abs(ray.direction.y)<.001f)return;
   var p=ray.GetPoint((HomeY-ray.origin.y)/ray.direction.y);Vector2 at=new Vector2(p.x,p.z);
   if(Mathf.Abs(at.x)>4.3f||Mathf.Abs(at.y)>3.5f)return;
   if(homeMove<0&&!homeTargetSet){
    for(int i=insideHouse.furniture.Count-1;i>=0;i--){var item=insideHouse.furniture[i];if(!HomeFurniture(item.id))continue;var h=HomeHalf(item.id,item.rotation);
     if(Mathf.Abs(item.x-at.x)<=h.x&&Mathf.Abs(item.z-at.y)<=h.y){homeMove=i;homeSelected=item.id;homeRotation=item.rotation;homeCell=new Vector2(item.x,item.z);homeTargetSet=true;HomeRefreshGhost();return;}
    }
   }
   homeCell=new Vector2(Mathf.Round(at.x*2)*.5f,Mathf.Round(at.y*2)*.5f);homeTargetSet=true;HomeRefreshGhost();
  }
  void HomeCommit(){
   if(!OwnHome||!homeTargetSet||!HomeValid(homeSelected,homeCell,homeRotation,homeMove)){homeMessage="Escolha um espaço livre";return;}
   var item=new HomeFurnitureSave{id=homeSelected,x=homeCell.x,z=homeCell.y,rotation=homeRotation};
   if(homeMove>=0)insideHouse.furniture[homeMove]=item;
   else {if(ItemCount(homeSelected)<=0){homeMessage="Fabrique o móvel na bancada";return;}SetCount(homeSelected,ItemCount(homeSelected)-1);insideHouse.furniture.Add(item);}
   homeMove=-1;homeTargetSet=false;homeMessage="Móvel colocado";HomeRenderRoom();SyncBag();SaveRoots();
  }
  void HomeStore(){
   if(!OwnHome||homeMove<0)return;var o=insideHouse.furniture[homeMove];
   if(!AddItem(o.id,1)){homeMessage="Mochila cheia";return;}
   insideHouse.furniture.RemoveAt(homeMove);homeMove=-1;homeTargetSet=false;homeMessage="Guardado na mochila";HomeRenderRoom();SaveRoots();
  }
  void HomeToggleEdit(){
   if(!OwnHome)return;homeEdit=!homeEdit;homeMove=-1;homeTargetSet=false;HomeClearGhost();HomeResetInput();homeMessage="";
  }
  Rect HomeTop(int i){var s=Screen.safeArea;float k=UiScale;return new Rect(s.xMax/k-150-i*140,(Screen.height-s.yMax)/k+16,130,48);}
  Rect HomeDock(){var s=Screen.safeArea;float k=UiScale;float w=Mathf.Min(680,s.width/k-24);return new Rect(s.center.x/k-w/2,(Screen.height-s.yMin)/k-146,w,132);}
  Rect HomeSlot(int i){var d=HomeDock();float w=(d.width-20)/6;return new Rect(d.x+10+i*w,d.y+8,w-4,62);}
  Rect HomeAction(int i){var d=HomeDock();float w=(d.width-20)/4;return new Rect(d.x+10+i*w,d.y+79,w-4,42);}
  bool HomePress(Vector2 screen){
   var p=GatherGuiPoint(screen);
   if(HomeTop(0).Contains(p)){homeTransition=2;homeFade=0;return true;}
   if(HomeTop(1).Contains(p)&&OwnHome){HomeToggleEdit();return true;}
   if(HomeTop(2).Contains(p)&&OwnHome&&homeEdit){insideHouse.interiorStyle=(insideHouse.interiorStyle+1)%3;HomeRenderRoom();SaveRoots();return true;}
   if(!homeEdit)return false;
   for(int i=0;i<6;i++)if(HomeSlot(i).Contains(p)){homeSelected=66+i;homeMove=-1;homeTargetSet=false;HomeClearGhost();return true;}
   if(HomeAction(0).Contains(p)){homeRotation=(homeRotation+1)%4;HomeRefreshGhost();return true;}
   if(HomeAction(1).Contains(p)){HomeCommit();return true;}
   if(HomeAction(2).Contains(p)){HomeStore();return true;}
   if(HomeAction(3).Contains(p)){homeMove=-1;homeTargetSet=false;HomeClearGhost();return true;}
   if(!HomeDock().Contains(p))HomeSelectPoint(screen);return true;
  }
  void HomeTick(){
   float dt=Mathf.Min(Time.deltaTime,.05f);
   if(homeTransition!=0){
    homeFade=Mathf.MoveTowards(homeFade,homeTransition==3?0:1,Time.unscaledDeltaTime*4);
    if(homeTransition==3){if(homeFade<=0)homeTransition=0;}
    else if(homeFade>=1){if(homeTransition==1)EnterHomeNow(homeNext);else ExitHomeNow();homeTransition=3;}
    return;
   }
   if(Input.GetKeyDown(KeyCode.Escape)){if(homeEdit)HomeToggleEdit();else {homeTransition=2;homeFade=0;}return;}
   if(Input.GetKeyDown(KeyCode.B))HomeToggleEdit();
   if(homeEdit){if(Input.GetKeyDown(KeyCode.R)){homeRotation=(homeRotation+1)%4;HomeRefreshGhost();}if(Input.GetKeyDown(KeyCode.Return))HomeCommit();if(Input.GetKeyDown(KeyCode.Delete))HomeStore();}
   stick=Vector2.zero;running=false;
   for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);
    if(t.phase==TouchPhase.Began){if(HomePress(t.position))continue;if(!homeEdit&&moveFinger<0&&(dynamicStick?CanStartMove(t.position):Vector2.Distance(t.position,MoveCenter())<100*UiScale)){moveFinger=t.fingerId;dynamicOrigin=t.position;}}
    if(t.fingerId!=moveFinger)continue;
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)moveFinger=-1;else stick=Vector2.ClampMagnitude((t.position-ActiveMoveCenter())/(62*UiScale),1);
   }
   if(Input.GetMouseButtonDown(0)&&!Application.isMobilePlatform)HomePress(Input.mousePosition);
   if(homeEdit||homeTransition!=0){AnimateLivingPlayer(0,dt);return;}
   var keys=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
   Vector2 d=Vector2.ClampMagnitude(keys+stick,1);Vector3 p=player.position,start=p,dir=new Vector3(d.x,0,d.y),delta=dir*WalkSpeed*dt;
   var q=p+new Vector3(delta.x,0,0);if(HomeWalkable(q))p=q;q=p+new Vector3(0,0,delta.z);if(HomeWalkable(q))p=q;
   player.position=p;if(dir.sqrMagnitude>.001f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(dir),dt*12);
   AnimateLivingPlayer(Vector3.Distance(start,p),dt);
  }
  void HomeDraw(){
   var s=Screen.safeArea;float k=UiScale,x=s.xMin/k+18,y=(Screen.height-s.yMax)/k+18;
   UiBox(new Rect(x,y,230,70),UiPanelColor,14);UiLabel(new Rect(x+10,y+4,210,30),OwnHome?"Minha casa":"Casa de morador",uiHeading);
   UiLabel(new Rect(x+10,y+36,210,25),HomeStyleName(insideHouse.interiorStyle),uiSecondary);
   UiTile(HomeTop(0));UiLabel(HomeTop(0),"Sair",uiRun);
   if(OwnHome){UiTile(HomeTop(1),homeEdit);UiLabel(HomeTop(1),homeEdit?"Concluir":"Decorar",homeEdit?uiDarkCenter:uiRun);}
   if(homeEdit){
    UiTile(HomeTop(2));UiLabel(HomeTop(2),"Estilo",uiRun);
    UiPanel(HomeDock());for(int i=0;i<6;i++){var r=HomeSlot(i);UiTile(r,homeSelected==66+i);GatherIcon(homeArt[i],new Vector2(r.center.x,r.y+22),35);UiLabel(new Rect(r.x,r.y+39,r.width,20),homeNames[i]+" ×"+ItemCount(66+i),uiSmall);}
    for(int i=0;i<4;i++){UiTile(HomeAction(i),i==1);UiLabel(HomeAction(i),i==0?"Girar":i==1?"Colocar":i==2?"Guardar":"Cancelar",i==1?uiDarkCenter:uiSmall);}
    UiLabel(new Rect(x,y+78,360,26),homeMessage!=""?homeMessage:"Toque no piso ou em um móvel",uiSecondary);
   }else if(Application.isMobilePlatform){Vector2 a=GatherGuiPoint(ActiveMoveCenter());Circle(a,70,new Color(.1f,.19f,.15f,.28f));Circle(a+new Vector2(stick.x,-stick.y)*47,27,new Color(.95f,.97f,.91f,.78f));}
   else UiLabel(new Rect(x,y+78,350,25),"WASD • B decorar • Esc sair",uiSecondary);
  }
  void DrawHomeFade(){if(homeFade>0)UiBox(new Rect(0,0,Screen.width/UiScale,Screen.height/UiScale),new Color(0,0,0,homeFade),0);}
 }
}
