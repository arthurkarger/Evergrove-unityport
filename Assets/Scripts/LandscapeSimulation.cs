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
     native=new NativeArray<int>(indices.Length,Allocator.TempJob,NativeArrayOptions.UninitializedMemory);
     handle=new TerrainGridRows{width=width,indices=native}.Schedule(width,8);
     scheduled=true;JobHandle.ScheduleBatchedJobs();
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
