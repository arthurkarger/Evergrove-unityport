using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Original Blender meshes remain the close-up level. A lower level retains
  // every leaf, branch, material and seeded position, but samples fewer vertices.
  sealed class TreeLodAsset {
   public Mesh high,medium,far;
   public int[] mediumOrder,farOrder;
  }
  sealed class TreeLodActor {
   public MeshFilter filter; public MeshRenderer renderer;public TreeLodAsset asset;
   public Material[] highMaterials,mediumMaterials,farMaterials;
   public int level;public Vector3 position;
  }
  readonly Dictionary<string,TreeLodAsset> treeLodAssets=new Dictionary<string,TreeLodAsset>();
  readonly List<TreeLodActor> treeLodActors=new List<TreeLodActor>();
  float nextTreeLod;
  static int[] TreeMaterialOrder(MeshRenderer original,MeshRenderer lod){
   var src=original.sharedMaterials;var dst=lod.sharedMaterials;
   if(src.Length!=dst.Length)return null;
   var order=new int[dst.Length];var used=new bool[src.Length];
   for(int i=0;i<dst.Length;i++){
    if(dst[i]==null)return null;
    int index=-1;
    for(int j=0;j<src.Length;j++)if(!used[j]&&src[j]!=null&&src[j].name==dst[i].name){index=j;break;}
    if(index<0)return null;order[i]=index;used[index]=true;
   }
   return order;
  }
  static Material[] OrderedTreeMaterials(Material[] high,int[] order){
   var result=new Material[order.Length];for(int i=0;i<order.Length;i++)result[i]=high[order[i]];return result;
  }
  static bool CompatibleTreeMesh(Mesh high,Mesh lod){
   if(high==null||lod==null||high.subMeshCount!=lod.subMeshCount||lod.vertexCount>=high.vertexCount)return false;
   var h=high.bounds;var l=lod.bounds;float scale=Mathf.Max(.001f,h.size.magnitude);
   return (h.center-l.center).magnitude<scale*.05f&&(h.size-l.size).magnitude<scale*.09f;
  }
  TreeLodAsset GetTreeLodAsset(string id,GameObject original){
   if(treeLodAssets.TryGetValue(id,out var cached))return cached;
   treeLodAssets[id]=null;
   // Fruit trees use a separate per-season mesh morph; never replace that mesh.
   if(id=="fruit_tree"||original==null)return null;
   var medium=Resources.Load<GameObject>("TreeLOD/medium/"+id);
   var far=Resources.Load<GameObject>("TreeLOD/far/"+id);
   if(medium==null||far==null)return null;
   var h=original.GetComponentsInChildren<MeshRenderer>(true);
   var m=medium.GetComponentsInChildren<MeshRenderer>(true);
   var f=far.GetComponentsInChildren<MeshRenderer>(true);
   if(h.Length!=1||m.Length!=1||f.Length!=1)return null;
   var hf=h[0].GetComponent<MeshFilter>();var mf=m[0].GetComponent<MeshFilter>();var ff=f[0].GetComponent<MeshFilter>();
   if(hf==null||mf==null||ff==null)return null;
   if(!CompatibleTreeMesh(hf.sharedMesh,mf.sharedMesh)||!CompatibleTreeMesh(hf.sharedMesh,ff.sharedMesh))return null;
   var mo=TreeMaterialOrder(h[0],m[0]);var fo=TreeMaterialOrder(h[0],f[0]);if(mo==null||fo==null)return null;
   var result=new TreeLodAsset{high=hf.sharedMesh,medium=mf.sharedMesh,far=ff.sharedMesh,mediumOrder=mo,farOrder=fo};
   treeLodAssets[id]=result;return result;
  }
  void RegisterTreeLod(string id,GameObject original,MeshRenderer[] renderers,Vector3 position){
   if(renderers.Length!=1)return;
   var asset=GetTreeLodAsset(id,original);if(asset==null)return;
   var renderer=renderers[0];var filter=renderer.GetComponent<MeshFilter>();
   if(filter==null||filter.sharedMesh!=asset.high)return;
   var materials=renderer.sharedMaterials;if(materials.Length!=asset.mediumOrder.Length)return;
   treeLodActors.Add(new TreeLodActor{filter=filter,renderer=renderer,asset=asset,highMaterials=materials,mediumMaterials=OrderedTreeMaterials(materials,asset.mediumOrder),farMaterials=OrderedTreeMaterials(materials,asset.farOrder),position=position});
  }
  void UpdateTreeLods(){
   if(cam==null||player==null||HomeInside||Time.unscaledTime<nextTreeLod)return;
   nextTreeLod=Time.unscaledTime+.12f;
   Vector3 center=titleOpen?focus:buildOpen?buildFocus:player.position;
   for(int i=treeLodActors.Count-1;i>=0;i--){
    var tree=treeLodActors[i];if(tree.filter==null||tree.renderer==null){treeLodActors.RemoveAt(i);continue;}
    // Hysteresis prevents rapid mesh toggling while crossing a boundary.
    Vector3 delta=tree.position-center;delta.y=0;float d=delta.sqrMagnitude;
    float near=titleQuality==3?9f:6.5f,far=titleQuality==3?17f:13f;
    int level=tree.level;
    if(level==0){if(d>(near+1)*(near+1))level=d>(far+1)*(far+1)?2:1;}
    else if(level==1){if(d<(near-1)*(near-1))level=0;else if(d>(far+1)*(far+1))level=2;}
    else if(d<(far-1)*(far-1))level=d<(near-1)*(near-1)?0:1;
    if(level==tree.level)continue;
    tree.filter.sharedMesh=level==0?tree.asset.high:level==1?tree.asset.medium:tree.asset.far;
    tree.renderer.sharedMaterials=level==0?tree.highMaterials:level==1?tree.mediumMaterials:tree.farMaterials;
    tree.level=level;
   }
  }
 }
}
