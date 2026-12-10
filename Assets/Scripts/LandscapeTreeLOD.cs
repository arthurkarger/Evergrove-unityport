using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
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
   public int shadowLevel=-2;public int level;public Vector3 position;
   public MeshFilter shadowFilter;public MeshRenderer shadowRenderer;public ShadowCastingMode originalShadow;
  }
  readonly Dictionary<string,TreeLodAsset> treeLodAssets=new Dictionary<string,TreeLodAsset>();
  readonly List<TreeLodActor> treeLodActors=new List<TreeLodActor>();
  float nextTreeLod;
  int treeLodBatch;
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
   // Fruit trees use their own seasonal LOD controller, sharing these validated assets.
   if(original==null)return null;
   var medium=Resources.Load<GameObject>("TreeLOD/medium/"+id);
   var far=Resources.Load<GameObject>("TreeLOD/far/"+id);
   if(medium==null)medium=Resources.Load<GameObject>("BeyondArt/LOD/medium/"+id);
   if(far==null)far=Resources.Load<GameObject>("BeyondArt/LOD/far/"+id);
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
   var actor=new TreeLodActor{filter=filter,renderer=renderer,asset=asset,highMaterials=materials,mediumMaterials=OrderedTreeMaterials(materials,asset.mediumOrder),farMaterials=OrderedTreeMaterials(materials,asset.farOrder),position=position,originalShadow=renderer.shadowCastingMode};
   treeLodActors.Add(actor);
   UpdateTreeShadow(actor);
  }
  void UpdateTreeShadow(TreeLodActor tree){
   if(!LightweightRendering||tree.originalShadow!=ShadowCastingMode.On||tree.renderer==null)return;
   // The Ultra preset keeps original shadows; Low has no sun shadows.
   // Far visible LODs already use the cheap mesh and need no second renderer.
   bool useProxy=tree.renderer.enabled&&titleQuality>0&&(titleQuality<3||(cinematicActive&&tree.level==1))&&tree.level<2;
   // Do not allocate shadow-only hierarchy in Low or for far trees.
   if(useProxy&&tree.shadowRenderer==null){
    var proxy=new GameObject("Tree shadow LOD");proxy.layer=tree.renderer.gameObject.layer;proxy.transform.SetParent(tree.renderer.transform,false);
    tree.shadowFilter=proxy.AddComponent<MeshFilter>();
    tree.shadowRenderer=proxy.AddComponent<MeshRenderer>();
    tree.shadowRenderer.shadowCastingMode=ShadowCastingMode.ShadowsOnly;tree.shadowRenderer.receiveShadows=false;
    tree.shadowRenderer.lightProbeUsage=LightProbeUsage.Off;tree.shadowRenderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
    tree.shadowRenderer.enabled=false;tree.shadowLevel=-2;
   }
   if(tree.shadowRenderer==null||tree.shadowFilter==null)return;
   int shadowLevel=useProxy?tree.level:-1;
   if(tree.shadowLevel==shadowLevel)return;
   tree.shadowLevel=shadowLevel;
   if(useProxy){
    Mesh mesh=tree.level==0?tree.asset.medium:tree.asset.far;
    if(tree.shadowFilter.sharedMesh!=mesh){tree.shadowFilter.sharedMesh=mesh;tree.shadowRenderer.sharedMaterials=tree.level==0?tree.mediumMaterials:tree.farMaterials;}
    if(tree.renderer.shadowCastingMode!=ShadowCastingMode.Off)tree.renderer.shadowCastingMode=ShadowCastingMode.Off;
   }else if(tree.renderer.shadowCastingMode!=tree.originalShadow)tree.renderer.shadowCastingMode=tree.originalShadow;
   if(tree.shadowRenderer.enabled!=useProxy)tree.shadowRenderer.enabled=useProxy;
  }
  static int TreeLevel(int previous,float squaredDistance,float near,float far){
   float enterNear=previous==0?near+1:near-1;
   if(previous==0?squaredDistance<=enterNear*enterNear:squaredDistance<enterNear*enterNear)return 0;
   float enterFar=previous==2?far-1:far+1;
   return (previous==2?squaredDistance>=enterFar*enterFar:squaredDistance>enterFar*enterFar)?2:1;
  }
  void UpdateTreeLods(){
   if(cam==null||player==null||HomeInside||Time.unscaledTime<nextTreeLod)return;
   // Spread a dense forest's visibility and shadow work over successive frames.
   int batches=treeLodActors.Count+detailFruit.Count<64?1:3;
   treeLodBatch%=batches;
   nextTreeLod=Time.unscaledTime+.12f/batches;
   Vector3 center=cinematicActive?cam.transform.position:titleOpen?focus:buildOpen?buildFocus:player.position;
   float baseNear=cinematicActive?(LightweightRendering?13f:20f):titleQuality==3?9f:6.5f,baseFar=cinematicActive?(LightweightRendering?29f:42f):titleQuality==3?17f:13f;
   for(int i=treeLodActors.Count-1-treeLodBatch;i>=0;i-=batches){
    var tree=treeLodActors[i];if(tree.filter==null||tree.renderer==null){treeLodActors.RemoveAt(i);continue;}
    // Hysteresis prevents rapid mesh toggling while crossing a boundary.
    Vector3 delta=tree.position-center;if(!cinematicActive)delta.y=0;float d=delta.sqrMagnitude;
    float near=baseNear,far=baseFar;
    if(cinematicActive){var v=cam.WorldToViewportPoint(tree.position+Vector3.up*2f);bool framed=v.z>0&&v.x>-.2f&&v.x<1.2f&&v.y>-.25f&&v.y<1.25f;if(!framed&&d>81f){near*=.60f;far*=.75f;}else if(framed&&Mathf.Abs(v.z-cinemaFocus)<5f){near+=3f;far+=5f;}}
    int level=TreeLevel(tree.level,d,near,far);
    if(level!=tree.level){
     tree.filter.sharedMesh=level==0?tree.asset.high:level==1?tree.asset.medium:tree.asset.far;
     tree.renderer.sharedMaterials=level==0?tree.highMaterials:level==1?tree.mediumMaterials:tree.farMaterials;
     tree.level=level;
    }
    UpdateTreeShadow(tree);
   }
   UpdateFruitLods(center,treeLodBatch,batches);
   treeLodBatch=(treeLodBatch+1)%batches;
  }
 }
}
