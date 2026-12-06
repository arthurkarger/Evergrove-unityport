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
  // Logical LOD chunks. Never deactivate a tree or change renderer visibility;
  // collision, shadows, reflection probes and saved resource identity stay intact.
  const float TreeLodCellSize=12f;
  sealed class TreeLodRegion {
   public Vector2Int key;
   public readonly List<TreeLodActor> actors=new List<TreeLodActor>();
   public int farCount;
   public float cleanupAt;
  }
  readonly Dictionary<Vector2Int,TreeLodRegion> treeLodRegionIndex=new Dictionary<Vector2Int,TreeLodRegion>();
  readonly List<TreeLodRegion> treeLodRegions=new List<TreeLodRegion>();
  int treeLodActorCount;
  static Vector2Int TreeLodCell(Vector3 p)=>new Vector2Int(Mathf.FloorToInt(p.x/TreeLodCellSize),Mathf.FloorToInt(p.z/TreeLodCellSize));
  void AddTreeToLodRegion(TreeLodActor actor){
   var key=TreeLodCell(actor.position);
   if(!treeLodRegionIndex.TryGetValue(key,out var region)){
    region=new TreeLodRegion{key=key};treeLodRegionIndex.Add(key,region);treeLodRegions.Add(region);
   }
   region.actors.Add(actor);if(actor.level==2)region.farCount++;treeLodActorCount++;
  }
  void RemoveTreeFromLodRegion(TreeLodRegion region,int index){
   if(region.actors[index].level==2)region.farCount--;
   region.actors.RemoveAt(index);treeLodActorCount--;
  }
  static float TreeRegionDistanceSquared(Vector2Int key,Vector3 center){
   // Expand the grid by a small conservative margin for float boundaries.
   float x=key.x*TreeLodCellSize,z=key.y*TreeLodCellSize;
   float dx=center.x-Mathf.Clamp(center.x,x-.05f,x+TreeLodCellSize+.05f);
   float dz=center.z-Mathf.Clamp(center.z,z-.05f,z+TreeLodCellSize+.05f);
   return dx*dx+dz*dz;
  }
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
   // Use only on mobile and only for regular opaque shadow casters. The child
   // follows the original transform during wind-independent shakes and felling.
   if(LightweightRendering&&actor.originalShadow==ShadowCastingMode.On){
    var proxy=new GameObject("Tree shadow LOD");proxy.layer=renderer.gameObject.layer;proxy.transform.SetParent(renderer.transform,false);
    actor.shadowFilter=proxy.AddComponent<MeshFilter>();actor.shadowFilter.sharedMesh=asset.medium;
    actor.shadowRenderer=proxy.AddComponent<MeshRenderer>();actor.shadowRenderer.sharedMaterials=actor.mediumMaterials;
    actor.shadowRenderer.shadowCastingMode=ShadowCastingMode.ShadowsOnly;actor.shadowRenderer.receiveShadows=false;
    actor.shadowRenderer.lightProbeUsage=LightProbeUsage.Off;actor.shadowRenderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
    actor.shadowRenderer.enabled=false;
   }
   AddTreeToLodRegion(actor);
   UpdateTreeShadow(actor);
  }
  void UpdateTreeShadow(TreeLodActor tree){
   if(tree.shadowRenderer==null||tree.shadowFilter==null)return;
   // The Ultra preset keeps original shadows; Low has no sun shadows.
   // Far visible LODs already use the cheap mesh and need no second renderer.
   bool useProxy=tree.renderer.enabled&&titleQuality>0&&(titleQuality<3||(cinematicActive&&tree.level==1))&&tree.level<2;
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
  void UpdateTreeLods(){
   if(cam==null||player==null||HomeInside||Time.unscaledTime<nextTreeLod)return;
   // Spread a dense forest's visibility and shadow work over successive frames.
   int batches=cinematicActive||treeLodActorCount<64?1:3;
   treeLodBatch%=batches;
   float now=Time.unscaledTime;
   nextTreeLod=now+.12f/batches;
   Vector3 center=cinematicActive?cam.transform.position:titleOpen?focus:buildOpen?buildFocus:player.position;
   float baseNear=cinematicActive?(LightweightRendering?13f:20f):titleQuality==3?9f:6.5f;
   float baseFar=cinematicActive?(LightweightRendering?29f:42f):titleQuality==3?17f:13f;
   float farGuard=(baseFar+1)*(baseFar+1);
   for(int r=treeLodRegions.Count-1;r>=0;r--){
    var region=treeLodRegions[r];var actors=region.actors;
    // All trees already in the far mesh can retain that level outside its
    // hysteresis band. Cinematic mode always uses per-tree camera framing.
    bool settled=!cinematicActive&&region.farCount==actors.Count&&TreeRegionDistanceSquared(region.key,center)>farGuard;
    if(settled){
     // Prune destroyed harvestables periodically, not on every LOD tick.
     if(now>=region.cleanupAt){
      for(int j=actors.Count-1;j>=0;j--)if(actors[j].filter==null||actors[j].renderer==null)RemoveTreeFromLodRegion(region,j);
      region.cleanupAt=now+1.5f+Mathf.Abs((region.key.x*17+region.key.y*31)%13)*.07f;
     }
     if(actors.Count==0){treeLodRegionIndex.Remove(region.key);treeLodRegions.RemoveAt(r);}
     continue;
    }
    for(int i=actors.Count-1-treeLodBatch;i>=0;i-=batches){
    var tree=actors[i];if(tree.filter==null||tree.renderer==null){RemoveTreeFromLodRegion(region,i);continue;}
    // Hysteresis and all graphics thresholds are unchanged.
    Vector3 delta=tree.position-center;if(!cinematicActive)delta.y=0;float d=delta.sqrMagnitude;
    float near=baseNear,far=baseFar;
    if(cinematicActive){var v=cam.WorldToViewportPoint(tree.position+Vector3.up*2f);bool framed=v.z>0&&v.x>-.2f&&v.x<1.2f&&v.y>-.25f&&v.y<1.25f;if(!framed&&d>81f){near*=.60f;far*=.75f;}else if(framed&&Mathf.Abs(v.z-cinemaFocus)<5f){near+=3f;far+=5f;}}
    int level=tree.level;
    if(level==0){if(d>(near+1)*(near+1))level=d>(far+1)*(far+1)?2:1;}
    else if(level==1){if(d<(near-1)*(near-1))level=0;else if(d>(far+1)*(far+1))level=2;}
    else if(d<(far-1)*(far-1))level=d<(near-1)*(near-1)?0:1;
    if(level!=tree.level){
     tree.filter.sharedMesh=level==0?tree.asset.high:level==1?tree.asset.medium:tree.asset.far;
     tree.renderer.sharedMaterials=level==0?tree.highMaterials:level==1?tree.mediumMaterials:tree.farMaterials;
     if(tree.level==2)region.farCount--;
     if(level==2)region.farCount++;
     tree.level=level;
    }
    UpdateTreeShadow(tree);
    }
    if(actors.Count==0){treeLodRegionIndex.Remove(region.key);treeLodRegions.RemoveAt(r);}
   }
   UpdateFruitLods(center,treeLodBatch,batches);
   treeLodBatch=(treeLodBatch+1)%batches;
  }
 }
}
