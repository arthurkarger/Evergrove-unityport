using UnityEngine;
namespace Evergrove {
 [RequireComponent(typeof(Rigidbody))]
 public sealed class WaterBuoyancy : MonoBehaviour {
  public LandscapeDemo water;
  public Vector3[] floatPoints={new Vector3(-.3f,0,-.5f),new Vector3(.3f,0,-.5f),new Vector3(-.3f,0,.5f),new Vector3(.3f,0,.5f)};
  [Min(.01f)] public float immersionDepth=.45f;
  [Min(0)] public float lift=1.8f;
  [Min(0)] public float damping=2.5f;
  Rigidbody body;bool wasWet;
  void Awake(){body=GetComponent<Rigidbody>();if(water==null)water=FindFirstObjectByType<LandscapeDemo>();}
  void FixedUpdate(){
   if(water==null||floatPoints==null||floatPoints.Length==0)return;
   bool wet=false;Vector3 impact=transform.position;
   float mass=body.mass/floatPoints.Length;
   foreach(var local in floatPoints){
    Vector3 p=transform.TransformPoint(local);
    if(!water.TryGetWaterSurface(p,out float surface)||p.y>=surface)continue;
    wet=true;impact=p;
    float submerged=Mathf.Clamp01((surface-p.y)/Mathf.Max(.01f,immersionDepth));
    Vector3 velocity=body.GetPointVelocity(p);
    float up=Mathf.Max(0,mass*(-Physics.gravity.y*lift*submerged-velocity.y*damping*submerged));
    body.AddForceAtPosition(Vector3.up*up-new Vector3(velocity.x,0,velocity.z)*mass*damping*.3f*submerged,p);
   }
   if(wet&&!wasWet)water.ReportWaterImpact(impact,Mathf.Clamp01(body.linearVelocity.magnitude*.25f));
   wasWet=wet;
  }
 }
}
