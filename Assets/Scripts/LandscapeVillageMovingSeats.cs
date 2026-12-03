using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  sealed class SeatSurface {
   public Mesh mesh;public Vector3[] rest,current;public float[] weights;
  }
  readonly Dictionary<VillageStop,List<SeatSurface>> movingSeats=new Dictionary<VillageStop,List<SeatSurface>>();
  readonly HashSet<VillageStop> activeSeats=new HashSet<VillageStop>();
  readonly List<VillageStop> finishedSeats=new List<VillageStop>();
  float seatClock;
  static float SeatTravel(string kind)=>Mathf.Sin(Time.time*(kind=="swing"?2f:1.25f))*(kind=="swing"?.14f:.035f);
  void PoseSeat(VillageStop stop,float travel){
   if(!movingSeats.TryGetValue(stop,out var surfaces)){
    if(travel==0)return;
    surfaces=new List<SeatSurface>();movingSeats.Add(stop,surfaces);
    foreach(var filter in stop.root.GetComponentsInChildren<MeshFilter>()){
     if(filter.sharedMesh==null)continue;
     var mesh=Instantiate(filter.sharedMesh);mesh.MarkDynamic();filter.sharedMesh=mesh;owned.Add(mesh);
     var vertices=mesh.vertices;var weights=new float[vertices.Length];bool swing=stop.action=="swing";
     for(int i=0;i<vertices.Length;i++){
      var p=vertices[i];
      // Both EVH1 models have identity transforms. Keep frame, uprights and axle fixed.
      if(swing&&Mathf.Abs(p.x)<.55f&&Mathf.Abs(p.z)<.25f)weights[i]=Mathf.Clamp01((2.12f-p.y)/1.64f);
      if(!swing&&Mathf.Abs(p.x)<1.20f&&Mathf.Abs(p.z)<.30f&&p.y<1.36f)weights[i]=1-Mathf.Pow(Mathf.Abs(p.x)/1.20f,2);
     }
     surfaces.Add(new SeatSurface{mesh=mesh,rest=vertices,current=(Vector3[])vertices.Clone(),weights=weights});
    }
   }
   foreach(var surface in surfaces){
    for(int i=0;i<surface.rest.Length;i++)surface.current[i].z=surface.rest[i].z+travel*surface.weights[i];
    surface.mesh.vertices=surface.current;
   }
  }
  void UpdateMovingSeats(float dt){
   seatClock-=dt;if(seatClock>0)return;seatClock=cinematicActive?.033f:titleQuality<2?.10f:.062f;
   activeSeats.Clear();
   foreach(var a in npcActors.Values){
    var s=a.visit;if(s==null||s.root==null||!a.scheduleGoalSet||a.moving||!ResidentOutdoor(a)||npcDialogue==a||ResidentChatMember(a)||GatherDistance(a.root.position,a.scheduleGoal)>.35f)continue;
    if((s.action!="swing"&&s.action!="hammock")||!NeedsFullSimulation(s.root.position,4))continue;
    activeSeats.Add(s);PoseSeat(s,SeatTravel(s.action));
   }
   foreach(var s in lastActiveSeats)if(!activeSeats.Contains(s))finishedSeats.Add(s);
   foreach(var s in finishedSeats)if(s.root!=null)PoseSeat(s,0);finishedSeats.Clear();
   lastActiveSeats.Clear();foreach(var s in activeSeats)lastActiveSeats.Add(s);
  }
  readonly HashSet<VillageStop> lastActiveSeats=new HashSet<VillageStop>();
 }
}
