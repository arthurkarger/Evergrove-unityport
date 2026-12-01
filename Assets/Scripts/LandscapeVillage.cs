using System;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const string TravelerId="evergrove.traveler",FisherId="evergrove.fisher";
  int leaves,rodTier,fishingBait;
  bool travelerHint,fishingShopOpen;
  int fishingShopTab;
  string fishingShopMessage="";
  float villageCheckClock;
  readonly int[] fishPrices={25,40,65,130,30,180,45,210,95,240,230,380,620};
  readonly string[] travelerGreeting={"Olá! Sou o Viajante. Que ilha bonita!","Há muito para explorar por aqui. Espero que encontre um lugar para chamar de lar."};
  readonly string[] travelerAdvice={"Fiquei sabendo que aqui perto existe um pescador famoso.","Talvez, se a gente tivesse bastante peixe, ele passaria aqui...","Pesque 16 peixes e prepare uma casa. Assim ele poderá morar aqui!"};
  readonly string[] travelerSuccess={"O pescador chegou! Parece que suas pescarias chamaram a atenção dele.","Passe lá para vender peixes e conhecer novos equipamentos."};
  int TotalFishCaught(){
   long total=0;for(int i=0;i<FishSpeciesCount;i++)total+=Mathf.Max(0,FishCaughtCount(i));return (int)Math.Min(int.MaxValue,total);
  }
  void TickVillageProgress(){
   villageCheckClock-=Time.unscaledDeltaTime;if(villageCheckClock>0)return;villageCheckClock=2f;
   CheckVillageProgress();
  }
  bool VillageArrivalPoint(out Vector3 point){
   // Only place on dry, unobstructed terrain, close enough to find the resident.
   point=Vector3.zero;if(player==null)return false;
   for(int ring=0;ring<7;ring++)for(int i=0;i<24;i++){
    float angle=(i*15+ring*11)*Mathf.Deg2Rad;float radius=3.2f+ring*1.2f;
    Vector3 p=player.position+new Vector3(Mathf.Sin(angle)*radius,0,Mathf.Cos(angle)*radius);
    if(Bank(p.x,p.z)<2.1f||!NpcValidPoint(p,null,true)||NpcNearPoint(p,1.3f))continue;
    bool clear=true;
    foreach(var obj in placedCrafts)if(GatherDistance(obj.position,p)<1.2f){clear=false;break;}
    if(!clear)continue;
    foreach(var b in benchPoints)if(GatherDistance(b,p)<1.2f){clear=false;break;}
    if(!clear)continue;
    foreach(var plot in farm.Values)if(GatherDistance(CellPoint(new Vector2Int(plot.x,plot.z)),p)<1.1f){clear=false;break;}
    if(!clear)continue;
    // Check straight access to a nearby dry position; do not create unreachable NPCs across a river.
    for(int step=1;step<=8;step++){Vector3 q=Vector3.Lerp(player.position,p,step/8f);if(!Walkable(q)){clear=false;break;}}
    if(!clear)continue;
    p.y=Ground(p.x,p.z)+.025f;point=p;return true;
   }
   return false;
  }
  void CheckVillageProgress(){
   if(!rootsReady||titleOpen)return;
   EnsureFirstTraveler();
   if(day>=3&&HasNpc(TravelerId)&&!TravelerSleeping(npcActors[TravelerId])){
    string[] expected=HasNpc(FisherId)?travelerSuccess:travelerAdvice;
    var current=npcActors[TravelerId].data.dialogue;
    if(current==null||current.Length==0||current[0]!=expected[0])SetNpcDialogue(TravelerId,expected);
   }
   AssignSpareResidentHouses();AssignResidentHouses();if(!WebDemo){CheckGardenProgress();CheckSpecialistProgress();}
   if(day>=3&&TotalFishCaught()>=FisherArrivalFish&&!HasNpc(FisherId)&&ReadyHouse(FisherId)!=null&&VillageArrivalPoint(out var fisherPoint)){
    if(SpawnNpc(FisherId,"Pescador",fisherPoint,new[]{"Olá! Quer negociar seus peixes?"},"d6a17a","4c493d","557f91","5f6350")){
     AssignResidentHouses();NotifyGather("O Pescador chegou à ilha!");if(HasNpc(TravelerId))SetNpcDialogue(TravelerId,travelerSuccess);
    }
   }
  }
  float RodReach=>rodTier==2?14f:rodTier==1?10f:6f;
  float RodAttractRadius=>rodTier==2?6f:rodTier==1?4.8f:3.2f;
  float RodReactionTime=>FishReactionWindow(fishKind);
  float RodMarkerSpeed=>rodTier==2?1.05f:rodTier==1?1.3f:1.6f;
  float RodTipLength=>rodTier==2?1.62f:rodTier==1?1.34f:1.05f;
  string RodIcon(int tier)=>tier==2?"rod_pro":tier==1?"rod_long":"rod";
  void ApplyRodUpgrade(){
   if(rodModel==null)return;
   rodModel.localScale=Vector3.one;
   for(int i=0;i<rodTierModels.Length;i++)if(rodTierModels[i]!=null)rodTierModels[i].gameObject.SetActive(i==rodTier);
  }
  void ApplyBaitToCast(){
   if(fishingBait<=0||targetFish<0||targetFish>=swimmingFish.Length||swimmingFish[targetFish]==null)return;
   fishingBait--;
   // One bait per valid cast: extra 35% chance to attract a rare fish in its habitat.
   if(UnityEngine.Random.value<.35f&&!RareFishKind(fishKind)){
    bool sea=Coast(castPoint.x,castPoint.z)<Inland(castPoint.x,castPoint.z);
    fishKind=sea?5:3;swimmingFish[targetFish].kind=fishKind;
   }
   SaveRoots();
  }
  void DrawVillageWallet(float x,float y){
   UiLabel(new Rect(x+14,y+49,176,23),"Folhas  •  "+leaves,uiLabel);
  }
  bool DrawVillageProgress(){
   if(npcActors.TryGetValue(TravelerId,out var traveler)&&traveler.data.met&&ReadyHouse(TravelerId)==null){
    Rect safeHouse=Screen.safeArea;float ks=UiScale,ws=Mathf.Min(500,safeHouse.width/ks-30),topHouse=(Screen.height-safeHouse.yMax)/ks;
    var objective=new Rect(safeHouse.center.x/ks-ws/2,topHouse+140,ws,52);UiBox(objective,UiPanelColor,12);
    UiLabel(new Rect(objective.x+12,objective.y+2,ws-24,20),"MORADIA DO VIAJANTE",uiSmall);
    UiLabel(new Rect(objective.x+12,objective.y+22,ws-24,26),ReservedHouse(TravelerId)?"A casa do Viajante está em preparação.":"Prepare um lote de casa para o Viajante.",uiSecondary);return true;
   }
   if(harvested>0&&!HasNpc(GardenerId)&&(HasNpc(FisherId)||!travelerHint||harvested>=GardenerArrivalHarvests)){DrawGardenProgress();return true;}
   if(!travelerHint||HasNpc(FisherId))return false;
   Rect safe=Screen.safeArea;float k=UiScale,w=Mathf.Min(500,safe.width/k-30),top=(Screen.height-safe.yMax)/k;
   var rect=new Rect(safe.center.x/k-w/2,top+140,w,52);
   UiBox(rect,UiPanelColor,12);
   UiLabel(new Rect(rect.x+12,rect.y+2,w-24,20),"CONVITE DO PESCADOR",uiSmall);
   UiLabel(new Rect(rect.x+12,rect.y+22,w-24,26),TotalFishCaught()>=FisherArrivalFish&&ReadyHouse(FisherId)==null?"Prepare uma casa para o Pescador":"Peixes capturados  "+Mathf.Min(FisherArrivalFish,TotalFishCaught())+" / "+FisherArrivalFish,uiSecondary);
   return true;
  }
  void OpenFishingShop(){
   CancelFishing();CancelBagDrag();moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;
   pirateShop=false;gardenShop=false;fishingShopOpen=true;fishingShopTab=0;fishShopPage=0;fishingShopMessage="";
  }
  void CloseFishingShop(){
   pirateShop=false;gardenShop=false;fishingShopOpen=false;moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;
  }
  Rect FishingShopPanel(){
   var safe=Screen.safeArea;float k=UiScale,w=Mathf.Min(780,safe.width/k-32),h=Mathf.Min(500,safe.height/k-32);
   return new Rect(safe.center.x/k-w/2,(Screen.height-safe.center.y)/k-h/2,w,h);
  }
  Rect FishingShopTab(Rect p,int i){float w=(p.width-50)/2;return new Rect(p.x+20+i*(w+10),p.y+66,w,40);}
  Rect FishingShopRow(Rect p,int i)=>new Rect(p.x+20,p.y+120+i*50,p.width-40,48);
  Rect FishingShopAction(Rect row)=>new Rect(row.xMax-146,row.y+5,134,38);
  Rect FishingShopClose(Rect p)=>new Rect(p.xMax-50,p.y+8,40,40);
  void SellFish(int kind){
   if(kind<0||kind>=FishSpeciesCount||ItemCount(FishItemId(kind))<=0){fishingShopMessage="Você não possui esse peixe.";return;}
   int sale=FishSellPrice(kind);if(leaves>int.MaxValue-sale){fishingShopMessage="Carteira cheia.";return;}
   int id=FishItemId(kind);SetCount(id,ItemCount(id)-1);leaves+=sale;RecordFishingTrade(kind);SyncBag();SaveRoots();PlayGather(pickupClip);
   fishingShopMessage="Vendido: "+FishName(kind)+"  •  +"+sale+" folhas";
  }
  int FishingShopBuyCount=>canoeRecipe&&!WebDemo?4:3;
  void BuyFishingItem(int index){
   if(index<0||index>=FishingShopBuyCount)return;
   if(index==3){
    if(!canoeRecipe||WebDemo)return;
    if(canoeFishingUnlocked){fishingShopMessage="Você já aprendeu a pescar na canoa.";return;}
    if(leaves<CanoeFishingPrice){fishingShopMessage="Folhas insuficientes.";return;}
    leaves-=CanoeFishingPrice;canoeFishingUnlocked=true;
    fishingShopMessage="Pesca na canoa desbloqueada!";
    RecordFishingTrade(-1);SaveRoots();PlayGather(pickupClip);return;
   }
   int price=index==0?300:index==1?750:100;
   if(index<2&&rodTier>=index+1){fishingShopMessage="Você já possui uma vara desse nível ou superior.";return;}
   if(index<2&&!wildTools[0]){fishingShopMessage="Fabrique a vara básica primeiro.";return;}
   if(index==1&&rodTier<1){fishingShopMessage="Adquira a vara longa primeiro.";return;}
   if(index==2&&fishingBait>994){fishingShopMessage="Limite de iscas atingido.";return;}
   if(leaves<price){fishingShopMessage="Folhas insuficientes.";return;}
   leaves-=price;
   if(index<2){rodTier=index+1;RestoreToolDurability(6);ApplyRodUpgrade();fishingShopMessage="Melhoria aplicada! Alcance: "+RodReach+" m • "+ToolMaxDurability(6)+" usos.";}
   else{fishingBait+=5;fishingShopMessage="+5 iscas especiais. Uso automático na pesca.";}
   RecordFishingTrade(-1);SaveRoots();PlayGather(pickupClip);
  }
  void FishingShopPointer(Vector2 screen){
   if(pirateShop){PirateShopPointer(screen);return;}
   if(gardenShop){GardenShopPointer(screen);return;}
   var q=GatherGuiPoint(screen);var p=FishingShopPanel();
   if(FishingShopClose(p).Contains(q)||!p.Contains(q)){CloseFishingShop();return;}
   for(int i=0;i<2;i++)if(FishingShopTab(p,i).Contains(q)){fishingShopTab=i;fishShopPage=0;fishingShopMessage="";return;}
   if(fishingShopTab==0&&q.y>=p.yMax-70){if(q.x<p.center.x)fishShopPage=Mathf.Max(0,fishShopPage-1);else fishShopPage=Mathf.Min((FishSpeciesCount-1)/5,fishShopPage+1);return;}
   for(int i=0;i<(fishingShopTab==0?Mathf.Min(5,FishSpeciesCount-fishShopPage*5):FishingShopBuyCount);i++)if(FishingShopAction(FishingShopRow(p,i)).Contains(q)){
    if(fishingShopTab==0)SellFish(fishShopPage*5+i);else BuyFishingItem(i);return;
   }
  }
  void UpdateFishingShop(){
   if(Input.GetKeyDown(KeyCode.Escape)){CloseFishingShop();return;}
   if(!TouchControls&&Input.GetMouseButtonDown(0)){FishingShopPointer(Input.mousePosition);return;}
   for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began){FishingShopPointer(t.position);return;}}
  }
  void DrawFishingShop(){
   if(pirateShop){DrawPirateShop();return;}
   if(gardenShop){DrawGardenShop();return;}
   var p=FishingShopPanel();UiScrim();UiPanel(p);
   UiLabel(new Rect(p.x+20,p.y+12,p.width-270,42),"Pescador",uiHeading);
   UiLabel(new Rect(p.xMax-218,p.y+12,165,42),leaves+" folhas",uiLabel);UiClose(new Vector2(p.xMax-30,p.y+28));
   for(int i=0;i<2;i++){var tab=FishingShopTab(p,i);UiTile(tab,fishingShopTab==i);UiLabel(tab,i==0?"Vender peixes":"Comprar",uiRun);}
   for(int i=0;i<(fishingShopTab==0?Mathf.Min(5,FishSpeciesCount-fishShopPage*5):FishingShopBuyCount);i++){
    var row=FishingShopRow(p,i);UiTile(row);
    string name,detail;int price;bool enabled;
    if(fishingShopTab==0){int kind=fishShopPage*5+i,id=FishItemId(kind);name=FishName(kind);detail="Na mochila: "+ItemCount(id);price=FishSellPrice(kind);enabled=ItemCount(id)>0;GatherIcon(FishIcon(kind),new Vector2(row.x+25,row.center.y),34);}
    else if(i==3){name="Pesca na canoa";detail="Aprendizado permanente";price=CanoeFishingPrice;enabled=!canoeFishingUnlocked&&leaves>=price;GatherIcon("canoe",new Vector2(row.x+25,row.center.y),34);}
    else{
     name=i==0?"Vara longa":i==1?"Vara profissional":"Isca especial ×5";
     detail=i==0?"10 m • 45 usos • reação +0,26 s":i==1?"14 m • 60 usos • reação +0,52 s":"Maior chance de peixe raro • Você tem "+fishingBait;
     price=i==0?300:i==1?750:100;
     enabled=leaves>=price&&(i==2?fishingBait<=994:wildTools[0]&&rodTier<i+1&&(i==0||rodTier>=1));
     GatherIcon(i==2?"fish":RodIcon(i+1),new Vector2(row.x+25,row.center.y),34);
    }
    float labelWidth=Mathf.Max(80,row.width-330);
    UiLabel(new Rect(row.x+48,row.y+2,labelWidth,24),name,uiLabel);
    UiLabel(new Rect(row.x+48,row.y+25,labelWidth,20),detail,uiSecondary);
    UiLabel(new Rect(row.xMax-280,row.y+5,128,38),price+" folhas",uiSecondary);
    var action=FishingShopAction(row);UiBox(action,enabled?UiAccentColor:UiSelectedColor,9);
    UiLabel(action,fishingShopTab==0?"Vender":(i<2&&rodTier>=i+1||i==3&&canoeFishingUnlocked)?"Adquirida":"Comprar",enabled?uiDarkCenter:uiSmall);
   }
   if(fishingShopTab==0){UiLabel(new Rect(p.x+20,p.yMax-78,p.width/2-20,32),"‹  "+(fishShopPage+1)+"/"+((FishSpeciesCount+4)/5),uiSmall);UiLabel(new Rect(p.center.x,p.yMax-78,p.width/2-20,32),"›",uiSmall);}
   if(fishingShopTab==1)UiLabel(new Rect(p.x+20,p.y+(FishingShopBuyCount==4?326:290),p.width-40,30),"Iscas são usadas automaticamente ao lançar a linha.",uiSecondary);
   UiLabel(new Rect(p.x+20,p.yMax-42,p.width-40,30),fishingShopMessage!=""?fishingShopMessage:fishingShopTab==0?"Negocie um peixe por vez.":"As melhorias da vara são permanentes.",uiSecondary);
  }
 }
}
