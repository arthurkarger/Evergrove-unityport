using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int HomeLotId=72, FirstHomeFurniture=66, LastHomeFurniture=71;
  const int HomeStyleCount=4;
  const string HomeOwner="player";
  static bool HomeFurniture(int id)=>id==FakeChestId||CottageItem(id)||id>=FirstHomeFurniture&&id<=LastHomeFurniture;
  readonly string[] homeNames={"Cama de madeira","Cadeira","Mesa","Sofá","Estante","Luminária"};
  readonly string[] homeArt={"home_bed","home_chair","home_table","home_sofa","home_shelf","home_lamp"};
  readonly Vector2[] homeHalf={new Vector2(.72f,1.05f),new Vector2(.39f,.42f),new Vector2(.78f,.53f),new Vector2(1.02f,.52f),new Vector2(.77f,.36f),new Vector2(.30f,.30f)};
  [Serializable] sealed class HomeFurnitureSave {public int id,rotation;public float x,z;public bool lampOff;}
  HouseLotSave insideHouse;
  Transform homeRoom;
  bool ExpandedHome=>OwnHome&&insideHouse.homeExpanded;
  float HomeWidthScale=>ExpandedHome?1.5f:1f;
  int homeGridColumns;
  Vector3 homeReturn;
  Quaternion homeReturnRotation;
  const float HomeY=300;
  bool homeEdit;
  int homeSelected=66,homeRotation,homeMove=-1;
  Vector2 homeCell;
  Transform homeGhost;
  bool homeTargetSet;
  int homeDragFinger=-999;Vector2 homeDragStart;bool homeDragging;
  Transform homeGrid;Mesh homeGridMesh;
  int homeGhostId=-1;MeshRenderer[] homeGhostRenderers;
  readonly List<Light> homeLights=new List<Light>();
  float homeLightingClock;
  readonly List<Transform> homeVisuals=new List<Transform>();
  float homeFade;
  int homeTransition;
  HouseLotSave homeNext;
  string homeMessage="";
  Color homeOldSky,homeOldEquator,homeOldGround,homeOldSunColor;float homeOldSunIntensity,homeOldShadowStrength;Quaternion homeOldSunRotation;
  bool HomeInside=>insideHouse!=null;
  bool OwnHome=>HomeInside&&insideHouse.resident==HomeOwner;
  Vector3 HomePosition(float x,float z)=>new Vector3(x,HomeY,z);
  string HomeStyleName(int n)=>n==1?"Costeiro":n==2?"Florestal":n==3?"Cottage":"Campestre";
  readonly Dictionary<Color32,int> homePaletteSlots=new Dictionary<Color32,int>();
  Texture2D homePalette;
  Material homePaletteMaterial;
  bool HomeSwatch(Color color,string hex)=>((Vector4)(color-C(hex))).sqrMagnitude<.0007f;
  Vector2 HomePaletteUV(Color color){
   if(homePalette==null){
    homePalette=new Texture2D(16,16,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
    owned.Add(homePalette);homePaletteMaterial=Copy("LandscapeLit");
    homePaletteMaterial.SetTexture("_BaseMap",homePalette);homePaletteMaterial.SetColor("_BaseColor",Color.white);
    homePaletteMaterial.SetFloat("_Smoothness",.18f);homePaletteMaterial.enableInstancing=true;
   }
   Color32 key=color;
   if(!homePaletteSlots.TryGetValue(key,out int slot)){
    slot=homePaletteSlots.Count;if(slot>=256)throw new InvalidOperationException("Interior palette is full");
    homePaletteSlots.Add(key,slot);homePalette.SetPixel(slot%16,slot/16,color);
    if(HomeSwatch(color,"a8cbd0"))homeGlassSlot=slot;
    if(HomeSwatch(color,"aac0b4"))homeHillSlot=slot;
    if(HomeSwatch(color,"f0dba2"))homeSunSlot=slot;
    if(HomeSwatch(color,"c0d0b6"))homeMeadowSlot=slot;
    homePaletteDirty=true;
   }
   return new Vector2((slot%16+.5f)/16,(slot/16+.5f)/16);
  }
  int homeGlassSlot=-1,homeHillSlot=-1,homeSunSlot=-1,homeMeadowSlot=-1;
  float homeWindowDaylight=-1;
  bool homePaletteDirty;
  void HomeWindowTint(int slot,Color night,Color day,float blend){
   if(slot>=0)homePalette.SetPixel(slot%16,slot/16,Color.Lerp(night,day,blend));
  }
  void ApplyHomePalette(){if(homePaletteDirty){homePalette.Apply(false,false);homePaletteDirty=false;}}
  string WallCollection(string id)=>id==FisherId?"coast":id==GardenerId?"garden":id==CarpenterId?"joiner":id==CookId?"kitchen":id==EntomologistId?"study":"hearth";
  HouseLotSave NearbyHome(){
   if(player==null||HomeInside||buildOpen||inventoryOpen||craftOpen||journalOpen||fishingState!=0)return null;
   HouseLotSave best=null;float distance=1.55f;
   foreach(var lot in houseLots){if(HouseStage(lot)!=2)continue;float d=GatherDistance(player.position,HouseDoor(lot));if(d<distance){best=lot;distance=d;}}
   return best;
  }
  Rect HomeDoorButton(){var s=Screen.safeArea;float k=UiScale;return new Rect(s.xMax/k-270,(Screen.height-s.yMax)/k+165,226,54);}
  void HomeDoorHUD(){var h=NearbyHome();if(h==null)return;UiTile(HomeDoorButton(),true);UiLabel(HomeDoorButton(),h.resident==HomeOwner?"Entrar em casa":h.resident!=null&&npcActors.TryGetValue(h.resident,out var occupant)&&occupant.data.atHome?"Visitar • Em casa":"Visitar • Ausente",uiDarkCenter);}
  bool HomeDoorPointer(Vector2 screen)=>HomeDoorButton().Contains(GatherGuiPoint(screen))&&TryEnterHome();
  bool TryEnterHome(){
   var lot=NearbyHome();if(lot==null||homeTransition!=0)return false;
   homeNext=lot;homeTransition=1;homeFade=0;return true;
  }
  void HomeResetInput(){homeDragFinger=-999;homeDragging=false;moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;CancelBagDrag();}
  void EnterHomeNow(HouseLotSave lot){
   SaveRoots();homeReturn=player.position;homeReturnRotation=player.rotation;insideHouse=lot;
   CancelFishing();SelectGatherTool(0);pendingBench=false;pendingCraft=-1;HomeResetInput();
   landscape.gameObject.SetActive(false);HomeWeatherEffects(false);
   homeOldSky=RenderSettings.ambientSkyColor;homeOldEquator=RenderSettings.ambientEquatorColor;homeOldGround=RenderSettings.ambientGroundColor;
   RenderSettings.ambientSkyColor=C("f3e5cd");RenderSettings.ambientEquatorColor=C("d0b99d");RenderSettings.ambientGroundColor=C("9c826c");
   if(RenderSettings.sun!=null){var sun=RenderSettings.sun;homeOldSunColor=sun.color;homeOldSunIntensity=sun.intensity;homeOldShadowStrength=sun.shadowStrength;sun.shadowStrength=.48f;homeOldSunRotation=sun.transform.rotation;sun.color=C("fff1d9");sun.intensity=1.05f;sun.transform.rotation=Quaternion.Euler(48,-32,0);}
   Shader.SetGlobalVector("_EvergroveWeather",new Vector4(0,0,1,0));Shader.SetGlobalFloat("_EvergroveNight",0);
   homeRoom=Pivot("Private furnished interior",transform,HomePosition(0,0));
   if(lot.furniture==null)lot.furniture=new List<HomeFurnitureSave>();
   if(!lot.interiorInitialized&&lot.furniture.Count==0){
    HomeDefaultResidentLayout(lot);
   }
   lot.interiorInitialized=true;homeEdit=false;homeMove=-1;homeTargetSet=false;homeMessage="";
   player.position=HomePosition(0,-2.6f)+Vector3.up*.025f;player.rotation=Quaternion.identity;
   HomeRenderRoom();ShowVisitedResident();HomeCamera(true);SaveRoots();
  }
  void ExitHomeNow(){
   if(!HomeInside)return;
   HideVisitedResident();HomeClearGhost();if(homeRoom!=null){homeRoom.gameObject.SetActive(false);Destroy(homeRoom.gameObject);}
   homeRoom=null;homeGrid=null;homeLights.Clear();homeVisuals.Clear();insideHouse=null;homeEdit=false;homeMove=-1;homeTargetSet=false;
   landscape.gameObject.SetActive(true);HomeWeatherEffects(true);player.position=homeReturn;player.rotation=homeReturnRotation;
   RenderSettings.ambientSkyColor=homeOldSky;RenderSettings.ambientEquatorColor=homeOldEquator;RenderSettings.ambientGroundColor=homeOldGround;
   if(RenderSettings.sun!=null){var sun=RenderSettings.sun;sun.color=homeOldSunColor;sun.intensity=homeOldSunIntensity;sun.shadowStrength=homeOldShadowStrength;sun.transform.rotation=homeOldSunRotation;}
   HomeResetInput();UpdateWeather(0);CheckVillageProgress();CameraPose(true);SaveRoots();
  }
  void HomeCamera(bool instant){
   Vector3 target=HomePosition(0,1);
   float k=instant?1:1-Mathf.Exp(-Time.unscaledDeltaTime*10);
   cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,Mathf.Max(homeEdit?5.7f:5.3f,ExpandedHome?6.8f/Mathf.Max(.75f,cam.aspect):0),k);
   Vector3 offset=homeEdit?new Vector3(0,14,-9):new Vector3(0,8,-13);
   cam.transform.position=Vector3.Lerp(cam.transform.position,target+offset,k);
   cam.transform.rotation=Quaternion.Slerp(cam.transform.rotation,Quaternion.LookRotation(-offset,Vector3.up),k);
   cam.backgroundColor=C("77675f");
  }
  void HomeRenderRoom(){
   for(int i=homeRoom.childCount-1;i>=0;i--){var o=homeRoom.GetChild(i).gameObject;o.SetActive(false);Destroy(o);}
   homeGhost=null;homeGhostId=-1;homeGhostRenderers=null;homeGrid=null;homeLights.Clear();homeVisuals.Clear();
   var shell=Pivot("Room architecture",homeRoom,Vector3.zero);shell.localScale=new Vector3(HomeWidthScale,1,1);
   int finish=insideHouse.resident==CookId?3:insideHouse.interiorStyle;
   if(!LoadHouseMesh(shell,"room_"+finish,"InteriorArt/")&&!LoadHouseMesh(shell,"interior_"+Mathf.Min(finish,2))){
    GatherPrimitive(PrimitiveType.Cube,shell,new Vector3(0,-.12f,0),new Vector3(8,.24f,6.5f),Quaternion.identity,"c69b6c");
    GatherPrimitive(PrimitiveType.Cube,shell,new Vector3(0,1.45f,3.2f),new Vector3(8,2.9f,.2f),Quaternion.identity,"e9d8af");
    foreach(int sign in new[]{-1,1})GatherPrimitive(PrimitiveType.Cube,shell,new Vector3(sign*3.95f,1.45f,0),new Vector3(.18f,2.9f,6.5f),Quaternion.identity,"d5c398");
   }
   LoadHouseMesh(shell,"wall_"+WallCollection(insideHouse.resident),"InteriorArt/");
   foreach(var item in insideHouse.furniture){if(!HomeFurniture(item.id)){homeVisuals.Add(null);continue;}homeVisuals.Add(HomeRenderItem(item,homeRoom));}
   ApplyHomePalette();HomeRefreshLights();HomeUpdateLighting(0);HomeShowGrid();if(homeEdit&&homeTargetSet)HomeRefreshGhost();
  }
  Transform HomeRenderItem(HomeFurnitureSave item,Transform parent){
   var t=Pivot(StackName(item.id),parent,new Vector3(item.x,0,item.z));t.localRotation=Quaternion.Euler(0,90*item.rotation,0);
   string model=item.id==FakeChestId?"trunk":item.id==CottageFirst+1?"wardrobe":
    item.id==70&&insideHouse.resident==CookId?"range":item.id>=66&&item.id<=71?homeArt[item.id-66].Substring(5):null;
   if(model!=null&&LoadHouseMesh(t,model,"InteriorArt/")){
    if(model=="wardrobe")t.localScale=new Vector3(1,1,.80f);
    return t;
   }
   if(item.id==FakeChestId){RenderVillageDecor(item.id,t);return t;}
   if(CottageItem(item.id)){RenderCottage(item.id,t);return t;}
   if(!LoadHouseMesh(t,homeArt[item.id-66])){
    Vector2 h=homeHalf[item.id-66];GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,.45f,0),new Vector3(h.x*2,.9f,h.y*2),Quaternion.identity,"bb9568");
   }
   return t;
  }
  Vector2 HomeHalf(int id,int rotation){var h=id==FakeChestId?new Vector2(.53f,.31f):CottageItem(id)?CottageHalf[id-CottageFirst]:homeHalf[id-66];return rotation%2==0?h:new Vector2(h.y,h.x);}
  bool HomeValid(int id,Vector2 p,int rotation,int ignore=-1){
   if(!HomeFurniture(id))return false;
   var h=HomeHalf(id,rotation);
   if(Mathf.Abs(p.x)+h.x>3.7f*HomeWidthScale||Mathf.Abs(p.y)+h.y>3f)return false;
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
   if(Mathf.Abs(p.x)>3.55f*HomeWidthScale||Mathf.Abs(p.z)>2.85f)return false;
   foreach(var o in insideHouse.furniture){if(!HomeFurniture(o.id)||CottageWalkable(o.id))continue;var h=HomeHalf(o.id,o.rotation);if(Mathf.Abs(p.x-o.x)<h.x+.26f&&Mathf.Abs(p.z-o.z)<h.y+.26f)return false;}
   return true;
  }
  void HomeClearGhost(){if(homeGhost!=null){homeGhost.gameObject.SetActive(false);Destroy(homeGhost.gameObject);}homeGhost=null;homeGhostId=-1;homeGhostRenderers=null;HomeRestoreOriginal();}
  void HomeRefreshGhost(){
   if(!homeTargetSet||!HomeFurniture(homeSelected)){HomeClearGhost();return;}
   if(homeGhost==null||homeGhostId!=homeSelected){HomeClearGhost();var item=new HomeFurnitureSave{id=homeSelected};homeGhost=HomeRenderItem(item,homeRoom);ApplyHomePalette();homeGhostId=homeSelected;homeGhostRenderers=homeGhost.GetComponentsInChildren<MeshRenderer>();}
   homeGhost.localPosition=new Vector3(homeCell.x,.025f,homeCell.y);homeGhost.localRotation=Quaternion.Euler(0,90*homeRotation,0);
   if(homeMove>=0&&homeMove<homeVisuals.Count&&homeVisuals[homeMove]!=null)homeVisuals[homeMove].gameObject.SetActive(false);
   bool valid=HomeValid(homeSelected,homeCell,homeRotation,homeMove)&&(homeMove>=0||ItemCount(homeSelected)>0);
   var mat=AvatarMaterial(valid?"9acf91":"d66a63");
   foreach(var r in homeGhostRenderers){var ms=r.sharedMaterials;for(int i=0;i<ms.Length;i++)ms[i]=mat;r.sharedMaterials=ms;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
  }
  void HomeSelectPoint(Vector2 screen){
   Ray ray=cam.ScreenPointToRay(screen);if(Mathf.Abs(ray.direction.y)<.001f)return;
   var p=ray.GetPoint((HomeY-ray.origin.y)/ray.direction.y);Vector2 at=new Vector2(p.x,p.z);
   if(homeMove<0&&!homeTargetSet){
    int best=-1;float depth=float.MaxValue;
    for(int i=0;i<insideHouse.furniture.Count;i++){
     var item=insideHouse.furniture[i];if(!HomeFurniture(item.id)||i>=homeVisuals.Count||homeVisuals[i]==null)continue;
     foreach(var renderer in homeVisuals[i].GetComponentsInChildren<MeshRenderer>()){
      if(renderer.bounds.IntersectRay(ray,out float hit)&&hit<depth){best=i;depth=hit;}
     }
    }
    if(best>=0){var item=insideHouse.furniture[best];homeMove=best;homeSelected=item.id;homeRotation=item.rotation;homeCell=new Vector2(item.x,item.z);homeTargetSet=true;HomeRefreshGhost();return;}
   }
   if(Mathf.Abs(at.x)>4.3f*HomeWidthScale||Mathf.Abs(at.y)>3.5f)return;
   var snapped=new Vector2(Mathf.Round(at.x*2)*.5f,Mathf.Round(at.y*2)*.5f);if(homeTargetSet&&snapped==homeCell)return;homeCell=snapped;homeTargetSet=true;HomeRefreshGhost();
  }
  void HomeCommit(){
   if(!OwnHome||!homeTargetSet||!HomeValid(homeSelected,homeCell,homeRotation,homeMove)){homeMessage="Escolha um espaço livre";return;}
   var item=new HomeFurnitureSave{id=homeSelected,x=homeCell.x,z=homeCell.y,rotation=homeRotation};
   if(homeMove>=0){
    int index=homeMove;item.lampOff=insideHouse.furniture[index].lampOff;
    HomeClearGhost();insideHouse.furniture[index]=item;
    var visual=homeVisuals[index];visual.localPosition=new Vector3(item.x,0,item.z);
    visual.localRotation=Quaternion.Euler(0,90*item.rotation,0);
   }else{
    if(ItemCount(homeSelected)<=0){homeMessage="Fabrique o móvel na bancada";return;}
    SetCount(homeSelected,ItemCount(homeSelected)-1);insideHouse.furniture.Add(item);
    HomeClearGhost();homeVisuals.Add(HomeRenderItem(item,homeRoom));ApplyHomePalette();
   }
   homeMove=-1;homeTargetSet=false;homeMessage="Móvel colocado";
   if(item.id==71)HomeRefreshLights();SyncBag();SaveRoots();
  }
  void HomeStore(){
   if(!OwnHome||homeMove<0)return;var o=insideHouse.furniture[homeMove];
   if(!AddItem(o.id,1)){homeMessage="Mochila cheia";return;}
   HomeClearGhost();var visual=homeVisuals[homeMove];
   visual.gameObject.SetActive(false);Destroy(visual.gameObject);homeVisuals.RemoveAt(homeMove);
   insideHouse.furniture.RemoveAt(homeMove);homeMove=-1;homeTargetSet=false;homeMessage="Guardado na mochila";
   if(o.id==71)HomeRefreshLights();SaveRoots();
  }
  void HomeToggleEdit(){
   if(!OwnHome)return;HomeClearGhost();homeEdit=!homeEdit;homeMove=-1;homeTargetSet=false;HomeResetInput();homeMessage="";HomeShowGrid();
  }
  Rect HomeTop(int i){var s=Screen.safeArea;float k=UiScale;return new Rect(s.xMax/k-150-i*140,(Screen.height-s.yMax)/k+16,130,48);}
  Rect HomeDock(){var s=Screen.safeArea;float k=UiScale;float w=Mathf.Min(680,s.width/k-24);return new Rect(s.center.x/k-w/2,(Screen.height-s.yMin)/k-146,w,132);}
  int homePage;
   int HomePageCount=>(7+CottageCount+3)/4;
   int HomePageItem(int i){int n=homePage*4+i;return n<6?66+n:n<6+CottageCount?CottageFirst+n-6:n==6+CottageCount?FakeChestId:-1;}
   Rect HomeSlot(int i){var d=HomeDock();float w=(d.width-20)/6;return new Rect(d.x+10+i*w,d.y+8,w-4,62);}
  Rect HomeAction(int i){var d=HomeDock();float w=(d.width-20)/4;return new Rect(d.x+10+i*w,d.y+79,w-4,42);}
  bool HomePress(Vector2 screen){
   var p=GatherGuiPoint(screen);
   if(HomeTop(0).Contains(p)){homeTransition=2;homeFade=0;return true;}
   if(HomeTop(1).Contains(p)&&OwnHome){HomeToggleEdit();return true;}
   if(HomeTop(2).Contains(p)&&OwnHome&&homeEdit){insideHouse.interiorStyle=(insideHouse.interiorStyle+1)%HomeStyleCount;HomeRenderRoom();SaveRoots();return true;}
   if(!homeEdit&&HomeTop(2).Contains(p)){OpenPause();return true;}
   if(!homeEdit&&NpcPointer(screen))return true;
   if(!homeEdit&&HomeInteractionButton().Contains(p)&&HomeInteract())return true;
   if(!homeEdit)return false;
   for(int i=0;i<6;i++)if(HomeSlot(i).Contains(p)){if(i==0||i==5){homePage=(homePage+(i==0?HomePageCount-1:1))%HomePageCount;return true;}int id=HomePageItem(i-1);if(id<0)return true;HomeClearGhost();homeSelected=id;homeMove=-1;homeTargetSet=false;return true;}
   if(HomeAction(0).Contains(p)){homeRotation=(homeRotation+1)%4;HomeRefreshGhost();return true;}
   if(HomeAction(1).Contains(p)){HomeCommit();return true;}
   if(HomeAction(2).Contains(p)){HomeStore();return true;}
   if(HomeAction(3).Contains(p)){HomeClearGhost();homeMove=-1;homeTargetSet=false;return true;}
   return false;
  }
  void HomeTick(){
   float dt=Mathf.Min(Time.deltaTime,.05f);
   if(homeTransition!=0){
    homeFade=Mathf.MoveTowards(homeFade,homeTransition==3?0:1,Time.unscaledDeltaTime*4);
    if(homeTransition==3){if(homeFade<=0)homeTransition=0;}
    else if(homeFade>=1){if(homeTransition==1)EnterHomeNow(homeNext);else ExitHomeNow();homeTransition=3;}
    return;
   }
   if(sleepStage!=0){UpdateSleepInput();return;}
   if(pausePage!=0){UpdatePauseInput();return;}
   if(SpecialistOpen){UpdateSpecialist();return;}
   if(npcDialogue!=null){UpdateNpcDialogue();return;}
   if(fishingShopOpen){UpdateFishingShop();return;}
   HomeClockTick();HomeUpdateLighting(dt);TickVisitedResident(dt);
   if(Input.GetKeyDown(KeyCode.Escape)){if(homeEdit)HomeToggleEdit();else OpenPause();return;}
   if(!homeEdit&&Input.GetKeyDown(KeyCode.E)){if(!TryTalkToNpc()&&!HomeInteract()&&Mathf.Abs(player.position.x)<.85f&&player.position.z< -2.1f){homeTransition=2;homeFade=0;}return;}
   if(Input.GetKeyDown(KeyCode.B))HomeToggleEdit();
   if(homeEdit){if(Input.GetKeyDown(KeyCode.R)){homeRotation=(homeRotation+1)%4;HomeRefreshGhost();}if(Input.GetKeyDown(KeyCode.Return))HomeCommit();if(Input.GetKeyDown(KeyCode.Delete))HomeStore();}
   stick=Vector2.zero;running=false;
   for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);
    if(homeEdit){HomeDrag(t.fingerId,t.position,t.phase);continue;}
    if(t.phase==TouchPhase.Began){if(HomePress(t.position))continue;if(!homeEdit&&moveFinger<0&&(dynamicStick?CanStartMove(t.position):Vector2.Distance(t.position,MoveCenter())<100*UiScale)){moveFinger=t.fingerId;dynamicOrigin=t.position;}}
    if(t.fingerId!=moveFinger)continue;
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)moveFinger=-1;else stick=Vector2.ClampMagnitude((t.position-ActiveMoveCenter())/(62*UiScale),1);
   }
   if(!TouchControls){if(homeEdit){if(Input.GetMouseButtonDown(0))HomeDrag(-10,Input.mousePosition,TouchPhase.Began);else if(Input.GetMouseButtonUp(0))HomeDrag(-10,Input.mousePosition,TouchPhase.Ended);else if(Input.GetMouseButton(0))HomeDrag(-10,Input.mousePosition,TouchPhase.Moved);}else if(Input.GetMouseButtonDown(0))HomePress(Input.mousePosition);}
   if(homeEdit||homeTransition!=0){AnimateLivingPlayer(0,dt);return;}
   var keys=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
   Vector2 d=Vector2.ClampMagnitude(keys+stick,1);Vector3 p=player.position,start=p,dir=new Vector3(d.x,0,d.y),delta=dir*WalkSpeed*dt;
   var q=p+new Vector3(delta.x,0,0);if(HomeWalkable(q)&&!HomeResidentBlocks(q,p))p=q;q=p+new Vector3(0,0,delta.z);if(HomeWalkable(q)&&!HomeResidentBlocks(q,p))p=q;
   player.position=p;if(dir.sqrMagnitude>.001f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(dir),dt*12);
   AnimateLivingPlayer(Vector3.Distance(start,p),dt);
  }
  void HomeDraw(){
   if(gameHudHidden&&!homeEdit)return;
   var s=Screen.safeArea;float k=UiScale,x=s.xMin/k+18,y=(Screen.height-s.yMax)/k+18;
   UiBox(new Rect(x,y,230,70),UiPanelColor,14);UiLabel(new Rect(x+10,y+4,210,30),OwnHome?"Minha casa":"Casa de morador",uiHeading);
   int minute=(360+Mathf.FloorToInt(dayClock/DaySeconds*1440))%1440;
   UiLabel(new Rect(x+10,y+36,210,25),HomeStyleName(insideHouse.resident==CookId?3:insideHouse.interiorStyle)+" • "+(minute/60).ToString("00")+":"+(minute%60).ToString("00"),uiSecondary);
   UiTile(HomeTop(0));UiLabel(HomeTop(0),"Sair",uiRun);
   if(OwnHome){UiTile(HomeTop(1),homeEdit);UiLabel(HomeTop(1),homeEdit?"Concluir":"Decorar",homeEdit?uiDarkCenter:uiRun);}
   if(homeEdit){
    UiTile(HomeTop(2));UiLabel(HomeTop(2),"Estilo",uiRun);
    UiPanel(HomeDock());for(int i=0;i<6;i++){var r=HomeSlot(i);if(i==0||i==5){UiTile(r);UiLabel(r,i==0?"‹":"›",uiSmall);continue;}int id=HomePageItem(i-1);if(id<0)continue;UiTile(r,homeSelected==id);GatherIcon(StackIcon(id),new Vector2(r.center.x,r.y+22),35);UiLabel(new Rect(r.x,r.y+39,r.width,20),StackName(id)+" ×"+ItemCount(id),uiSmall);}
    for(int i=0;i<4;i++){UiTile(HomeAction(i),i==1);UiLabel(HomeAction(i),i==0?"Girar":i==1?"Colocar":i==2?"Guardar":"Cancelar",i==1?uiDarkCenter:uiSmall);}
    UiLabel(new Rect(x,y+78,360,26),homeMessage!=""?homeMessage:"Toque no piso ou em um móvel",uiSecondary);
   }else{
    UiTile(HomeTop(2));UiLabel(HomeTop(2),"Pausa",uiRun);
    DrawNpcPrompt();int index=HomeNearbyInteractive();if(index>=0){var item=insideHouse.furniture[index];var button=HomeInteractionButton();UiTile(button,true);UiLabel(button,item.id==66?"Dormir":item.lampOff?"Acender":"Apagar",uiDarkCenter);}
    if(TouchControls){Vector2 a=GatherGuiPoint(ActiveMoveCenter());if(!dynamicStick||moveFinger>=0){Circle(a,70,new Color(.1f,.19f,.15f,.28f));Circle(a+new Vector2(stick.x,-stick.y)*47,27,new Color(.95f,.97f,.91f,.78f));}}
    else UiLabel(new Rect(x,y+78,350,25),"WASD • E interagir • B decorar • Esc pausa",uiSecondary);
    if(homeMessage!="")UiLabel(new Rect(x,y+108,350,25),homeMessage,uiSecondary);
   }
  }
  void HomeDefaultResidentLayout(HouseLotSave lot){
   void Add(int id,float x,float z,int r=0){lot.furniture.Add(new HomeFurnitureSave{id=id,x=x,z=z,rotation=r});}
   if(lot.resident==HomeOwner){
    Add(66,-2.65f,1.55f);Add(67,2.45f,.05f);Add(68,2.45f,1.20f);Add(71,-2.95f,-.55f);
   }else if(lot.resident==FisherId){
    lot.interiorStyle=1;Add(FakeChestId,2.65f,-1.75f);Add(66,-2.5f,1.65f);Add(70,2.5f,2.4f);Add(68,1.65f,.65f);Add(67,1.65f,-.45f);Add(71,-2.9f,-1.7f);
   }else if(lot.resident==EntomologistId){
    lot.interiorStyle=2;Add(66,2.55f,1.7f);Add(70,-2.65f,2.4f);Add(68,-1.7f,.65f);Add(67,-1.7f,-.45f);Add(71,2.85f,-1.7f);
   }else if(lot.resident==CarpenterId){
    Add(FakeChestId,-2.45f,-2.05f);Add(66,-2.5f,1.7f);Add(68,2.25f,1.75f);Add(70,-2.8f,-.8f,1);Add(67,2.25f,.6f);Add(71,2.8f,-1.7f);
   }else if(lot.resident==CookId){
    lot.interiorStyle=3;Add(CottageFirst+1,2.9f,-1.55f);Add(66,-2.6f,1.7f);Add(68,1.7f,.9f);Add(67,1.7f,-.2f);Add(70,2.5f,2.4f);Add(71,-2.85f,-1.7f);
   }else if(lot.resident==GardenerId){
    lot.interiorStyle=2;Add(CottageFirst+30,-2.90f,-1.82f);Add(66,2.5f,1.65f);Add(70,-2.5f,2.4f);Add(68,-1.7f,.25f);Add(67,-1.7f,-.8f);Add(71,2.8f,-1.7f);
   }else{
    Add(66,-2.55f,1.7f);Add(69,1.6f,2.35f);Add(68,1.6f,.75f);Add(67,2.8f,-.3f,1);Add(71,-2.8f,-1.8f);
   }
  }
  void HomeRestoreOriginal(){if(homeMove>=0&&homeMove<homeVisuals.Count&&homeVisuals[homeMove]!=null)homeVisuals[homeMove].gameObject.SetActive(true);}
  void HomeDrag(int finger,Vector2 screen,TouchPhase phase){
   if(phase==TouchPhase.Began){
    if(homeDragFinger!=-999||HomePress(screen))return;
    homeDragFinger=finger;homeDragStart=screen;homeDragging=false;HomeSelectPoint(screen);
   }else if(finger==homeDragFinger){
    if(phase==TouchPhase.Canceled){HomeClearGhost();homeMove=-1;homeTargetSet=false;homeDragFinger=-999;return;}
    if(Vector2.Distance(screen,homeDragStart)>7*UiScale)homeDragging=true;
    if(homeDragging&&(phase==TouchPhase.Moved||phase==TouchPhase.Ended))HomeSelectPoint(screen);
    if(phase==TouchPhase.Ended)homeDragFinger=-999;
   }
  }
  void HomeShowGrid(){
   if(homeGrid==null&&homeEdit){
    int columns=ExpandedHome?11:7;
    if(homeGridMesh==null||homeGridColumns!=columns){
     if(homeGridMesh!=null){owned.Remove(homeGridMesh);Destroy(homeGridMesh);}homeGridColumns=columns;
     var vertices=new List<Vector3>();var indices=new List<int>();
     for(int x=-columns;x<=columns;x++){indices.Add(vertices.Count);vertices.Add(new Vector3(x*.5f,.031f,-3));indices.Add(vertices.Count);vertices.Add(new Vector3(x*.5f,.031f,3));}
     for(int z=-6;z<=6;z++){indices.Add(vertices.Count);vertices.Add(new Vector3(-columns*.5f,.031f,z*.5f));indices.Add(vertices.Count);vertices.Add(new Vector3(columns*.5f,.031f,z*.5f));}
     homeGridMesh=new Mesh{name="Interior decoration grid"};homeGridMesh.SetVertices(vertices);var normals=new Vector3[vertices.Count];for(int i=0;i<normals.Length;i++)normals[i]=Vector3.up;homeGridMesh.normals=normals;homeGridMesh.SetIndices(indices,MeshTopology.Lines,0);homeGridMesh.RecalculateBounds();owned.Add(homeGridMesh);
    }
    homeGrid=Pivot("Interior snap grid",homeRoom,Vector3.zero);homeGrid.gameObject.AddComponent<MeshFilter>().sharedMesh=homeGridMesh;
    var r=homeGrid.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=AvatarMaterial("9fbbb0");r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
   }
   if(homeGrid!=null)homeGrid.gameObject.SetActive(homeEdit);
  }
  void HomeWeatherEffects(bool show){
   foreach(var ps in new[]{rainParticles,leafParticles,seasonalSnow,seasonalLeaves,seasonalPetals})if(ps!=null){if(show)ps.Play();else ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);}
   if(!show&&rainAudio!=null)rainAudio.volume*=.25f;
   if(!show&&thunderAudio!=null)thunderAudio.Stop();
  }
  void HomeClockTick(){
   if(!rootsReady)return;
   float elapsed=Time.unscaledDeltaTime;dayClock+=elapsed;saveClock+=elapsed;TickFarmBuffs(elapsed);
   if(dayClock>=DaySeconds)AdvanceWorldDay(dayClock-DaySeconds);
   if(saveClock>=12){saveClock=0;SaveRoots();}
  }
  void HomeRefreshLights(){
   foreach(var light in homeLights)if(light!=null){light.gameObject.SetActive(false);Destroy(light.gameObject);}
   homeLights.Clear();
   foreach(var item in insideHouse.furniture){
    if(item.id!=71||item.lampOff||homeLights.Count>=3)continue;
    var t=Pivot("Warm interior lamp",homeRoom,new Vector3(item.x,1.65f,item.z));
    var light=t.gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=C("ffd6a0");light.range=5f;light.intensity=1.15f;light.shadows=LightShadows.None;homeLights.Add(light);
   }
   homeLightingClock=0;
  }
  void HomeUpdateLighting(float dt){
   homeLightingClock-=dt;if(homeLightingClock>0)return;homeLightingClock=.15f;
   float hour=Mathf.Repeat(6+dayClock/DaySeconds*24,24);
   float daylight=Smooth(5.5f,8f,hour)*(1-Smooth(17f,19.5f,hour));
   if(homePalette!=null&&Mathf.Abs(daylight-homeWindowDaylight)>.035f){
    HomeWindowTint(homeGlassSlot,C("465371"),C("bbdae0"),daylight);
    HomeWindowTint(homeHillSlot,C("485668"),C("aabfb4"),daylight);
    HomeWindowTint(homeMeadowSlot,C("52635e"),C("c0d0b6"),daylight);
    HomeWindowTint(homeSunSlot,C("e6e3c9"),C("f0dba2"),daylight);
    homePalette.Apply(false,false);homeWindowDaylight=daylight;
   }
   float ambient=Mathf.Lerp(.42f,.95f,daylight);
   RenderSettings.ambientSkyColor=Color.Lerp(C("796f89"),C("f3e5cd"),ambient);
   RenderSettings.ambientEquatorColor=Color.Lerp(C("655e75"),C("d0b99d"),ambient);
   RenderSettings.ambientGroundColor=Color.Lerp(C("514a61"),C("9c826c"),ambient);
   if(RenderSettings.sun!=null){RenderSettings.sun.color=Color.Lerp(C("ffc483"),C("fff0d3"),daylight);RenderSettings.sun.intensity=Mathf.Lerp(.52f,1.05f,daylight);}
   foreach(var light in homeLights)if(light!=null)light.intensity=Mathf.Lerp(1.7f,.85f,daylight);
  }
  int HomeNearbyInteractive(){
   int best=-1;float distance=1.85f;
   for(int i=0;i<insideHouse.furniture.Count;i++){var item=insideHouse.furniture[i];if(item.id!=71&&(item.id!=66||!OwnHome))continue;var h=HomeHalf(item.id,item.rotation);float dx=Mathf.Max(0,Mathf.Abs(player.position.x-item.x)-h.x),dz=Mathf.Max(0,Mathf.Abs(player.position.z-item.z)-h.y);float d=Mathf.Sqrt(dx*dx+dz*dz);if(d<distance){best=i;distance=d;}}
   return best;
  }
  Rect HomeInteractionButton(){var s=Screen.safeArea;float k=UiScale;return new Rect(s.xMax/k-190,(Screen.height-s.yMin)/k-106,154,50);}
  bool HomeInteract(){
   int index=HomeNearbyInteractive();if(index<0)return false;var item=insideHouse.furniture[index];
   if(item.id==71){if(!OwnHome){homeMessage="Luminária do morador";return true;}item.lampOff=!item.lampOff;HomeRefreshLights();SaveRoots();homeMessage=item.lampOff?"Luz apagada":"Luz acesa";return true;}
   if(!CanSleepNow()){homeMessage="Você pode dormir a partir das 18:30";return true;}
   HomeResetInput();sleepStage=1;sleepFade=0;return true;
  }
  void DrawHomeFade(){if(homeFade>0)UiBox(new Rect(0,0,Screen.width/UiScale,Screen.height/UiScale),new Color(0,0,0,homeFade),0);}
 }
}
