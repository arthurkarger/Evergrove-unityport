using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  readonly Plane[] worldViewPlanes=new Plane[6];
  Matrix4x4 lastViewProjection;
  void RefreshViewPlanes(){
   var matrix=cam.projectionMatrix*cam.worldToCameraMatrix;
   if(matrix.Equals(lastViewProjection))return;
   lastViewProjection=matrix;GeometryUtility.CalculateFrustumPlanes(matrix,worldViewPlanes);
  }
  readonly Dictionary<Color,Material> residentPalette=new Dictionary<Color,Material>();
  Material SharedResidentMaterial(Color color){
   if(residentPalette.TryGetValue(color,out var m))return m;
   m=Copy("LandscapeLit");m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.18f);
   m.SetFloat("_Surface",0);m.SetFloat("_AlphaClip",0);
   m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.One);m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.Zero);
   m.SetFloat("_ZWrite",1);m.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Back);
   m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");m.DisableKeyword("_ALPHATEST_ON");
   m.DisableKeyword("_ALPHAPREMULTIPLY_ON");m.DisableKeyword("_ALPHAMODULATE_ON");
   m.SetOverrideTag("RenderType","Opaque");m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Geometry;
   m.SetShaderPassEnabled("ShadowCaster",true);residentPalette.Add(color,m);return m;
  }
 }
}
