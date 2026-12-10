using UnityEngine;
using System.Collections.Generic;
using System.Collections;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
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
    int x0=Cell(p.x-radius)-1,x1=Cell(p.x+radius)+1,y1=Cell(p.y+radius)+1;
    for(int y=Cell(p.y-radius)-1;y<=y1;y++)for(int x=x0;x<=x1;x++){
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
    int x0=Cell(p.x-radius),x1=Cell(p.x+radius),z1=Cell(p.z+radius);
    for(int z=Cell(p.z-radius);z<=z1;z++)for(int x=x0;x<=x1;x++){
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
    int x0=Cell(p.x-margin),x1=Cell(p.x+margin),z1=Cell(p.z+margin);
    for(int z=Cell(p.z-margin);z<=z1;z++)for(int x=x0;x<=x1;x++){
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
  int simulationViewFrame=-1;
  Vector3 simulationCenter;
  bool NeedsFullSimulation(Vector3 position,float padding){
   if(cam==null||player==null||titleOpen||buildOpen)return true;
   // All simulation consumers run in Update. LateUpdate refreshes the render
   // planes independently after camera movement.
   if(simulationViewFrame!=Time.frameCount){
    RefreshViewPlanes();
    simulationCenter=cinematicActive?cam.transform.position:player.position;
    simulationViewFrame=Time.frameCount;
   }
   Vector3 diff=position-simulationCenter;if(!cinematicActive)diff.y=0;
   if(diff.sqrMagnitude<144f)return true;
   var center=position+Vector3.up;
   foreach(var plane in worldViewPlanes)if(plane.GetDistanceToPoint(center)<-padding)return false;
   return true;
  }
 }
}
