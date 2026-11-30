using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  int sleepStage; float sleepFade;
  bool SleepingBagValid(Vector3 p,int rotation){
   if(GatherDistance(p,player.position)<1.5f||NpcNearPoint(p,1.6f))return false;
   Vector3 axis=rotation%2==0?Vector3.forward:Vector3.right;
   for(int j=-1;j<=1;j++){
    Vector3 q=p+axis*(j*.65f);var cell=new Vector2Int(Mathf.RoundToInt(q.x),Mathf.RoundToInt(q.z));
    if(!SoilValid(cell)||farm.ContainsKey(cell)||Mathf.Abs(Ground(q.x,q.z)-p.y)>.23f||!Walkable(q))return false;
    foreach(var drop in gatherDrops)if(drop.root!=null&&GatherDistance(q,drop.point)<.8f)return false;
   }return true;
  }
  void PlaceSleepingBag(Vector3 p,int rotation){
   placedCrafts.Add(new PlacedCraft{id=SleepingBagId,position=p,rotation=rotation});
   var t=Pivot("Saco de dormir",landscape,p);t.localRotation=Quaternion.Euler(0,90*rotation,0);
   GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,.065f,0),new Vector3(.76f,.13f,1.55f),Quaternion.identity,"566b45");
   GatherPrimitive(PrimitiveType.Sphere,t,new Vector3(0,.13f,-.20f),new Vector3(.73f,.22f,1.15f),Quaternion.identity,"8cac70");
   GatherPrimitive(PrimitiveType.Sphere,t,new Vector3(0,.16f,.53f),new Vector3(.64f,.19f,.42f),Quaternion.identity,"e9d7ae");
   for(int i=0;i<3;i++)GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,.224f,-.46f+i*.23f),new Vector3(.50f,.015f,.025f),Quaternion.identity,"6c8758");
   blockers.Add(new Bounds(p+Vector3.up*.13f,rotation%2==0?new Vector3(.78f,.26f,1.58f):new Vector3(1.58f,.26f,.78f)));
  }
  PlacedCraft NearbySleepingBag(){
   if(!rootsReady||player==null||titleOpen||buildOpen||pausePage!=0||inventoryOpen||craftOpen||journalOpen||fishingState!=0||npcDialogue!=null||fishingShopOpen)return null;
   PlacedCraft best=null;float d=2.1f;
   foreach(var obj in placedCrafts)if(obj.id==SleepingBagId){float n=GatherDistance(player.position,obj.position);if(n<d){d=n;best=obj;}}
   return best;
  }
  Rect SleepPrompt(PlacedCraft bag){
   Vector3 s=cam.WorldToScreenPoint(bag.position+Vector3.up*.55f);
   if(s.z<=0)return new Rect();
   Vector2 p=GatherGuiPoint(s);Rect a=TitleArea();
   return new Rect(Mathf.Clamp(p.x-67,a.x+8,a.xMax-142),Mathf.Clamp(p.y-48,a.y+112,a.yMax-145),134,42);
  }
  void DrawSleepPrompt(){var bag=NearbySleepingBag();if(bag==null)return;var r=SleepPrompt(bag);if(r.width<=0)return;UiBox(r,UiPanelColor,12);GatherIcon("sleeping_bag",new Vector2(r.x+23,r.center.y),32);UiLabel(new Rect(r.x+39,r.y,r.width-41,r.height),CanSleepNow()?(Application.isMobilePlatform?"Dormir":"E • Dormir"):"18:30",CanSleepNow()?uiRun:uiSecondary);}
  // The world day starts at 06:00; sleep unlocks 12.5 in-game hours later.
  bool CanSleepNow()=>Mathf.FloorToInt(dayClock/DaySeconds*1440f)>=750;
  bool TryOpenSleep(){
   if(NearbySleepingBag()==null)return false;
   if(!CanSleepNow()){NotifyGather("Você só pode dormir a partir das 18:30.");return true;}
   sleepStage=1;sleepFade=0;moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;CancelBagDrag();return true;
  }
  bool SleepPointer(Vector2 screen){var bag=NearbySleepingBag();return bag!=null&&SleepPrompt(bag).Contains(GatherGuiPoint(screen))&&TryOpenSleep();}
  Rect SleepPanel()=>PausePanel(450,280);
  Rect SleepButton(Rect p,int i)=>new Rect(p.x+24+i*(p.width-36)/2,p.yMax-72,(p.width-60)/2,48);
  bool UpdateSleepInput(){
   if(sleepStage==0)return false;
   if(sleepStage==1){
    if(Input.GetKeyDown(KeyCode.Escape)){sleepStage=0;return true;}
    if(Application.isMobilePlatform){for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began){SleepConfirmPointer(GatherGuiPoint(t.position));break;}}}
    else if(Input.GetMouseButtonDown(0))SleepConfirmPointer(GatherGuiPoint(Input.mousePosition));
   }else if(sleepStage==2){
    sleepFade=Mathf.MoveTowards(sleepFade,1f,Time.unscaledDeltaTime*2f);
    if(sleepFade>=1f){
     AdvanceWorldDay(0);if(!HomeInside){UpdateWeather(0);CheckVillageProgress();}SaveRoots();
     sleepStage=3;
    }
   }else{
    sleepFade=Mathf.MoveTowards(sleepFade,0f,Time.unscaledDeltaTime*1.5f);
    if(sleepFade<=0){sleepStage=0;NotifyGather("Bom dia! Dia "+day);}
   }
   return true;
  }
  void SleepConfirmPointer(Vector2 p){
   Rect panel=SleepPanel();
   if(SleepButton(panel,0).Contains(p))sleepStage=0;
   else if(SleepButton(panel,1).Contains(p)){if(!CanSleepNow()){sleepStage=0;NotifyGather("Você só pode dormir a partir das 18:30.");return;}sleepStage=2;sleepFade=0;SaveRoots();}
  }
  void DrawSleepUI(){
   if(sleepStage!=1){UiBox(new Rect(0,0,Screen.width/UiScale,Screen.height/UiScale),new Color(0,0,0,sleepFade),0);return;}
   UiScrim();var r=SleepPanel();UiPanel(r);
   GatherIcon("sleeping_bag",new Vector2(r.center.x,r.y+44),68);
   UiLabel(new Rect(r.x+18,r.y+80,r.width-36,44),"Dormir até amanhã?",new UiTextStyle(uiHeading){alignment=TextAnchor.MiddleCenter});
   UiLabel(new Rect(r.x+18,r.y+126,r.width-36,36),"Acorde às 06:00 do dia "+(day+1)+".",uiSmall);
   PauseButton(SleepButton(r,0),"Cancelar");PauseButton(SleepButton(r,1),"Dormir",true);
  }
 }
}
