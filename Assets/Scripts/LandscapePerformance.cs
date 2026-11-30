using UnityEngine;
using Unity.Profiling;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  bool devPerformance;
  ProfilerRecorder perfDrawCalls,perfBatches,perfSetPass,perfTriangles;
  readonly FrameTiming[] perfFrames=new FrameTiming[4];
  float perfSampleClock;
  string perfTime="CPU/GPU: coletando amostras";
  string perfRender="Renderização: coletando amostras";
  string perfMemory="Memória: coletando amostras";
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
   perfDrawCalls=TryPerfCounter("Draw Calls Count");perfBatches=TryPerfCounter("Batches Count");
   perfSetPass=TryPerfCounter("SetPass Calls Count");perfTriangles=TryPerfCounter("Triangles Count");
   perfSampleClock=0;perfTime="CPU/GPU: coletando amostras";perfRender="Renderização: coletando amostras";
  }
  void DisposePerformance(){
   if(perfDrawCalls.Valid)perfDrawCalls.Dispose();
   if(perfBatches.Valid)perfBatches.Dispose();
   if(perfSetPass.Valid)perfSetPass.Dispose();
   if(perfTriangles.Valid)perfTriangles.Dispose();
   perfDrawCalls=default;perfBatches=default;perfSetPass=default;perfTriangles=default;
   devPerformance=false;
  }
  string PerfCounter(ProfilerRecorder recorder)=>recorder.Valid&&recorder.Count>0&&recorder.LastValue>0?recorder.LastValue.ToString("N0"):"N/D";
  void UpdateDevPerformance(){
   if(!devPerformance||!DeveloperWorld||titleOpen||pausePage!=0)return;
   if(FrameTimingManager.IsFeatureEnabled()){
    FrameTimingManager.CaptureFrameTimings();
    uint n=FrameTimingManager.GetLatestTimings(1,perfFrames);
    if(n>0){var timing=perfFrames[0];if(timing.cpuFrameTime>0){perfCpu+=timing.cpuFrameTime;perfCpuCount++;}if(timing.gpuFrameTime>0){perfGpu+=timing.gpuFrameTime;perfGpuCount++;}}
   }
   perfSampleClock+=Time.unscaledDeltaTime;if(perfSampleClock<1f)return;perfSampleClock=0;
   string cpu=perfCpuCount>0?(perfCpu/perfCpuCount).ToString("F1")+" ms":"N/D";
   string gpu=perfGpuCount>0?(perfGpu/perfGpuCount).ToString("F1")+" ms":"N/D";
   perfTime="CPU "+cpu+"  •  GPU "+gpu+"  •  Meta 16,7 ms";
   perfCpu=perfGpu=0;perfCpuCount=perfGpuCount=0;
   perfRender="Draw "+PerfCounter(perfDrawCalls)+"  •  Batches "+PerfCounter(perfBatches)+"  •  SetPass "+PerfCounter(perfSetPass);
   perfMemory="Triângulos "+PerfCounter(perfTriangles)+"  •  "+(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576)+" MB";
   int lod0=0,lod1=0,lod2=0;foreach(var tree in treeLodActors){if(tree.filter==null)continue;if(tree.level==0)lod0++;else if(tree.level==1)lod1++;else lod2++;}
   perfMemory+="  •  LOD "+lod0+"/"+lod1+"/"+lod2;
   float charge=SystemInfo.batteryLevel;perfBattery=charge>=0?"Bateria "+Mathf.RoundToInt(charge*100)+"%  •  "+SystemInfo.batteryStatus:"Bateria N/D";
  }
  void DrawDevPerformance(){
   if(!devPerformance||!DeveloperWorld||titleOpen||pausePage!=0)return;
   Rect safe=Screen.safeArea;float k=UiScale,w=Mathf.Min(460,safe.width/k-32);
   var r=new Rect(safe.xMin/k+16,(Screen.height-safe.yMax)/k+196,w,126);
   UiBox(r,new Color(.10f,.18f,.16f,.92f),12);
   UiLabel(new Rect(r.x+10,r.y+3,w-20,23),"DEV • "+Mathf.RoundToInt(fps)+" FPS / "+Application.targetFrameRate+" FPS",uiHeading);
   UiLabel(new Rect(r.x+10,r.y+27,w-20,23),perfTime,uiSmall);
   UiLabel(new Rect(r.x+10,r.y+51,w-20,23),perfRender,uiSmall);
   UiLabel(new Rect(r.x+10,r.y+75,w-20,23),perfMemory,uiSmall);
   UiLabel(new Rect(r.x+10,r.y+99,w-20,23),perfBattery,uiSmall);
  }
 }
}
