using System;
using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Interior assets are private to the current room. The world and its saves
  // are not unloaded, and shared exterior/cottage assets remain untouched.
  readonly Dictionary<string,ResourceRequest> interiorPrefetch=new Dictionary<string,ResourceRequest>();
  readonly HashSet<TextAsset> interiorRawAssets=new HashSet<TextAsset>();
  readonly List<ResourceRequest> interiorPendingRequests=new List<ResourceRequest>();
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
   if(asset==null)asset=Resources.Load<TextAsset>(path);
   if(asset!=null)interiorRawAssets.Add(asset);
   return asset;
  }
  void ClearInteriorPrefetch(){
   foreach(var request in interiorPrefetch.Values){
    if(request==null)continue;
    if(!request.isDone){interiorPendingRequests.Add(request);continue;}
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
    var request=interiorPendingRequests[i];if(!request.isDone)continue;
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
     for(int py=-IconPadding;py<sh+IconPadding;py++)for(int px=-IconPadding;px<sw+IconPadding;px++){
      int i=(e.y+py)*width+e.x+px;
      pixels[i]=src[Mathf.Clamp(py,0,sh-1)*sw+Mathf.Clamp(px,0,sw-1)];
     }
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
    iconUV[e.key]=new Rect((e.x+crop.x*source.width)/width,(e.y+crop.y*source.height)/height,crop.width*source.width/width,crop.height*source.height/height);
    gatherIcons[e.key]=atlas;retired.Add(source);
   }
  }
 }
}
