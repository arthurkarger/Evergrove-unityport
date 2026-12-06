using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Visual residency only. Logical terrain, collision, occupied positions,
  // harvested nodes, buildings, farms and NPCs are never moved or retired here.
  const float StreamCellSize=16f,StreamKeepDistance=28f,StreamReleaseDistance=40f;
  const float StreamPreloadMargin=12f,StreamReleaseMargin=22f,StreamCooldown=4f;
  const int StreamOpsPerFrame=3;
  bool externalStreamingEnabled=true,streamingFailed;
  int streamResidentCount,streamObjectCount,streamCursor;
  readonly Dictionary<Vector2Int,StreamRegion> streamRegions=new Dictionary<Vector2Int,StreamRegion>();
  readonly List<StreamRegion> streamRegionList=new List<StreamRegion>();
  sealed class StreamRegion {
   public Bounds bounds;public float outsideSince=-1;
   public readonly List<StreamVisual> items=new List<StreamVisual>();
   public int residentCount;
  }
  sealed class StreamTransform {
   public string name;public Vector3 pos,scale;public Quaternion rot;public int layer;public bool active;
  }
  sealed class StreamRenderer {
   public Material[] materials;public bool enabled,receiveShadows;
   public ShadowCastingMode shadow;
  }
  sealed class StreamVisual {
   public GameObject live,prefab;public Mesh grass;public Material grassMaterial;
   public StreamTransform[] wrappers;public StreamRenderer[] renderers;
   public bool instancingCandidate;
  }
  static StreamTransform CaptureStreamTransform(Transform t)=>new StreamTransform{name=t.name,pos=t.localPosition,scale=t.localScale,rot=t.localRotation,layer=t.gameObject.layer,active=t.gameObject.activeSelf};
  static void ApplyStreamTransform(GameObject go,StreamTransform state){
   var t=go.transform;go.name=state.name;go.layer=state.layer;t.localPosition=state.pos;t.localRotation=state.rot;t.localScale=state.scale;go.SetActive(state.active);
  }
  void AddStreamVisual(StreamVisual entry,Bounds bounds){
   // XZ is immutable; generous vertical padding covers terrain brush height
   // changes and foliage shader displacement without changing mesh bounds.
   bounds.Expand(new Vector3(4,20,4));
   var p=bounds.center;var key=new Vector2Int(Mathf.FloorToInt(p.x/StreamCellSize),Mathf.FloorToInt(p.z/StreamCellSize));
   if(!streamRegions.TryGetValue(key,out var region)){
    region=new StreamRegion{bounds=bounds};streamRegions.Add(key,region);streamRegionList.Add(region);
   }else region.bounds.Encapsulate(bounds);
   region.items.Add(entry);region.residentCount++;streamResidentCount++;streamObjectCount++;
  }
  void RegisterStreamGrass(GameObject go,Mesh mesh,Material material){
   if(WebDemo||go==null||mesh==null||material==null)return;
   var r=go.GetComponent<MeshRenderer>();
   if(r==null||r.shadowCastingMode!=ShadowCastingMode.Off)return;
   AddStreamVisual(new StreamVisual{live=go,grass=mesh,grassMaterial=material},r.bounds);
  }
  void RegisterStreamDecor(Transform root,GameObject prefab,Transform imported,MeshRenderer[] renderers,bool instancingCandidate){
   if(WebDemo||root==null||prefab==null||imported==null||renderers.Length==0)return;
   // Only simple, static imported scenery. Do not retire anything that can
   // cast shadows, animate on CPU, emit lights or participate in collisions.
   foreach(var c in root.GetComponentsInChildren<Component>(true)){
    if(c==null)return;
    if(c is Transform||c is MeshFilter||c is MeshRenderer)continue;
    if(c is Collider col&&!col.enabled)continue;
    return;
   }
   var bounds=renderers[0].bounds;
   var states=new StreamRenderer[renderers.Length];
   for(int i=0;i<renderers.Length;i++){
    var r=renderers[i];
    if(r.shadowCastingMode!=ShadowCastingMode.Off||r.HasPropertyBlock()||r.isPartOfStaticBatch)return;
    bounds.Encapsulate(r.bounds);
    states[i]=new StreamRenderer{materials=r.sharedMaterials,enabled=r.enabled,receiveShadows=r.receiveShadows,shadow=r.shadowCastingMode};
   }
   var wrappers=new List<StreamTransform>();
   for(var t=imported.parent;t!=null&&t!=landscape;t=t.parent)wrappers.Add(CaptureStreamTransform(t));
   if(wrappers.Count==0||root.parent!=landscape)return;
   wrappers.Reverse();
   AddStreamVisual(new StreamVisual{live=root.gameObject,prefab=prefab,wrappers=wrappers.ToArray(),renderers=states,instancingCandidate=instancingCandidate},bounds);
  }
  void RestoreStreamVisual(StreamRegion region,StreamVisual e){
   if(e.live!=null)return;
   GameObject root=null;
   try{
    if(e.grass!=null){
     root=new GameObject("Meadow detail");root.transform.SetParent(landscape,false);
     root.AddComponent<MeshFilter>().sharedMesh=e.grass;
     var r=root.AddComponent<MeshRenderer>();r.sharedMaterial=e.grassMaterial;r.shadowCastingMode=ShadowCastingMode.Off;
    }else{
     Transform parent=landscape;
     foreach(var state in e.wrappers){
      var go=new GameObject(state.name);if(root==null)root=go;
      go.transform.SetParent(parent,false);ApplyStreamTransform(go,state);parent=go.transform;
     }
     var clone=Instantiate(e.prefab,parent,false);
     foreach(var col in clone.GetComponentsInChildren<Collider>(true))col.enabled=false;
     var renderers=clone.GetComponentsInChildren<MeshRenderer>(true);
     if(renderers.Length!=e.renderers.Length)throw new InvalidOperationException("Streamed scenery renderer count changed");
     for(int i=0;i<renderers.Length;i++){
      var r=renderers[i];var state=e.renderers[i];
      r.sharedMaterials=state.materials;r.enabled=state.enabled;r.receiveShadows=state.receiveShadows;r.shadowCastingMode=state.shadow;
     }
     if(e.instancingCandidate)RegisterDecorInstancingCandidates(renderers);
    }
    e.live=root;region.residentCount++;streamResidentCount++;
   }catch{
    if(root!=null){root.SetActive(false);Destroy(root);}
    throw;
   }
  }
  void RetireStreamVisual(StreamRegion region,StreamVisual e){
   if(e.live==null)return;
   // Restore/rebuild GPU instancing independently; no stale renderer handles.
   if(e.instancingCandidate){
    foreach(var r in e.live.GetComponentsInChildren<MeshRenderer>(true))decorCandidates.Remove(r);
   }
   e.live.SetActive(false);Destroy(e.live);e.live=null;
   region.residentCount--;streamResidentCount--;
  }
  static float StreamDistanceSquared(Bounds bounds,Vector3 p){
   float dx=p.x-Mathf.Clamp(p.x,bounds.min.x,bounds.max.x);
   float dz=p.z-Mathf.Clamp(p.z,bounds.min.z,bounds.max.z);
   return dx*dx+dz*dz;
  }
  bool StreamInView(Bounds bounds,float margin){
   if(margin>0)bounds.Expand(margin*2);
   return GeometryUtility.TestPlanesAABB(worldViewPlanes,bounds);
  }
  bool StreamNear(StreamRegion r,Vector3 p,float radius,float margin)=>StreamDistanceSquared(r.bounds,p)<=radius*radius||StreamInView(r.bounds,margin);
  void RestoreAllStreamVisuals(){
   foreach(var region in streamRegionList){
    region.outsideSince=-1;
    if(region.residentCount==region.items.Count)continue;
    foreach(var e in region.items)if(e.live==null)RestoreStreamVisual(region,e);
   }
  }
  void ToggleExternalStreaming(){
   if(!DeveloperWorld)return;
   externalStreamingEnabled=!externalStreamingEnabled;
   if(!externalStreamingEnabled)RestoreAllStreamVisuals();
   developerNotice=externalStreamingEnabled?"Streaming de cenário ativado.":"Streaming de cenário desativado.";
  }
  void UpdateExternalStreaming(){
   if(streamObjectCount==0||cam==null||player==null||HomeInside)return;
   // Cameras, capture modes, construction and instancing must see the complete
   // original scene. Restore BEFORE the water reflection probe starts.
   bool probeBusy=waterProbe!=null&&waterProbeJob>=0&&!waterProbe.IsFinishedRendering(waterProbeJob);
   bool allowed=externalStreamingEnabled&&!streamingFailed&&!titleOpen&&!cinematicActive&&!buildOpen&&!decorInstancingRequested&&pausePage==0&&homeTransition==0&&!worldEntryInProgress&&!(!LightweightRendering&&titleQuality==3)&&!probeBusy;
   try{
    if(!allowed){if(streamResidentCount<streamObjectCount)RestoreAllStreamVisuals();return;}
    RefreshViewPlanes();
    float now=Time.unscaledTime;Vector3 p=player.position;
    int remaining=StreamOpsPerFrame;
    // Visible regions are mandatory even after a teleport or a camera jump;
    // never defer these restores to the next rendered frame.
    foreach(var region in streamRegionList){
     if(region.residentCount==region.items.Count)continue;
     if(!StreamInView(region.bounds,2f))continue;
     foreach(var e in region.items)if(e.live==null){RestoreStreamVisual(region,e);remaining--;}
     region.outsideSince=-1;
    }
    // Prewarm regions before they enter the view. Optional retirements use
    // hysteresis, a four-second delay and the remaining operation budget.
    int n=streamRegionList.Count;
    for(int k=0;k<n;k++){
     int i=(streamCursor+k)%n;var region=streamRegionList[i];
     bool keep=StreamNear(region,p,StreamKeepDistance,StreamPreloadMargin);
     if(keep){
      region.outsideSince=-1;
      if(remaining>0&&region.residentCount<region.items.Count)
       foreach(var e in region.items)if(e.live==null){RestoreStreamVisual(region,e);if(--remaining<=0)break;}
      continue;
     }
     if(StreamNear(region,p,StreamReleaseDistance,StreamReleaseMargin)){region.outsideSince=-1;continue;}
     if(region.outsideSince<0){region.outsideSince=now;continue;}
     if(remaining<=0||now-region.outsideSince<StreamCooldown||region.residentCount==0)continue;
     foreach(var e in region.items)if(e.live!=null){RetireStreamVisual(region,e);if(--remaining<=0)break;}
    }
    streamCursor=(streamCursor+1)%n;
   }catch(Exception e){
    streamingFailed=true;externalStreamingEnabled=false;
    Debug.LogError("Evergrove scenery streaming fallback: "+e);
    // Do not continue retiring objects if recreation fails.
    try{RestoreAllStreamVisuals();}catch(Exception restoreError){Debug.LogException(restoreError);}
   }
  }
 }
}
