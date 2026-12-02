using System;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const string GardenerId="evergrove.gardener";
  int harvested;
  float carrotBuff,potatoBuff;
  bool gardenShop;
  readonly int[] gardenPrices={18,27,35,42,40,55,24};
  int FarmSeedId(int c)=>c<4?3+c:40+c-4;
  int FarmProduceId(int c)=>c<4?7+c:43+c-4;
  int FarmSeedIndex(int id)=>id>=3&&id<=6?id-3:id>=40&&id<=42?id-36:-1;
  void TickFarmBuffs(float dt){
   if(carrotBuff>0){carrotBuff=Mathf.Max(0,carrotBuff-dt);if(carrotBuff==0)NotifyGather("O efeito da cenoura acabou.");}
   if(potatoBuff>0){potatoBuff=Mathf.Max(0,potatoBuff-dt);if(potatoBuff==0)NotifyGather("O efeito da batata acabou.");}
  }
  bool FarmItemUsable(int id)=>id==SaplingId||id==SaladId||id==StewId||id==HoneyId||id>=52&&id<=56||id==51||id==7||id==8||id==9||id==10||id==43||id==44||id==46||id==47||id==48||id==49;
  string FarmUseLabel(int id)=>id==SaplingId?"Plantar broto":id==SaladId||id==StewId||id==HoneyId?"Consumir":id==52?"Beber água de coco":id==53?"Fazer tábuas ×3 (bancada)":id==54?"Preparar fertilizante (bancada)":id==55?"Fazer floreira (bancada)":id==56?"Trocar cobre por 25 folhas":id==51?"Comer cogumelo":id==10?"Preparar lanche":id==8?"Moer trigo":id==43?"Fazer isca":id==44?"Presentear":id==46?"Fertilizar":id==47?"Fazer pão":id==49?"Usar isca":id==48?"Comer pão":"Comer";
  Rect FarmUseRect(Rect p)=>new Rect(p.x+10,p.yMax-28,p.width-20,26);
  void UseFarmItem(int id){
   if(!FarmItemUsable(id)||ItemCount(id)<=0)return;
   if(id==SaplingId){if(PlantSapling())inventoryOpen=false;return;}
   if(id==SaladId||id==StewId||id==HoneyId){SetCount(id,ItemCount(id)-1);if(id==SaladId)carrotBuff=Mathf.Max(carrotBuff,180);else if(id==StewId){carrotBuff=Mathf.Max(carrotBuff,180);potatoBuff=Mathf.Max(potatoBuff,180);}else carrotBuff=Mathf.Max(carrotBuff,90);NotifyGather("Energia renovada!");}
   else if(id==52){SetCount(id,ItemCount(id)-1);carrotBuff=Mathf.Max(carrotBuff,90);NotifyGather("Água de coco: corrida +25% por 90 segundos!");}
   else if(id>=53&&id<=55){
    if(!BenchNearby()){NotifyGather("Aproxime-se da bancada de trabalho");return;}
    int output=id==53?32:id==54?46:35,amount=id==53?3:1;
    SetCount(id,ItemCount(id)-1);if(!AddItem(output,amount)){SetCount(id,ItemCount(id)+1);SyncBag();NotifyGather("Mochila cheia");return;}
    NotifyGather("Fabricado: "+StackName(output));
   }else if(id==56){
    if(!BenchNearby()){NotifyGather("Aproxime-se da bancada para trocar cobre");return;}
    if(leaves>int.MaxValue-25)return;SetCount(id,ItemCount(id)-1);leaves+=25;NotifyGather("Cobre trocado: +25 folhas");
   }else if(id==51){SetCount(id,ItemCount(id)-1);carrotBuff=Mathf.Max(carrotBuff,240);NotifyGather("Cogumelo luminoso: corrida +25% por 4 minutos!");}
   else if(id==7||id==9){SetCount(id,ItemCount(id)-1);if(id==7)carrotBuff=180;else potatoBuff=180;NotifyGather(id==7?"Corrida +25% por 3 minutos!":"Força aumentada por 3 minutos!");}
   else if(id==10){
    if(!BenchNearby()||ItemCount(48)<1){NotifyGather("Prepare um pão e aproxime-se da bancada");return;}
    SetCount(10,ItemCount(10)-1);SetCount(48,ItemCount(48)-1);carrotBuff=Mathf.Max(carrotBuff,120);NotifyGather("Lanche de tomate: corrida +25% por 2 minutos!");
   }else if(id==8||id==47||id==43){
    if(!BenchNearby()){NotifyGather("Aproxime-se da bancada de trabalho");return;}
    int result=id==8?47:id==47?48:49;int count=id==43?3:1;
    SetCount(id,ItemCount(id)-1);if(!AddItem(result,count)){SetCount(id,ItemCount(id)+1);SyncBag();NotifyGather("Mochila cheia");return;}NotifyGather("Fabricado: "+StackName(result));
   }else if(id==49){
    if(fishingBait>=999){NotifyGather("Limite de iscas atingido");return;}SetCount(id,ItemCount(id)-1);fishingBait++;NotifyGather("Isca especial pronta para a pesca");
   }else if(id==44){
    var a=NearbyNpc(true);if(a==null||!IsLivingResident(a.data.id)){NotifyGather("Aproxime-se de um morador");return;}
    if(a.data.lastGiftDay==day||a.data.friendship>=10){NotifyGather("Já presenteou hoje ou amizade máxima");return;}
    a.data.lastGiftDay=day;a.data.friendship=Mathf.Min(10,a.data.friendship+2);SetCount(id,ItemCount(id)-1);NotifyGather("Presente entregue! Amizade +2");
   }else if(id==46){
    if(!farm.TryGetValue(TargetCell(),out var f)||f.crop<0||f.fertilized||f.growth>=CropDays(f.crop)){NotifyGather("Vire-se para uma plantação em crescimento");return;}
    f.fertilized=true;SetCount(id,ItemCount(id)-1);RenderPlot(f);NotifyGather("Fertilizante aplicado");
   }else if(id==48){SetCount(id,ItemCount(id)-1);carrotBuff=Mathf.Max(carrotBuff,60);NotifyGather("Pão: corrida +25% por 1 minuto");}
   SyncBag();SaveRoots();PlayGather(pickupClip);if(ItemCount(id)==0)inventorySelected=-1;
  }
  void DrawFarmBuffs(float x,float y){
   if(carrotBuff<=0&&potatoBuff<=0)return;
   float yy=y+108;UiBox(new Rect(x,yy,204,30),UiPanelColor,8);
   UiLabel(new Rect(x+6,yy,192,30),(carrotBuff>0?"Corrida "+Mathf.CeilToInt(carrotBuff)+"s ":"")+(potatoBuff>0?"Força "+Mathf.CeilToInt(potatoBuff)+"s":""),uiSmall);
  }
  bool FlowerAttracts(Vector3 p){
   foreach(var obj in placedCrafts)if(obj.id==35&&GatherDistance(obj.position,p)<4f)return UnityEngine.Random.value<.65f;
   foreach(var f in farm.Values)if(f.crop==6&&f.growth>=CropDays(6)&&GatherDistance(CellPoint(new Vector2Int(f.x,f.z)),p)<4f)return UnityEngine.Random.value<.75f;
   return false;
  }
  void CheckGardenProgress(){
   if(harvested<GardenerArrivalHarvests||HasNpc(GardenerId))return;
   if(!houseLots.Exists(h=>h.resident==GardenerId)){
    var spare=houseLots.Find(h=>string.IsNullOrEmpty(h.resident));if(spare!=null){spare.resident=GardenerId;spare.renderedStage=-1;RenderHouseLot(spare);SaveRoots();}
   }
   if(ReadyHouse(GardenerId)!=null&&VillageArrivalPoint(out var point)){
    if(SpawnNpc(GardenerId,"Jardineiro",point,new[]{"Que terra boa para cultivar!"},"e6b58d","805537","83a86c","8d7357")){
     AssignResidentHouses();NotifyGather("O Jardineiro chegou à ilha!");SaveRoots();
    }
   }
  }
  string[] GardenDialogue(NpcActor a){
   var s=a.data;if(s.lastTalkDay!=day)s.friendship=Mathf.Min(10,s.friendship+1);s.lastTalkDay=day;s.met=true;s.talkCount++;
   if(Rainy)return new[]{"A chuva já está regando seus canteiros!","Quer negociar algumas sementes?"};
   return new[]{new[]{"Batatas fortalecem os braços. Cenouras ajudam a correr!","Tomates e morangos crescem novamente depois da colheita.","Milho vira isca na bancada. Flores atraem borboletas."}[day%3],"Quer negociar?"};
  }
  void DrawGardenProgress(){var safe=Screen.safeArea;float k=UiScale,w=Mathf.Min(500,safe.width/k-30),top=(Screen.height-safe.yMax)/k;var r=new Rect(safe.center.x/k-w/2,top+140,w,52);UiBox(r,UiPanelColor,12);UiLabel(new Rect(r.x+12,r.y+2,w-24,20),"CONVITE DO JARDINEIRO",uiSmall);UiLabel(new Rect(r.x+12,r.y+22,w-24,26),harvested>=GardenerArrivalHarvests?"Prepare uma casa para o Jardineiro":"Colheitas  "+Mathf.Min(harvested,GardenerArrivalHarvests)+" / "+GardenerArrivalHarvests,uiSecondary);}
  void OpenGardenShop(){OpenFishingShop();gardenShop=true;}
  int GardenRows=>fishingShopTab==0?7:8;
  Rect GardenRow(Rect p,int i){float h=Mathf.Min(39,(p.height-155)/8);return new Rect(p.x+16,p.y+108+i*h,p.width-32,h-2);}
  Rect GardenAction(Rect r)=>new Rect(r.xMax-90,r.y+2,86,r.height-4);
  int GardenItem(int i)=>fishingShopTab==0?FarmProduceId(i):i==7?46:FarmSeedId(i);
  int GardenPrice(int i)=>fishingShopTab==0?gardenPrices[i]:i==7?25:Mathf.Max(5,gardenPrices[i]/3);
  void GardenShopPointer(Vector2 screen){
   var q=GatherGuiPoint(screen);var p=FishingShopPanel();
   if(FishingShopClose(p).Contains(q)||!p.Contains(q)){CloseFishingShop();return;}
   for(int i=0;i<2;i++)if(FishingShopTab(p,i).Contains(q)){fishingShopTab=i;return;}
   for(int i=0;i<GardenRows;i++)if(GardenAction(GardenRow(p,i)).Contains(q)){
    int id=GardenItem(i),price=GardenPrice(i);
    if(fishingShopTab==0){if(ItemCount(id)<1||leaves>int.MaxValue-price){fishingShopMessage="Não é possível vender.";return;}SetCount(id,ItemCount(id)-1);leaves+=price;}
    else{if(leaves<price||!AddItem(id,1)){fishingShopMessage="Folhas insuficientes ou mochila cheia.";return;}leaves-=price;}
    SyncBag();SaveRoots();PlayGather(pickupClip);fishingShopMessage=(fishingShopTab==0?"Vendido: ":"Comprado: ")+StackName(id);return;
   }
  }
  void DrawGardenShop(){
   var p=FishingShopPanel();UiScrim();UiPanel(p);
   UiLabel(new Rect(p.x+20,p.y+8,p.width-250,42),"Jardineiro",uiHeading);UiLabel(new Rect(p.xMax-200,p.y+8,150,42),leaves+" folhas",uiLabel);UiClose(new Vector2(p.xMax-30,p.y+28));
   for(int i=0;i<2;i++){var tab=FishingShopTab(p,i);UiTile(tab,fishingShopTab==i);UiLabel(tab,i==0?"Vender colheita":"Comprar sementes",uiRun);}
   for(int i=0;i<GardenRows;i++){var r=GardenRow(p,i);int id=GardenItem(i),price=GardenPrice(i);UiTile(r);GatherIcon(StackIcon(id),new Vector2(r.x+18,r.center.y),r.height*.8f);
    UiLabel(new Rect(r.x+38,r.y,r.width-220,r.height),StackName(id)+" ×"+ItemCount(id),uiSmall);
    UiLabel(new Rect(r.xMax-180,r.y,85,r.height),price+" folhas",uiSmall);
    var a=GardenAction(r);UiTile(a,true);UiLabel(a,fishingShopTab==0?"Vender":"Comprar",uiDarkCenter);}
   UiLabel(new Rect(p.x+16,p.yMax-34,p.width-32,26),fishingShopMessage,uiSmall);
  }
  bool FarmModel(string id,Transform parent){
   var prefab=Resources.Load<GameObject>((id=="iron_axe"||id=="iron_pick"||id=="iron_hoe"?"IronArt/":"FarmArt/")+id);if(prefab==null)return false;
   // FBX roots may carry the Blender Z-up to Unity Y-up conversion. Keep it.
   var o=Instantiate(prefab,parent,false);o.transform.localPosition=Vector3.zero;
   foreach(var col in o.GetComponentsInChildren<Collider>())col.enabled=false;
   foreach(var r in o.GetComponentsInChildren<MeshRenderer>()){
    var ms=r.sharedMaterials;for(int i=0;i<ms.Length;i++){string n=ms[i]!=null?ms[i].name:"";string hex=n.Length>=7&&n[0]=='C'?n.Substring(1,6):"739b50";ms[i]=AvatarMaterial(hex);}r.sharedMaterials=ms;
   }return true;
  }
  void InitFarmIcons(){
   ItemArt("event_star",p=>{p.Poly("f6c86b",50,8,62,37,92,40,69,59,75,90,50,72,25,90,31,59,8,40,38,37);p.Poly("fff3bb",50,18,59,42,50,64,41,42);});
   ItemArt("event_mushroom",p=>{p.Box(43,48,14,37,"b3d7c7");p.Ell(50,42,36,25,"61bfbf");p.Ell(50,31,18,9,"b5f2e2");p.Ell(29,43,5,5,"e4f9d2");p.Ell(67,39,6,5,"e4f9d2");});
   SeedArt("seed_corn","e2bc53",1);SeedArt("seed_berry","d16e65",3);SeedArt("seed_flower","e1ac74",0);
   ItemArt("corn",p=>{p.Ell(50,47,19,34,"e5bf56",-18);for(int j=0;j<5;j++)for(int i=0;i<3;i++)p.Ell(39+i*9,26+j*10,4,5,"f6d779");p.Poly("6e9950",25,44,44,67,59,86,35,77);});
   ItemArt("berry",p=>{p.Poly("d95c57",20,35,36,24,62,24,81,36,71,62,50,88,29,63);p.Poly("649848",28,24,43,31,51,13,59,30,76,24,63,40,43,38);for(int j=0;j<3;j++)for(int i=0;i<3;i++)p.Ell(35+i*13,44+j*10,2,3,"f5d0a2");});
   ItemArt("flower",p=>{p.Line(50,53,50,88,5,"60934a");for(int i=0;i<6;i++){float a=i*Mathf.PI/3;p.Ell(50+Mathf.Cos(a)*18,40+Mathf.Sin(a)*18,13,13,"f6dfb3");}p.Ell(50,40,12,12,"d9ac49");});
   ItemArt("fertilizer",p=>{p.Poly("b99064",20,20,78,20,84,81,16,81);p.Box(24,36,52,29,"e5d6ad");p.Ell(49,50,12,9,"698d4f");});
   ItemArt("flour",p=>{p.Poly("d3bd95",22,19,75,19,82,82,17,82);p.Ell(49,55,20,14,"f3e6ce");});
   ItemArt("bread",p=>{p.Ell(50,54,35,26,"b98145",-15);p.Line(34,37,45,51,4,"f4d29a");p.Line(51,30,62,44,4,"f4d29a");});
   ItemArt("bait_farm",p=>{p.Ell(50,52,31,23,"b9905e");for(int i=0;i<5;i++)p.Ell(29+i*10,47+i%2*10,5,6,"edce72");});
   foreach(string key in new[]{"seed_carrot","seed_wheat","seed_potato","seed_tomato","seed_corn","seed_berry","seed_flower","carrot","wheat","potato","tomato","corn","berry","flower","fertilizer","flour","bread","bait_farm","hoe","water","shovel"}){
    var asset=Resources.Load<TextAsset>("FarmIcons/"+key);if(asset==null)continue;
    var t=new Texture2D(2,2,TextureFormat.RGBA32,false);if(t.LoadImage(asset.bytes,false)){t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;gatherIcons[key]=t;owned.Add(t);}else Destroy(t);
   }
  }
 }
}
