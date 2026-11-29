using System;
using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Stack ids: existing resources 0-2, seeds 3-6, harvested produce 7-10, bench 11.
  readonly string[] itemNames={"Troncos","Galhos","Pedras","Semente de cenoura","Semente de trigo","Semente de batata","Semente de tomate","Cenoura","Trigo","Batata","Tomate","Bancada","Lambari","Carpa","Perca","Truta","Sardinha","Atum","Borboleta amarela","Borboleta azul","Libélula","Besouro","Joaninha","Libélula dourada"};
  readonly string[] itemIcons={"log","branch","stone","seed_carrot","seed_wheat","seed_potato","seed_tomato","carrot","wheat","potato","tomato","bench","fish_lambari","fish_carp","fish_perch","fish_trout","fish_sardine","fish_tuna","bug_yellow","bug_blue","bug_dragon","bug_beetle","bug_lady","bug_gold"};
  readonly string[] recipes={"Enxada","Regador","Pá","Bancada","Semente de cenoura","Semente de trigo","Semente de batata","Semente de tomate","Vara de pesca","Rede de insetos","Tábuas","Corda","Banquinho","Floreira","Cerca"};
  readonly string[] recipeIcons={"hoe","water","shovel","bench","seed_carrot","seed_wheat","seed_potato","seed_tomato","rod","net","plank","rope","stool","planter","fence"};
  readonly int[,] costs={{1,2,1,0,0},{1,1,2,0,0},{1,2,2,0,0},{4,2,2,0,0},{0,1,0,0,0},{0,1,0,0,0},{0,1,0,0,0},{0,1,0,0,0},{1,3,0,0,1},{1,2,1,0,1},{1,0,0,0,0},{0,3,0,0,0},{0,0,0,3,0},{0,0,1,2,0},{0,1,0,2,0}};
  readonly int[] ingredientIds={0,1,2,32,33};
  readonly int[] recipeCategory={1,1,1,2,0,0,0,0,1,1,0,0,3,4,5};
  readonly int[] recipeOutput={27,28,29,11,3,4,5,6,30,31,32,33,34,35,36};
  readonly int[] recipeAmount={1,1,1,1,3,3,3,3,1,1,2,1,1,1,1};
  readonly string[] craftCategories={"Materiais","Ferramentas","Utilidades","Móveis","Decoração","Construção"};
  readonly string[] craftCategoryIcons={"log","axe","bench","stool","planter","fence"};
  readonly string[] addedNames={"Tábuas","Corda","Banquinho","Floreira","Cerca"};
  readonly string[] addedIcons={"plank","rope","stool","planter","fence"};
  readonly List<PlacedCraft> placedCrafts=new List<PlacedCraft>();
  [Serializable] sealed class PlacedCraft {public int id;public Vector3 position;}
  bool craftAtBench;
  int craftCategory,craftSelected=-1,pendingCraft=-1;
  string craftFeedback="";
  bool IsStackItem(int id)=>id>=0&&(id<ToolBase||id>=32&&id<=36);
  string StackName(int id)=>id>=32?addedNames[id-32]:itemNames[id];
  string StackIcon(int id)=>id>=32?addedIcons[id-32]:itemIcons[id];
  bool AdvancedRecipe(int r)=>r<3||r==8||r==9||r>=12;
  bool BenchNearby(){if(player==null)return false;foreach(var p in benchPoints)if(GatherDistance(p,player.position)<=2.3f)return true;return false;}
  Vector2 BenchInteractCenter()=>GatherActionCenter()+new Vector2(-106*UiScale,0);
  void OpenCraft(bool atBench){craftOpen=true;craftAtBench=atBench&&BenchNearby();inventoryOpen=false;journalOpen=false;craftCategory=0;craftSelected=-1;craftFeedback="";CancelFishing();}
  bool InteractBench(){if(inventoryOpen||craftOpen||journalOpen||!BenchNearby())return false;OpenCraft(true);return true;}
  bool RecipeOwned(int r)=>r<3&&rootTools[r]||r>=8&&r<=9&&wildTools[r-8];
  bool RecipeAccessible(int r)=>!AdvancedRecipe(r)||craftAtBench&&BenchNearby();
  bool RecipeAffordable(int r){for(int i=0;i<ingredientIds.Length;i++)if(ItemCount(ingredientIds[i])<costs[r,i])return false;return true;}
  List<int> CategoryRecipes(){var list=new List<int>();for(int i=0;i<recipes.Length;i++)if(recipeCategory[i]==craftCategory)list.Add(i);return list;}

  readonly int[] extraItems=new int[26];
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
  string RootsSaveKey=>SlotKey(currentWorldSlot);
  [Serializable] sealed class FarmPlot {public int x,z,crop=-1,growth;public float growthFraction;public bool wet;[NonSerialized] public Transform visual;}
  [Serializable] sealed class DropState { public int kind; public Vector3 position; }
  [Serializable] sealed class NodeState { public string key; public int hp; }
  [Serializable] sealed class RootsSave {
   public int[] resources,items,discoveries,bagIds,bagAmounts; public int quick=-1; public bool[] tools,wildTools; public Vector3 position;public int day,seed,weatherSeed;public float clock;
   public FarmPlot[] plots;public string[] removed;public Vector3[] benches;public PlacedCraft[] placed;public DropState[] drops;public NodeState[] damaged;
  }
  int ItemCount(int i)=>i<3?gathered[i]:extraItems[i>=32?i-11:i-3];
  void SetCount(int i,int n){if(i<3)gathered[i]=n;else extraItems[i>=32?i-11:i-3]=n;}
  int SlotsUsed(){int n=0;for(int i=0;i<=36;i++)if(IsStackItem(i))n+=(ItemCount(i)+98)/99;return n;}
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
   InitItemIllustrations();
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
   if(pendingCraft>=34){
    if(ItemCount(pendingCraft)<1){pendingCraft=-1;return true;}
    if(plot!=null||!SoilValid(cell)){NotifyGather("Local ocupado");return true;}
    SetCount(pendingCraft,ItemCount(pendingCraft)-1);PlaceCraft(pendingCraft,CellPoint(cell));pendingCraft=-1;gatherCooldown=.35f;SaveRoots();return true;
   }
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
  void PlaceCraft(int id,Vector3 p){
   if(id<34||id>36)return;
   placedCrafts.Add(new PlacedCraft{id=id,position=p});
   var t=Pivot(StackName(id),landscape,p);
   if(id==34){
    GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,.48f,0),new Vector3(.7f,.12f,.62f),Quaternion.identity,"c58d56");
    for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)GatherPrimitive(PrimitiveType.Cube,t,new Vector3(x*.25f,.23f,z*.22f),new Vector3(.1f,.46f,.1f),Quaternion.identity,"875938");
   }else if(id==35){
    GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,.17f,0),new Vector3(.72f,.34f,.54f),Quaternion.identity,"b97851");
    for(int i=-1;i<=1;i++){GatherPrimitive(PrimitiveType.Capsule,t,new Vector3(i*.19f,.36f,0),new Vector3(.13f,.22f,.13f),Quaternion.identity,"66934a");GatherPrimitive(PrimitiveType.Sphere,t,new Vector3(i*.19f,.55f,0),new Vector3(.16f,.14f,.16f),Quaternion.identity,i==0?"e7b95b":"e68d83");}
   }else{
    for(int i=-1;i<=1;i+=2)GatherPrimitive(PrimitiveType.Cube,t,new Vector3(i*.38f,.43f,0),new Vector3(.13f,.86f,.15f),Quaternion.identity,"91603c");
    for(int i=0;i<2;i++)GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,.28f+i*.34f,0),new Vector3(.9f,.12f,.11f),Quaternion.identity,"c39560");
   }
   blockers.Add(new Bounds(p+Vector3.up*.35f,new Vector3(.9f,.7f,.65f)));
  }
  void CraftRecipe(int r){
   if(r<0||r>=recipes.Length||!RecipeAccessible(r)){craftFeedback="Requer bancada de trabalho";return;}
   if(RecipeOwned(r)){craftFeedback="Você já possui esta ferramenta";return;}
   if(!RecipeAffordable(r)){craftFeedback="Materiais insuficientes";return;}
   int id=recipeOutput[r],amount=recipeAmount[r];
   for(int i=0;i<ingredientIds.Length;i++)SetCount(ingredientIds[i],ItemCount(ingredientIds[i])-costs[r,i]);
   if(!HasBagSpace(id,amount)){
    for(int i=0;i<ingredientIds.Length;i++)SetCount(ingredientIds[i],ItemCount(ingredientIds[i])+costs[r,i]);
    SyncBag();craftFeedback="Mochila cheia";return;
   }
   if(r<3)rootTools[r]=true;
   else if(r==8||r==9)wildTools[r-8]=true;
   else SetCount(id,ItemCount(id)+amount);
   if(r>=4&&r<8)selectedSeed=r-4;
   SyncBag();craftFeedback="Fabricado: "+recipes[r];PlayGather(pickupClip);NotifyGather(craftFeedback);SaveRoots();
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
   SyncBag();var s=new RootsSave{bagIds=bagIds,bagAmounts=bagAmounts,quick=activeQuick,resources=gathered,items=extraItems,tools=rootTools,wildTools=wildTools,discoveries=discoveries,position=player.position,day=day,clock=dayClock,seed=selectedSeed,weatherSeed=weatherSeed,plots=plots.ToArray(),removed=new List<string>(removedNodes).ToArray(),benches=benchPoints.ToArray(),placed=placedCrafts.ToArray(),drops=drops.ToArray(),damaged=damaged.ToArray()};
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
   if(s.placed!=null)foreach(var obj in s.placed)PlaceCraft(obj.id,obj.position);
   RestoreBag(s.bagIds,s.bagAmounts,s.quick);
   if(Walkable(s.position)){var p=s.position;p.y=Ground(p.x,p.z)+.025f;player.position=p;}
  }catch(Exception ex){Debug.LogWarning("Could not load Roots save: "+ex.Message);}finally{rootsReady=true;}}
  Vector2 CraftCenter()=>GatherBagCenter()+new Vector2(-96*UiScale,0);
  Rect RootsPanel(){var s=Screen.safeArea;float k=UiScale,w=Mathf.Min(790,s.width/k-28),h=Mathf.Min(500,s.height/k-30);return new Rect(s.center.x/k-w/2,(Screen.height-s.center.y)/k-h/2,w,h);}
  Rect CraftTab(Rect p,int i){float w=(p.width-32)/6;return new Rect(p.x+16+i*w,p.y+51,w-4,60);}
  float CraftListWidth(Rect p)=>p.width*.52f;
  Rect RecipeCell(Rect p,int i){float w=(CraftListWidth(p)-25)/2,h=(p.height-180)/3;return new Rect(p.x+16+(i%2)*(w+5),p.y+125+(i/2)*h,w,h-5);}
  Rect CraftDetail(Rect p)=>new Rect(p.x+CraftListWidth(p)+15,p.y+125,p.width-CraftListWidth(p)-31,p.height-180);
  Rect CraftMake(Rect p){var d=CraftDetail(p);return new Rect(d.x+6,p.yMax-48,d.width-12,38);}
  Rect BenchButton(Rect p)=>new Rect(p.x+16,p.yMax-48,CraftListWidth(p)-10,38);
  bool RootsPointer(Vector2 screen){
   var pt=GatherGuiPoint(screen);var panel=RootsPanel();
   if(Vector2.Distance(screen,CraftCenter())<43*UiScale){if(craftOpen)craftOpen=false;else OpenCraft(false);return true;}
   if(!craftOpen)return false;
   if(!panel.Contains(pt)||new Rect(panel.xMax-55,panel.y+8,42,42).Contains(pt)){craftOpen=false;return true;}
   for(int i=0;i<craftCategories.Length;i++)if(CraftTab(panel,i).Contains(pt)){craftCategory=i;craftSelected=-1;craftFeedback="";return true;}
   var list=CategoryRecipes();
   for(int i=0;i<list.Count;i++)if(RecipeCell(panel,i).Contains(pt)){craftSelected=list[i];craftFeedback="";return true;}
   if(CraftMake(panel).Contains(pt)&&craftSelected>=0){CraftRecipe(craftSelected);return true;}
   if(BenchButton(panel).Contains(pt)&&craftSelected>=0){
    int id=recipeOutput[craftSelected];
    if((id==11||id>=34&&id<=36)&&ItemCount(id)>0){
     SelectGatherTool(0);activeQuick=-1;pendingBench=id==11;pendingCraft=id==11?-1:id;craftOpen=false;NotifyGather("Escolha um local e use Posicionar");
    }
   }
   return true;
  }
  void FillRect(Rect r,Color c){UiBox(r,c,0);}
  void RootsHUD(){
   if(!craftOpen)return;
   if(craftAtBench&&!BenchNearby()){craftAtBench=false;craftFeedback="Você se afastou da bancada";}
   var p=RootsPanel();UiScrim();UiPanel(p);
   UiLabel(new Rect(p.x+18,p.y+5,p.width-85,40),craftAtBench?"Bancada de trabalho":"Crafting pessoal",uiHeading);
   UiClose(new Vector2(p.xMax-34,p.y+27));
   for(int i=0;i<craftCategories.Length;i++){
    var t=CraftTab(p,i);bool selected=i==craftCategory;UiTile(t,selected);GatherIcon(craftCategoryIcons[i],new Vector2(t.center.x,t.y+19),29);
    UiLabel(new Rect(t.x,t.y+33,t.width,23),craftCategories[i],selected?uiDarkCenter:uiSmall);
   }
   var list=CategoryRecipes();if(craftSelected<0&&list.Count>0)craftSelected=list[0];
   for(int i=0;i<list.Count;i++){
    int id=list[i];var r=RecipeCell(p,i);bool access=RecipeAccessible(id);
    UiTile(r,id==craftSelected);GatherIcon(recipeIcons[id],new Vector2(r.center.x,r.y+r.height*.36f),Mathf.Min(43,r.height*.55f));
    UiLabel(new Rect(r.x+2,r.y+r.height*.62f,r.width-4,r.height*.35f),recipes[id],id==craftSelected?uiDarkCenter:uiSmall);
    if(!access)UiLabel(new Rect(r.x+2,r.y+2,72,16),"Bancada",id==craftSelected?uiDarkCenter:uiSmall);
   }
   var d=CraftDetail(p);UiBox(d,UiTileColor,12);
   if(craftSelected>=0){
    int r=craftSelected;
    GatherIcon(recipeIcons[r],new Vector2(d.x+40,d.y+35),52);
    UiLabel(new Rect(d.x+73,d.y+5,d.width-79,40),recipes[r],uiLabel);
    UiLabel(new Rect(d.x+73,d.y+44,d.width-79,24),AdvancedRecipe(r)?"Requer bancada":"Receita pessoal",uiSecondary);
    float y=d.y+78;
    for(int i=0;i<ingredientIds.Length;i++)if(costs[r,i]>0){
     int id=ingredientIds[i],have=ItemCount(id),need=costs[r,i];
     GatherIcon(StackIcon(id),new Vector2(d.x+23,y+12),22);
     UiLabel(new Rect(d.x+39,y,d.width-102,24),StackName(id),uiSecondary);
     var style=new UiTextStyle(uiSmall){color=have>=need?C("b8e39a"):C("f2a28e")};
     UiLabel(new Rect(d.xMax-60,y,55,24),have+"/"+need,style);y+=27;
    }
    UiLabel(new Rect(d.x+8,d.yMax-38,d.width-16,34),craftFeedback!=""?craftFeedback:RecipeOwned(r)?"Já fabricada":!RecipeAccessible(r)?"Interaja com uma bancada":!RecipeAffordable(r)?"Materiais insuficientes":"Produz "+recipeAmount[r]+" unidade(s)",uiSmall);
    bool ready=RecipeAccessible(r)&&RecipeAffordable(r)&&!RecipeOwned(r);
    var make=CraftMake(p);UiTile(make,ready);UiLabel(make,"Fabricar",ready?uiDarkCenter:uiSmall);
    int output=recipeOutput[r];if((output==11||output>=34&&output<=36)&&ItemCount(output)>0){var place=BenchButton(p);UiTile(place,true);UiLabel(place,"Posicionar ("+ItemCount(output)+")",uiDarkCenter);}
   }
  }
 }
}
