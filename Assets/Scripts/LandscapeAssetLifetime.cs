using System;
using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Interior assets are private to the current room. The world and its saves
  // are not unloaded, and shared exterior/cottage assets remain untouched.
  readonly Dictionary<string,ResourceRequest> interiorPrefetch=new Dictionary<string,ResourceRequest>();
  readonly HashSet<TextAsset> interiorRawAssets=new HashSet<TextAsset>();
  readonly List<KeyValuePair<string,ResourceRequest>> interiorPendingRequests=new List<KeyValuePair<string,ResourceRequest>>();
  int iconAtlasPages,iconAtlasEntries;
  long iconAtlasBytes;
  readonly List<string> interiorEvictionKeys=new List<string>();
  float interiorPrefetchDeadline;
  const int MaxInteriorPrefetch=12;
  static string InteriorModelPath(string name)=>"InteriorArt/"+name;
  string InteriorFurnitureModel(int id,string resident)=>id==FakeChestId?"trunk":id==CottageFirst+1?"wardrobe":id==70&&resident==CookId?"range":id>=66&&id<=71?homeArt[id-66].Substring(5):null;
  void QueueInteriorAsset(string name){
   if(string.IsNullOrEmpty(name)||interiorPrefetch.Count>=MaxInteriorPrefetch)return;
   string path=InteriorModelPath(name);
   if(cachedHouseArt.ContainsKey(path)||interiorPrefetch.ContainsKey(path))return;
   for(int i=0;i<interiorPendingRequests.Count;i++){
    if(interiorPendingRequests[i].Key!=path)continue;
    interiorPrefetch.Add(path,interiorPendingRequests[i].Value);interiorPendingRequests.RemoveAt(i);return;
   }
   try{interiorPrefetch.Add(path,Resources.LoadAsync<TextAsset>(path));}
   catch(Exception e){Debug.LogWarning("Interior prefetch fallback: "+e.Message);}
  }
  void BeginInteriorPrefetch(HouseLotSave lot){
   ClearInteriorPrefetch();interiorPrefetchDeadline=Time.realtimeSinceStartup+1.5f;
   int finish=lot.resident==CookId?3:lot.interiorStyle;
   QueueInteriorAsset("room_"+finish);QueueInteriorAsset("wall_"+WallCollection(lot.resident));
   if(lot.furniture!=null)foreach(var f in lot.furniture)if(f!=null)QueueInteriorAsset(InteriorFurnitureModel(f.id,lot.resident));
   if(!lot.interiorInitialized&&(lot.furniture==null||lot.furniture.Count==0)){
    // Preload likely default furniture without changing the saved layout.
    for(int id=66;id<=71;id++)QueueInteriorAsset(InteriorFurnitureModel(id,lot.resident));
   }
  }
  bool InteriorPrefetchReady(){
   if(Time.realtimeSinceStartup>=interiorPrefetchDeadline)return true;
   foreach(var request in interiorPrefetch.Values)if(request!=null&&!request.isDone)return false;
   return true;
  }
  TextAsset GetInteriorAsset(string path){
   TextAsset asset=null;
   if(interiorPrefetch.TryGetValue(path,out var request)&&request!=null&&request.isDone)asset=request.asset as TextAsset;
   else asset=Resources.Load<TextAsset>(path);
   if(asset!=null)interiorRawAssets.Add(asset);
   return asset;
  }
  void ClearInteriorPrefetch(){
   foreach(var pair in interiorPrefetch){
    var request=pair.Value;
    if(request==null)continue;
    if(!request.isDone){interiorPendingRequests.Add(pair);continue;}
    if(request.asset is TextAsset asset)interiorRawAssets.Add(asset);
   }
   interiorPrefetch.Clear();
  }
  void RetireInteriorRawAsset(TextAsset asset){
   if(asset==null)return;
   try{Resources.UnloadAsset(asset);}
   catch(Exception e){Debug.LogWarning("Interior asset release fallback: "+e.Message);}
  }
  void DrainInteriorPendingRequests(){
   if(interiorPendingRequests.Count==0)return;
   // Requests cannot be cancelled. Retain unfinished handles after the fade
   // deadline, then release only when no active or incoming room needs them.
   for(int i=interiorPendingRequests.Count-1;i>=0;i--){
    var request=interiorPendingRequests[i].Value;if(!request.isDone)continue;
    if(request.asset is TextAsset asset){
     if(HomeInside||homeTransition==1)interiorRawAssets.Add(asset);
     else RetireInteriorRawAsset(asset);
    }
    interiorPendingRequests.RemoveAt(i);
   }
  }
  void ReleaseInteriorAssets(){
   // Call only after disabling the room and clearing its render references.
   ClearInteriorPrefetch();interiorEvictionKeys.Clear();
   foreach(var pair in cachedHouseArt)if(pair.Key.StartsWith("InteriorArt/",StringComparison.Ordinal)){
    interiorEvictionKeys.Add(pair.Key);
    var mesh=pair.Value.mesh;if(mesh!=null){owned.Remove(mesh);Destroy(mesh);}
   }
   foreach(string key in interiorEvictionKeys)cachedHouseArt.Remove(key);
   interiorEvictionKeys.Clear();
   // All decoded meshes contain their own geometry; raw bytes are no longer needed.
   foreach(var asset in interiorRawAssets)RetireInteriorRawAsset(asset);
   interiorRawAssets.Clear();
   if(homeGridMesh!=null){owned.Remove(homeGridMesh);Destroy(homeGridMesh);homeGridMesh=null;}
   homeGridColumns=0;
  }

  // Native-resolution UI atlas, with two texels of replicated border around
  // each complete source. No compression, resampling or mipmap generation.
  sealed class InventoryAtlasEntry {
   public string key;public Texture2D source;public Rect crop;public int x,y;
  }
  const int IconPadding=2,IconPageLimit=1024;
  void BuildInventoryAtlases(){
   if(SystemInfo.maxTextureSize<IconPageLimit)return;
   iconAtlasPages=iconAtlasEntries=0;iconAtlasBytes=0;
   var entries=new List<InventoryAtlasEntry>();
   foreach(var pair in gatherIcons){
    var t=pair.Value;
    if(t==null||!t.isReadable||t.mipmapCount!=1||t.width>256||t.height>256||t.filterMode!=FilterMode.Bilinear||t.wrapMode!=TextureWrapMode.Clamp)continue;
    if(!iconUV.TryGetValue(pair.Key,out var uv))uv=new Rect(0,0,1,1);
    entries.Add(new InventoryAtlasEntry{key=pair.Key,source=t,crop=uv});
   }
   entries.Sort((a,b)=>{int c=b.source.height.CompareTo(a.source.height);return c!=0?c:string.CompareOrdinal(a.key,b.key);});
   var page=new List<InventoryAtlasEntry>();var retired=new HashSet<Texture2D>();
   int x=0,y=0,row=0,usedWidth=0;
   foreach(var e in entries){
    int w=e.source.width+IconPadding*2,h=e.source.height+IconPadding*2;
    if(x+w>IconPageLimit){x=0;y+=row;row=0;}
    if(y+h>IconPageLimit){
     CommitIconAtlasPage(page,usedWidth,y,retired);
     page.Clear();x=y=row=usedWidth=0;
    }
    e.x=x+IconPadding;e.y=y+IconPadding;
    page.Add(e);x+=w;row=Mathf.Max(row,h);usedWidth=Mathf.Max(usedWidth,x);
   }
   CommitIconAtlasPage(page,usedWidth,y+row,retired);
   // A source may be shared by multiple keys. Retire it only after the last
   // dictionary reference is replaced, and only if it was generated by us.
   foreach(var t in gatherIcons.Values)retired.Remove(t);
   foreach(var t in retired)if(t!=null&&owned.Remove(t))Destroy(t);
  }
  static void CopyIconWithPadding(Color32[] target,int width,Color32[] source,int sw,int sh,int x,int y){
   for(int py=-IconPadding;py<sh+IconPadding;py++)for(int px=-IconPadding;px<sw+IconPadding;px++){
    target[(y+py)*width+x+px]=source[Mathf.Clamp(py,0,sh-1)*sw+Mathf.Clamp(px,0,sw-1)];
   }
  }
  static Rect AtlasCrop(Rect crop,int sw,int sh,int x,int y,int width,int height)=>
   new Rect((x+crop.x*sw)/width,(y+crop.y*sh)/height,crop.width*sw/width,crop.height*sh/height);
#if UNITY_EDITOR
  static void ValidateInventoryAtlas(){
   const int width=128,height=96;
   var pixels=new Color32[width*height];
   var src=new Color32[31*27];
   for(int i=0;i<src.Length;i++)src[i]=new Color32((byte)(i%251),(byte)(i*7%255),(byte)(i*13%253),(byte)(i%256));
   CopyIconWithPadding(pixels,width,src,31,27,2,2);
   CopyIconWithPadding(pixels,width,src,31,27,72,53);
   foreach(var origin in new[]{new Vector2Int(2,2),new Vector2Int(72,53)}){
    for(int y=-IconPadding;y<27+IconPadding;y++)for(int x=-IconPadding;x<31+IconPadding;x++){
     var expected=src[Mathf.Clamp(y,0,26)*31+Mathf.Clamp(x,0,30)];
     if(!pixels[(origin.y+y)*width+origin.x+x].Equals(expected))
      throw new InvalidOperationException("Inventory atlas pixel or padding mismatch");
    }
    var original=new Rect(3f/31,4f/27,23f/31,19f/27);
    var uv=AtlasCrop(original,31,27,origin.x,origin.y,width,height);
    if(Mathf.Abs(uv.x*width-origin.x-3)>1e-4f||Mathf.Abs(uv.y*height-origin.y-4)>1e-4f||
       Mathf.Abs(uv.width*width-23)>1e-4f||Mathf.Abs(uv.height*height-19)>1e-4f)
     throw new InvalidOperationException("Inventory atlas crop or resolution mismatch");
   }
   var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
   try{
    texture.SetPixels32(pixels);texture.Apply(false,false);
    var actual=texture.GetPixels32();
    for(int i=0;i<pixels.Length;i++)if(!actual[i].Equals(pixels[i]))
     throw new InvalidOperationException("Inventory atlas texture upload mismatch");
   }finally{UnityEngine.Object.DestroyImmediate(texture);}
  }
#endif
#if UNITY_EDITOR
  static void ValidateLodAndWaterSelection(){
   // Equality at either edge keeps the existing LOD. Teleports can skip a level.
   if(TreeLevel(0,49,6,13)!=0||TreeLevel(1,25,6,13)!=1||TreeLevel(2,144,6,13)!=2||
      TreeLevel(1,196,6,13)!=1||TreeLevel(0,225,6,13)!=2||TreeLevel(2,16,6,13)!=0)
    throw new InvalidOperationException("Tree LOD hysteresis mismatch");
   var grid=WorldGridTriangles(2,1);
   int[] expected={0,3,1,1,3,4,1,4,2,2,4,5};
   if(grid.Length!=expected.Length)throw new InvalidOperationException("Streaming index count mismatch");
   for(int i=0;i<grid.Length;i++)if(grid[i]!=expected[i])throw new InvalidOperationException("Streaming triangle winding mismatch");
   var rng=new System.Random(710);
   var nearest=new List<StreamWater>(4);var reference=new List<StreamWater>();
   for(int tick=0;tick<32;tick++){
    nearest.Clear();reference.Clear();
    for(int i=0;i<tick*8;i++){
     var water=new StreamWater{rank=rng.Next(50)};
     reference.Add(water);OfferWaterSector(nearest,water,4);
    }
    if(nearest.Count!=Math.Min(4,reference.Count))throw new InvalidOperationException("Water budget mismatch");
    foreach(var chosen in nearest){
     int first=0;
     for(int i=1;i<reference.Count;i++)if(reference[i].rank<reference[first].rank)first=i;
     if(reference[first]!=chosen)throw new InvalidOperationException("Water streaming priority mismatch");
     reference.RemoveAt(first);
    }
   }
  }
  public static void ValidateIntegratedPerformance(){
   ValidateLodAndWaterSelection();
   ValidateInventoryAtlas();
   var rng=new System.Random(731);var index=new OccupiedPositions();var points=new List<Vector2>();
   var drops=new GatherDropIndex();var root=new GameObject("Temporary spatial index validation");
   try{
    for(int i=0;i<800;i++){
     var p=new Vector2((float)rng.NextDouble()*160-80,(float)rng.NextDouble()*160-80);
     index.Add(p);points.Add(p);drops.Add(new GatherDrop{root=root.transform,point=new Vector3(p.x,0,p.y)});
    }
    for(int i=0;i<1000;i++){
     var p=new Vector2((float)rng.NextDouble()*170-85,(float)rng.NextDouble()*170-85);
     float radius=i%3==0?.8f:i%3==1?2.5f:7.3f;
     bool found=false,squared=false;
     foreach(var q in points){if(Vector2.Distance(p,q)<radius)found=true;if((q-p).sqrMagnitude<radius*radius)squared=true;}
     if(index.AnyWithin(p,radius)!=found||index.AnyWithinSquared(p,radius*radius)!=squared)throw new InvalidOperationException("Spatial occupancy mismatch");
     var pos=new Vector3(p.x,0,p.y);GatherDrop nearest=null;float best=radius;
     foreach(var d in drops){float n=GatherDistance(pos,d.point);if(n<best){nearest=d;best=n;}}
     if(drops.Nearest(pos,radius)!=nearest||drops.AnyWithin(pos,radius)!=(nearest!=null))throw new InvalidOperationException("Drop lookup mismatch");
    }
    index.Clear();drops.Clear();
    if(index.Count!=0||drops.Count!=0||index.AnyWithin(Vector2.zero,10)||drops.AnyWithin(Vector3.zero,10))throw new InvalidOperationException("Spatial reset mismatch");
   }finally{UnityEngine.Object.DestroyImmediate(root);}
   Debug.Log("Evergrove spatial query and atlas validation passed");
  }
#endif
  void CommitIconAtlasPage(List<InventoryAtlasEntry> page,int width,int height,HashSet<Texture2D> retired){
   if(page.Count<2||width<1||height<1)return;
   long sourceArea=0;foreach(var e in page)sourceArea+=(long)e.source.width*e.source.height;
   // Avoid trading texture bindings for a disproportionately large allocation.
   if((long)width*height>sourceArea*1.30)return;
   Texture2D atlas=null;
   try{
    var pixels=new Color32[width*height];
    foreach(var e in page){
     var src=e.source.GetPixels32();int sw=e.source.width,sh=e.source.height;
     CopyIconWithPadding(pixels,width,src,sw,sh,e.x,e.y);
    }
    atlas=new Texture2D(width,height,TextureFormat.RGBA32,false){name="Evergrove inventory atlas",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
    atlas.SetPixels32(pixels);atlas.Apply(false,true);
   }catch(Exception e){
    if(atlas!=null)Destroy(atlas);
    Debug.LogWarning("Inventory atlas fallback: "+e.Message);return;
   }
   owned.Add(atlas);iconAtlasPages++;iconAtlasEntries+=page.Count;iconAtlasBytes+=(long)width*height*4;
   foreach(var e in page){
    var crop=e.crop;var source=e.source;
    iconUV[e.key]=AtlasCrop(crop,source.width,source.height,e.x,e.y,width,height);
    gatherIcons[e.key]=atlas;retired.Add(source);
   }
  }
 }
}
