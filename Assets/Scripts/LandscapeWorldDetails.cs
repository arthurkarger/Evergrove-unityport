using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Local cosmetic pools: no changes to saves, inventory, terrain collision or fishing.
  sealed class DetailPrint { public Transform root; public float life,total; public Vector3 size; }
  readonly DetailPrint[] detailPrints=new DetailPrint[40];
  int detailPrintCursor;
  Mesh detailPrintMesh,detailUmbrellaMesh;
  Material detailSandPrint,detailSnowPrint;
  readonly List<Transform> detailMushrooms=new List<Transform>();
  readonly Dictionary<NpcActor,Transform> detailUmbrellas=new Dictionary<NpcActor,Transform>();
  readonly List<NpcActor> detailRetired=new List<NpcActor>();
  sealed class DetailBird {public Transform root,left,right;public GatherNode tree;public Transform structure;public Vector3 perch,from;public float clock,phase; }
  readonly DetailBird[] detailBirds=new DetailBird[4];
  float detailScan,detailMushroomScan;
  bool detailUmbrellasPending;
  int nextDetailMaintenance,pendingBirdPerches;
  const double CosmeticFrameBudgetMs=.8;
  int activeMushrooms;
  int detailMushroomDay=-1;
  bool detailMushroomWet;
  Vector3 detailMushroomCenter;
  bool detailReady;
  sealed class DetailFruit {public MeshFilter filter;public Mesh[] stages;public MeshRenderer renderer;public int[] slots;public Mesh[][] lodStages;public Material[][] lodMaterials;public int[][] lodSlots;public int level;public Vector3 position;}
  sealed class FruitLodRegion {
   public Vector2Int key;
   public readonly List<DetailFruit> actors=new List<DetailFruit>();
   public int settledCount;
   public float cleanupAt;
  }
  readonly Dictionary<Vector2Int,FruitLodRegion> fruitRegionIndex=new Dictionary<Vector2Int,FruitLodRegion>();
  readonly List<FruitLodRegion> fruitRegions=new List<FruitLodRegion>();
  static bool FruitSettled(DetailFruit f)=>f.lodStages==null||f.level==2;
  void RemoveFruitActor(FruitLodRegion region,int i){
   if(FruitSettled(region.actors[i]))region.settledCount--;
   region.actors.RemoveAt(i);
  }
  void PruneFruitRegion(FruitLodRegion region,int i){
   if(region.actors.Count!=0)return;
   fruitRegionIndex.Remove(region.key);fruitRegions.RemoveAt(i);
  }
  readonly Dictionary<Mesh,Mesh[]> detailFruitMeshes=new Dictionary<Mesh,Mesh[]>();
  int detailFruitStage=-1;

  void DetailInit(){
   if(detailReady)return;detailReady=true;
   var v=new List<Vector3>{Vector3.zero};var tri=new List<int>();
   for(int i=0;i<16;i++){float a=i*Mathf.PI/8;v.Add(new Vector3(Mathf.Cos(a)*.5f,0,Mathf.Sin(a)*.5f));}
   for(int i=0;i<16;i++){tri.Add(0);tri.Add((i+1)%16+1);tri.Add(i+1);}
   detailPrintMesh=Quad("Footprint sole",v.ToArray(),tri.ToArray());
   detailSandPrint=AvatarMaterial("af8b60");detailSnowPrint=AvatarMaterial("a9c2d6");
   for(int i=0;i<detailPrints.Length;i++){
    var p=Pivot("Pooled footprint",landscape,Vector3.zero);
    p.gameObject.AddComponent<MeshFilter>().sharedMesh=detailPrintMesh;
    var r=p.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=detailSandPrint;r.shadowCastingMode=ShadowCastingMode.Off;
    p.gameObject.SetActive(false);detailPrints[i]=new DetailPrint{root=p};
   }
   for(int i=0;i<detailBirds.Length;i++){
    var root=Pivot("Perching songbird",landscape,Vector3.zero);
    string plumage=i%2==0?"927e62":"78939d";
    GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(0,.065f,0),new Vector3(.17f,.16f,.23f),Quaternion.identity,plumage);
    GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(0,.135f,.075f),new Vector3(.13f,.13f,.13f),Quaternion.identity,"b5a78e");
    GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(0,.125f,.15f),new Vector3(.045f,.04f,.07f),Quaternion.identity,"d6a055");
    GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(-.052f,.15f,.115f),Vector3.one*.025f,Quaternion.identity,"282b2c");
    GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(.052f,.15f,.115f),Vector3.one*.025f,Quaternion.identity,"282b2c");
    GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(0,.045f,-.13f),new Vector3(.06f,.045f,.20f),Quaternion.Euler(-16,0,0),plumage);
    var left=Pivot("Wing",root,new Vector3(-.07f,.08f,0));var right=Pivot("Wing",root,new Vector3(.07f,.08f,0));
    GatherPrimitive(PrimitiveType.Sphere,left,new Vector3(-.075f,0,-.015f),new Vector3(.19f,.045f,.16f),Quaternion.identity,plumage);
    GatherPrimitive(PrimitiveType.Sphere,right,new Vector3(.075f,0,-.015f),new Vector3(.19f,.045f,.16f),Quaternion.identity,plumage);
    foreach(var r in root.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.Off;
    root.gameObject.SetActive(false);detailBirds[i]=new DetailBird{root=root,left=left,right=right,phase=i*1.7f,clock=9+i*4};
   }
  }
  void DetailStep(Vector3 p){
   if(!detailReady||Bank(p.x,p.z)<.95f)return;
   bool snow=seasonSnow>.32f&&Bank(p.x,p.z)>2.1f;
   bool sand=Bank(p.x,p.z)<2.45f;
   if(!sand&&!snow)return;
   var f=detailPrints[detailPrintCursor++%detailPrints.Length];
   float x=(Ground(p.x+.10f,p.z)-Ground(p.x-.10f,p.z))/.20f,z=(Ground(p.x,p.z+.10f)-Ground(p.x,p.z-.10f))/.20f;
   var normal=new Vector3(-x,1,-z).normalized;
   f.root.position=new Vector3(p.x,Ground(p.x,p.z),p.z)+normal*.018f;
   f.root.rotation=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0,player.eulerAngles.y,0);
   f.size=new Vector3(.13f,1,.25f);f.root.localScale=f.size;
   f.root.GetComponent<MeshRenderer>().sharedMaterial=snow?detailSnowPrint:detailSandPrint;
   f.total=f.life=snow?38f:24f;f.root.gameObject.SetActive(true);
  }
  void DetailRegisterFruit(MeshRenderer renderer,Material[] original){
   var filter=renderer.GetComponent<MeshFilter>();if(filter==null||filter.sharedMesh==null)return;
   var mesh=filter.sharedMesh;var slots=new List<int>();
   for(int i=0;i<original.Length&&i<mesh.subMeshCount;i++){
    string n=original[i]!=null?original[i].name:"";
    if(n.StartsWith("FFruit_")||n.IndexOf("Apple",System.StringComparison.OrdinalIgnoreCase)>=0)slots.Add(i);
   }
   if(slots.Count==0||!mesh.isReadable)return;
   var highSlots=slots.ToArray();var stages=DetailFruitStages(mesh,highSlots);
   var f=new DetailFruit{filter=filter,renderer=renderer,stages=stages,slots=highSlots,position=renderer.transform.position};
   // Each LOD gets its own dormant/young/ripe fruit mesh; never overwrite the seasonal morph.
   var asset=GetTreeLodAsset("fruit_tree",ArtPrefab("fruit_tree"));
   if(asset!=null&&mesh==asset.high&&asset.medium.isReadable&&asset.far.isReadable){
    var high=renderer.sharedMaterials;
    if(high.Length==asset.mediumOrder.Length&&high.Length==asset.farOrder.Length){
     var ms=DetailFruitLodSlots(highSlots,asset.mediumOrder);var fs=DetailFruitLodSlots(highSlots,asset.farOrder);
     if(ms.Length==highSlots.Length&&fs.Length==highSlots.Length){
      f.lodSlots=new[]{highSlots,ms,fs};
      f.lodMaterials=new[]{high,OrderedTreeMaterials(high,asset.mediumOrder),OrderedTreeMaterials(high,asset.farOrder)};
      f.lodStages=new[]{stages,DetailFruitStages(asset.medium,ms),DetailFruitStages(asset.far,fs)};
     }
    }
   }
   var key=TreeLodCell(f.position);
   if(!fruitRegionIndex.TryGetValue(key,out var region)){
    region=new FruitLodRegion{key=key};fruitRegionIndex.Add(key,region);fruitRegions.Add(region);
   }
   region.actors.Add(f);if(FruitSettled(f))region.settledCount++;
   detailFruitStage=-1;
  }
  static int[] DetailFruitLodSlots(int[] original,int[] order){
   var slots=new List<int>();for(int i=0;i<order.Length;i++)if(System.Array.IndexOf(original,order[i])>=0)slots.Add(i);return slots.ToArray();
  }
  Mesh[] DetailFruitStages(Mesh mesh,int[] slots){
   if(!detailFruitMeshes.TryGetValue(mesh,out var stages)){
    // Reuse the imported Blender geometry; only fruit submesh vertices are scaled.
    stages=new Mesh[3];stages[2]=mesh;
    var bare=Instantiate(mesh);bare.name=mesh.name+" dormant";
    foreach(int slot in slots)bare.SetTriangles(new int[0],slot,false);
    owned.Add(bare);stages[0]=bare;
    var young=Instantiate(mesh);young.name=mesh.name+" young fruit";var vertices=mesh.vertices;
    foreach(int slot in slots){
     var indices=mesh.GetTriangles(slot);var unique=new HashSet<int>(indices);
     // Each fruit is a compact disconnected cluster. Group spatial neighbors,
     // using the original mesh dimensions so FBX import scale is immaterial.
     float distance=Mathf.Max(.00001f,mesh.bounds.size.y*.088f);
     var remaining=new HashSet<int>(unique);var queue=new Queue<int>();var group=new List<int>();
     while(remaining.Count>0){
      int seed=-1;foreach(int index in remaining){seed=index;break;}
      remaining.Remove(seed);queue.Enqueue(seed);group.Clear();
      while(queue.Count>0){
       int index=queue.Dequeue();group.Add(index);var near=new List<int>();
       foreach(int other in remaining)if((vertices[other]-vertices[index]).sqrMagnitude<distance*distance)near.Add(other);
       foreach(int other in near){remaining.Remove(other);queue.Enqueue(other);}
      }
      Vector3 center=Vector3.zero;foreach(int index in group)center+=vertices[index];center/=group.Count;
      foreach(int index in group)vertices[index]=center+(vertices[index]-center)*.48f;
     }
    }
    young.vertices=vertices;young.RecalculateBounds();owned.Add(young);stages[1]=young;detailFruitMeshes[mesh]=stages;
   }
   return stages;
  }
  MaterialPropertyBlock detailFruitBlock;
  void ApplyDetailFruit(DetailFruit f,int stage,bool swapMaterials){
   if(detailFruitBlock==null)detailFruitBlock=new MaterialPropertyBlock();
   var slots=f.lodSlots==null?f.slots:f.lodSlots[f.level];
   if(swapMaterials&&f.lodMaterials!=null){
    // Clear old material-index overrides before reordering the FBX submeshes.
    for(int j=0;j<f.lodMaterials[f.level].Length;j++)f.renderer.SetPropertyBlock(null,j);
    f.renderer.sharedMaterials=f.lodMaterials[f.level];
   }
   f.filter.sharedMesh=f.lodStages==null?f.stages[stage]:f.lodStages[f.level][stage];
   foreach(int slot in slots){detailFruitBlock.Clear();if(stage==1){detailFruitBlock.SetColor("_BaseColor",C("a7b64e"));f.renderer.SetPropertyBlock(detailFruitBlock,slot);}else f.renderer.SetPropertyBlock(null,slot);}
  }
  void UpdateFruitLods(Vector3 center,int batch,int batches){
   if(detailFruitStage<0)return;
   float near=titleQuality==3?9f:6.5f,far=titleQuality==3?17f:13f;
   float guard=(far+1)*(far+1),now=Time.unscaledTime;
   for(int r=fruitRegions.Count-1;r>=0;r--){
    var region=fruitRegions[r];var actors=region.actors;
    if(region.settledCount==actors.Count&&TreeRegionDistanceSquared(region.key,center)>guard){
     if(now>=region.cleanupAt){
      for(int j=actors.Count-1;j>=0;j--)if(actors[j].filter==null||actors[j].renderer==null)RemoveFruitActor(region,j);
      region.cleanupAt=now+1.8f+Mathf.Abs((region.key.x*17+region.key.y*31)%13)*.07f;
     }
     PruneFruitRegion(region,r);continue;
    }
    for(int i=actors.Count-1-batch;i>=0;i-=batches){
    var f=actors[i];if(f.filter==null||f.renderer==null){RemoveFruitActor(region,i);continue;}
    if(f.lodStages==null)continue;
    var delta=f.position-center;delta.y=0;float d=delta.sqrMagnitude;
    int level=f.level;
    if(level==0){if(d>(near+1)*(near+1))level=d>(far+1)*(far+1)?2:1;}
    else if(level==1){if(d<(near-1)*(near-1))level=0;else if(d>(far+1)*(far+1))level=2;}
    else if(d<(far-1)*(far-1))level=d<(near-1)*(near-1)?0:1;
    if(level==f.level)continue;
    if(FruitSettled(f))region.settledCount--;
    f.level=level;if(FruitSettled(f))region.settledCount++;
    ApplyDetailFruit(f,detailFruitStage,true);
    }
    PruneFruitRegion(region,r);
   }
  }
  void DetailUpdateFruit(){
   float fraction=Mathf.Clamp01(dayClock/DaySeconds);
   float local=((Mathf.Max(1,day)-1)+fraction)%SeasonDays;
   int season=SeasonIndex(day);
   int stage=season==3?0:season==0?(local<8?0:1):season==1?(local<8?1:2):local<23?2:0;
   if(stage==detailFruitStage)return;detailFruitStage=stage;
   for(int r=fruitRegions.Count-1;r>=0;r--){
    var region=fruitRegions[r];var actors=region.actors;
    for(int i=actors.Count-1;i>=0;i--){
     var f=actors[i];if(f.filter==null||f.renderer==null){RemoveFruitActor(region,i);continue;}
     ApplyDetailFruit(f,stage,false);
    }
    PruneFruitRegion(region,r);
   }
  }
  void DetailRefreshMushrooms(){
   bool previousRain=day>1&&(WeatherForDay(day-1)==WeatherKind.Rain||WeatherForDay(day-1)==WeatherKind.Storm);
   bool wet=seasonSnow<.18f&&(weatherWetness>.35f||previousRain);
   if(!wet){while(activeMushrooms>0)detailMushrooms[--activeMushrooms].gameObject.SetActive(false);detailMushroomWet=false;return;}
   if(detailMushroomWet&&detailMushroomDay==day&&GatherDistance(detailMushroomCenter,player.position)<12f)return;
   detailMushroomWet=true;detailMushroomDay=day;detailMushroomCenter=player.position;
   int count=0;
   var rng=new System.Random(unchecked(worldMap*131+day*71+Mathf.RoundToInt(player.position.x/12)*17+Mathf.RoundToInt(player.position.z/12)*37));
   foreach(var n in LocalGatherNodes(player.position,23)){
    if(count>=18)break;
    if(!n.tree||n.root==null||n.hp<=0||GatherDistance(n.root.position,player.position)>23f||rng.NextDouble()>.6)continue;
    float angle=(float)rng.NextDouble()*Mathf.PI*2;
    var p=n.root.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(1.0f+(float)rng.NextDouble()*.7f);
    if(!Walkable(p)||Bank(p.x,p.z)<2.7f||!ResidentPlotClear(p))continue;
    p.y=Ground(p.x,p.z)+.012f;
    if(count==detailMushrooms.Count){
     var fresh=Pivot("Rain mushrooms",landscape,p);
     if(!FarmModel("event_mushroom",fresh)){Destroy(fresh.gameObject);continue;}
     foreach(var r in fresh.GetComponentsInChildren<MeshRenderer>()){
      var ms=r.sharedMaterials;for(int j=0;j<ms.Length;j++)ms[j]=AvatarMaterial(j%2==0?"b67e50":"e4d1a3");r.sharedMaterials=ms;
     }
     detailMushrooms.Add(fresh);
    }
    var root=detailMushrooms[count++];root.position=p;root.gameObject.SetActive(true);
    root.localScale=Vector3.one*(.42f+(float)rng.NextDouble()*.28f);
    root.rotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
   }
   for(int i=count;i<activeMushrooms;i++)detailMushrooms[i].gameObject.SetActive(false);
   activeMushrooms=count;
  }
  Transform DetailMakeUmbrella(NpcActor a){
   var root=Pivot("Rain umbrella",a.root,new Vector3(.25f,0,.04f));
   if(detailUmbrellaMesh==null){
    var v=new List<Vector3>{new Vector3(0,.32f,0)};var tris=new List<int>();
    for(int ring=1;ring<=2;ring++)for(int i=0;i<16;i++){
     float angle=i*Mathf.PI/8,radius=ring==1?.35f:.67f;
     v.Add(new Vector3(Mathf.Cos(angle)*radius,ring==1?.24f:0,Mathf.Sin(angle)*radius));
    }
    for(int i=0;i<16;i++){int next=(i+1)%16;tris.AddRange(new[]{0,next+1,i+1,i+1,next+1,i+17,next+1,next+17,i+17});}
    detailUmbrellaMesh=Quad("Umbrella canopy",v.ToArray(),tris.ToArray());
   }
   var canopy=Pivot("Canopy",root,new Vector3(0,1.72f,0));
   canopy.gameObject.AddComponent<MeshFilter>().sharedMesh=detailUmbrellaMesh;
   var r=canopy.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=AvatarMaterial(a.data.id==FisherId?"527eaa":a.data.id==GardenerId?"cf9b58":"b76d61");
   GatherPrimitive(PrimitiveType.Cylinder,root,new Vector3(0,1.18f,0),new Vector3(.035f,.59f,.035f),Quaternion.identity,"684e3c");
   return root;
  }
  void DetailUpdateUmbrellas(){
   detailRetired.Clear();
   foreach(var pair in detailUmbrellas)if(pair.Key.root==null)detailRetired.Add(pair.Key);
   foreach(var a in detailRetired)detailUmbrellas.Remove(a);
   foreach(var a in npcActors.Values){
    if(a.root==null)continue;
    bool open=ResidentOutdoor(a)&&weatherRain>.23f&&seasonSnow<.25f&&!Stormy&&GatherDistance(a.root.position,player.position)<30f&&a.activity!="fish"&&a.activity!="garden";
    if(!detailUmbrellas.TryGetValue(a,out var umbrella)){if(!open)continue;umbrella=DetailMakeUmbrella(a);detailUmbrellas[a]=umbrella;}
    if(umbrella==null)continue;
    if(umbrella.gameObject.activeSelf!=open)umbrella.gameObject.SetActive(open);
    if(open)umbrella.localRotation=Quaternion.Euler(4,0,Mathf.Sin(Time.time*2+a.root.position.x)*4);
   }
  }
  void DetailChoosePerch(DetailBird b,int index){
   if(BuildingPerch(b,index))return;
   GatherNode best=null;float score=float.MaxValue;
   foreach(var n in LocalGatherNodes(player.position,24)){
    if(!n.tree||n.root==null||n.hp<=0||n==b.tree)continue;
    float d=GatherDistance(player.position,n.root.position);
    if(d<5||d>24)continue;
    bool used=false;foreach(var other in detailBirds)if(other!=null&&other!=b&&other.tree==n){used=true;break;}if(used)continue;
    float s=Mathf.Abs(d-(9+index*3))+Mathf.Abs(Mathf.Sin(n.root.position.x*1.7f+n.root.position.z))*3;
    if(s<score){score=s;best=n;}
   }
   if(best==null)return;
   Bounds bounds=new Bounds(best.root.position,Vector3.zero);foreach(var r in best.root.GetComponentsInChildren<MeshRenderer>())bounds.Encapsulate(r.bounds);
   b.from=b.root.gameObject.activeSelf?b.root.position:bounds.center+Vector3.up*1.7f+Vector3.right*2;
   b.structure=null;b.tree=best;b.perch=new Vector3(bounds.center.x,bounds.min.y+bounds.size.y*.65f,bounds.center.z)+best.root.right*bounds.extents.x*.48f;
   b.clock=0;b.root.position=b.from;b.root.gameObject.SetActive(true);
  }
  void DetailUpdateBirds(float dt){
   bool good=weatherDaylight>.48f&&!Rainy&&weatherWind<.75f;
   for(int i=0;i<detailBirds.Length;i++){
    var b=detailBirds[i];b.clock+=dt;
    if(!good){pendingBirdPerches&=~(1<<i);if(b.root.gameObject.activeSelf)b.root.gameObject.SetActive(false);b.tree=null;b.structure=null;continue;}
    if((b.structure==null&&(b.tree==null||b.tree.root==null||b.tree.hp<=0))||GatherDistance(b.perch,VillageFocus)>29f||b.clock>13+i*2){
     if(b.structure==null&&(b.tree==null||b.tree.root==null||b.tree.hp<=0))b.root.gameObject.SetActive(false);
     if(detailScan<=0)pendingBirdPerches|=1<<i;continue;
    }
    pendingBirdPerches&=~(1<<i);
    if(!b.root.gameObject.activeSelf)continue;
    float t=Mathf.Clamp01(b.clock/2.4f);
    var next=Vector3.Lerp(b.from,b.perch,Mathf.SmoothStep(0,1,t))+Vector3.up*Mathf.Sin(t*Mathf.PI)*.8f;
    var direction=next-b.root.position;direction.y=0;
    if(direction.sqrMagnitude>.0001f)b.root.rotation=Quaternion.Slerp(b.root.rotation,Quaternion.LookRotation(direction),dt*7);
    b.root.position=next;
    float flap=t<1?Mathf.Sin(b.clock*28)*55: -24;
    b.left.localRotation=Quaternion.Euler(0,0,-flap);b.right.localRotation=Quaternion.Euler(0,0,flap);
   }
  }
  // A shared rendezvous rather than independent random wandering.
  bool DetailVillageParty(float hour)=>day>1&&(day%7==0||(day-1)%SeasonDays==0)&&hour>=16&&hour<19&&!Rainy&&npcActors.Count>=2;
  Vector3 DetailPartyCenter(){
   if(fairRoot!=null)return fairRoot.position;
   foreach(var f in villageFountains)if(f.root!=null)return f.root.position;
   NpcActor host=null;foreach(var a in npcActors.Values)if(a.root!=null&&(host==null||string.CompareOrdinal(a.data.id,host.data.id)<0))host=a;
   return host!=null?host.data.routineHome:player.position;
  }
  void DetailUpdate(float dt){
   if(player==null||titleOpen)return;
   if(!detailReady)DetailInit();
   foreach(var f in detailPrints){if(f.life<=0)continue;f.life-=dt;if(f.life<=0){f.root.gameObject.SetActive(false);continue;}
    float fade=Mathf.Clamp01(f.life/5);f.root.localScale=new Vector3(f.size.x*fade,1,f.size.z*fade);
   }
   detailScan-=dt;detailMushroomScan-=dt;
   DetailUpdateBirds(dt);
   if(detailScan<=0||detailUmbrellasPending||detailMushroomScan<=0||pendingBirdPerches!=0){using(perfCosmeticMarker.Auto())RunCosmeticFrameBudget();}
  }
  void RunCosmeticFrameBudget(){
   // At least one due task makes progress; additional work is allowed only
   // while within the time budget. A running atomic task is never interrupted.
   long start=System.Diagnostics.Stopwatch.GetTimestamp();
   int completed=0,attempted=0;
   for(int step=0;step<4;step++){
    int task=(nextDetailMaintenance+step)%4;
    bool due=task==0?detailScan<=0:task==1?detailUmbrellasPending:task==2?detailMushroomScan<=0:pendingBirdPerches!=0;
    if(!due)continue;
    attempted=task+1;
    if(task==0){detailScan=1.2f;DetailUpdateFruit();detailUmbrellasPending=true;}
    else if(task==1){detailUmbrellasPending=false;DetailUpdateUmbrellas();}
    else if(task==2){detailMushroomScan=3;DetailRefreshMushrooms();}
    else{
     for(int i=0;i<detailBirds.Length;i++)if((pendingBirdPerches&(1<<i))!=0){
      pendingBirdPerches&=~(1<<i);DetailChoosePerch(detailBirds[i],i);break;
     }
    }
    completed++;
    double elapsed=(System.Diagnostics.Stopwatch.GetTimestamp()-start)*1000.0/System.Diagnostics.Stopwatch.Frequency;
    if(completed>=2||elapsed>=CosmeticFrameBudgetMs)break;
   }
   if(attempted!=0)nextDetailMaintenance=attempted%4;
  }
 }
}
