using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Do not disable objects, colliders or shadow casters manually.
  bool NeedsFullSimulation(Vector3 position,float padding){
   if(cam==null||player==null||titleOpen||buildOpen)return true;
   Vector3 diff=position-player.position;diff.y=0;
   if(diff.sqrMagnitude<12f*12f)return true;
   Vector3 view=cam.WorldToViewportPoint(position+Vector3.up);
   float yMargin=padding/Mathf.Max(.01f,2f*cam.orthographicSize);
   float xMargin=yMargin/Mathf.Max(.01f,cam.aspect);
   return view.z>=cam.nearClipPlane-padding&&view.z<=cam.farClipPlane+padding&&
    view.x>=-xMargin&&view.x<=1f+xMargin&&view.y>=-yMargin&&view.y<=1f+yMargin;
  }
 }
}
