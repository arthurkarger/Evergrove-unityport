using System;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int BagSize=30, QuickSize=6, TotalSlots=36, ToolBase=24, MaxBagId=MaxStackId;
  static int ToolIndex(int id)=>id>ToolBase&&id<=31?id-ToolBase:id>=57&&id<=59?id-49:0;
  int[] bagIds=new int[TotalSlots],bagAmounts=new int[TotalSlots];
  bool bagReady;
  int activeQuick=-1,dragSlot=-1,dragFinger=-999;
  Vector2 dragStart,dragPoint;
  bool dragMoved;
  void InitBag(){
   if(bagReady)return;
   for(int i=0;i<TotalSlots;i++)bagIds[i]=-1;
   bagIds[BagSize]=25;bagAmounts[BagSize]=1;
   bagIds[BagSize+1]=26;bagAmounts[BagSize+1]=1;
   bagReady=true;
  }
  int BagDesired(int id)=>IsStackItem(id)?ItemCount(id):ToolIndex(id)>0&&ToolUnlocked(ToolIndex(id))?1:0;
  readonly int[] syncDesired=new int[MaxBagId+1],syncIds=new int[TotalSlots],syncAmounts=new int[TotalSlots];
  bool syncSnapshotValid;
  void SyncBag(){
   InitBag();
   // Check actual inventory values and slot arrangement, not a hash or a time delay.
   bool changed=!syncSnapshotValid;
   for(int id=0;id<=MaxBagId;id++){
    if(id==24)continue;
    int wanted=BagDesired(id);if(syncDesired[id]!=wanted)changed=true;syncDesired[id]=wanted;
   }
   if(!changed)for(int i=0;i<TotalSlots;i++)if(syncIds[i]!=bagIds[i]||syncAmounts[i]!=bagAmounts[i]){changed=true;break;}
   if(!changed)return;
   for(int i=0;i<TotalSlots;i++)if(bagIds[i]<0||bagIds[i]>MaxBagId||bagIds[i]==24||bagAmounts[i]<=0){bagIds[i]=-1;bagAmounts[i]=0;}
   for(int id=0;id<=MaxBagId;id++){
    if(id==24)continue;
    int left=syncDesired[id],max=IsStackItem(id)?99:1;
    for(int i=0;i<TotalSlots;i++)if(bagIds[i]==id){
     int keep=Mathf.Min(left,Mathf.Min(max,bagAmounts[i]));left-=keep;bagAmounts[i]=keep;
     if(keep==0)bagIds[i]=-1;
    }
   }
   // Release every consumed stack before allocating outputs, irrespective of item ID.
   // Otherwise a lower-ID crafting result could remain invisible in a full bag
   // when a higher-ID ingredient frees a slot later in the same synchronization.
   for(int id=0;id<=MaxBagId;id++){
    if(id==24)continue;
    int left=syncDesired[id],max=IsStackItem(id)?99:1;
    for(int i=0;i<TotalSlots;i++)if(bagIds[i]==id)left-=bagAmounts[i];
    for(int i=0;i<TotalSlots&&left>0;i++)if(bagIds[i]==id){int add=Mathf.Min(left,max-bagAmounts[i]);bagAmounts[i]+=add;left-=add;}
    for(int i=0;i<TotalSlots&&left>0;i++)if(bagIds[i]<0){int n=Mathf.Min(max,left);bagIds[i]=id;bagAmounts[i]=n;left-=n;}
   }
   System.Array.Copy(bagIds,syncIds,TotalSlots);System.Array.Copy(bagAmounts,syncAmounts,TotalSlots);syncSnapshotValid=true;
  }
  bool HasBagSpace(int id,int n){
   SyncBag();int room=0,max=IsStackItem(id)?99:1;
   for(int i=0;i<TotalSlots;i++)if(bagIds[i]<0)room+=max;else if(bagIds[i]==id)room+=max-bagAmounts[i];
   return room>=n;
  }
  string BagIcon(int id)=>IsStackItem(id)?StackIcon(id):ToolIndex(id)==6?RodIcon(rodTier):toolIcons[ToolIndex(id)];
  void RestoreBag(int[] ids,int[] counts,int selected){
   InitBag();
   if(ids!=null&&counts!=null&&ids.Length==TotalSlots&&counts.Length==TotalSlots){Array.Copy(ids,bagIds,TotalSlots);Array.Copy(counts,bagAmounts,TotalSlots);activeQuick=Mathf.Clamp(selected,-1,QuickSize-1);}
   SyncBag();if(activeQuick>=0)EquipQuick(activeQuick,false);
  }
  void EquipQuick(int i,bool toggle=true){
   SyncBag();pendingBench=false;pendingCraft=-1;
   if(i<0||i>=QuickSize||toggle&&i==activeQuick){activeQuick=-1;SelectGatherTool(0);return;}
   int id=bagIds[BagSize+i];activeQuick=id<0?-1:i;
   SelectGatherTool(ToolIndex(id));
   if(FarmSeedIndex(id)>=0)selectedSeed=FarmSeedIndex(id);
   if(id==11)pendingBench=true;
   if(id>=34&&BuildItem(id))pendingCraft=id;
  }
  Rect BagPanel(){
   var s=Screen.safeArea;float k=UiScale,w=Mathf.Min(520,s.width/k-28),h=Mathf.Min(510,s.height/k-30);
   return new Rect(s.center.x/k-w/2,(Screen.height-s.center.y)/k-h/2,w,h);
  }
  Rect BagCell(Rect p,int i){
   float w=(p.width-40)/6,step=(p.height-132)/6;
   float y=i<BagSize?p.y+53+(i/6)*step:p.y+53+5*step+24;
   return new Rect(p.x+20+(i%6)*w+3,y,w-6,step-5);
  }
  int BagHit(Vector2 p){Rect panel=BagPanel();for(int i=0;i<TotalSlots;i++)if(BagCell(panel,i).Contains(p))return i;return -1;}
  bool BagTouch(int finger,Vector2 screen,TouchPhase phase){
   if(dragFinger==finger){
    if(!inventoryOpen||phase==TouchPhase.Canceled){CancelBagDrag();return true;}
    dragPoint=GatherGuiPoint(screen);if(Vector2.Distance(dragPoint,dragStart)>7)dragMoved=true;
    if(phase==TouchPhase.Ended){
     int to=BagHit(dragPoint);
     if(dragMoved&&to>=0&&to!=dragSlot&&bagIds[dragSlot]>=0){
      int a=dragSlot,id=bagIds[a];
      if(id==bagIds[to]&&IsStackItem(id)&&bagAmounts[to]<99){int n=Mathf.Min(99-bagAmounts[to],bagAmounts[a]);bagAmounts[to]+=n;bagAmounts[a]-=n;if(bagAmounts[a]==0)bagIds[a]=-1;}
      else {int tmp=bagIds[to];bagIds[to]=id;bagIds[a]=tmp;tmp=bagAmounts[to];bagAmounts[to]=bagAmounts[a];bagAmounts[a]=tmp;}
      if(activeQuick>=0&&(a==BagSize+activeQuick||to==BagSize+activeQuick))EquipQuick(activeQuick,false);
      SaveRoots();
     }else if(!dragMoved&&to==dragSlot&&bagIds[to]>=0){int id=bagIds[to];inventorySelected=IsStackItem(id)?id:-1;if(FarmSeedIndex(id)>=0)selectedSeed=FarmSeedIndex(id);if(to>=BagSize)EquipQuick(to-BagSize);}
     CancelBagDrag();
    }
    return true;
   }
   if(!inventoryOpen)return false;
   if(phase==TouchPhase.Began){
    if(dragFinger!=-999)return true;
    SyncBag();var p=GatherGuiPoint(screen);var panel=BagPanel();
    if(new Rect(panel.xMax-52,panel.y+6,42,42).Contains(p)||!panel.Contains(p)){inventoryOpen=false;CancelBagDrag();return true;}
    if(FarmItemUsable(inventorySelected)&&FarmUseRect(panel).Contains(p)){UseFarmItem(inventorySelected);return true;}
    int hit=BagHit(p);if(hit>=0&&bagIds[hit]>=0){dragFinger=finger;dragSlot=hit;dragStart=dragPoint=p;dragMoved=false;}
   }
   return true;
  }
  void CancelBagDrag(){dragFinger=-999;dragSlot=-1;dragMoved=false;}
  void BagRound(Rect r,Color tint){UiBox(r,tint,9);}
  void DrawBagSlot(Rect r,int i,bool floating=false){
   int id=bagIds[i];bool active=i==BagSize+activeQuick&&activeQuick>=0;
   UiTile(r,active||floating||id>=0&&inventorySelected==id);
   if(id<0||!floating&&dragMoved&&dragSlot==i)return;
   GatherIcon(BagIcon(id),r.center,Mathf.Min(r.width,r.height)*.58f);
   if(IsStackItem(id)){
    var count=new Rect(r.xMax-26,r.yMax-19,23,17);
    UiBox(count,new Color(.13f,.23f,.19f,.88f),5);
    UiLabel(count,bagAmounts[i].ToString(),uiSmall);
   }else DrawToolWear(r,id);
  }
  void BagHUD(){
   var p=BagPanel();
   UiScrim();UiPanel(p);
   int used=0;for(int i=0;i<BagSize;i++)if(bagIds[i]>=0)used++;
   UiLabel(new Rect(p.x+20,p.y+8,p.width-115,35),"Mochila",uiHeading);
   UiLabel(new Rect(p.xMax-124,p.y+10,68,32),used+" / "+BagSize,uiSecondary);
   UiClose(new Vector2(p.xMax-31,p.y+27));
   for(int i=0;i<TotalSlots;i++)DrawBagSlot(BagCell(p,i),i);
   var quick=BagCell(p,BagSize);
   UiLabel(new Rect(p.x+23,quick.y-23,p.width-46,22),"Acesso rápido",uiSecondary);
   UiLabel(new Rect(p.x+10,p.yMax-26,p.width-20,23),dragMoved?"Solte para mover ou trocar":FarmItemUsable(inventorySelected)?"":"Arraste os itens entre os espaços",uiSmall);
   if(!dragMoved&&FarmItemUsable(inventorySelected)){var use=FarmUseRect(p);UiTile(use,true);UiLabel(use,FarmUseLabel(inventorySelected),uiDarkCenter);}
   if(dragMoved&&dragSlot>=0){
    int target=BagHit(dragPoint);
    if(target>=0)UiBox(BagCell(p,target),new Color(.95f,.87f,.68f,.28f),9);
    var src=BagCell(p,dragSlot);
    DrawBagSlot(new Rect(dragPoint.x-src.width/2,dragPoint.y-src.height/2,src.width,src.height),dragSlot,true);
   }
  }
  GatherDrop NearbyDrop(){GatherDrop best=null;float dist=PickupRange;foreach(var d in gatherDrops){if(d.root==null)continue;float n=GatherDistance(d.point,player.position);if(n<dist){dist=n;best=d;}}return best;}
  bool PickupNearby(){
   if(inventoryOpen||craftOpen||journalOpen||fishingState>0)return false;
   var drop=NearbyDrop();if(drop==null)return false;
   if(!AddItem(DropItemId(drop.kind),1)){NotifyGather("Mochila cheia");return true;}
   if(DropItemId(drop.kind)==0)lifetimeLogs=Mathf.Min(1000000,lifetimeLogs+1);
   Destroy(drop.root.gameObject);gatherDrops.Remove(drop);PlayGather(pickupClip);NotifyGather("+1 "+resourceNames[drop.kind]);SaveRoots();return true;
  }
  Vector2 PickupCenter()=>TouchCenter(7);
  bool ToolActionVisible()=>SelectedCanoe||SelectedSapling||pendingBench||pendingCraft>=34||gatherTool!=GatherTool.Hand||farm.ContainsKey(TargetCell())||farm.ContainsKey(FeetCell());
  void PickupHUD(){
   if(inventoryOpen||craftOpen||journalOpen||fishingState>0)return;
   var drop=NearbyDrop();if(drop==null)return;
   var p=GatherGuiPoint(PickupCenter());UiControl(p,42,resourceIcons[drop.kind],38,true);
   UiBox(new Rect(p.x-66,p.y+43,132,25),UiPanelColor,8);UiLabel(new Rect(p.x-66,p.y+43,132,25),"Pegar",uiSmall);
  }
 }
}
