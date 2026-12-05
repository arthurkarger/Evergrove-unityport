using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  sealed class ResidentDetail {
   public SkinnedMeshRenderer renderer; public Mesh high,low;
   public string resource; public Matrix4x4[] bind; public int palette;
   public bool simplified;
  }
  readonly List<ResidentDetail> residentDetails=new List<ResidentDetail>();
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
  Mesh ReadOffscreenResident(ResidentDetail detail){
   Mesh mesh=null;
   try{
    var asset=Resources.Load<TextAsset>(detail.resource);if(asset==null)return null;
    using(var r=new BinaryReader(new MemoryStream(asset.bytes))){
     if(r.ReadUInt32()!=0x45564731||r.ReadInt32()!=detail.palette)return null;
     for(int i=0;i<detail.palette;i++)for(int j=0;j<3;j++)r.ReadSingle();
     int n=r.ReadInt32();if(n<3||n>=detail.high.vertexCount)return null;
     var vertices=new Vector3[n];var normals=new Vector3[n];var weights=new BoneWeight[n];
     for(int i=0;i<n;i++){
      vertices[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
      normals[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
      int a=r.ReadByte(),b=r.ReadByte();float w=r.ReadSingle();
      if(a>7||b>7||float.IsNaN(w)||w<0||w>1)throw new InvalidDataException("LOD weights");
      weights[i]=new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=w,weight1=1-w};
     }
     mesh=new Mesh{name="Offscreen resident",indexFormat=n<=65535?UnityEngine.Rendering.IndexFormat.UInt16:UnityEngine.Rendering.IndexFormat.UInt32};
     mesh.vertices=vertices;mesh.normals=normals;mesh.boneWeights=weights;mesh.bindposes=detail.bind;mesh.subMeshCount=detail.palette;
     for(int i=0;i<detail.palette;i++){
      int k=r.ReadInt32();if(k<0||k>3000000||k%3!=0)throw new InvalidDataException("LOD triangles");
      var tris=new int[k];for(int j=0;j<k;j++){tris[j]=r.ReadInt32();if(tris[j]<0||tris[j]>=n)throw new InvalidDataException("LOD index");}
      for(int j=0;j<k;j+=3){int temp=tris[j+1];tris[j+1]=tris[j+2];tris[j+2]=temp;}
      mesh.SetTriangles(tris,i,false);
     }
     if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("LOD length");
     mesh.RecalculateBounds();mesh.UploadMeshData(true);owned.Add(mesh);return mesh;
    }
   }catch(Exception e){if(mesh!=null)Destroy(mesh);Debug.LogWarning("Resident offscreen LOD: "+e.Message);return null;}
  }
  Mesh RegisterResidentDetail(SkinnedMeshRenderer renderer,Mesh mesh,string resource,Matrix4x4[] bind,int palette){
   if(!resource.StartsWith("ResidentArtV2/"))return null;
   var d=new ResidentDetail{renderer=renderer,high=mesh,resource="ResidentOffscreenLOD/"+resource.Substring("ResidentArtV2/".Length),bind=bind,palette=palette};
   // Load at spawn, not during camera movement.
   d.low=ReadOffscreenResident(d);if(d.low!=null)residentDetails.Add(d);return d.low;
  }
  void UpdateResidentMeshDetail(){
   if(cam==null||player==null||residentDetails.Count==0)return;
   RefreshViewPlanes();
   for(int i=residentDetails.Count-1;i>=0;i--){
    var d=residentDetails[i];if(d.renderer==null){residentDetails.RemoveAt(i);continue;}
    // Orthographic projection means visible distant objects are still full size.
    // Retain the original mesh for every visible character and generous margin.
    var b=d.renderer.bounds;b.Expand(d.simplified?5f:7f);
    bool simplify=!HomeInside&&!titleOpen&&!buildOpen&&
     (d.renderer.transform.position-(cinematicActive?cam.transform.position:player.position)).sqrMagnitude>144f&&
     (!GeometryUtility.TestPlanesAABB(worldViewPlanes,b)||(cinematicActive&&(d.renderer.transform.position-cam.transform.position).sqrMagnitude>900f));
    if(simplify==d.simplified)continue;
    d.renderer.sharedMesh=simplify?d.low:d.high;
    d.simplified=simplify;
   }
  }
 }
}
