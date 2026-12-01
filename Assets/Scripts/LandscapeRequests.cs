using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int RequestBoardId=88;
  int requestBoardDay,requestBoardDone,requestBoardPage;
  bool requestBoardOpen;
  string requestBoardNotice="";
  readonly string[] requestRoles={TravelerId,FisherId,GardenerId,CarpenterId,CookId,EntomologistId,PirateId};
  readonly int[][] requestItems={
   new[]{0,1,2,7,9},
   new[]{12,13,14,16,49},
   new[]{7,8,9,10,43,44,45},
   new[]{0,32,33,37,53},
   new[]{7,8,9,10,12,43,44},
   new[]{18,19,20,21,22,45},
   new[]{0,2,37,56,52}
  };
  readonly int[][] requestGifts={
   new[]{46,40,41},new[]{49,49,50},new[]{46,40,41},new[]{37,53,66},
   new[]{SaladId,StewId,HoneyId},new[]{HoneyId,46,42},new[]{50,56,53}
  };
  sealed class VillageRequest {public int role,item,amount,leaves,gift;}
  void RefreshRequestBoard(){
   if(requestBoardDay==day)return;
   requestBoardDay=day;requestBoardDone=0;requestBoardPage=0;
  }
  VillageRequest RequestForRole(int role){
   // Stable for this island/day/resident. Reopening or reloading cannot reroll rewards.
   var rng=new System.Random(unchecked(worldMap*7919+day*104729+role*137));
   int[] pool=requestItems[role];int id=pool[rng.Next(pool.Length)];
   if(role==0&&day<=3)id=rng.Next(3);
   int amount=id<=2?rng.Next(4,9):id==32||id==33?rng.Next(2,5):id==37||id==56?rng.Next(1,3):rng.Next(2,4);
   int value=id==0?18:id==1?9:id==2?12:id==37||id==56?65:id==32||id==33?22:id>=12&&id<=23?42:id==53?55:26;
   int reward=amount*value+25+rng.Next(0,26);
   int gift=rng.Next(100)<25?requestGifts[role][rng.Next(requestGifts[role].Length)]:-1;
   return new VillageRequest{role=role,item=id,amount=amount,leaves=reward,gift=gift};
  }
  List<VillageRequest> AvailableRequests(){
   var list=new List<VillageRequest>(7);
   for(int i=0;i<requestRoles.Length;i++){
    if(!npcActors.TryGetValue(requestRoles[i],out var a)||a.root==null||TravelerSleeping(a)||TravelerWaking(a))continue;
    list.Add(RequestForRole(i));
   }
   return list;
  }
  string RequestResidentName(int role)=>role==6?"Pirata":ResidentRoleName(requestRoles[role]);
  bool RequestDone(VillageRequest r)=>(requestBoardDone&(1<<r.role))!=0;
  void DeliverVillageRequest(VillageRequest r){
   RefreshRequestBoard();
   if(RequestDone(r)||!HasNpc(requestRoles[r.role]))return;
   if(ItemCount(r.item)<r.amount){requestBoardNotice="Materiais insuficientes";return;}
   if(leaves>int.MaxValue-r.leaves){requestBoardNotice="Carteira cheia.";return;}
   SetCount(r.item,ItemCount(r.item)-r.amount);
   if(r.gift>=0&&!AddItem(r.gift,1)){
    SetCount(r.item,ItemCount(r.item)+r.amount);SyncBag();requestBoardNotice="Mochila cheia";return;
   }
   leaves+=r.leaves;requestBoardDone|=1<<r.role;
   if(npcActors.TryGetValue(requestRoles[r.role],out var actor))actor.data.friendship=Mathf.Min(10,actor.data.friendship+1);
   SyncBag();SaveRoots();PlayGather(pickupClip);requestBoardNotice="Pedido concluído!";
  }
  bool NearbyRequestBoard(out Vector3 point){
   point=Vector3.zero;
   if(WebDemo||player==null||HomeInside||inventoryOpen||craftOpen||journalOpen||buildOpen||fishingState>0)return false;
   float nearest=2.6f;
   bool found=false;
   foreach(var p in placedCrafts)if(p.id==RequestBoardId){
    float d=GatherDistance(player.position,p.position);
    if(d<nearest){nearest=d;point=p.position;found=true;}
   }
   return found;
  }
  Rect RequestPrompt(Vector3 p){
   var s=Screen.safeArea;float k=UiScale;var projected=cam.WorldToScreenPoint(p+Vector3.up*1.95f);
   if(projected.z<=0)return new Rect();
   var g=GatherGuiPoint(projected);
   return new Rect(Mathf.Clamp(g.x-96,s.xMin/k+8,s.xMax/k-200),Mathf.Clamp(g.y-34,(Screen.height-s.yMax)/k+200,(Screen.height-s.yMin)/k-180),192,38);
  }
  void DrawRequestPrompt(){
   if(!NearbyRequestBoard(out var p)||NearbyNpc()!=null)return;
   var r=RequestPrompt(p);if(r.width<=0)return;
   UiBox(r,UiPanelColor,10);UiLabel(r,TouchControls?"Ver pedidos":"E • Ver pedidos",uiSmall);
  }
  bool RequestBoardPointer(Vector2 screen){
   if(!NearbyRequestBoard(out var p)||NearbyNpc()!=null||!RequestPrompt(p).Contains(GatherGuiPoint(screen)))return false;
   return OpenRequestBoard();
  }
  bool OpenRequestBoard(){
   if(!NearbyRequestBoard(out _))return false;
   RefreshRequestBoard();requestBoardOpen=true;requestBoardPage=0;requestBoardNotice="";
   ClearResidentChat(false);CancelFishing();HomeResetInput();return true;
  }
  void CloseRequestBoard(){requestBoardOpen=false;requestBoardNotice="";HomeResetInput();}
  Rect RequestBoardPanel()=>PausePanel(790,490);
  Rect RequestRow(Rect p,int i){float h=(p.height-145)/4f;return new Rect(p.x+16,p.y+74+i*h,p.width-32,h-5);}
  Rect RequestDeliver(Rect r)=>new Rect(r.xMax-130,r.y+7,122,r.height-14);
  Rect RequestPrev(Rect p)=>new Rect(p.x+16,p.yMax-45,96,34);
  Rect RequestNext(Rect p)=>new Rect(p.xMax-112,p.yMax-45,96,34);
  void RequestPanelPointer(Vector2 screen){
   var g=GatherGuiPoint(screen);var p=RequestBoardPanel();
   if(SpecialistClose(p).Contains(g)||!p.Contains(g)){CloseRequestBoard();return;}
   var list=AvailableRequests();int pages=Mathf.Max(1,(list.Count+3)/4);
   if(RequestPrev(p).Contains(g)){requestBoardPage=Mathf.Max(0,requestBoardPage-1);return;}
   if(RequestNext(p).Contains(g)){requestBoardPage=Mathf.Min(pages-1,requestBoardPage+1);return;}
   for(int i=0;i<4&&requestBoardPage*4+i<list.Count;i++)if(RequestDeliver(RequestRow(p,i)).Contains(g)){DeliverVillageRequest(list[requestBoardPage*4+i]);return;}
  }
  void UpdateRequestBoard(){
   if(Input.GetKeyDown(KeyCode.Escape)){CloseRequestBoard();return;}
   if(!TouchControls&&Input.GetMouseButtonDown(0)){RequestPanelPointer(Input.mousePosition);return;}
   for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began){RequestPanelPointer(t.position);return;}}
  }
  void DrawRequestBoard(){
   var p=RequestBoardPanel();UiScrim();UiPanel(p);
   UiLabel(new Rect(p.x+18,p.y+8,p.width-270,38),"Mural de pedidos",uiHeading);
   UiLabel(new Rect(p.xMax-235,p.y+8,180,38),leaves+" "+Localize("folhas"),uiLabel);UiClose(new Vector2(p.xMax-30,p.y+26));
   UiLabel(new Rect(p.x+18,p.y+46,p.width-36,24),"Novos pedidos a cada dia",uiSecondary);
   var list=AvailableRequests();int pages=Mathf.Max(1,(list.Count+3)/4);requestBoardPage=Mathf.Clamp(requestBoardPage,0,pages-1);
   if(list.Count==0)UiLabel(new Rect(p.x+22,p.y+110,p.width-44,70),"Nenhum morador publicou pedidos ainda.",uiSecondary);
   for(int i=0;i<4&&requestBoardPage*4+i<list.Count;i++){
    var q=list[requestBoardPage*4+i];var r=RequestRow(p,i);UiTile(r);
    GatherIcon(StackIcon(q.item),new Vector2(r.x+25,r.center.y),35);
    bool done=RequestDone(q),ready=!done&&ItemCount(q.item)>=q.amount;
    float w=r.width-195;
    UiLabel(new Rect(r.x+49,r.y+2,w,22),RequestResidentName(q.role),uiLabel);
    UiLabel(new Rect(r.x+49,r.y+24,w,20),Localize(StackName(q.item))+"  "+Mathf.Min(ItemCount(q.item),q.amount)+"/"+q.amount,uiSecondary);
    string reward="+"+q.leaves+" "+Localize("folhas")+(q.gift>=0?"  •  "+Localize(StackName(q.gift)):"");
    UiLabel(new Rect(r.x+49,r.y+44,w,20),reward,uiSmall);
    var b=RequestDeliver(r);UiBox(b,ready?UiAccentColor:UiSelectedColor,9);UiLabel(b,done?"Concluído":"Entregar",ready?uiDarkCenter:uiSmall);
   }
   PauseButton(RequestPrev(p),"‹",requestBoardPage>0);PauseButton(RequestNext(p),"›",requestBoardPage<pages-1);
   UiLabel(new Rect(p.x+118,p.yMax-52,p.width-236,42),requestBoardNotice!=""?requestBoardNotice:(requestBoardPage+1)+" / "+pages,uiSmall);
  }
  void RenderRequestBoard(Transform t){
   var prefab=Resources.Load<GameObject>("VillageArt/request_board");
   if(prefab!=null){
    var obj=Instantiate(prefab,t,false);
    foreach(var col in obj.GetComponentsInChildren<Collider>(true))col.enabled=false;
    foreach(var rr in obj.GetComponentsInChildren<MeshRenderer>(true)){var mats=rr.sharedMaterials;for(int j=0;j<mats.Length;j++){string n=mats[j]!=null?mats[j].name:"";mats[j]=AvatarMaterial(n.Length>=7&&n[0]=='C'?n.Substring(1,6):"9a714b");}rr.sharedMaterials=mats;}
    return;
   }
   void Box(Vector3 pos,Vector3 size,string color,float angle=0)=>GatherPrimitive(PrimitiveType.Cube,t,pos,size,Quaternion.Euler(0,0,angle),color);
   for(int x=-1;x<=1;x+=2)Box(new Vector3(x*.65f,.84f,0),new Vector3(.14f,1.68f,.16f),"79533b");
   Box(new Vector3(0,1.23f,0),new Vector3(1.65f,.95f,.15f),"a87549");
   Box(new Vector3(0,1.23f,.085f),new Vector3(1.46f,.77f,.045f),"c49b69");
   Box(new Vector3(-.43f,1.37f,.13f),new Vector3(.31f,.44f,.015f),"f4e5c8",-8);
   Box(new Vector3(.04f,1.23f,.13f),new Vector3(.31f,.43f,.015f),"eee0bd",5);
   Box(new Vector3(.45f,1.36f,.13f),new Vector3(.27f,.36f,.015f),"dbe7bf",-4);
   Box(new Vector3(0,1.78f,0),new Vector3(1.84f,.13f,.52f),"58806b");
  }
  void InitRequestBoardIcon(){
   ItemArt("request_board",p=>{p.Box(17,28,8,62,"79533b");p.Box(75,28,8,62,"79533b");p.Box(10,19,80,54,"a87549");p.Box(15,24,70,44,"c49b69");p.Box(21,29,17,28,"f4e5c8");p.Box(41,35,16,25,"eee0bd");p.Box(61,29,17,25,"dbe7bf");p.Box(5,14,90,10,"58806b");});
  }
 }
}
