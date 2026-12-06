using UnityEngine;
using Unity.Profiling;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Stable subsystem markers for CPU Timeline captures, without allocating samples.
  static readonly ProfilerMarker perfGatheringMarker=new ProfilerMarker("Evergrove.Gathering");
  static readonly ProfilerMarker perfWeatherMarker=new ProfilerMarker("Evergrove.Weather");
  static readonly ProfilerMarker perfRootsMarker=new ProfilerMarker("Evergrove.Roots");
  static readonly ProfilerMarker perfEventsMarker=new ProfilerMarker("Evergrove.Events");
  static readonly ProfilerMarker perfWildlifeMarker=new ProfilerMarker("Evergrove.Wildlife");
  static readonly ProfilerMarker perfNpcsMarker=new ProfilerMarker("Evergrove.NPCs");
  static readonly ProfilerMarker perfLivingMarker=new ProfilerMarker("Evergrove.LivingWorld");
  static readonly ProfilerMarker perfTreeMarker=new ProfilerMarker("Evergrove.TreeLOD");
  static readonly ProfilerMarker perfWaterMarker=new ProfilerMarker("Evergrove.Water");
  static readonly ProfilerMarker perfResidentMarker=new ProfilerMarker("Evergrove.ResidentLOD");
  static readonly ProfilerMarker perfCosmeticMarker=new ProfilerMarker("Evergrove.CosmeticBudget");
  static readonly ProfilerMarker perfStreamingMarker=new ProfilerMarker("Evergrove.ExternalStreaming");
  static readonly ProfilerMarker perfInstancingMarker=new ProfilerMarker("Evergrove.DecorInstancing");
  static readonly ProfilerMarker perfUiMarker=new ProfilerMarker("Evergrove.UI");
  bool devPerformance;
  ProfilerRecorder perfDrawCalls,perfBatches,perfSetPass,perfTriangles,perfGcAlloc;
  long perfGcBytes,perfGcPeak;
  int perfGcSamples,perfGcCollections;
  string perfGc="GC: coletando";
  readonly FrameTiming[] perfFrames=new FrameTiming[4];
  float perfSampleClock;
  readonly float[] sampleDurations=new float[256];
  int durationCount;
  string perfFrame="",perfObjects="Objetos ativos: coletando",perfThermal="";
  struct ObjectScan {public Transform node;public int child;}
  readonly System.Collections.Generic.List<ObjectScan> objectStack=new System.Collections.Generic.List<ObjectScan>();
  Transform objectRoot;
  float nextObjectScan,nextThermalRead;
  int objectCount;
  // Walk only the current island/room, a bounded slice at a time, while the developer panel is visible.
  void SampleObjects(){
   Transform root=HomeInside?homeRoom:landscape;
   if(root==null)return;
   if(objectRoot!=root){objectStack.Clear();objectRoot=root;nextObjectScan=0;perfObjects="Objetos ativos: coletando";}
   if(objectStack.Count==0){
    if(Time.unscaledTime<nextObjectScan)return;
    objectCount=1;objectStack.Add(new ObjectScan{node=root});
   }
   for(int i=0;i<128&&objectStack.Count>0;i++){
    int last=objectStack.Count-1;var scan=objectStack[last];
    if(scan.node==null||scan.child>=scan.node.childCount){objectStack.RemoveAt(last);continue;}
    var child=scan.node.GetChild(scan.child++);objectStack[last]=scan;
    if(!child.gameObject.activeInHierarchy)continue;
    objectCount++;objectStack.Add(new ObjectScan{node=child});
   }
   if(objectStack.Count==0){perfObjects=(HomeInside?"Casa":"Ilha")+" • objetos ativos ≈ "+objectCount;nextObjectScan=Time.unscaledTime+5;}
  }
  void SampleThermal(){
#if UNITY_ANDROID && !UNITY_EDITOR
   if(Time.unscaledTime<nextThermalRead)return;nextThermalRead=Time.unscaledTime+10;
   try{
    using(var version=new AndroidJavaClass("android.os.Build$VERSION")){
     if(version.GetStatic<int>("SDK_INT")<29){nextThermalRead=float.PositiveInfinity;return;}
    }
    using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
    using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))
    using(var power=activity.Call<AndroidJavaObject>("getSystemService","power")){
     int state=power.Call<int>("getCurrentThermalStatus");
     perfThermal=" • Térmico "+state+"/6";
    }
   }catch(System.Exception){perfThermal=" • Térmico N/D";nextThermalRead=float.PositiveInfinity;}
#endif
  }
  string perfTime="CPU/GPU: coletando amostras";
  string perfRender="Renderização: coletando amostras";
  string perfMemory="Memória: coletando amostras",perfAssets="Assets: coletando",perfStreaming="";
  string perfBattery="";
  double perfCpu,perfGpu;
  int perfCpuCount,perfGpuCount;
  static ProfilerRecorder TryPerfCounter(string name){
   try{return ProfilerRecorder.StartNew(ProfilerCategory.Render,name,1);}catch(System.Exception){return default;}
  }
  void SetDevPerformance(bool enabled){
   if(devPerformance==enabled)return;
   devPerformance=enabled;
   if(!enabled){DisposePerformance();return;}
   durationCount=perfCpuCount=perfGpuCount=0;perfCpu=perfGpu=0;objectStack.Clear();nextObjectScan=0;
   perfDrawCalls=TryPerfCounter("Draw Calls Count");perfBatches=TryPerfCounter("Batches Count");
   perfSetPass=TryPerfCounter("SetPass Calls Count");perfTriangles=TryPerfCounter("Triangles Count");
   try{perfGcAlloc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1);}catch(System.Exception){perfGcAlloc=default;}
   perfGcBytes=perfGcPeak=0;perfGcSamples=0;perfGcCollections=System.GC.CollectionCount(0);perfGc="GC: coletando";
   perfSampleClock=0;perfTime="CPU/GPU: coletando amostras";perfRender="Renderização: coletando amostras";
  }
  void DisposePerformance(){
   if(perfDrawCalls.Valid)perfDrawCalls.Dispose();
   if(perfBatches.Valid)perfBatches.Dispose();
   if(perfSetPass.Valid)perfSetPass.Dispose();
   if(perfTriangles.Valid)perfTriangles.Dispose();
   if(perfGcAlloc.Valid)perfGcAlloc.Dispose();perfGcAlloc=default;
   perfDrawCalls=default;perfBatches=default;perfSetPass=default;perfTriangles=default;
   devPerformance=false;
  }
  string PerfCounter(ProfilerRecorder recorder)=>recorder.Valid&&recorder.Count>0?recorder.LastValue.ToString("N0"):"N/D";
  void UpdateDevPerformance(){
   if(!devPerformance||titleOpen||pausePage!=0)return;
   SampleObjects();SampleThermal();
   if(perfGcAlloc.Valid&&perfGcAlloc.Count>0){long value=perfGcAlloc.LastValue;perfGcBytes+=value;perfGcPeak=System.Math.Max(perfGcPeak,value);perfGcSamples++;}
   if(durationCount<sampleDurations.Length)sampleDurations[durationCount++]=Time.unscaledDeltaTime*1000;
   if(FrameTimingManager.IsFeatureEnabled()){
    FrameTimingManager.CaptureFrameTimings();
    uint n=FrameTimingManager.GetLatestTimings(1,perfFrames);
    if(n>0){var timing=perfFrames[0];if(timing.cpuFrameTime>0){perfCpu+=timing.cpuFrameTime;perfCpuCount++;}if(timing.gpuFrameTime>0){perfGpu+=timing.gpuFrameTime;perfGpuCount++;}}
   }
   perfSampleClock+=Time.unscaledDeltaTime;if(perfSampleClock<1f)return;perfSampleClock=0;
   System.Array.Sort(sampleDurations,0,durationCount);
   perfFrame="p95 "+sampleDurations[Mathf.CeilToInt(durationCount*.95f)-1].ToString("F1")+" • p99 "+sampleDurations[Mathf.CeilToInt(durationCount*.99f)-1].ToString("F1")+" • máx "+sampleDurations[durationCount-1].ToString("F1")+" ms";
   int gcNow=System.GC.CollectionCount(0);
   perfGc=perfGcSamples>0?"GC "+(perfGcBytes/(double)perfGcSamples/1024).ToString("F1")+" KB/quadro • pico "+(perfGcPeak/1024.0).ToString("F1")+" • coletas "+(gcNow-perfGcCollections):"GC N/D • coletas "+(gcNow-perfGcCollections);
   perfGcBytes=perfGcPeak=0;perfGcSamples=0;perfGcCollections=gcNow;
   durationCount=0;
   string cpu=perfCpuCount>0?(perfCpu/perfCpuCount).ToString("F1")+" ms":"N/D";
   string gpu=perfGpuCount>0?(perfGpu/perfGpuCount).ToString("F1")+" ms":"N/D";
   perfTime="CPU "+cpu+"  •  GPU "+gpu;
   perfCpu=perfGpu=0;perfCpuCount=perfGpuCount=0;
   perfRender="Draw "+PerfCounter(perfDrawCalls)+"  •  Batches "+PerfCounter(perfBatches)+"  •  SetPass "+PerfCounter(perfSetPass);
   perfMemory="Triângulos "+PerfCounter(perfTriangles)+"  •  "+(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576)+" MB";
   int lod0=0,lod1=0,lod2=0;foreach(var region in treeLodRegions)foreach(var tree in region.actors){if(tree.filter==null)continue;if(tree.level==0)lod0++;else if(tree.level==1)lod1++;else lod2++;}
   perfMemory+="  •  LOD "+lod0+"/"+lod1+"/"+lod2+" • R "+treeLodRegions.Count;
   int interiorCount=0;long interiorBytes=0;
   foreach(var pair in cachedHouseArt)if(pair.Key.StartsWith("InteriorArt/",System.StringComparison.Ordinal)&&pair.Value.mesh!=null){interiorCount++;interiorBytes+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(pair.Value.mesh);}
   perfAssets="Atlas "+iconAtlasPages+" ("+iconAtlasEntries+") • "+(iconAtlasBytes/1048576.0).ToString("F1")+" MB • Interior "+interiorCount+" / "+(interiorBytes/1048576.0).ToString("F1")+" MB";
   perfStreaming=streamRegionList.Count>0?" • S "+streamResidentCount+"/"+streamObjectCount:"";
   if(decorInstancingRequested)perfRender+=" • I "+decorInstancedCount+"/"+decorBatches.Count;
   float charge=SystemInfo.batteryLevel;perfBattery=charge>=0?"Bateria "+Mathf.RoundToInt(charge*100)+"%  •  "+SystemInfo.batteryStatus:"Bateria N/D";
  }
  void DrawDevPerformance(){
   if(!devPerformance||titleOpen||pausePage!=0)return;
   Rect safe=Screen.safeArea;float k=UiScale,w=Mathf.Min(460,safe.width/k-32);
   var r=new Rect(safe.xMin/k+16,(Screen.height-safe.yMax)/k+196,w,222);
   UiBox(r,new Color(.10f,.18f,.16f,.92f),12);
   UiLabel(new Rect(r.x+10,r.y+3,w-20,23),"PERF • "+Mathf.RoundToInt(fps)+" FPS / "+Application.targetFrameRate+" FPS",uiHeading);
   UiLabel(new Rect(r.x+10,r.y+27,w-20,23),perfTime,uiSmall);
   UiLabel(new Rect(r.x+10,r.y+51,w-20,23),perfRender,uiSmall);
   UiLabel(new Rect(r.x+10,r.y+75,w-20,23),perfMemory,uiSmall);
   UiLabel(new Rect(r.x+10,r.y+99,w-20,23),perfBattery+perfThermal,uiSmall);
   UiLabel(new Rect(r.x+10,r.y+123,w-20,23),perfFrame,uiSmall);
   UiLabel(new Rect(r.x+10,r.y+147,w-20,23),perfGc,uiSmall);
   UiLabel(new Rect(r.x+10,r.y+171,w-20,23),perfObjects+perfStreaming,uiSmall);
   UiLabel(new Rect(r.x+10,r.y+195,w-20,23),perfAssets,uiSmall);
  }
 }
}
