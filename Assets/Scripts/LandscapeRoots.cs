using System;
using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Stack ids: existing resources 0-2, seeds 3-6, harvested produce 7-10, bench 11.
  readonly string[] itemNames={"Troncos","Galhos","Pedras","Semente de cenoura","Semente de trigo","Semente de batata","Semente de tomate","Cenoura","Trigo","Batata","Tomate","Bancada","Lambari","Carpa","Perca","Truta","Sardinha","Atum","Borboleta amarela","Borboleta azul","Libélula","Besouro","Joaninha","Libélula dourada"};
  readonly string[] itemIcons={"log","branch","stone","seed","seed","seed","seed","crop","crop","crop","crop","bench","fish","fish","fish","fish","fish","fish","bug","bug","bug","bug","bug","bug"};
  readonly string[] recipes={"Enxada","Regador","Pá","Bancada","Sementes de cenoura","Sementes de trigo","Sementes de batata","Sementes de tomate","Vara de pesca","Rede de insetos"};
  readonly string[] recipeIcons={"hoe","water","shovel","bench","seed","seed","seed","seed","rod","net"};
  readonly int[,] costs={{1,2,1},{1,1,2},{1,2,2},{4,2,2},{0,1,0},{0,1,0},{0,1,0},{0,1,0},{1,3,0},{1,2,1}};
  readonly int[] extraItems=new int[21];
  readonly bool[] rootTools=new bool[3];
  readonly Transform[] rootToolModels=new Transform[3];
  readonly Dictionary<string,Rect> iconUV=new Dictionary<string,Rect>();
  readonly Dictionary<Vector2Int,FarmPlot> farm=new Dictionary<Vector2Int,FarmPlot>();
  readonly List<Vector3> benchPoints=new List<Vector3>();
  readonly HashSet<string> removedNodes=new HashSet<string>();
  bool craftOpen,pendingBench,rootsReady;
  int selectedSeed=0,day=1,inventorySelected=-1;
  float dayClock,saveClock;
  const float DaySeconds=120f;
  const string RootsSaveKey="evergrove.unity.roots.v1";
  [Serializable] sealed class FarmPlot {public int x,z,crop=-1,growth;public float growthFraction;public bool wet;[NonSerialized] public Transform visual;}
  [Serializable] sealed class DropState { public int kind; public Vector3 position; }
  [Serializable] sealed class NodeState { public string key; public int hp; }
  [Serializable] sealed class RootsSave {
   public int[] resources,items,discoveries,bagIds,bagAmounts; public int quick=-1; public bool[] tools,wildTools; public Vector3 position;public int day,seed,weatherSeed;public float clock;
   public FarmPlot[] plots;public string[] removed;public Vector3[] benches;public DropState[] drops;public NodeState[] damaged;
  }
  int ItemCount(int i)=>i<3?gathered[i]:extraItems[i-3];
  void SetCount(int i,int n){if(i<3)gathered[i]=n;else extraItems[i-3]=n;}
  int SlotsUsed(){int n=0;for(int i=0;i<itemNames.Length;i++)n+=(ItemCount(i)+98)/99;return n;}
  bool AddItem(int i,int n){if(!HasBagSpace(i,n))return false;SetCount(i,ItemCount(i)+n);SyncBag();return true;}
  static string NodeKey(Vector3 p)=>Mathf.RoundToInt(p.x*100)+":"+Mathf.RoundToInt(p.z*100);
  void InitRootsArt(){
   // Figma exports retain a shared 64x64 canvas. Trim alpha for true visual centering.
   foreach(var entry in RootsArt.Png){
    var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
    if(t.LoadImage(Convert.FromBase64String(entry.Value),false)){t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;gatherIcons[entry.Key]=t;owned.Add(t);}else Destroy(t);
   }
   foreach(var entry in WildlifeArt.Png){var t=new Texture2D(2,2,TextureFormat.RGBA32,false);if(t.LoadImage(Convert.FromBase64String(entry.Value),false)){t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;gatherIcons[entry.Key]=t;owned.Add(t);}else Destroy(t);}
   // Existing imported icons were previously non-readable; decode once for alpha bounds.
   foreach(var entry in GatheringArt.Png){
    var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
    if(t.LoadImage(Convert.FromBase64String(entry.Value),false)){t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;gatherIcons[entry.Key]=t;owned.Add(t);}else Destroy(t);
   }
   foreach(var entry in gatherIcons){
    var t=entry.Value;var px=t.GetPixels32();int left=t.width,bottom=t.height,right=-1,top=-1;
    for(int y=0;y<t.height;y++)for(int x=0;x<t.width;x++)if(px[y*t.width+x].a>18){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
    if(right>=left)iconUV[entry.Key]=new Rect((float)left/t.width,(float)bottom/t.height,(float)(right-left+1)/t.width,(float)(top-bottom+1)/t.height);
   }
   for(int i=0;i<3;i++){
    var t=Pivot("Equipped "+recipeIcons[i],rightArm,new Vector3(0,-.32f,.055f));rootToolModels[i]=t;
    if(i==1){
     GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,-.06f,.16f),new Vector3(.27f,.18f,.27f),Quaternion.identity,"91afb2");
     GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,-.01f,.34f),new Vector3(.085f,.20f,.085f),Quaternion.Euler(75,0,0),"91afb2");
    }else{
     GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,0,.19f),new Vector3(.052f,.28f,.052f),Quaternion.Euler(90,0,0),"a36e44");
     GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,i==0?-.07f:0,.44f),i==0?new Vector3(.27f,.11f,.09f):new Vector3(.22f,.065f,.25f),Quaternion.identity,"b8c4bb");
    }
   }RefreshRootTools();
  }
  void RefreshRootTools(){for(int i=0;i<3;i++)if(rootToolModels[i]!=null)rootToolModels[i].gameObject.SetActive((int)gatherTool==i+3);}
  Vector2Int TargetCell(){Vector3 p=player.position+player.forward*1.15f;return new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));}
  Vector3 CellPoint(Vector2Int c)=>new Vector3(c.x,Ground(c.x,c.y),c.y);
  bool SoilValid(Vector2Int c){Vector3 p=CellPoint(c);if(Bank(p.x,p.z)<3.3f||PathDistance(p.x,p.z)<2f||!Walkable(p))return false;
   foreach(var b in blockers)if(p.x>=b.min.x-.6f&&p.x<=b.max.x+.6f&&p.z>=b.min.z-.6f&&p.z<=b.max.z+.6f)return false;return true;}
  void RenderPlot(FarmPlot f){
   if(f.visual!=null)Destroy(f.visual.gameObject);
   var p=CellPoint(new Vector2Int(f.x,f.z));f.visual=Pivot("Farm plot",landscape,p);
   GatherPrimitive(PrimitiveType.Cube,f.visual,new Vector3(0,.035f,0),new Vector3(.87f,.07f,.87f),Quaternion.identity,f.wet?"624732":"99704b");
   if(f.crop<0)return;
   float scale=.10f+.08f*(f.growth+f.growthFraction);
   for(int i=0;i<3;i++){float x=(i-1)*.19f;
    GatherPrimitive(PrimitiveType.Capsule,f.visual,new Vector3(x,.10f+scale*.5f,0),new Vector3(scale,scale,scale),Quaternion.Euler(0,0,(i-1)*24),i==1?"659a48":"80ab4e");
   }
   if(f.growth>=CropDays(f.crop)){
    string color=f.crop==0?"dc893c":f.crop==1?"e3bd65":f.crop==2?"bda06c":"c75443";
    GatherPrimitive(PrimitiveType.Sphere,f.visual,new Vector3(0,.14f,0),new Vector3(.28f,.23f,.28f),Quaternion.identity,color);
   }
  }
  int CropDays(int c)=>c==0?2:c==1?2:c==2?3:4;
  bool RootsAction(){
   var cell=TargetCell();farm.TryGetValue(cell,out var plot);
   if(pendingBench){
    if(ItemCount(11)<1){pendingBench=false;return true;}
    if(plot!=null||!SoilValid(cell)){NotifyGather("Local ocupado");return true;}
    SetCount(11,ItemCount(11)-1);PlaceBench(CellPoint(cell));pendingBench=false;gatherCooldown=.35f;SaveRoots();return true;
   }
   if(gatherTool==GatherTool.Hoe){
    if(plot!=null){NotifyGather("Solo já preparado");return true;}
    if(!SoilValid(cell)){NotifyGather("Escolha uma área de grama livre");return true;}
    plot=new FarmPlot{x=cell.x,z=cell.y,wet=Rainy};farm.Add(cell,plot);RenderPlot(plot);NotifyGather("Solo preparado");}
   else if(gatherTool==GatherTool.Water){
    if(plot==null||plot.crop<0){NotifyGather("Aproxime-se de uma plantação");return true;}plot.wet=true;RenderPlot(plot);NotifyGather("Plantação regada");}
   else if(gatherTool==GatherTool.Shovel){
    if(plot==null){NotifyGather("Aproxime-se de um canteiro");return true;}
    if(plot.crop>=0&&!AddItem(3+plot.crop,1)){NotifyGather("Mochila cheia");return true;}
    Destroy(plot.visual.gameObject);farm.Remove(cell);NotifyGather("Grama restaurada");}
   else if(gatherTool==GatherTool.Hand&&plot!=null){
    if(plot.crop<0){
     if(ItemCount(3+selectedSeed)<=0){NotifyGather("Selecione e fabrique sementes");return true;}
     SetCount(3+selectedSeed,ItemCount(3+selectedSeed)-1);plot.crop=selectedSeed;plot.growth=0;plot.growthFraction=0;plot.wet=Rainy;RenderPlot(plot);NotifyGather("Semente plantada");
    }else if(plot.growth>=CropDays(plot.crop)){
     if(!AddItem(7+plot.crop,1)){NotifyGather("Mochila cheia");return true;}
     AddItem(3+plot.crop,1);if(plot.crop==3)plot.growth=2;else{plot.crop=-1;plot.growth=0;}plot.growthFraction=0;plot.wet=Rainy;RenderPlot(plot);NotifyGather("Colheita realizada");
    }else{NotifyGather("Ainda crescendo");return true;}
   }else return false;
   gatherCooldown=.38f;swingClock=.32f;SaveRoots();return true;
  }
  void PlaceBench(Vector3 p){benchPoints.Add(p);var t=Pivot("Crafting workbench",landscape,p);
   GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,.7f,0),new Vector3(1.05f,.15f,.6f),Quaternion.identity,"a67a4a");
   for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)GatherPrimitive(PrimitiveType.Cube,t,new Vector3(x*.4f,.31f,z*.20f),new Vector3(.12f,.62f,.12f),Quaternion.identity,"81593a");
   blockers.Add(new Bounds(p+Vector3.up*.35f,new Vector3(1.05f,.7f,.6f)));
  }
  void CraftRecipe(int r){
   if(r>=8&&wildTools[r-8]){NotifyGather("Já fabricada");return;}
   if(r<3&&rootTools[r]){NotifyGather("Já fabricada");return;}
   for(int i=0;i<3;i++)if(ItemCount(i)<costs[r,i]){NotifyGather("Recursos insuficientes");return;}
   for(int i=0;i<3;i++)SetCount(i,ItemCount(i)-costs[r,i]);
   if((r>=8||r<3)&&!HasBagSpace(ToolBase+(r>=8?r-2:r+3),1)){for(int i=0;i<3;i++)SetCount(i,ItemCount(i)+costs[r,i]);SyncBag();NotifyGather("Mochila cheia");return;}
   if(r>=8)wildTools[r-8]=true;
   else if(r<3)rootTools[r]=true;
   else if(!AddItem(r==3?11:3+r-4,r==3?1:3)){
    for(int i=0;i<3;i++)SetCount(i,ItemCount(i)+costs[r,i]);NotifyGather("Mochila cheia");return;
   }
   if(r>=4&&r<8)selectedSeed=r-4;NotifyGather("Fabricado: "+recipes[r]);SaveRoots();
  }
  void UpdateRoots(float dt){if(!rootsReady)return;dayClock+=dt;saveClock+=dt;
   if(dayClock>=DaySeconds){
    bool wasRainy=Rainy;dayClock-=DaySeconds;day++;
    var next=WeatherForDay(day);bool nextRain=next==WeatherKind.Rain||next==WeatherKind.Storm;
    foreach(var f in farm.Values){
     if(f.crop>=0&&(f.wet||wasRainy)){
      float progress=Mathf.Min(CropDays(f.crop),f.growth+f.growthFraction+(wasRainy?1.5f:1f));
      f.growth=Mathf.FloorToInt(progress);f.growthFraction=progress-f.growth;
     }
     f.wet=nextRain;RenderPlot(f);
    }
    SaveRoots();
   }
   if(saveClock>=12){saveClock=0;SaveRoots();}
  }
  void SaveRoots(){if(!rootsReady||player==null)return;
   var plots=new List<FarmPlot>(farm.Values);var drops=new List<DropState>();foreach(var d in gatherDrops)if(d.root!=null)drops.Add(new DropState{kind=d.kind,position=d.point});
   var damaged=new List<NodeState>();foreach(var n in gatherNodes)if(n.root!=null&&n.hp>0&&n.hp<3)damaged.Add(new NodeState{key=NodeKey(n.root.position),hp=n.hp});
   SyncBag();var s=new RootsSave{bagIds=bagIds,bagAmounts=bagAmounts,quick=activeQuick,resources=gathered,items=extraItems,tools=rootTools,wildTools=wildTools,discoveries=discoveries,position=player.position,day=day,clock=dayClock,seed=selectedSeed,weatherSeed=weatherSeed,plots=plots.ToArray(),removed=new List<string>(removedNodes).ToArray(),benches=benchPoints.ToArray(),drops=drops.ToArray(),damaged=damaged.ToArray()};
   PlayerPrefs.SetString(RootsSaveKey,JsonUtility.ToJson(s));PlayerPrefs.Save();
  }
  void LoadRoots(){try{
   if(!PlayerPrefs.HasKey(RootsSaveKey))return;
   var s=JsonUtility.FromJson<RootsSave>(PlayerPrefs.GetString(RootsSaveKey));if(s==null)return;
   if(s.resources!=null)Array.Copy(s.resources,gathered,Math.Min(s.resources.Length,gathered.Length));
   if(s.items!=null)Array.Copy(s.items,extraItems,Math.Min(s.items.Length,extraItems.Length));
   if(s.tools!=null)Array.Copy(s.tools,rootTools,Math.Min(s.tools.Length,rootTools.Length));
   if(s.wildTools!=null)Array.Copy(s.wildTools,wildTools,Math.Min(s.wildTools.Length,wildTools.Length));
   if(s.discoveries!=null)Array.Copy(s.discoveries,discoveries,Math.Min(s.discoveries.Length,discoveries.Length));
   weatherSeed=s.weatherSeed;day=Mathf.Max(1,s.day);dayClock=Mathf.Clamp(s.clock,0,DaySeconds);selectedSeed=Mathf.Clamp(s.seed,0,3);
   if(s.removed!=null)foreach(var key in s.removed)removedNodes.Add(key);
   var damaged=new Dictionary<string,int>();if(s.damaged!=null)foreach(var n in s.damaged)damaged[n.key]=n.hp;
   for(int i=gatherNodes.Count-1;i>=0;i--){var n=gatherNodes[i];string key=NodeKey(n.root.position);if(removedNodes.Contains(key)){blockers.Remove(n.obstacle);Destroy(n.root.gameObject);gatherNodes.RemoveAt(i);}else if(damaged.TryGetValue(key,out int hp))n.hp=Mathf.Clamp(hp,1,3);}
   if(s.drops!=null){foreach(var d in gatherDrops)Destroy(d.root.gameObject);gatherDrops.Clear();foreach(var d in s.drops)if(d.kind>=0&&d.kind<3)SpawnGatherDrop(d.kind,d.position);}
   if(s.plots!=null)foreach(var f in s.plots){farm[new Vector2Int(f.x,f.z)]=f;RenderPlot(f);}
   if(s.benches!=null)foreach(var p in s.benches)PlaceBench(p);
   RestoreBag(s.bagIds,s.bagAmounts,s.quick);
   if(Walkable(s.position)){var p=s.position;p.y=Ground(p.x,p.z)+.025f;player.position=p;}
  }catch(Exception ex){Debug.LogWarning("Could not load Roots save: "+ex.Message);}finally{rootsReady=true;}}
  Vector2 CraftCenter()=>GatherBagCenter()+new Vector2(-96*UiScale,0);
  Rect RootsPanel(){var s=Screen.safeArea;float k=UiScale;float w=Mathf.Min(580,s.width/k-32);return new Rect(s.center.x/k-w/2,(Screen.height-s.yMax)/k+115,w,420);}
  Rect InvCell(Rect p,int i){float w=(p.width-42)/6;return new Rect(p.x+18+(i%6)*w,p.y+75+(i/6)*70,w-6,64);}
  Rect RecipeCell(Rect p,int i){float w=(p.width-48)/2;return new Rect(p.x+18+(i%2)*(w+12),p.y+52+(i/2)*62,w,56);}
  List<int> InventorySlots(){var list=new List<int>();for(int i=0;i<itemNames.Length;i++)for(int count=ItemCount(i);count>0;count-=99)list.Add(i);return list;}
  Rect BenchButton(Rect p)=>new Rect(p.x+18,p.yMax-53,p.width-36,40);
  bool RootsPointer(Vector2 screen){
   var p=GatherGuiPoint(screen);var panel=RootsPanel();
   if(Vector2.Distance(screen,CraftCenter())<43*UiScale){craftOpen=!craftOpen;inventoryOpen=false;CancelFishing();return true;}
   if(!inventoryOpen&&!craftOpen)return false;
   if(Vector2.Distance(screen,GatherBagCenter())<43*UiScale){inventoryOpen=!inventoryOpen;craftOpen=false;return true;}
   if(!panel.Contains(p)||new Rect(panel.xMax-55,panel.y+8,42,42).Contains(p)){inventoryOpen=false;craftOpen=false;return true;}
   if(craftOpen){for(int i=0;i<10;i++)if(RecipeCell(panel,i).Contains(p)){CraftRecipe(i);return true;}
    if(BenchButton(panel).Contains(p)&&ItemCount(11)>0){pendingBench=true;craftOpen=false;SelectGatherTool(0);activeQuick=-1;NotifyGather("Escolha um local e use Posicionar");}
   }else{var list=InventorySlots();for(int i=0;i<Mathf.Min(24,list.Count);i++)if(InvCell(panel,i).Contains(p)){inventorySelected=list[i];if(inventorySelected>=3&&inventorySelected<=6)selectedSeed=inventorySelected-3;return true;}}
   return true;
  }
  void FillRect(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
  void RootsHUD(){
   var safe=Screen.safeArea;float k=UiScale,top=(Screen.height-safe.yMax)/k;
   GUI.Label(new Rect(safe.center.x/k-160,top+95,320,25),"Dia "+day+"  •  "+itemNames[3+selectedSeed],uiRun);
   if(inventoryOpen){BagHUD();return;}
   if(!craftOpen)return;
   var p=RootsPanel();FillRect(p,C("203b30"));GUI.Label(new Rect(p.x+12,p.y+8,p.width-24,38),craftOpen?"CRAFTING":"MOCHILA • "+SlotsUsed()+"/24",uiRun);
   GatherIcon("close",new Vector2(p.xMax-34,p.y+29),28);
   if(craftOpen){
    for(int i=0;i<10;i++){var r=RecipeCell(p,i);FillRect(r,C("395747"));GatherIcon(recipeIcons[i],new Vector2(r.x+29,r.center.y),34);
     GUI.Label(new Rect(r.x+53,r.y+3,r.width-55,27),recipes[i],uiLabel);
     GUI.Label(new Rect(r.x+53,r.y+29,r.width-55,26),(i<3&&rootTools[i]||i>=8&&wildTools[i-8])?"Fabricada":costs[i,0]+" T / "+costs[i,1]+" G / "+costs[i,2]+" P",uiLabel);}
    FillRect(BenchButton(p),C("395747"));GUI.Label(BenchButton(p),"Posicionar bancada ("+ItemCount(11)+")",uiRun);
   }else{
    var slots=InventorySlots();var displayed=new int[itemNames.Length];
    for(int i=0;i<24;i++){var r=InvCell(p,i);FillRect(r,C("395747"));if(i>=slots.Count)continue;int item=slots[i];int n=Mathf.Min(99,ItemCount(item)-displayed[item]);displayed[item]+=n;
     GatherIcon(itemIcons[item],r.center,36);GUI.Label(new Rect(r.xMax-28,r.yMax-22,26,20),n.ToString(),uiRun);}
    GUI.Label(new Rect(p.x+10,p.yMax-50,p.width-20,32),inventorySelected>=0?itemNames[inventorySelected]+" × "+ItemCount(inventorySelected):"Toque em um item • sementes são selecionáveis",uiRun);
   }
  }
 }
}
