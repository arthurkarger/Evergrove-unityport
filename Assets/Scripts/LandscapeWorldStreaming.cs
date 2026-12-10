using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Runtime render payloads are disposable. The original deterministic world, collision
  // registry and persistent gameplay records remain authoritative.
  const int WorldTerrainStep=40;
  sealed class StreamTerrain {public int x,z,w,h;public Mesh coarse,detail;public GameObject go;public MeshFilter filter;}
  struct StreamGrass {public GameObject go;public Mesh mesh;}
  sealed class StreamWater {public Material mat;public float x,z,x1,z1;public int nx,nz;public GameObject go;public Mesh mesh;public Renderer renderer;public float rank;public Bounds bounds;}
  sealed class StreamModel {
   public Transform root,content,cached;public GameObject prefab;public string artId,id;
   public LinkedListNode<StreamModel> cacheNode;public float cachedAt;public List<TreeLodActor> cachedLods;
   public Vector3 position,scale;public Quaternion rotation,orientation;public bool biome,upgradedRock,palm;
  }
  readonly List<StreamTerrain> streamTerrain=new List<StreamTerrain>();
  readonly Dictionary<Vector2Int,StreamGrass> streamGrass=new Dictionary<Vector2Int,StreamGrass>();
  readonly Dictionary<Vector2Int,StreamWater> streamWater=new Dictionary<Vector2Int,StreamWater>();
  readonly List<StreamWater> streamWetActive=new List<StreamWater>();
  readonly List<StreamWater> streamWetCandidates=new List<StreamWater>();
  static readonly Comparison<StreamWater> streamWetCompare=(a,b)=>a.rank.CompareTo(b.rank);
  readonly List<StreamModel> streamModels=new List<StreamModel>();
  readonly List<Vector2Int> streamGrassRemove=new List<Vector2Int>();
  sealed class StreamTerrainJob {
   public StreamTerrain sector;public int row,columns,rows;
   public Vector3[] v,n;public Color[] c;public int[] t;
  }
  StreamTerrainJob streamTerrainJob;
  // A single main-thread builder owns the scratch geometry. Unity copies it on upload.
  readonly StreamTerrainJob terrainScratch=new StreamTerrainJob();
  Material streamTerrainMaterial,streamGrassMaterial;
  float streamNext;
  int streamModelCursor;
  bool streamForce;
  // A bounded same-anchor visual cache: no gameplay state is pooled or moved.
  readonly LinkedList<StreamModel> streamVisualCache=new LinkedList<StreamModel>();
  Transform streamCacheRoot;
  int streamCacheHits,streamCacheMisses,streamCacheEvictions;
  int WorldVisualCacheLimit=>SystemInfo.systemMemorySize<5000?16:LightweightRendering?48:96;
  const float WorldVisualCacheSeconds=20f;
  void WorldEvictCached(StreamModel a){
   if(a.cacheNode?.List!=null)streamVisualCache.Remove(a.cacheNode);
   if(a.cached!=null){Destroy(a.cached.gameObject);streamCacheEvictions++;}
   a.cached=null;a.cachedLods?.Clear();
  }
  void WorldTrimVisualCache(){
   if(streamVisualCache.First==null)return;
   int limit=WorldVisualCacheLimit;float now=Time.unscaledTime;
   while(streamVisualCache.First!=null){
    var a=streamVisualCache.First.Value;
    if(streamVisualCache.Count<=limit&&now-a.cachedAt<WorldVisualCacheSeconds)break;
    WorldEvictCached(a);
   }
  }
  bool WorldCacheable(StreamModel a){
   // Fruit stage, mined rocks and other stateful visuals keep the existing rebuild path.
   if(a.id=="fruit_tree"||a.id=="mineable_rock"||a.id=="copper_rock"||a.upgradedRock)return false;
   return a.biome||a.id=="tree"||a.id=="tree_alt"||a.id=="pine"||a.id=="wildflowers"||a.id=="shrub";
  }
  void WorldTerrainInit(){
   streamTerrainMaterial=Copy("LandscapeTerrain");streamTerrainMaterial.SetFloat("_ShowPath",ProceduralIsland||devCityActive?0:1);
   streamTerrainMaterial.SetTexture("_BankTex",shorelineMap);streamTerrainMaterial.SetFloat("_MapExtent",Extent);
   var grass=Resources.Load<Texture2D>("Original/grass");if(grass!=null)streamTerrainMaterial.SetTexture("_GrassTex",grass);
   for(int z=0;z<N;z+=WorldTerrainStep)for(int x=0;x<N;x+=WorldTerrainStep){
    var sector=new StreamTerrain{x=x,z=z,w=Mathf.Min(WorldTerrainStep,N-x),h=Mathf.Min(WorldTerrainStep,N-z)};
    sector.coarse=WorldCoarseTerrainMesh(sector);sector.go=MeshObject("Streamed terrain sector",sector.coarse,streamTerrainMaterial);
    sector.filter=sector.go.GetComponent<MeshFilter>();reliefTerrain.Add(sector.coarse);streamTerrain.Add(sector);
   }
  }
  Mesh WorldCoarseTerrainMesh(StreamTerrain s){
   // Coarse interiors keep the exact fine-grid boundary vertices: adjacent LODs
   // share identical edges, including after relief edits. No skirts or holes.
   const int step=4;float spacing=2*Extent/N;
   var v=new List<Vector3>();var normals=new List<Vector3>();var colors=new List<Color>();var tri=new List<int>();
   var lookup=new Dictionary<Vector2Int,int>();
   int Vert(int x,int z){
    var key=new Vector2Int(x,z);if(lookup.TryGetValue(key,out int idx))return idx;
    float a=-Extent+(s.x+x)*spacing,b=-Extent+(s.z+z)*spacing;
    idx=v.Count;lookup.Add(key,idx);v.Add(new Vector3(a,Ground(a,b),b));
    normals.Add(new Vector3(Ground(a-.1f,b)-Ground(a+.1f,b),.2f,Ground(a,b-.1f)-Ground(a,b+.1f)).normalized);
    colors.Add(TerrainColor(a,b));return idx;
   }
   void T(int a,int b,int c){tri.Add(a);tri.Add(b);tri.Add(c);}
   var edge=new List<int>(20);
   for(int z=0;z<s.h;z+=step)for(int x=0;x<s.w;x+=step){
    int xx=Mathf.Min(s.w,x+step),zz=Mathf.Min(s.h,z+step);
    int a=Vert(x,z),b=Vert(x,zz),c=Vert(xx,zz),d=Vert(xx,z);
    if(x>0&&z>0&&xx<s.w&&zz<s.h||xx-x<2||zz-z<2){T(a,b,d);T(d,b,c);continue;}
    edge.Clear();edge.Add(a);
    if(x==0)for(int j=z+1;j<zz;j++)edge.Add(Vert(x,j));
    edge.Add(b);if(zz==s.h)for(int i=x+1;i<xx;i++)edge.Add(Vert(i,zz));
    edge.Add(c);if(xx==s.w)for(int j=zz-1;j>z;j--)edge.Add(Vert(xx,j));
    edge.Add(d);if(z==0)for(int i=xx-1;i>x;i--)edge.Add(Vert(i,z));
    int center=Vert((x+xx)/2,(z+zz)/2);
    for(int i=0;i<edge.Count;i++)T(center,edge[i],edge[(i+1)%edge.Count]);
   }
   var m=new Mesh{name="Distant terrain"};m.SetVertices(v);m.SetNormals(normals);m.SetColors(colors);m.SetTriangles(tri,0);return m;
  }
  static float WorldDistance(Bounds b,Vector3 p){
   float dx=Mathf.Max(0,Mathf.Abs(p.x-b.center.x)-b.extents.x),dz=Mathf.Max(0,Mathf.Abs(p.z-b.center.z)-b.extents.z);return dx*dx+dz*dz;
  }
  void WorldDropTerrainDetail(StreamTerrain s){
   s.filter.sharedMesh=s.coarse;reliefTerrain.Remove(s.detail);owned.Remove(s.detail);Destroy(s.detail);s.detail=null;
  }
  static int[] WorldGridTriangles(int columns,int rows){
   var indices=new int[columns*rows*6];int k=0,stride=columns+1;
   for(int z=0;z<rows;z++)for(int x=0;x<columns;x++){
    int a=z*stride+x,b=a+stride;
    indices[k++]=a;indices[k++]=b;indices[k++]=a+1;
    indices[k++]=a+1;indices[k++]=b;indices[k++]=b+1;
   }
   return indices;
  }
  void WorldTerrainStartJob(StreamTerrain s){
   int count=(s.w+1)*(s.h+1);
   var j=terrainScratch;
   if(j.v==null||j.v.Length!=count){
    j.v=new Vector3[count];j.n=new Vector3[count];j.c=new Color[count];
   }
   if(j.columns!=s.w||j.rows!=s.h){
    j.columns=s.w;j.rows=s.h;j.t=WorldGridTriangles(s.w,s.h);
   }
   j.sector=s;j.row=0;streamTerrainJob=j;
  }
  void WorldTerrainAdvance(){
   var j=streamTerrainJob;if(j==null)return;var s=j.sector;
   float spacing=2*Extent/N;
   double started=Time.realtimeSinceStartupAsDouble;
   int stride=s.w+1;
   // Yield between rows; on very slow hardware a single row is the minimum job.
   do{
    int z=j.row;
    for(int x=0;x<=s.w;x++){
     float a=-Extent+(s.x+x)*spacing,b=-Extent+(s.z+z)*spacing;int i=z*stride+x;
     j.v[i]=new Vector3(a,Ground(a,b),b);
     j.n[i]=new Vector3(Ground(a-.1f,b)-Ground(a+.1f,b),.2f,Ground(a,b-.1f)-Ground(a,b+.1f)).normalized;
     j.c[i]=TerrainColor(a,b);
    }
    j.row++;
   }while(j.row<=s.h&&(streamForce||Time.realtimeSinceStartupAsDouble-started<.0016));
   if(j.row<=s.h)return;
   if(s.detail==null&&s.filter!=null){
    var m=new Mesh{name="Near streamed terrain"};m.vertices=j.v;m.normals=j.n;m.colors=j.c;m.triangles=j.t;
    s.detail=m;s.filter.sharedMesh=m;reliefTerrain.Add(m);owned.Add(m);
   }
   streamTerrainJob=null;
  }
  // Terrain edits invalidate in-progress geometry, preventing stale heights.
  void WorldInvalidateTerrainJob(){streamTerrainJob=null;}
  // Padded ground-sector bounds for prefetch only; never suppress a renderer
  // that may contribute to shadows, reflections or a secondary camera.
  static bool WorldVegetationNearView(int x,int z,float size,float y,Plane[] planes){
   var bounds=new Bounds(new Vector3((x+.5f)*size,Mathf.Clamp(y,0f,8f),(z+.5f)*size),new Vector3(size+20f,36f,size+20f));
   return GeometryUtility.TestPlanesAABB(planes,bounds);
  }
  bool WorldLimitOffscreenVegetation=>LightweightRendering&&titleQuality<=1&&!cinematicActive&&!titleOpen&&!buildOpen;
  void WorldGrassInit(){
   streamGrassMaterial=Copy("LandscapeFoliage");streamGrassMaterial.SetColor("_BaseColor",Color.white);streamGrassMaterial.SetFloat("_GrassMode",1);streamGrassMaterial.SetFloat("_Wind",.065f);
  }
  void WorldGrassAttach(int x,int z,GameObject go,Mesh m){streamGrass[new Vector2Int(x,z)]=new StreamGrass{go=go,mesh=m};}
  void WorldGrassDrop(Vector2Int k){
   var g=streamGrass[k];if(g.go!=null){g.go.SetActive(false);Destroy(g.go);}
   if(g.mesh!=null){reliefGrass.Remove(g.mesh);owned.Remove(g.mesh);Destroy(g.mesh);}streamGrass.Remove(k);
  }
  void WorldWaterRegister(Material mat,float x,float z,float x1,float z1,int nx,int nz){
   var k=new Vector2Int(Mathf.RoundToInt(x),Mathf.RoundToInt(z));
   if(streamWater.ContainsKey(k))return;
   var bounds=new Bounds(new Vector3((x+x1)*.5f,WaterY,(z+z1)*.5f),new Vector3(x1-x,3,z1-z));
   streamWater.Add(k,new StreamWater{bounds=bounds,mat=mat,x=x,z=z,x1=x1,z1=z1,nx=nx,nz=nz});
   // Registered origin is persistent even when its render payload is absent.
   waterTileOrigins.Add(k);
  }
  void WorldWaterLoad(StreamWater w){
   if(w.go!=null)return;int i=waterSectors.Count;
   WorldWaterMesh(w.mat,w.x,w.z,w.x1,w.z1,w.nx,w.nz,true);
   if(waterSectors.Count<=i)return;
   w.renderer=waterSectors[i].renderer;w.go=w.renderer.gameObject;w.mesh=w.go.GetComponent<MeshFilter>().sharedMesh;streamWetActive.Add(w);
  }
  // Only the nearest four eligible tiles are consumed on an ordinary tick.
  static void OfferWaterSector(List<StreamWater> candidates,StreamWater sector,int limit){
   int i=candidates.Count;
   if(i==limit){
    if(sector.rank>=candidates[i-1].rank)return;
    i--;
   }else candidates.Add(sector);
   while(i>0&&sector.rank<candidates[i-1].rank){
    candidates[i]=candidates[i-1];i--;
   }
   candidates[i]=sector;
  }
  void WorldWaterDrop(StreamWater w){
   if(w.go==null)return;for(int i=waterSectors.Count-1;i>=0;i--)if(waterSectors[i].renderer==w.renderer)waterSectors.RemoveAt(i);
   lastVisibleWaterSector=-1;w.go.SetActive(false);Destroy(w.go);owned.Remove(w.mesh);Destroy(w.mesh);
   w.go=null;w.renderer=null;w.mesh=null;
  }
  readonly Dictionary<GameObject,Bounds> streamModelBounds=new Dictionary<GameObject,Bounds>();
  static bool WorldNaturalId(string id)=>id=="tree"||id=="tree_alt"||id=="pine"||id=="fruit_tree"||id=="mineable_rock"||id=="copper_rock"||id=="river_stones"||id=="wildflowers"||id=="shrub";
  void WorldCacheModelBounds(GameObject prefab,Bounds bounds){if(!streamModelBounds.ContainsKey(prefab))streamModelBounds.Add(prefab,bounds);}
  bool WorldDeferInitialModel(string id,string artId,GameObject prefab,Vector2 p,float height,float angle,bool bakedOre,bool? forcedIron){
   // The first instance validates the imported bounds. Subsequent distant
   // instances need only their lightweight anchor, not a prefab hierarchy.
   if(rootsReady||!WorldNaturalId(id)||(p-new Vector2(-3,-1)).sqrMagnitude<34*34||!streamModelBounds.TryGetValue(prefab,out Bounds bounds))return false;
   var root=Pivot(id,landscape,new Vector3(p.x,Ground(p.x,p.y),p.y));root.rotation=Quaternion.Euler(0,angle,0);
   float factor=height/bounds.size.y;var bottom=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
   if(id=="tree"||id=="tree_alt"||id=="pine"||id=="fruit_tree"){
    var obstacle=new Bounds(root.position+Vector3.up,new Vector3(.65f,2,.65f));blockers.Add(obstacle);RegisterGatherNode(root,obstacle,true,false,id,height,angle);
   }else if(id=="mineable_rock"||id=="copper_rock"){
    var obstacle=new Bounds(root.position+Vector3.up*.4f,new Vector3(.90f,.80f,.90f));blockers.Add(obstacle);RegisterGatherNode(root,obstacle,false,bakedOre,id,height,angle,forcedIron);
   }else if(id=="river_stones")blockers.Add(new Bounds(root.position,new Vector3(.55f,.4f,.55f)));
   streamModels.Add(new StreamModel{root=root,prefab=prefab,artId=artId,id=id,position=-bottom*factor,scale=Vector3.one*factor,rotation=Quaternion.identity});
   return true;
  }
  void WorldRegisterModel(Transform root,Transform content,string artId,string id,GameObject prefab){
   if(root==null||content==null||prefab==null)return;
   streamModels.Add(new StreamModel{root=root,content=content,prefab=prefab,artId=artId,id=id,position=content.localPosition,scale=content.localScale,rotation=content.localRotation});
  }
  void WorldRegisterBiomeModel(Transform root,Transform fit,Transform orientation,string name,string rockId,GameObject prefab,bool upgradedRock,bool palm){
   streamModels.Add(new StreamModel{root=root,content=fit,prefab=prefab,artId=rockId,id=name,position=fit.localPosition,scale=fit.localScale,rotation=fit.localRotation,orientation=orientation.localRotation,biome=true,upgradedRock=upgradedRock,palm=palm});
  }
  void WorldModelUnload(StreamModel a){
   if(a.content==null)return;
   bool cache=!streamForce&&WorldCacheable(a)&&a.root!=null;
   // Seasonal fruit must rebuild against the current day, not a cached stage.
   for(int i=detailFruit.Count-1;i>=0;i--){
    var fruit=detailFruit[i];if(fruit.renderer==null){detailFruit.RemoveAt(i);continue;}
    if(fruit.renderer.transform.IsChildOf(a.content)){cache=false;detailFruit.RemoveAt(i);}
   }
   for(int i=treeLodActors.Count-1;i>=0;i--){
    var tree=treeLodActors[i];if(tree.renderer==null){treeLodActors.RemoveAt(i);continue;}
    if(!tree.renderer.transform.IsChildOf(a.content))continue;
    if(cache){if(a.cachedLods==null)a.cachedLods=new List<TreeLodActor>(1);a.cachedLods.Add(tree);}
    treeLodActors.RemoveAt(i);
   }
   a.content.gameObject.SetActive(false);
   if(cache){
    if(streamCacheRoot==null){streamCacheRoot=Pivot("Inactive vegetation cache",landscape,Vector3.zero);streamCacheRoot.gameObject.SetActive(false);}
    a.cached=a.content;a.cached.SetParent(streamCacheRoot,false);a.cachedAt=Time.unscaledTime;
    a.cacheNode??=new LinkedListNode<StreamModel>(a);streamVisualCache.AddLast(a.cacheNode);WorldTrimVisualCache();
   }else Destroy(a.content.gameObject);
   a.content=null;
  }
  void WorldModelLoad(StreamModel a){
   if(a.root==null||a.content!=null)return;
   if(a.cached!=null){
    if(a.cacheNode?.List!=null)streamVisualCache.Remove(a.cacheNode);
    a.content=a.cached;a.cached=null;
    a.content.SetParent(a.root,false);a.content.localPosition=a.position;a.content.localScale=a.scale;a.content.localRotation=a.rotation;
    if(a.cachedLods!=null){foreach(var tree in a.cachedLods){if(tree.renderer==null)continue;tree.position=a.root.position;treeLodActors.Add(tree);}a.cachedLods.Clear();}
    a.content.gameObject.SetActive(true);streamCacheHits++;return;
   }
   if(a.cacheNode?.List!=null){streamVisualCache.Remove(a.cacheNode);a.cachedLods?.Clear();}
   streamCacheMisses++;
   var content=Pivot("Streamed model",a.root,a.position);content.localScale=a.scale;content.localRotation=a.rotation;
   var mount=content;if(a.biome){mount=Pivot("Imported orientation",content,Vector3.zero);mount.localRotation=a.orientation;}
   var imported=Instantiate(a.prefab,mount,false);var renderers=imported.GetComponentsInChildren<MeshRenderer>(true);
   if(a.biome)foreach(var col in imported.GetComponentsInChildren<Collider>(true))col.enabled=false;
   foreach(var r in renderers){
    var old=r.sharedMaterials;var replacement=new Material[old.Length];for(int i=0;i<old.Length;i++){
     if(!a.biome||a.upgradedRock)replacement[i]=ModelMaterial(a.artId,old[i],i);
     else{string raw=old[i]!=null?old[i].name:"";string hex=raw.Length>=7&&raw[0]=='C'?raw.Substring(1,6):"739b50";replacement[i]=raw.StartsWith("FLeaf_")||raw.StartsWith("FWood_")||raw.StartsWith("FFruit_")?TreeSurfaceMaterial(raw):AvatarMaterial(hex);}
    }
    r.sharedMaterials=replacement;r.enabled=true;if(a.id=="fruit_tree")DetailRegisterFruit(r,old);
   }
   if(a.palm||a.id=="tree"||a.id=="tree_alt"||a.id=="pine")RegisterTreeLod(a.palm?a.id:a.artId,a.prefab,renderers,a.root.position);
   a.content=content;
  }
  void WorldStreamPrime(){
   if(cam==null||player==null)return;streamForce=true;WorldStreamTick();streamForce=false;
  }
  void WorldStreamTick(){
   if(cam==null||player==null||landscape==null||!landscape.gameObject.activeInHierarchy)return;
   if(!streamForce)WorldTerrainAdvance();else streamTerrainJob=null;
   if(!streamForce&&Time.unscaledTime<streamNext)return;streamNext=Time.unscaledTime+.10f;
   Vector3 center=cinematicActive?cam.transform.position:titleOpen?focus:buildOpen?buildFocus:player.position;
   RefreshViewPlanes();WorldTrimVisualCache();
   float radius=cinematicActive?64:Mathf.Max(24,cam.orthographicSize*cam.aspect+12);
   float far=radius+16;
   int terrainBudget=streamForce?64:1;
   // Closest detailed terrain is prioritized; a seamless coarse mesh exists even
   // during a teleport or a cinematic camera cut.
   foreach(var s in streamTerrain){
    if(s.detail!=null&&WorldDistance(s.coarse.bounds,center)>far*far)WorldDropTerrainDetail(s);
   }
   for(int i=0;i<terrainBudget&&(streamForce||streamTerrainJob==null&&!buildOpen);i++){
    StreamTerrain best=null;float nearest=float.PositiveInfinity;
    foreach(var s in streamTerrain){
     if(s.detail!=null)continue;var bounds=s.coarse.bounds;float d=WorldDistance(bounds,center);
     if(d>=radius*radius)continue;
     bounds.Expand(12f);float rank=d+(GeometryUtility.TestPlanesAABB(worldViewPlanes,bounds)?0:radius*radius);
     if(rank<nearest){nearest=rank;best=s;}
    }
    if(best==null)break;
    WorldTerrainStartJob(best);if(streamForce)WorldTerrainAdvance();
   }
   if(streamGrassMaterial!=null){
    int r=cinematicActive?(LightweightRendering?5:7):Mathf.CeilToInt(radius/8);
    int gx=Mathf.FloorToInt(center.x/8),gz=Mathf.FloorToInt(center.z/8);
    streamGrassRemove.Clear();foreach(var kv in streamGrass)if(Mathf.Abs(kv.Key.x-gx)>r+1||Mathf.Abs(kv.Key.y-gz)>r+1)streamGrassRemove.Add(kv.Key);
    foreach(var k in streamGrassRemove)WorldGrassDrop(k);
    int budget=streamForce?64:3;
    int xMax=WhiteFieldsIsland?15:LargeIsland?12:8,zMax=WhiteFieldsIsland?13:LargeIsland?10:7;
    // Keep existing retention and immediate neighborhood; defer distant
    // offscreen decorative geometry on low/medium mobile presets only.
    bool limit=WorldLimitOffscreenVegetation&&!streamForce;
    for(int pass=0;pass<(limit?1:2)&&budget>0;pass++)
    for(int ring=0;ring<=r&&budget>0;ring++)for(int dz=-ring;dz<=ring&&budget>0;dz++){
     // Top and bottom rows are full. Interior rows only have two edge cells.
     int stride=Mathf.Abs(dz)==ring?1:2*ring;
     for(int dx=-ring;dx<=ring&&budget>0;dx+=stride){
      int x=gx+dx,z=gz+dz;if(x< -xMax||x>=xMax||z< -zMax||z>=zMax)continue;
      var k=new Vector2Int(x,z);if(streamGrass.ContainsKey(k))continue;
      bool nearView=ring<=1||WorldVegetationNearView(x,z,8,center.y,worldViewPlanes);
      if(nearView!=(pass==0))continue;
      streamGrass.Add(k,new StreamGrass());WorldGrassSector(x,z,streamGrassMaterial);budget--;
     }
    }
   }
   // Water tiles have a prefetch margin around the view and the player.
   // A channel added by terraforming registers a new tile through the same path.
   float wetRadius=cinematicActive?100:radius+12;
   for(int i=streamWetActive.Count-1;i>=0;i--){
    var w=streamWetActive[i];var bounds=w.bounds;
    if(WorldDistance(bounds,center)>(wetRadius+16)*(wetRadius+16)&&!GeometryUtility.TestPlanesAABB(worldViewPlanes,bounds)){WorldWaterDrop(w);streamWetActive.RemoveAt(i);}
   }
   int wetBudget=streamForce?128:4;
   streamWetCandidates.Clear();
   foreach(var w in streamWater.Values){
    if(w.go!=null)continue;
    var b=w.bounds;
    float d=WorldDistance(b,center);bool visible=GeometryUtility.TestPlanesAABB(worldViewPlanes,b);
    if(d>wetRadius*wetRadius&&!visible)continue;
    w.rank=d+(visible?0:10000);
    if(streamForce)streamWetCandidates.Add(w);
    else OfferWaterSector(streamWetCandidates,w,wetBudget);
   }
   if(streamForce)streamWetCandidates.Sort(streamWetCompare);
   for(int i=0;i<Mathf.Min(wetBudget,streamWetCandidates.Count);i++)WorldWaterLoad(streamWetCandidates[i]);
   // Keep natural-resource anchors live for saves, collisions, renewal and NPC
   // queries. Only the expensive imported visual hierarchy is destroyed/rebuilt.
   float modelRadius=cinematicActive?90:radius+4;int scan=streamForce?streamModels.Count:Mathf.Min(96,streamModels.Count),load=streamForce?128:6,unload=streamForce?streamModels.Count:12;
   for(int n=0;n<scan&&streamModels.Count>0;n++){
    if(streamModelCursor>=streamModels.Count)streamModelCursor=0;
    var a=streamModels[streamModelCursor];
    if(a.root==null){WorldEvictCached(a);streamModels.RemoveAt(streamModelCursor);continue;}
    streamModelCursor++;if(!a.root.gameObject.activeSelf)continue;
    var p=a.root.position;float dx=p.x-center.x,dz=p.z-center.z;float d=dx*dx+dz*dz;
    if(a.content!=null&&d>(modelRadius+12)*(modelRadius+12)&&unload>0){WorldModelUnload(a);unload--;}
    else if(a.content==null&&d<modelRadius*modelRadius&&load>0){WorldModelLoad(a);load--;}
   }
  }
  void WorldStreamDispose(){
   while(streamVisualCache.First!=null)WorldEvictCached(streamVisualCache.First.Value);
   if(streamCacheRoot!=null)Destroy(streamCacheRoot.gameObject);streamCacheRoot=null;
   streamTerrainJob=null;streamGrass.Clear();streamWetActive.Clear();streamWetCandidates.Clear();streamWater.Clear();streamTerrain.Clear();streamModels.Clear();streamModelBounds.Clear();
  }
 }
}
