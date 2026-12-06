using System;
using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // 0.2.0: real world resources; tool selection is independent of movement.
  enum GatherTool { Hand, Axe, Pick, Hoe, Water, Shovel, Rod, Net, IronAxe, IronPick, IronHoe }
  const int GatherNodeMaxHp=5;
  sealed class GatherNode {
   public int order;public Vector2Int region;
   public Transform root; public Bounds obstacle; public bool tree,iron,copper;public string modelId;public float modelHeight,modelAngle;public PlantedTree planted; public int hp=GatherNodeMaxHp;
   public Quaternion rotation; public float shake,fall; public Vector3 fallAxis;
  }
  sealed class GatherDrop { public Transform root; public int kind; public float age; public Vector3 point; public long sequence; }
  // Ordered spatial collection; save enumeration and exact nearest ties keep insertion order.
  sealed class GatherDropIndex : System.Collections.Generic.IEnumerable<GatherDrop> {
   const float CellSize=4f;
   readonly List<GatherDrop> all=new List<GatherDrop>();
   readonly Dictionary<Vector2Int,List<GatherDrop>> cells=new Dictionary<Vector2Int,List<GatherDrop>>();
   long nextSequence;
   static int Cell(float v)=>Mathf.FloorToInt(v/CellSize);
   static Vector2Int Key(Vector3 p)=>new Vector2Int(Cell(p.x),Cell(p.z));
   public int Count=>all.Count;
   public GatherDrop this[int i]=>all[i];
   public void Add(GatherDrop d){
    d.sequence=nextSequence++;all.Add(d);
    var key=Key(d.point);if(!cells.TryGetValue(key,out var bucket))cells.Add(key,bucket=new List<GatherDrop>());
    bucket.Add(d);
   }
   public void Clear(){all.Clear();cells.Clear();nextSequence=0;}
   void Unindex(GatherDrop d){
    var key=Key(d.point);if(!cells.TryGetValue(key,out var bucket))return;
    bucket.Remove(d);if(bucket.Count==0)cells.Remove(key);
   }
   public bool Remove(GatherDrop d){if(!all.Remove(d))return false;Unindex(d);return true;}
   public void RemoveAt(int index){var d=all[index];all.RemoveAt(index);Unindex(d);}
   public bool AnyWithin(Vector3 p,float radius,bool liveOnly=true){
    if(radius<=0)return false;
    if(all.Count<32){foreach(var d in all)if((!liveOnly||d.root!=null)&&GatherDistance(p,d.point)<radius)return true;return false;}
    for(int z=Cell(p.z-radius)-1;z<=Cell(p.z+radius)+1;z++)for(int x=Cell(p.x-radius)-1;x<=Cell(p.x+radius)+1;x++){
     if(!cells.TryGetValue(new Vector2Int(x,z),out var bucket))continue;
     foreach(var d in bucket)if((!liveOnly||d.root!=null)&&GatherDistance(p,d.point)<radius)return true;
    }
    return false;
   }
   public GatherDrop Nearest(Vector3 p,float radius){
    if(radius<=0)return null;
    GatherDrop best=null;float distance=radius;
    if(all.Count<32){foreach(var d in all){if(d.root==null)continue;float n=GatherDistance(d.point,p);if(n<distance){best=d;distance=n;}}return best;}
    for(int z=Cell(p.z-radius)-1;z<=Cell(p.z+radius)+1;z++)for(int x=Cell(p.x-radius)-1;x<=Cell(p.x+radius)+1;x++){
     if(!cells.TryGetValue(new Vector2Int(x,z),out var bucket))continue;
     foreach(var d in bucket){
      if(d.root==null)continue;
      float n=GatherDistance(d.point,p);
      if(n<distance||(best!=null&&n==distance&&d.sequence<best.sequence)){best=d;distance=n;}
     }
    }
    return best;
   }
   public List<GatherDrop>.Enumerator GetEnumerator()=>all.GetEnumerator();
   System.Collections.Generic.IEnumerator<GatherDrop> System.Collections.Generic.IEnumerable<GatherDrop>.GetEnumerator()=>all.GetEnumerator();
   System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()=>all.GetEnumerator();
  }
  readonly List<GatherNode> movingGatherNodes=new List<GatherNode>();
  readonly List<GatherNode> gatherNodes=new List<GatherNode>();
  readonly GatherDropIndex gatherDrops=new GatherDropIndex();
  // Cache only collected drops; active drops keep their original ordering and save format.
  readonly Dictionary<int,Stack<GatherDrop>> collectedDropPool=new Dictionary<int,Stack<GatherDrop>>();
  const int MaxCollectedDropsPerKind=3;
  void ReleaseCollectedDrop(GatherDrop drop){
   if(drop.root==null)return;
   drop.root.gameObject.SetActive(false);
   if(!collectedDropPool.TryGetValue(drop.kind,out var pool)){
    pool=new Stack<GatherDrop>(MaxCollectedDropsPerKind);collectedDropPool.Add(drop.kind,pool);
   }
   if(pool.Count>=MaxCollectedDropsPerKind){Destroy(drop.root.gameObject);return;}
   pool.Push(drop);
  }
  bool TryReuseCollectedDrop(int kind,Vector3 p,Quaternion rotation){
   if(!collectedDropPool.TryGetValue(kind,out var pool))return false;
   while(pool.Count>0){
    var d=pool.Pop();if(d.root==null)continue;
    d.root.localPosition=p;d.root.localRotation=rotation;
    d.point=p;d.age=0;d.root.gameObject.SetActive(true);gatherDrops.Add(d);return true;
   }
   return false;
  }
  readonly Dictionary<string,Texture2D> gatherIcons=new Dictionary<string,Texture2D>();
  readonly int[] gathered=new int[3];
  readonly string[] resourceNames={"Troncos","Gravetos","Pedras","Minério de ferro","Coco","Madeira nobre","Erva natural","Argila","Minério de cobre","Broto de árvore","Algodão"};
  readonly string[] resourceIcons={"log","branch","stone","iron","biome_coconut","biome_hardwood","biome_herb","biome_clay","biome_copper","tree_sapling","cotton"};
  readonly string[] toolIcons={"hand","axe","pick","hoe","water","shovel","rod","net","iron_axe","iron_pick","iron_hoe"};
  GatherTool gatherTool;
  readonly int[] toolDurability={0,25,25,25,60,40,30,40,0,0,0};
  readonly string[] toolDisplayNames={"Mão","Machado","Picareta","Enxada","Regador","Pá","Vara de pesca","Rede","Machado de ferro","Picareta de ferro","Enxada de ferro"};
  int ToolMaxDurability(int i){
   switch(i){case 1:case 2:case 3:return 25;case 5:case 7:return 40;case 4:return 60;case 6:return 30+rodTier*15;case 8:case 9:case 10:return 50;default:return 0;}
  }
  void RestoreToolDurability(int i){if(i>0&&i<toolDurability.Length)toolDurability[i]=ToolMaxDurability(i);}
  bool WearTool(int i){
   if(i<=0||i>=toolDurability.Length||!ToolUnlocked(i))return false;
   toolDurability[i]=Mathf.Max(0,toolDurability[i]-1);
   if(toolDurability[i]>0)return false;
   if(i>=3&&i<6)rootTools[i-3]=false;
   else if(i>=6&&i<=7)wildTools[i-6]=false;
   if((int)gatherTool==i){activeQuick=-1;SelectGatherTool(0);}
   SyncBag();NotifyGather(toolDisplayNames[i]+" quebrou! Fabrique outra.");return true;
  }
  void DrawToolWear(Rect r,int id){
   int i=ToolIndex(id);if(i<1||i>=toolDurability.Length)return;
   float fraction=Mathf.Clamp01((float)toolDurability[i]/ToolMaxDurability(i));
   var bar=new Rect(r.x+7,r.yMax-9,r.width-14,4);
   UiBox(bar,new Color(.10f,.16f,.13f,.88f),2);
   if(fraction>0)UiBox(new Rect(bar.x,bar.y,bar.width*fraction,bar.height),fraction>.5f?C("91ca79"):fraction>.2f?C("edc26b"):C("e57964"),2);
  }
  void ReplenishBranches(){
   int count=0;foreach(var drop in gatherDrops)if(drop.kind==1&&drop.root!=null)count++;
   if(count>=8)return;
   var rng=new System.Random(unchecked(12031+worldMap*17+day*701));
   for(int a=0;a<300&&count<8;a++){
    float angle=(float)rng.NextDouble()*Mathf.PI*2,dist=3+(float)rng.NextDouble()*12;
    Vector3 p=(HomeInside?homeReturn:player.position)+new Vector3(Mathf.Cos(angle)*dist,0,Mathf.Sin(angle)*dist);
    if(Bank(p.x,p.z)<1.6f||!Walkable(p)||farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z))))continue;
    bool close=gatherDrops.AnyWithin(p,1.2f,false);
    if(close)continue;
    SpawnGatherDrop(1,p);count++;
   }
  }
  Transform axeVisual,pickVisual;
  readonly Transform[] ironToolVisuals=new Transform[3];
  bool IronEquipped=>(int)gatherTool>=8;
  void InitIronTools(){
   for(int i=0;i<3;i++){
    var t=Pivot("Equipped iron "+i,rightArm,new Vector3(0,-.32f,.055f));ironToolVisuals[i]=t;
    if(DetailedToolModel(toolIcons[8+i],t)||FarmModel(toolIcons[8+i],t))continue;
    GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,0,.20f),new Vector3(.055f,.28f,.055f),Quaternion.Euler(90,0,0),"79543a");
    GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,0,.36f),new Vector3(.082f,.055f,.082f),Quaternion.Euler(90,0,0),"535d63");
    if(i==0)GatherPrimitive(PrimitiveType.Cube,t,new Vector3(-.08f,0,.45f),new Vector3(.27f,.13f,.095f),Quaternion.identity,"c3d2db");
    else if(i==1)for(int sign=-1;sign<=1;sign+=2)GatherPrimitive(PrimitiveType.Cube,t,new Vector3(sign*.105f,0,.45f),new Vector3(.23f,.065f,.085f),Quaternion.Euler(0,sign*22,0),"c3d2db");
    else GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,-.075f,.45f),new Vector3(.30f,.13f,.075f),Quaternion.identity,"c3d2db");
   }
  }
  float gatherCooldown,swingClock,gatherNoticeTimer; string gatherNotice="";
  bool inventoryOpen,actionQueued;
  AudioSource gatherAudio; AudioClip woodHit,rockHit,pickupClip;
  const float GatherRange=1.95f, PickupRange=1.25f;
  void RegisterGatherNode(Transform t,Bounds obstacle,bool tree,bool bakedOre=false,string modelId="tree",float modelHeight=3.4f,float modelAngle=0,bool? forcedIron=null){
   var node=new GatherNode{root=t,obstacle=obstacle,tree=tree,rotation=t.rotation,modelId=modelId,modelHeight=modelHeight,modelAngle=modelAngle};
   if(!tree){
    int index=0;foreach(var existing in gatherNodes)if(!existing.tree)index++;
    node.copper=modelId=="copper_rock";node.iron=!node.copper&&(forcedIron??(index%2==0));
    if(node.copper&&!bakedOre)for(int k=0;k<5;k++){float a=k*72*Mathf.Deg2Rad;GatherPrimitive(PrimitiveType.Sphere,t,new Vector3(Mathf.Cos(a)*.34f,.38f+(k%2)*.16f,Mathf.Sin(a)*.34f),new Vector3(.19f,.12f,.17f),Quaternion.Euler(15,k*72,18),k%2==0?"d69259":"a56340");}
    if(node.iron&&!bakedOre)for(int k=0;k<3;k++)GatherPrimitive(PrimitiveType.Sphere,t,new Vector3((k-1)*.19f,.32f+k%2*.12f,.36f),new Vector3(.22f,.18f,.17f),Quaternion.Euler(0,k*30,0),"a6aab7");
   }
   node.order=nextGatherOrder++;node.region=GatherRegion(t.position);gatherNodes.Add(node);
   if(!gatherRegions.TryGetValue(node.region,out var region))gatherRegions.Add(node.region,region=new List<GatherNode>());
   region.Add(node);
  }
  void ScatterGatherables(){
   // Mineable boulders are sparse; decorative river pebbles remain separate.
   int rockLimit=worldMap==4?18:10,branchLimit=worldMap==1?92:worldMap==3?48:66;
   if(LargeIsland){rockLimit=18;branchLimit=115;}
   float rockSpacing=worldMap==4?4.8f:6f;
   var rockRng=new System.Random(9021+worldMap*311);
   var rockPositions=new List<Vector2>();
   for(int i=0;i<900&&rockPositions.Count<rockLimit;i++){
    float x=((float)rockRng.NextDouble()*70-35)*IslandSizeScale,z=((float)rockRng.NextDouble()*52-26)*IslandSizeScale;
    var p=new Vector2(x,z);
    if(!Free(p,2.4f)||Bank(x,z)<4f||PathDistance(x,z)<2.8f||
       Vector2.Distance(p,new Vector2(-3,-1))<4f)continue;
    bool clear=true;
    foreach(var q in rockPositions)if((q-p).sqrMagnitude<rockSpacing*rockSpacing){clear=false;break;}
    if(!clear)continue;
    // Keep the entire visible rock cluster away from building footprints and obstacles.
    if(blockers.ContainsExpandedXZ(new Vector3(x,0,z),1.5f))clear=false;
    if(!clear)continue;
    if(Model("mineable_rock",p,.83f+(float)rockRng.NextDouble()*.36f,rockRng.Next(360))){
     occupied.Add(p);rockPositions.Add(p);
    }
   }
   // Branches retain their own population and initial village-area bias.
   var rng=new System.Random(9021+worldMap*311);
   int branches=0;
   for(int i=0;i<900&&branches<branchLimit;i++){
    float x=((float)rng.NextDouble()*70-35)*IslandSizeScale,z=((float)rng.NextDouble()*52-26)*IslandSizeScale;
    if(i<100){x=(float)rng.NextDouble()*22-14;z=(float)rng.NextDouble()*20-9;}
    var p=new Vector2(x,z);
    if(!Free(p,1.75f)||Vector2.Distance(p,new Vector2(-3,-1))<1.5f)continue;
    SpawnGatherDrop(1,new Vector3(x,Ground(x,z),z));occupied.Add(p);branches++;
   }
  }
  Transform GatherPrimitive(PrimitiveType type,Transform parent,Vector3 local,Vector3 size,Quaternion rot,string color){
   var g=GameObject.CreatePrimitive(type);
   g.transform.SetParent(parent,false);g.transform.localPosition=local;
   g.transform.localRotation=rot;g.transform.localScale=size;
   var collider=g.GetComponent<Collider>();if(collider!=null)collider.enabled=false;
   g.GetComponent<Renderer>().sharedMaterial=AvatarMaterial(color);return g.transform;
  }
  int DropItemId(int kind)=>kind==CottonDrop?CottonId:kind==SaplingDrop?SaplingId:kind<3?kind:kind==3?IronId:52+kind-4;
  void SpawnGatherDrop(int kind,Vector3 p){
   if(DevCityReserved(p.x,p.z)&&(!rootsReady||kind==1||kind>=4))return;
   p.y=Ground(p.x,p.z)+.035f;
   var rotation=Quaternion.Euler(0,UnityEngine.Random.Range(0,360),0);
   if(TryReuseCollectedDrop(kind,p,rotation))return;
   var root=Pivot(resourceNames[kind],landscape,p);
   root.localRotation=rotation;
   if(kind==SaplingDrop){SaplingArt(root,0);}
   else if(kind==8){
    if(!TryCopperDrop(root)&&!FarmModel(resourceIcons[kind],root)){
     GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(0,.10f,0),new Vector3(.30f,.22f,.29f),Quaternion.identity,"626c6a");
     GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(.07f,.19f,.025f),new Vector3(.16f,.12f,.15f),Quaternion.identity,"d69259");
    }
   }else if(kind>=4){if(!FarmModel(resourceIcons[kind],root)){Destroy(root.gameObject);return;}}
   else if(kind==0){
    GatherPrimitive(PrimitiveType.Cylinder,root,new Vector3(0,.105f,0),new Vector3(.22f,.27f,.22f),Quaternion.Euler(0,0,90),"94613d");
    for(int s=-1;s<=1;s+=2)GatherPrimitive(PrimitiveType.Cylinder,root,new Vector3(s*.275f,.105f,0),new Vector3(.19f,.012f,.19f),Quaternion.Euler(0,0,90),"e3bf89");
   }else if(kind==1){
    GatherPrimitive(PrimitiveType.Cylinder,root,new Vector3(0,.05f,0),new Vector3(.075f,.26f,.075f),Quaternion.Euler(0,0,90),"a57a4f");
    GatherPrimitive(PrimitiveType.Cylinder,root,new Vector3(.055f,.05f,.08f),new Vector3(.05f,.14f,.05f),Quaternion.Euler(80,0,35),"8f603e");
   }else if((kind==2||kind==3)&&TryRockDrop(root,kind==3)){
   }else if(kind==3){
    GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(0,.10f,0),new Vector3(.30f,.22f,.29f),Quaternion.identity,"656a73");
    GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(.07f,.19f,.025f),new Vector3(.15f,.12f,.13f),Quaternion.identity,"bdc4cb");
   }else{
    GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(0,.10f,0),new Vector3(.26f,.20f,.32f),Quaternion.Euler(10,0,20),"989d91");
   }
   gatherDrops.Add(new GatherDrop{root=root,kind=kind,point=p});
  }
  bool TryCopperDrop(Transform root){
   const string id="rock_copper_drop";var prefab=ArtPrefab(id);if(prefab==null)return false;
   var obj=Instantiate(prefab,root,false);obj.transform.localPosition=Vector3.zero;
   foreach(var col in obj.GetComponentsInChildren<Collider>(true))col.enabled=false;
   foreach(var rr in obj.GetComponentsInChildren<MeshRenderer>(true)){var ms=rr.sharedMaterials;for(int i=0;i<ms.Length;i++)ms[i]=ModelMaterial(id,ms[i],i);rr.sharedMaterials=ms;}
   return true;
  }
  void ScatterCopperRocks(){
   var rng=new System.Random(unchecked(8329+worldMap*137));
   // Separate population: do not displace ordinary stone or iron nodes.
   int golden=0,other=0,goldenCap=LargeIsland?7:4,otherCap=LargeIsland?3:1;
   for(int i=0;i<1800&&(golden<goldenCap||other<otherCap);i++){
    float x=((float)rng.NextDouble()*100-50)*IslandSizeScale,z=((float)rng.NextDouble()*84-42)*IslandSizeScale;
    var p=new Vector2(x,z);bool gold=BiomeAt(x,z)==Biome.Golden;
    if(gold?golden>=goldenCap:other>=otherCap)continue;
    if(rng.NextDouble()>(gold?.62:.045))continue;
    if(!Free(p,2.0f)||Bank(x,z)<3.6f||PathDistance(x,z)<2.8f||Vector2.Distance(p,new Vector2(-3,-1))<5f)continue;
    var q=new Vector3(x,Ground(x,z),z);
    if(blockers.IntersectsCircle(q,1.25f))continue;
    bool close=false;foreach(var n in gatherNodes)if(!n.tree&&GatherDistance(n.root.position,q)<4f){close=true;break;}
    if(close)continue;
    if(Model("copper_rock",p,.85f+(float)rng.NextDouble()*.34f,rng.Next(360),false)){occupied.Add(p);if(gold)golden++;else other++;}
   }
  }
  bool TryRockDrop(Transform root,bool iron){
   string id=iron?"rock_ore_drop":"rock_stone_drop";var prefab=ArtPrefab(id);if(prefab==null)return false;
   // Keep the imported FBX rotation, as for copper drops.
   var obj=Instantiate(prefab,root,false);obj.transform.localPosition=Vector3.zero;
   foreach(var col in obj.GetComponentsInChildren<Collider>(true))col.enabled=false;
   foreach(var rr in obj.GetComponentsInChildren<MeshRenderer>(true)){var ms=rr.sharedMaterials;for(int i=0;i<ms.Length;i++)ms[i]=ModelMaterial(id,ms[i],i);rr.sharedMaterials=ms;}
   return true;
  }
  void InitGathering(){
   axeVisual=Pivot("Equipped axe",rightArm,new Vector3(0,-.32f,.055f));
   if(!DetailedToolModel("axe",axeVisual)){
   GatherPrimitive(PrimitiveType.Cylinder,axeVisual,new Vector3(0,0,.18f),new Vector3(.052f,.25f,.052f),Quaternion.Euler(90,0,0),"a36e44");
   GatherPrimitive(PrimitiveType.Cube,axeVisual,new Vector3(-.05f,0,.39f),new Vector3(.23f,.12f,.09f),Quaternion.Euler(0,0,10),"b8c4bb");
   }
   pickVisual=Pivot("Equipped pickaxe",rightArm,new Vector3(0,-.32f,.055f));
   if(!DetailedToolModel("pick",pickVisual)){
   GatherPrimitive(PrimitiveType.Cylinder,pickVisual,new Vector3(0,0,.18f),new Vector3(.052f,.25f,.052f),Quaternion.Euler(90,0,0),"a36e44");
   for(int s=-1;s<=1;s+=2)GatherPrimitive(PrimitiveType.Cube,pickVisual,new Vector3(s*.075f,0,.39f),new Vector3(.18f,.075f,.075f),Quaternion.Euler(0,s*25,0),"a4b5af");
   }
   InitIronTools();SelectGatherTool(0);
   InitRootsArt(); // Loads gathering, roots and wildlife icons once, with alpha bounds.
   gatherAudio=SoundSource("Gathering effects",false,.45f);
   woodHit=GatherClip("Wood chop",160,false);rockHit=GatherClip("Rock strike",440,false);pickupClip=GatherClip("Pickup",790,true);
  }
  AudioClip GatherClip(string name,float pitch,bool bell){
   const int rate=22050;int n=rate/5;var data=new float[n];var rng=new System.Random((int)pitch);
   for(int i=0;i<n;i++){float t=(float)i/rate,env=Mathf.Min(1,t*550)*Mathf.Exp(-t*(bell?17:30));float tone=Mathf.Sin(2*Mathf.PI*pitch*t)+.35f*Mathf.Sin(2*Mathf.PI*pitch*1.8f*t);data[i]=env*(tone*.33f+(bell?0:((float)rng.NextDouble()*2-1)*.25f));}
   var c=AudioClip.Create(name,n,1,rate,false);c.SetData(data,0);owned.Add(c);return c;
  }
  void PlayGather(AudioClip clip){if(!soundMuted&&gatherAudio!=null&&clip!=null)gatherAudio.PlayOneShot(clip);}
  void SelectGatherTool(int i){
   i=Mathf.Clamp(i,0,toolDurability.Length-1);if(!ToolUnlocked(i)){NotifyGather("Fabrique a ferramenta primeiro");return;}if((int)gatherTool!=i)CancelFishing();gatherTool=(GatherTool)i;if(i==6||i==7)wildPage=true;else if(i>=4)wildPage=false;
   if(axeVisual!=null)axeVisual.gameObject.SetActive(gatherTool==GatherTool.Axe);
   if(pickVisual!=null)pickVisual.gameObject.SetActive(gatherTool==GatherTool.Pick);
   for(int j=0;j<ironToolVisuals.Length;j++)if(ironToolVisuals[j]!=null)ironToolVisuals[j].gameObject.SetActive(i==8+j);
   RefreshRootTools();RefreshWildTools();
  }
  void NotifyGather(string s){gatherNotice=s;gatherNoticeTimer=2.2f;}
  static float GatherDistance(Vector3 a,Vector3 b){return new Vector2(a.x-b.x,a.z-b.z).magnitude;}
  readonly Dictionary<Vector2Int,List<GatherNode>> gatherRegions=new Dictionary<Vector2Int,List<GatherNode>>();
  readonly List<GatherNode> gatherCandidates=new List<GatherNode>();
  int nextGatherOrder;
  static Vector2Int GatherRegion(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/12),Mathf.FloorToInt(p.z/12));
  void UnregisterGatherNode(int index){
   var node=gatherNodes[index];movingGatherNodes.Remove(node);var region=gatherRegions[node.region];region.Remove(node);
   if(region.Count==0)gatherRegions.Remove(node.region);
   gatherNodes.RemoveAt(index);
  }
  // Callers finish their synchronous scan before another query. Preserve source
  // order for seeded decorations, equal-distance targets and bird perches.
  List<GatherNode> LocalGatherNodes(Vector3 p,float radius){
   var lo=GatherRegion(p-new Vector3(radius,0,radius));var hi=GatherRegion(p+new Vector3(radius,0,radius));
   gatherCandidates.Clear();
   for(int z=lo.y;z<=hi.y;z++)for(int x=lo.x;x<=hi.x;x++)
    if(gatherRegions.TryGetValue(new Vector2Int(x,z),out var region))gatherCandidates.AddRange(region);
   gatherCandidates.Sort(CompareGatherOrder);return gatherCandidates;
  }
  static readonly Comparison<GatherNode> CompareGatherOrder=(a,b)=>a.order.CompareTo(b.order);
  GatherNode NearestGatherNode(){
   GatherNode best=null;float score=GatherRange+1;
   Vector3 origin=player.position,forward=player.forward;float rangeSquared=GatherRange*GatherRange;
   foreach(var n in LocalGatherNodes(origin,GatherRange)){
    if(n.hp<=0||n.root==null)continue;
    var delta=n.root.position-origin;delta.y=0;float distanceSquared=delta.sqrMagnitude;
    if(distanceSquared>rangeSquared)continue;
    float dist=delta.magnitude;
    if(dist>GatherRange)continue;
    float facing=Vector3.Dot(forward,delta.normalized);
    float rank=dist+(1-facing)*.55f;
    if(rank<score){score=rank;best=n;}
   }return best;
  }
  void GatherAction(){
   if(inventoryOpen||craftOpen||journalOpen||gatherCooldown>0)return;
   if(SelectedCanoe){LaunchCanoe();return;}
   if(SelectedSapling){PlantSapling();return;}
   if(gatherTool==GatherTool.Rod||gatherTool==GatherTool.Net){WildAction();return;}
   if(pendingBench||pendingCraft>=34){OpenBuild(pendingBench?11:pendingCraft);return;}
   if(gatherTool==GatherTool.IronHoe||((int)gatherTool>=3&&(int)gatherTool<=5)){RootsAction();return;}
   if(gatherTool==GatherTool.Hand&&RootsAction())return;
   var node=NearestGatherNode();
   if(node==null){NotifyGather("Aproxime-se de um recurso");return;}
   if(node.tree&&gatherTool!=GatherTool.Axe&&gatherTool!=GatherTool.IronAxe){NotifyGather("Equipe o machado");return;}
   if(!node.tree&&gatherTool!=GatherTool.Pick&&gatherTool!=GatherTool.IronPick){NotifyGather("Equipe a picareta");return;}
   var dir=node.root.position-player.position;dir.y=0;
   if(dir.sqrMagnitude>.01f)player.rotation=Quaternion.LookRotation(dir);
   swingClock=.32f;gatherCooldown=.42f;node.hp=Mathf.Max(0,node.hp-((IronEquipped?2:1)+(potatoBuff>0?1:0)));node.shake=.22f;
   if(!movingGatherNodes.Contains(node))movingGatherNodes.Add(node);
   PlayGather(node.tree?woodHit:rockHit);
   NotifyGather(node.hp>0?(node.tree?"Árvore ":node.copper?"Rocha de cobre ":node.iron?"Rocha de ferro ":"Rocha ")+(GatherNodeMaxHp-node.hp)+"/"+GatherNodeMaxHp:(node.tree?"Árvore derrubada":"Rocha quebrada"));
   int usedTool=(int)gatherTool;
   if(node.hp!=0){if(WearTool(usedTool))SaveRoots();return;}
   if(node.planted!=null)plantedTrees.Remove(node.planted);else removedNodes.Add(NodeKey(node.root.position));blockers.Remove(node.obstacle);node.fall=.52f;
   var away=dir.normalized;if(away.sqrMagnitude<.01f)away=Vector3.forward;
   node.fallAxis=Vector3.Cross(Vector3.up,away);
   int count=node.tree?3:node.iron||node.copper?5:3;
   for(int i=0;i<count;i++){
    float angle=(i*360f/count+30)*Mathf.Deg2Rad;var p=node.root.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(.72f+i*.12f);
    if(Bank(p.x,p.z)<1.2f||!Walkable(p))p=node.root.position;
    SpawnGatherDrop(node.tree?0:node.copper&&i<2?8:node.iron&&i<2?3:2,p);
   }
   if(node.tree)SpawnGatherDrop(SaplingDrop,node.root.position+away*.55f);
   WearTool(usedTool);SaveRoots();
  }
  Vector2 GatherSlotCenter(int i){var s=Screen.safeArea;return new Vector2(s.center.x+(i-2.5f)*72*UiScale,s.yMin+49*UiScale);}
  Vector2 GatherActionCenter()=>TouchCenter(2);
  Vector2 GatherBagCenter()=>TouchCenter(3);
  bool GatherPointer(Vector2 p){
   float k=UiScale;
   if(inventoryOpen)return true;
   if(craftOpen)return RootsPointer(p);
   if(WildPointer(p))return true;
   if(RootsPointer(p))return true;
   if(CavePointer(p))return true;
   if(HomeDoorPointer(p))return true;
   if(SleepPointer(p))return true;
    if(NpcPointer(p))return true;
    if(RequestBoardPointer(p))return true;
    if(GoldenRuinPointer(p))return true;
    if(EventPointer(p))return true;
   if(TouchControls&&Vector2.Distance(p,GatherBagCenter())<43*k){inventoryOpen=!inventoryOpen;CancelFishing();return true;}
   for(int i=0;i<6;i++)if(Vector2.Distance(p,GatherSlotCenter(i))<34*k){EquipQuick(i);return true;}
   if(TouchControls&&!craftOpen&&!journalOpen&&fishingState==0&&NearbyDrop()!=null&&Vector2.Distance(p,PickupCenter())<44*k){PickupNearby();return true;}
   if(TouchControls&&!craftOpen&&!journalOpen&&BenchNearby()&&Vector2.Distance(p,BenchInteractCenter())<44*k){InteractBench();return true;}
   if(TouchControls&&ToolActionVisible()&&Vector2.Distance(p,GatherActionCenter())<48*k){actionQueued=true;return true;}
   return false;
  }
  void UpdateGathering(float dt){
   gatherCooldown=Mathf.Max(0,gatherCooldown-dt);gatherNoticeTimer=Mathf.Max(0,gatherNoticeTimer-dt);
   for(int i=0;i<QuickSize;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i)))EquipQuick(i);
   if(Input.GetKeyDown(KeyCode.J))ToggleJournal();
   if(Input.GetKeyDown(KeyCode.I)||Input.GetKeyDown(KeyCode.Tab)){inventoryOpen=!inventoryOpen;craftOpen=false;journalOpen=false;CancelFishing();}
   if(Input.GetKeyDown(KeyCode.C)){if(craftOpen)craftOpen=false;else OpenCraft(false);}
   if(Input.GetKeyDown(KeyCode.Escape)){inventoryOpen=false;craftOpen=false;journalOpen=false;CancelFishing();}
   SyncBag();if(!inventoryOpen&&dragFinger!=-999)CancelBagDrag();
   if(!TouchControls){if(Input.GetMouseButtonDown(0)){if(!BagTouch(-10,Input.mousePosition,TouchPhase.Began)&&!GatherPointer(Input.mousePosition)&&!inventoryOpen&&!craftOpen&&!journalOpen)actionQueued=true;}else if(Input.GetMouseButtonUp(0))BagTouch(-10,Input.mousePosition,TouchPhase.Ended);else if(Input.GetMouseButton(0))BagTouch(-10,Input.mousePosition,TouchPhase.Moved);}
   if(Input.GetKeyDown(KeyCode.E)&&SelectedCanoe){actionQueued=true;}
   else if(Input.GetKeyDown(KeyCode.E)&&!TryEnterCave()&&!TryEnterHome()&&!PickupNearby()&&!InteractBench()&&!TryOpenSleep()&&!TryTalkToNpc()&&!OpenRequestBoard()&&!OpenGoldenRuinChest()&&!TryEventAction()||Input.GetKeyDown(KeyCode.Space))actionQueued=true;
   if(caveTransition!=0||homeTransition!=0||npcDialogue!=null||fishingShopOpen||eventShopOpen||requestBoardOpen||sleepStage!=0){actionQueued=false;return;}
   if(actionQueued){actionQueued=false;GatherAction();}
   if(swingClock>0){
    swingClock=Mathf.Max(0,swingClock-dt);
    AnimateToolSwing(Mathf.Clamp01(1-swingClock/.32f));
   }
   for(int i=movingGatherNodes.Count-1;i>=0;i--){
    var n=movingGatherNodes[i];
    if(n.root==null){movingGatherNodes.RemoveAt(i);continue;}
    if(n.hp<=0){
     n.fall=Mathf.Max(0,n.fall-dt);float t=1-n.fall/.52f;
     if(n.tree)n.root.rotation=Quaternion.AngleAxis(85*t*t,n.fallAxis)*n.rotation;
     else n.root.localScale=Vector3.one*(1-.8f*t);
     if(n.fall<=0){Destroy(n.root.gameObject);UnregisterGatherNode(gatherNodes.IndexOf(n));}
    }else if(n.shake>0){
     n.shake=Mathf.Max(0,n.shake-dt);n.root.rotation=Quaternion.AngleAxis(Mathf.Sin(n.shake*74)*5*(n.shake/.22f),Vector3.forward)*n.rotation;
     if(n.shake<=0)movingGatherNodes.RemoveAt(i);
    }
   }
  }
  Vector2 GatherGuiPoint(Vector2 p)=>new Vector2(p.x,Screen.height-p.y)/UiScale;
  void GatherIcon(string name,Vector2 p,float size){
   if(!gatherIcons.TryGetValue(name,out var t))return;
   Rect uv;if(!iconUV.TryGetValue(name,out uv))uv=new Rect(0,0,1,1);
   float ratio=uv.width*t.width/Mathf.Max(1,uv.height*t.height);
   float w=size*Mathf.Min(1,ratio),h=size*Mathf.Min(1,1/ratio);
   UiImage(new Rect(p.x-w/2,p.y-h/2,w,h),t,uv);
  }
  void GatherHUD(){
   float k=UiScale;Rect safe=Screen.safeArea;float top=(Screen.height-safe.yMax)/k;
   Vector2 center=new Vector2(safe.center.x/k,top+32);
   UiBox(new Rect(center.x-177,top+8,354,48),new Color(.13f,.23f,.19f,.86f),14);
   for(int i=0;i<4;i++){
    var p=center+new Vector2((i-1.5f)*86-17,0);
    if(i>0)UiBox(new Rect(p.x-24,p.y-13,1,26),UiTileColor,0);
    GatherIcon(resourceIcons[i],p,30);
    UiLabel(new Rect(p.x+17,p.y-14,36,28),UiNumber(ItemCount(i==3?IronId:i)),uiRun);
   }
   var first=GatherGuiPoint(GatherSlotCenter(0));
   UiBox(new Rect(first.x-38,first.y-38,436,76),new Color(.13f,.23f,.19f,.63f),15);
   for(int i=0;i<QuickSize;i++){
    var p=GatherGuiPoint(GatherSlotCenter(i));int id=bagIds[BagSize+i];bool active=i==activeQuick;
    UiTile(new Rect(p.x-32,p.y-32,64,64),active);
    if(!TouchControls)UiLabel(new Rect(p.x-30,p.y-29,18,18),UiNumber(i+1),uiSmall);
    if(id>=0){GatherIcon(BagIcon(id),p,37);if(IsStackItem(id))UiLabel(new Rect(p.x+7,p.y+10,24,18),UiNumber(bagAmounts[BagSize+i]),uiSmall);else DrawToolWear(new Rect(p.x-32,p.y-32,64,64),id);}
   }
   if(TouchControls){
   if(ToolActionVisible()){
    var action=GatherGuiPoint(GatherActionCenter());
    if(SelectedCanoe)UiControl(action,46,"canoe",45,true);
    else if(gatherTool!=GatherTool.Hand)UiControl(action,46,gatherTool==GatherTool.Rod?RodIcon(rodTier):toolIcons[(int)gatherTool],45);
    else{Circle(action,46,UiTileColor);UiLabel(new Rect(action.x-45,action.y-18,90,36),SelectedSapling?"Plantar broto":pendingBench||pendingCraft>=34?"Posicionar":"Cultivar",uiSmall);}
   }
   if(!inventoryOpen&&!craftOpen&&!journalOpen&&BenchNearby()){var b=GatherGuiPoint(BenchInteractCenter());UiControl(b,42,"bench",38,true);UiBox(new Rect(b.x-53,b.y+43,106,24),UiPanelColor,8);UiLabel(new Rect(b.x-53,b.y+43,106,24),"Usar bancada",uiSmall);}
   PickupHUD();
   UiControl(GatherGuiPoint(GatherBagCenter()),40,"bag",38,inventoryOpen);
   UiControl(GatherGuiPoint(CraftCenter()),40,"craft",38,craftOpen);
   UiControl(GatherGuiPoint(JournalCenter()),40,"journal",37,journalOpen);
   }else if(!inventoryOpen&&!craftOpen&&!journalOpen&&fishingState==0){
    string hint=NearbyDrop()!=null?"E • Pegar recurso":BenchNearby()?"E • Usar bancada":ToolActionVisible()?"Clique esquerdo / Espaço • Usar ferramenta":"";
    if(hint!=""){var r=new Rect(center.x-165,(Screen.height-safe.yMin)/k-154,330,28);UiBox(r,UiPanelColor,8);UiLabel(r,hint,uiSmall);}
   }
   if(gatherNoticeTimer>0&&!inventoryOpen&&!craftOpen&&!journalOpen){
    var notice=new Rect(center.x-220,top+63,440,33);
    UiBox(notice,new Color(.13f,.23f,.19f,.91f),12);UiLabel(notice,gatherNotice,uiRun);
   }
   if(inventoryOpen)BagHUD();
   else if(craftOpen)RootsHUD();
   else WildHUD();
  }
 }
}
