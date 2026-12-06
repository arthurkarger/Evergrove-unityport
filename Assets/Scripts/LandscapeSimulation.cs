using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Integer topology only: no Unity objects or procedural RNG are accessed in worker jobs.
  [BurstCompile]
  struct TerrainGridRows : IJobParallelFor {
   public int width;
   [WriteOnly,NativeDisableParallelForRestriction] public NativeArray<int> indices;
   public void Execute(int z){
    int stride=width+1,k=z*width*6;
    for(int x=0;x<width;x++){
     int i=z*stride+x,j=i+stride;
     indices[k++]=i;indices[k++]=j;indices[k++]=i+1;
     indices[k++]=i+1;indices[k++]=j;indices[k++]=j+1;
    }
   }
  }
  static void FillGridIndices(int[] output,int width,int height){
   int stride=width+1,k=0;
   for(int z=0;z<height;z++)for(int x=0;x<width;x++){
    int i=z*stride+x,j=i+stride;
    output[k++]=i;output[k++]=j;output[k++]=i+1;
    output[k++]=i+1;output[k++]=j;output[k++]=j+1;
   }
  }
  void SampleTerrainGrid(Vector3[] vertices,Color[] colors,int[] indices,int width){
   // Schedule topology while the main thread samples the original terrain functions.
   // WebGL uses the identical serial implementation, without requiring worker threads.
   NativeArray<int> native=default;JobHandle handle=default;bool scheduled=false;
   try{
#if !UNITY_WEBGL || UNITY_EDITOR
    if(Unity.Jobs.LowLevel.Unsafe.JobsUtility.JobWorkerCount>0){
     try{
      native=new NativeArray<int>(indices.Length,Allocator.TempJob,NativeArrayOptions.UninitializedMemory);
      handle=new TerrainGridRows{width=width,indices=native}.Schedule(width,8);
      scheduled=true;JobHandle.ScheduleBatchedJobs();
     }catch(System.Exception e){
      if(scheduled)handle.Complete();
      scheduled=false;if(native.IsCreated)native.Dispose();native=default;
      Debug.LogWarning("Evergrove terrain Job fallback: "+e.Message);
     }
    }
#endif
    for(int z=0;z<=width;z++)for(int x=0;x<=width;x++){
     float a=-Extent+2*Extent*x/width,b=-Extent+2*Extent*z/width;
     int i=z*(width+1)+x;vertices[i]=new Vector3(a,Ground(a,b),b);colors[i]=TerrainColor(a,b);
    }
    if(scheduled){handle.Complete();native.CopyTo(indices);}else FillGridIndices(indices,width,width);
   }finally{
    if(scheduled)handle.Complete();
    if(native.IsCreated)native.Dispose();
   }
  }
#if UNITY_EDITOR
  public static void ValidatePerformanceAlgorithms(){
   const int width=37;
   var expected=new int[width*width*6];FillGridIndices(expected,width,width);
   using(var native=new NativeArray<int>(expected.Length,Allocator.TempJob,NativeArrayOptions.UninitializedMemory)){
    var job=new TerrainGridRows{width=width,indices=native}.Schedule(width,4);job.Complete();
    for(int i=0;i<expected.Length;i++)if(native[i]!=expected[i])throw new System.InvalidOperationException("Evergrove terrain topology mismatch: "+i);
   }
   var rng=new System.Random(731);var occupiedTest=new OccupiedPositions();
   var points=new List<Vector2>();var drops=new GatherDropIndex();
   var root=new GameObject("Temporary performance test");
   try{
    for(int i=0;i<800;i++){
     var p=new Vector2((float)rng.NextDouble()*160-80,(float)rng.NextDouble()*160-80);
     points.Add(p);occupiedTest.Add(p);drops.Add(new GatherDrop{root=root.transform,point=new Vector3(p.x,0,p.y)});
    }
    var a=new GatherDrop{root=root.transform,point=new Vector3(-.5f,0,0)};
    var b=new GatherDrop{root=root.transform,point=new Vector3(.5f,0,0)};
    var tie=new GatherDropIndex();tie.Add(b);tie.Add(a);
    // Force the indexed path rather than its small-collection fallback.
    for(int i=0;i<40;i++)tie.Add(new GatherDrop{root=root.transform,point=new Vector3(40+i,0,40)});
    if(tie.Nearest(Vector3.zero,1)!=b||tie.Nearest(Vector3.zero,.5f)!=null)throw new System.InvalidOperationException("Evergrove pickup ordering mismatch");
    tie.Remove(b);if(tie.Nearest(Vector3.zero,1)!=a)throw new System.InvalidOperationException("Evergrove pickup removal mismatch");
    for(int i=0;i<1000;i++){
     var p=new Vector2((float)rng.NextDouble()*170-85,(float)rng.NextDouble()*170-85);
     float radius=i%3==0?.8f:i%3==1?2.5f:7.3f;
     bool found=false,foundSquared=false;
     foreach(var q in points){if(Vector2.Distance(p,q)<radius)found=true;if((p-q).sqrMagnitude<radius*radius)foundSquared=true;if(found&&foundSquared)break;}
     if(occupiedTest.AnyWithin(p,radius)!=found||occupiedTest.AnyWithinSquared(p,radius*radius)!=foundSquared||drops.AnyWithin(new Vector3(p.x,0,p.y),radius)!=found)throw new System.InvalidOperationException("Evergrove spatial query mismatch");
     GatherDrop best=null;float distance=radius;var world=new Vector3(p.x,0,p.y);
     foreach(var d in drops){float dist=GatherDistance(d.point,world);if(dist<distance){distance=dist;best=d;}}
     if(drops.Nearest(world,radius)!=best)throw new System.InvalidOperationException("Evergrove nearest drop mismatch");
    }
    drops.Clear();occupiedTest.Clear();
    if(drops.Count!=0||drops.AnyWithin(Vector3.zero,100)||occupiedTest.AnyWithin(Vector2.zero,100))throw new System.InvalidOperationException("Evergrove spatial clear mismatch");
   }finally{UnityEngine.Object.DestroyImmediate(root);}
   ValidateStreamingBounds();
   ValidateInventoryAtlas();
   Debug.Log("Evergrove performance algorithm validation passed (terrain topology, 1000 spatial queries, pickup order, 2500 streaming regions, atlas pixel/UV parity).");
  }
#endif
  // Generation occupancy is independent of gameplay blockers. Keep the exact
  // float distance predicate (including strict boundary) and original list order.
  sealed class OccupiedPositions : IEnumerable<Vector2> {
   const float CellSize=4f;
   readonly List<Vector2> all=new List<Vector2>();
   readonly Dictionary<Vector2Int,List<Vector2>> cells=new Dictionary<Vector2Int,List<Vector2>>();
   static int Cell(float v)=>Mathf.FloorToInt(v/CellSize);
   public void Add(Vector2 p){
    all.Add(p);var key=new Vector2Int(Cell(p.x),Cell(p.y));
    if(!cells.TryGetValue(key,out var bucket)){bucket=new List<Vector2>();cells.Add(key,bucket);}
    bucket.Add(p);
   }
   public void Clear(){all.Clear();cells.Clear();}
   public int Count=>all.Count;
   public Vector2 this[int i]=>all[i];
   public bool AnyWithin(Vector2 p,float radius)=>Any(p,radius*radius,radius,true);
   public bool AnyWithinSquared(Vector2 p,float radiusSquared)=>Any(p,radiusSquared,Mathf.Sqrt(radiusSquared),false);
   bool Any(Vector2 p,float radiusSquared,float radius,bool distance){
    if(radius<=0)return false;
    // One-cell conservative margin also covers rounding at a float boundary.
    for(int y=Cell(p.y-radius)-1;y<=Cell(p.y+radius)+1;y++)
    for(int x=Cell(p.x-radius)-1;x<=Cell(p.x+radius)+1;x++){
     if(!cells.TryGetValue(new Vector2Int(x,y),out var bucket))continue;
     foreach(var q in bucket)if(distance?Vector2.Distance(q,p)<radius:(q-p).sqrMagnitude<radiusSquared)return true;
    }
    return false;
   }
   public List<Vector2>.Enumerator GetEnumerator()=>all.GetEnumerator();
   IEnumerator<Vector2> IEnumerable<Vector2>.GetEnumerator()=>all.GetEnumerator();
   IEnumerator IEnumerable.GetEnumerator()=>all.GetEnumerator();
  }
  // Exact same circle-vs-AABB collision test, restricted to nearby grid cells.
  // All construction and removal sites use the same collection; no stale index.
  sealed class SpatialBlockers : IEnumerable<Bounds> {
   const float CellSize=4f;
   readonly List<Bounds> all=new List<Bounds>();
   readonly Dictionary<Vector2Int,List<Bounds>> cells=new Dictionary<Vector2Int,List<Bounds>>();
   static int Cell(float v)=>Mathf.FloorToInt(v/CellSize);
   public void Add(Bounds b){
    all.Add(b);
    for(int z=Cell(b.min.z);z<=Cell(b.max.z);z++)for(int x=Cell(b.min.x);x<=Cell(b.max.x);x++){
     var key=new Vector2Int(x,z);
     if(!cells.TryGetValue(key,out var bucket)){bucket=new List<Bounds>();cells.Add(key,bucket);}
     bucket.Add(b);
    }
   }
   public bool Remove(Bounds b){
    if(!all.Remove(b))return false;
    for(int z=Cell(b.min.z);z<=Cell(b.max.z);z++)for(int x=Cell(b.min.x);x<=Cell(b.max.x);x++){
     var key=new Vector2Int(x,z);if(!cells.TryGetValue(key,out var bucket))continue;
     bucket.Remove(b);if(bucket.Count==0)cells.Remove(key);
    }
    return true;
   }
   public bool IntersectsCircle(Vector3 p,float radius){
    float rr=radius*radius;
    for(int z=Cell(p.z-radius);z<=Cell(p.z+radius);z++)for(int x=Cell(p.x-radius);x<=Cell(p.x+radius);x++){
     if(!cells.TryGetValue(new Vector2Int(x,z),out var bucket))continue;
     foreach(var b in bucket){
      float dx=p.x-Mathf.Clamp(p.x,b.min.x,b.max.x),dz=p.z-Mathf.Clamp(p.z,b.min.z,b.max.z);
      if(dx*dx+dz*dz<rr)return true;
     }
    }
    return false;
   }
   // Identical inclusive expanded AABB test, limited to the intersecting spatial cells.
   public bool ContainsExpandedXZ(Vector3 p,float margin){
    for(int z=Cell(p.z-margin);z<=Cell(p.z+margin);z++)for(int x=Cell(p.x-margin);x<=Cell(p.x+margin);x++){
     if(!cells.TryGetValue(new Vector2Int(x,z),out var bucket))continue;
     foreach(var b in bucket)if(p.x>=b.min.x-margin&&p.x<=b.max.x+margin&&p.z>=b.min.z-margin&&p.z<=b.max.z+margin)return true;
    }
    return false;
   }
   public List<Bounds>.Enumerator GetEnumerator()=>all.GetEnumerator();
   IEnumerator<Bounds> IEnumerable<Bounds>.GetEnumerator()=>all.GetEnumerator();
   IEnumerator IEnumerable.GetEnumerator()=>all.GetEnumerator();
  }
  // Do not disable objects, colliders or shadow casters manually.
  bool NeedsFullSimulation(Vector3 position,float padding){
   if(cam==null||player==null||titleOpen||buildOpen)return true;
   Vector3 diff=position-(cinematicActive?cam.transform.position:player.position);if(!cinematicActive)diff.y=0;
   if(diff.sqrMagnitude<12f*12f)return true;
   Vector3 view=cam.WorldToViewportPoint(position+Vector3.up);
   float visibleHeight=cam.orthographic?2f*cam.orthographicSize:2f*Mathf.Max(.1f,view.z)*Mathf.Tan(cam.fieldOfView*.5f*Mathf.Deg2Rad);
   float yMargin=padding/Mathf.Max(.01f,visibleHeight);
   float xMargin=yMargin/Mathf.Max(.01f,cam.aspect);
   return view.z>=cam.nearClipPlane-padding&&view.z<=cam.farClipPlane+padding&&
    view.x>=-xMargin&&view.x<=1f+xMargin&&view.y>=-yMargin&&view.y<=1f+yMargin;
  }
 }
}
