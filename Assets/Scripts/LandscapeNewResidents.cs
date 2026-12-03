using System;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const string CarpenterId="evergrove.carpenter",CookId="evergrove.cook",EntomologistId="evergrove.entomologist";
  const int ApiaryId=73,HoneyId=74,SaladId=75,StewId=76;
  int lifetimeLogs,lifetimeFurniture;
  int netTier,apiaryHoney,bugCommissionDay;
  string specialistShop="";
  string specialistNotice="";
  int specialistPage;
  readonly string[] residentRoles={TravelerId,FisherId,GardenerId,CarpenterId,CookId,EntomologistId};
  bool Specialist(string id)=>id==CarpenterId||id==CookId||id==EntomologistId;
  string ResidentRoleName(string id)=>id==TravelerId?"Viajante":id==FisherId?"Pescador":id==GardenerId?"Jardineiro":id==CarpenterId?"Carpinteiro":id==CookId?"Cozinheiro":"Entomologista";
  int TotalBugsCaught(){long count=0;for(int i=6;i<discoveries.Length;i++)count+=Mathf.Max(0,discoveries[i]);return (int)Math.Min(int.MaxValue,count);}
  const int FisherArrivalFish=16,GardenerArrivalHarvests=12,CarpenterArrivalFurniture=8,CarpenterArrivalLogs=85,CookArrivalHarvests=25,EntomologistArrivalBugs=20,EntomologistArrivalHarvests=16;
  bool ResidentRequirements(string id)=>id==TravelerId?day>=1:id==FisherId?TotalFishCaught()>=FisherArrivalFish:id==GardenerId?harvested>=GardenerArrivalHarvests:id==CarpenterId?lifetimeFurniture>=CarpenterArrivalFurniture&&lifetimeLogs>=CarpenterArrivalLogs:id==CookId?harvested>=CookArrivalHarvests:id==EntomologistId&&TotalBugsCaught()>=EntomologistArrivalBugs&&harvested>=EntomologistArrivalHarvests;
  string ResidentRequirementText(string id)=>id==FisherId?"Peixes "+Mathf.Min(FisherArrivalFish,TotalFishCaught())+"/"+FisherArrivalFish:id==GardenerId?"Colheitas "+Mathf.Min(GardenerArrivalHarvests,harvested)+"/"+GardenerArrivalHarvests:id==CarpenterId?"Móveis "+Mathf.Min(CarpenterArrivalFurniture,lifetimeFurniture)+"/"+CarpenterArrivalFurniture+"; troncos "+Mathf.Min(CarpenterArrivalLogs,lifetimeLogs)+"/"+CarpenterArrivalLogs:id==CookId?"Colheitas "+Mathf.Min(CookArrivalHarvests,harvested)+"/"+CookArrivalHarvests:"Insetos "+Mathf.Min(EntomologistArrivalBugs,TotalBugsCaught())+"/"+EntomologistArrivalBugs+"; colheitas "+Mathf.Min(EntomologistArrivalHarvests,harvested)+"/"+EntomologistArrivalHarvests;
  bool ReservedHouse(string id)=>houseLots.Exists(h=>h.resident==id);
  string NextHouseResident(){
   foreach(var id in residentRoles)if(!ReservedHouse(id)&&ResidentRequirements(id))return id;
   foreach(var id in residentRoles)if(!ReservedHouse(id))return id;
   return "";
  }
  void AssignSpareResidentHouses(){
   foreach(var id in residentRoles){
    if(!ResidentRequirements(id)||ReservedHouse(id))continue;
    var lot=houseLots.Find(h=>string.IsNullOrEmpty(h.resident));if(lot==null)break;
    lot.resident=id;lot.interiorStyle=id==EntomologistId||id==GardenerId?2:id==FisherId?1:0;lot.renderedStage=-1;RenderHouseLot(lot);SaveRoots();
   }
  }
  void CheckSpecialistProgress(){
   foreach(var id in residentRoles){
    if(!Specialist(id)||HasNpc(id)||!ResidentRequirements(id)||ReadyHouse(id)==null)continue;
    var lot=ReadyHouse(id);var point=ResidentDoor(lot);
    if(!NpcValidPoint(point,null,true)&&!VillageArrivalPoint(out point))continue;
    if(SpawnNpc(id,ResidentRoleName(id),point,new[]{"Olá! Que bom morar nesta ilha."},"e2b38a","815738","879d70","866c50")){
     AssignResidentHouses();NotifyGather(ResidentRoleName(id)+" chegou à ilha!");SaveRoots();
    }
   }
  }
  void MarkResidentConversation(NpcActor a){var s=a.data;if(s.lastTalkDay!=day)s.friendship=Mathf.Min(10,s.friendship+1);s.lastTalkDay=day;s.met=true;if(s.talkCount<int.MaxValue)s.talkCount++;}
  bool TravelerHasRecruitmentTopic(NpcSave s){
   if(!HasNpc(FisherId))return true;
   if(WebDemo)return false;
   return !HasNpc(GardenerId)||!HasNpc(CarpenterId)||!HasNpc(CookId)||!HasNpc(EntomologistId)||!HasNpc(PirateId)||(s.travelerAdviceMask&(1<<6))==0;
  }
  string[] GuideResidents(NpcActor a){
   // Migrate an existing advice history without allowing another hint on the same day.
   if(a.data.travelerAdviceDay<=0&&a.data.travelerAdviceMask!=0)
    a.data.travelerAdviceDay=Mathf.Clamp(a.data.lastTalkDay,0,day);
   MarkResidentConversation(a);
   travelerHint=true;
   var lines=new System.Collections.Generic.List<string>();

   // The first recruitment hint is always the Fisher, then a saved shuffle bag.
   string[] roles={FisherId,GardenerId,CarpenterId,CookId,EntomologistId,PirateId,"event.merchant"};
   int eligible=0;
   for(int i=0;i<roles.Length;i++){
    if(WebDemo&&i!=0)continue;
    if(i==6?(a.data.travelerAdviceMask&(1<<6))==0:!HasNpc(roles[i]))eligible|=1<<i;
   }
   if(eligible==0){lines.Add("Todos os moradores disponíveis já chegaram!");return lines.ToArray();}
   int chosen=-1;
   bool repeated=a.data.travelerAdviceDay==day;
   if(repeated){
    chosen=Array.IndexOf(roles,a.data.travelerLastAdvice);
    // If today's resident already arrived, wait until tomorrow rather than reveal a second NPC.
    if(chosen<0||(eligible&(1<<chosen))==0){lines.Add("Amanhã posso contar mais sobre outros visitantes.");return lines.ToArray();}
   }
   if(!repeated&&!a.data.travelerFisherHintGiven){
    a.data.travelerFisherHintGiven=true;
    if(!HasNpc(FisherId))chosen=0;
   }
   if(chosen<0){
    int remaining=eligible&~a.data.travelerAdviceMask;
    if(remaining==0){a.data.travelerAdviceMask&=1<<6;remaining=eligible;}
    var choices=new System.Collections.Generic.List<int>();
    for(int i=0;i<roles.Length;i++)if((remaining&(1<<i))!=0)choices.Add(i);
    if(choices.Count>1)choices.RemoveAll(i=>roles[i]==a.data.travelerLastAdvice);
    chosen=choices[UnityEngine.Random.Range(0,choices.Count)];
   }
   string id=roles[chosen];
   if(!repeated){a.data.travelerAdviceMask|=1<<chosen;a.data.travelerLastAdvice=id;a.data.travelerAdviceDay=day;}
   switch(chosen){
    case 0:
     lines.Add("Conheço um pescador que adora lugares cheios de peixes.");
     lines.Add("Capture 16 peixes e prepare uma casa para ele.");break;
    case 1:
     lines.Add("Tenho um amigo jardineiro que adoraria ver esta ilha florescer.");
     lines.Add("Faça 12 colheitas e prepare uma casa para ele.");break;
    case 2:
     lines.Add("Conheço um carpinteiro que procura um novo lar.");
     lines.Add("Colete 85 troncos, fabrique 8 móveis e prepare uma casa para ele.");break;
    case 3:
     lines.Add("Conheço um cozinheiro que procura ingredientes frescos.");
     lines.Add("Faça 25 colheitas e prepare uma casa para ele.");break;
    case 4:
     lines.Add("Um entomologista adoraria conhecer os insetos desta ilha.");
     lines.Add("Capture 20 insetos, faça 16 colheitas e prepare uma casa para ele.");break;
    case 5:
     lines.Add("Ouvi histórias de um pirata que navega por estas águas.");
     lines.Add("Depois de uma tempestade, procure um naufrágio na praia. Talvez ele esteja lá!");break;
    case 6:
     lines.Add("Um vendedor ambulante visita ilhas de vez em quando.");
     lines.Add("Ele aparece em dias aleatórios, das 07h às 19h, sem precisar de casa.");break;
   }
   if(chosen<5&&ReservedHouse(id))lines.Add(ReadyHouse(id)!=null?"A casa dele já está pronta!":"A casa dele já está em preparação.");
   if(repeated)lines.Add("Amanhã posso contar mais sobre outros visitantes.");
   return lines.ToArray();
  }
  string[] SpecialistDialogue(NpcActor a){
   MarkResidentConversation(a);
   if(a.data.id==CarpenterId)return new[]{"Adoro trabalhar com madeira. Tenho móveis para deixar sua casa aconchegante.","Veja o meu catálogo de móveis!"};
   if(a.data.id==CookId)return new[]{"A ilha está cheia de ingredientes frescos!","Posso preparar refeições que dão força e energia."};
   return new[]{"Insetos são essenciais para a natureza. Posso comprar suas capturas.","Tenho colmeias para polinizar seus canteiros, além de melhorias para sua rede."};
  }
  void OpenSpecialist(string id){specialistShop=id;specialistPage=0;specialistNotice="";HomeResetInput();CancelFishing();}
  bool SpecialistOpen=>specialistShop!="";
  void CloseSpecialist(){specialistShop="";HomeResetInput();}
  Rect SpecialistPanel()=>PausePanel(820,510);
  Rect SpecialistRow(Rect p,int i)=>new Rect(p.x+20,p.y+100+i*57,p.width-40,50);
  Rect SpecialistButton(Rect r)=>new Rect(r.xMax-145,r.y+5,136,40);
  Rect SpecialistClose(Rect p)=>new Rect(p.xMax-54,p.y+8,44,44);
  Rect SpecialistTab(Rect p,int i){int n=specialistShop==CarpenterId?3:2;float w=(p.width-40-(n-1)*10)/n;return new Rect(p.x+20+i*(w+10),p.y+52,w,40);}
  void SpecialistTrade(int i){
   if(specialistShop==CarpenterId){if(specialistPage>0){UpgradePlayerHouse(specialistPage==2?i+5:i);return;}int id=66+i;BuySpecialistItem(id,180+i*55);return;}
   if(specialistShop==CookId){
    int output=i==0?SaladId:StewId;int a=i==0?7:9,b=i==0?10:12;
    if(ItemCount(a)<1||ItemCount(b)<1){specialistNotice="Ingredientes insuficientes";return;}
    SetCount(a,ItemCount(a)-1);SetCount(b,ItemCount(b)-1);
    if(!AddItem(output,1)){SetCount(a,ItemCount(a)+1);SetCount(b,ItemCount(b)+1);SyncBag();specialistNotice="Mochila cheia";return;}
    specialistNotice="Refeição preparada! Use pela mochila.";SaveRoots();return;
   }
   if(specialistPage==0){
    int id=18+i,price=new[]{35,55,70,80,45,160}[i];
    if(ItemCount(id)<=0){specialistNotice="Você não tem esse inseto";return;}
    if(leaves>int.MaxValue-price)return;
    SetCount(id,ItemCount(id)-1);leaves+=price;SyncBag();SaveRoots();specialistNotice="Vendido por "+price+" folhas";return;
   }
   if(i==0){BuySpecialistItem(ApiaryId,350);return;}
   if(i==1){BuySpecialistItem(35,85);return;}
   if(i==2){
    if(!wildTools[1]){specialistNotice="Fabrique uma rede primeiro";return;}
    if(netTier>=2){specialistNotice="Rede no nível máximo";return;}
    int price=netTier==0?350:800;if(leaves<price){specialistNotice="Folhas insuficientes";return;}
    leaves-=price;netTier++;specialistNotice="Rede melhorada permanentemente";SaveRoots();return;
   }
   if(i==3){
    if(ItemCount(HoneyId)<=0){specialistNotice="Você não tem mel";return;}
    if(leaves>int.MaxValue-110)return;SetCount(HoneyId,ItemCount(HoneyId)-1);leaves+=110;SyncBag();SaveRoots();specialistNotice="Mel vendido por 110 folhas";return;
   }
   if(i==4){
    if(apiaryHoney<=0){specialistNotice="As colmeias ainda não produziram mel";return;}
    if(!AddItem(HoneyId,1)){specialistNotice="Mochila cheia";return;}
    apiaryHoney--;SaveRoots();specialistNotice="Mel recolhido!";return;
   }
   if(i==5){int id=CommissionBugId();if(bugCommissionDay==day){specialistNotice="Pedido diário já concluído";return;}if(ItemCount(id)<3){specialistNotice="Traga 3 insetos do tipo solicitado";return;}if(leaves>int.MaxValue-240)return;SetCount(id,ItemCount(id)-3);leaves+=240;bugCommissionDay=day;SyncBag();SaveRoots();specialistNotice="Missão concluída! +240 folhas";}
  }
  void UpgradePlayerHouse(int i){
   var house=ReadyHouse(HomeOwner);if(house==null){specialistNotice="Construa sua própria casa primeiro.";return;}
   if(i==0){if(house.homeExpanded){specialistNotice="Sua casa já está ampliada.";return;}if(leaves<1000){specialistNotice="Folhas insuficientes";return;}leaves-=1000;house.homeExpanded=true;specialistNotice="Interior ampliado!";}
   else if(i>=1&&i<=ownHouseStyles.Length){if(Resources.Load<TextAsset>("HousingArt/"+PlayerHouseArt(i-1))==null){specialistNotice="Modelo indisponível.";return;}if(!house.hasCustomExterior&&house.exteriorStyle==i-1){specialistNotice="Este já é o estilo atual.";return;}if(leaves<250){specialistNotice="Folhas insuficientes";return;}leaves-=250;house.hasCustomExterior=false;house.finish=null;house.exteriorStyle=i-1;house.renderedStage=-1;RenderHouseLot(house);specialistNotice="Exterior renovado!";}
   SaveRoots();
  }
  void BuySpecialistItem(int id,int price){
   if(leaves<price){specialistNotice="Folhas insuficientes";return;}
   if(!AddItem(id,1)){specialistNotice="Mochila cheia";return;}
   leaves-=price;specialistNotice="Comprado: "+StackName(id);SaveRoots();
  }
  void SpecialistPointer(Vector2 q){
   var p=SpecialistPanel();if(SpecialistClose(p).Contains(q)||!p.Contains(q)){CloseSpecialist();return;}
   if(specialistShop==EntomologistId||specialistShop==CarpenterId)for(int i=0;i<(specialistShop==CarpenterId?3:2);i++)if(SpecialistTab(p,i).Contains(q)){specialistPage=i;specialistNotice="";return;}
   int count=specialistShop==CookId?2:specialistShop==CarpenterId&&specialistPage>0?(specialistPage==1?5:4):6;
   for(int i=0;i<count;i++)if(SpecialistButton(SpecialistRow(p,i)).Contains(q)){SpecialistTrade(i);return;}
  }
  void UpdateSpecialist(){
   if(Input.GetKeyDown(KeyCode.Escape)){CloseSpecialist();return;}
   if(!TouchControls&&Input.GetMouseButtonDown(0))SpecialistPointer(GatherGuiPoint(Input.mousePosition));
   for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began){SpecialistPointer(GatherGuiPoint(t.position));break;}}
  }
  void DrawSpecialist(){
   var p=SpecialistPanel();UiScrim();UiPanel(p);
   UiLabel(new Rect(p.x+20,p.y+10,p.width-80,38),ResidentRoleName(specialistShop)+"  •  "+leaves+" folhas",uiHeading);UiClose(SpecialistClose(p).center);
   if(specialistShop==CarpenterId){PauseButton(SpecialistTab(p,0),"Móveis",specialistPage==0);PauseButton(SpecialistTab(p,1),"Minha casa",specialistPage==1);PauseButton(SpecialistTab(p,2),"Novos estilos",specialistPage==2);}
   if(specialistShop==EntomologistId){PauseButton(SpecialistTab(p,0),"Vender insetos",specialistPage==0);PauseButton(SpecialistTab(p,1),"Apicultura e rede",specialistPage==1);}
   int count=specialistShop==CookId?2:specialistShop==CarpenterId&&specialistPage>0?(specialistPage==1?5:4):6;
   for(int i=0;i<count;i++){
    var r=SpecialistRow(p,i);UiTile(r);
    int id=specialistShop==CarpenterId?66+i:specialistShop==CookId?(i==0?SaladId:StewId):specialistPage==0?18+i:i==0?ApiaryId:i==1?35:i==2?31:HoneyId;
    string name=id==31?"Rede":StackName(id),action="";
    if(specialistShop==CarpenterId&&specialistPage>0){var house=ReadyHouse(HomeOwner);int choice=specialistPage==2?i+5:i;name=choice==0?"Ampliar interior (+50% de área)":ownHouseStyles[choice-1];action=house==null?"Sem casa":choice==0?(house.homeExpanded?"Concluído":"1000 folhas"):house.exteriorStyle==choice-1?"Atual":"250 folhas";id=HomeLotId;}
    else if(specialistShop==CarpenterId)action=(180+i*55)+" folhas";
    else if(specialistShop==CookId){name=i==0?"Salada: 1 cenoura + 1 tomate":"Ensopado: 1 batata + 1 lambari";action="Preparar";}
    else if(specialistPage==0){name+=" ×"+ItemCount(id);action="+"+new[]{35,55,70,80,45,160}[i]+" folhas";}
    else if(i==0)action="350 folhas";else if(i==1){name="Floreira";action="85 folhas";}else if(i==2){name="Rede • nível "+(netTier+1);action=netTier>=2?"Máximo":(netTier==0?350:800)+" folhas";}else if(i==3){name="Mel ×"+ItemCount(HoneyId);action="+110 folhas";}else if(i==4){name="Mel produzido ×"+apiaryHoney;action="Recolher";}else{id=CommissionBugId();name="Pedido: 3 "+StackName(id);action=bugCommissionDay==day?"Concluído":"+240 folhas";}
    GatherIcon(id==31?"net":StackIcon(id),new Vector2(r.x+25,r.center.y),34);
    UiLabel(new Rect(r.x+48,r.y,r.width-202,r.height),name,uiSecondary);PauseButton(SpecialistButton(r),action,true);
   }
   UiLabel(new Rect(p.x+20,p.yMax-51,p.width-40,38),specialistNotice,uiSmall);
  }
  int SeasonalBugKind(Vector3 p,float bank){
   if(UnityEngine.Random.value<.45f){int season=SeasonIndex(day);if(season==0)return UnityEngine.Random.value<.6f?0:4;if(season==1)return bank<3.5f?2:1;if(season==2)return UnityEngine.Random.value<.75f?3:4;return 3;}
   return BiomeBugKind(p,bank);
  }
  int CommissionBugId()=>18+new[]{0,1,3,3}[SeasonIndex(day)];
  bool ApiaryPollination(FarmPlot f){
   Vector3 p=new Vector3(f.x,0,f.z);
   foreach(var obj in placedCrafts)if(obj.id==ApiaryId&&GatherDistance(obj.position,p)<=5f)return true;
   return false;
  }
  void ProduceHoney(bool rainy){if(rainy)return;foreach(var obj in placedCrafts)if(obj.id==ApiaryId)apiaryHoney=Mathf.Min(999,apiaryHoney+1);}
  void PlaceApiary(Vector3 p,int rotation){
   placedCrafts.Add(new PlacedCraft{id=ApiaryId,position=p,rotation=rotation});
   var t=Pivot("Colmeia",landscape,p);t.localRotation=Quaternion.Euler(0,90*rotation,0);
   if(!LoadHouseMesh(t,"apiary"))GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,.55f,0),new Vector3(1.0f,1.1f,.8f),Quaternion.identity,"d6a85e");
   blockers.Add(new Bounds(p+Vector3.up*.5f,new Vector3(1.12f,1.2f,1.12f)));
  }
 }
}
