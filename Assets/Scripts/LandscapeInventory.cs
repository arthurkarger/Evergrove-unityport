using System;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int BagSize=30, QuickSize=6, TotalSlots=36, ToolBase=24;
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
  int BagDesired(int id)=>id<ToolBase?ItemCount(id):ToolUnlocked(id-ToolBase)?1:0;
  void SyncBag(){
   InitBag();
   for(int i=0;i<TotalSlots;i++)if(bagIds[i]<0||bagIds[i]>31||bagIds[i]==24||bagAmounts[i]<=0){bagIds[i]=-1;bagAmounts[i]=0;}
   for(int id=0;id<=31;id++){
    if(id==24)continue;
    int left=BagDesired(id),max=id<ToolBase?99:1;
    for(int i=0;i<TotalSlots;i++)if(bagIds[i]==id){
     int keep=Mathf.Min(left,Mathf.Min(max,bagAmounts[i]));left-=keep;bagAmounts[i]=keep;
     if(keep==0)bagIds[i]=-1;
    }
    for(int i=0;i<TotalSlots&&left>0;i++)if(bagIds[i]==id){int add=Mathf.Min(left,max-bagAmounts[i]);bagAmounts[i]+=add;left-=add;}
    for(int i=0;i<TotalSlots&&left>0;i++)if(bagIds[i]<0){int n=Mathf.Min(max,left);bagIds[i]=id;bagAmounts[i]=n;left-=n;}
   }
  }
  bool HasBagSpace(int id,int n){
   SyncBag();int room=0,max=id<ToolBase?99:1;
   for(int i=0;i<TotalSlots;i++)if(bagIds[i]<0)room+=max;else if(bagIds[i]==id)room+=max-bagAmounts[i];
   return room>=n;
  }
  string BagIcon(int id)=>id<ToolBase?itemIcons[id]:toolIcons[id-ToolBase];
  void RestoreBag(int[] ids,int[] counts,int selected){
   InitBag();
   if(ids!=null&&counts!=null&&ids.Length==TotalSlots&&counts.Length==TotalSlots){Array.Copy(ids,bagIds,TotalSlots);Array.Copy(counts,bagAmounts,TotalSlots);activeQuick=Mathf.Clamp(selected,-1,QuickSize-1);}
   SyncBag();if(activeQuick>=0)EquipQuick(activeQuick,false);
  }
  void EquipQuick(int i,bool toggle=true){
   SyncBag();pendingBench=false;
   if(i<0||i>=QuickSize||toggle&&i==activeQuick){activeQuick=-1;SelectGatherTool(0);return;}
   int id=bagIds[BagSize+i];activeQuick=id<0?-1:i;
   SelectGatherTool(id>ToolBase?id-ToolBase:0);
   if(id>=3&&id<=6)selectedSeed=id-3;
   if(id==11)pendingBench=true;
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
      if(id==bagIds[to]&&id<ToolBase&&bagAmounts[to]<99){int n=Mathf.Min(99-bagAmounts[to],bagAmounts[a]);bagAmounts[to]+=n;bagAmounts[a]-=n;if(bagAmounts[a]==0)bagIds[a]=-1;}
      else {int tmp=bagIds[to];bagIds[to]=id;bagIds[a]=tmp;tmp=bagAmounts[to];bagAmounts[to]=bagAmounts[a];bagAmounts[a]=tmp;}
      if(activeQuick>=0&&(a==BagSize+activeQuick||to==BagSize+activeQuick))EquipQuick(activeQuick,false);
      SaveRoots();
     }else if(!dragMoved&&to==dragSlot&&bagIds[to]>=0){int id=bagIds[to];inventorySelected=id<ToolBase?id:-1;if(id>=3&&id<=6)selectedSeed=id-3;if(to>=BagSize)EquipQuick(to-BagSize);}
     CancelBagDrag();
    }
    return true;
   }
   if(!inventoryOpen)return false;
   if(phase==TouchPhase.Began){
    if(dragFinger!=-999)return true;
    SyncBag();var p=GatherGuiPoint(screen);var panel=BagPanel();
    if(new Rect(panel.xMax-52,panel.y+6,42,42).Contains(p)||!panel.Contains(p)){inventoryOpen=false;CancelBagDrag();return true;}
    int hit=BagHit(p);if(hit>=0&&bagIds[hit]>=0){dragFinger=finger;dragSlot=hit;dragStart=dragPoint=p;dragMoved=false;}
   }
   return true;
  }
  void CancelBagDrag(){dragFinger=-999;dragSlot=-1;dragMoved=false;}
  Texture2D bagRound;
  void BagRound(Rect r,Color tint){
   if(bagRound==null){
    bagRound=new Texture2D(32,32,TextureFormat.RGBA32,false);bagRound.filterMode=FilterMode.Bilinear;bagRound.wrapMode=TextureWrapMode.Clamp;
    var pixels=new Color32[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float dx=Mathf.Max(0,Mathf.Abs(x-15.5f)-10),dy=Mathf.Max(0,Mathf.Abs(y-15.5f)-10);pixels[y*32+x]=new Color(1,1,1,Mathf.Clamp01(6-Mathf.Sqrt(dx*dx+dy*dy)));}
    bagRound.SetPixels32(pixels);bagRound.Apply(false,true);owned.Add(bagRound);
   }
   var old=GUI.color;GUI.color=tint;GUI.DrawTexture(r,bagRound);GUI.color=old;
  }
  void DrawBagSlot(Rect r,int i,bool floating=false){
   int id=bagIds[i];bool active=i==BagSize+activeQuick&&activeQuick>=0;
   BagRound(r,active?C("f1dfae"):C("395747"));
   if(active)BagRound(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),C("587963"));
   if(id<0||!floating&&dragMoved&&dragSlot==i)return;
   GatherIcon(BagIcon(id),r.center,Mathf.Min(r.width,r.height)*.64f);
   if(id<ToolBase)GUI.Label(new Rect(r.xMax-30,r.yMax-22,28,20),bagAmounts[i].ToString(),uiRun);
  }
  void BagHUD(){
   var p=BagPanel();var safe=Screen.safeArea;float k=UiScale;
   FillRect(new Rect(safe.xMin/k,(Screen.height-safe.yMax)/k,safe.width/k,safe.height/k),new Color(0,0,0,.46f));
   int used=0;for(int i=0;i<BagSize;i++)if(bagIds[i]>=0)used++;
   BagRound(p,C("203b30"));GUI.Label(new Rect(p.x+20,p.y+8,p.width-65,34),"MOCHILA  •  "+used+"/"+BagSize,uiLabel);
   GatherIcon("close",new Vector2(p.xMax-31,p.y+27),28);
   for(int i=0;i<TotalSlots;i++)DrawBagSlot(BagCell(p,i),i);
   var quick=BagCell(p,BagSize);
   GUI.Label(new Rect(p.x+20,quick.y-25,p.width-40,22),"ACESSO RÁPIDO",uiLabel);
   GUI.Label(new Rect(p.x+10,p.yMax-26,p.width-20,23),dragMoved?"Solte para mover ou trocar":"Arraste os itens entre os espaços",uiRun);
   if(dragMoved&&dragSlot>=0){int target=BagHit(dragPoint);if(target>=0)FillRect(BagCell(p,target),new Color(.95f,.87f,.68f,.45f));var src=BagCell(p,dragSlot);DrawBagSlot(new Rect(dragPoint.x-src.width/2,dragPoint.y-src.height/2,src.width,src.height),dragSlot,true);}
  }
  GatherDrop NearbyDrop(){GatherDrop best=null;float dist=PickupRange;foreach(var d in gatherDrops){if(d.root==null)continue;float n=GatherDistance(d.point,player.position);if(n<dist){dist=n;best=d;}}return best;}
  bool PickupNearby(){
   if(inventoryOpen||craftOpen||journalOpen||fishingState>0)return false;
   var drop=NearbyDrop();if(drop==null)return false;
   if(!AddItem(drop.kind,1)){NotifyGather("Mochila cheia");return true;}
   Destroy(drop.root.gameObject);gatherDrops.Remove(drop);PlayGather(pickupClip);NotifyGather("+1 "+resourceNames[drop.kind]);SaveRoots();return true;
  }
  Vector2 PickupCenter()=>GatherActionCenter()+new Vector2(0,205*UiScale);
  bool ToolActionVisible()=>pendingBench||gatherTool!=GatherTool.Hand||farm.ContainsKey(TargetCell());
  void PickupHUD(){
   if(inventoryOpen||craftOpen||journalOpen||fishingState>0)return;
   var drop=NearbyDrop();if(drop==null)return;
   var p=GatherGuiPoint(PickupCenter());Circle(p,42,C("f1dfae"));Circle(p,39,C("395747"));GatherIcon(resourceIcons[drop.kind],p,41);
   GUI.Label(new Rect(p.x-66,p.y+40,132,25),"Pegar",uiRun);
  }
 }
}
