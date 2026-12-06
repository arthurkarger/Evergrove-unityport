using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Opt-in comparison exclusively in developer islands. Original renderers
  // are preserved and restored; this is not a replacement for measured parity.
  const int DecorBatchCapacity=128;
  readonly List<MeshRenderer> decorCandidates=new List<MeshRenderer>();
  sealed class DecorBatch {
   public Mesh mesh;public RenderParams parameters;
   public Matrix4x4[] matrices;public MeshRenderer[] originals;
  }
  readonly List<DecorBatch> decorBatches=new List<DecorBatch>();
  bool decorInstancingRequested,decorBatchesReady;
  int decorInstancedCount;
  void RegisterDecorInstancingCandidates(MeshRenderer[] renderers){
   if(WebDemo)return;
   foreach(var r in renderers)if(r!=null)decorCandidates.Add(r);
  }
  void ToggleDecorInstancing(){
   if(!DeveloperWorld)return;
   if(!SystemInfo.supportsInstancing){developerNotice="Instancing indisponível neste dispositivo.";return;}
   decorInstancingRequested=!decorInstancingRequested;
   RestoreDecorRenderers();
   developerNotice=decorInstancingRequested?"Instancing experimental ativado.":"Instancing desativado.";
  }
  void RestoreDecorRenderers(){
   foreach(var batch in decorBatches)foreach(var r in batch.originals)if(r!=null)r.forceRenderingOff=false;
   decorBatches.Clear();decorBatchesReady=false;decorInstancedCount=0;
  }
  void PrepareDecorBatches(){
   for(int i=decorCandidates.Count-1;i>=0;i--)if(decorCandidates[i]==null)decorCandidates.RemoveAt(i);
   var groups=new Dictionary<(Mesh,Material,Vector2Int,int,uint,ShadowCastingMode,bool,LightProbeUsage,ReflectionProbeUsage),List<MeshRenderer>>();
   foreach(var r in decorCandidates){
    if(r==null||!r.enabled||!r.gameObject.activeInHierarchy||r.forceRenderingOff||r.HasPropertyBlock()||r.isPartOfStaticBatch||r.probeAnchor!=null)continue;
    var f=r.GetComponent<MeshFilter>();if(f==null||f.sharedMesh==null||f.sharedMesh.subMeshCount!=1)continue;
    var mats=r.sharedMaterials;if(mats.Length!=1||mats[0]==null)continue;
    var m=mats[0];if(!m.enableInstancing||m.renderQueue>2500||r.lightmapIndex>=0&&r.lightmapIndex<65534)continue;
    if(m.shader==null||(m.shader.name!="Universal Render Pipeline/Lit"&&m.shader.name!="Evergrove/Foliage"))continue;
    if(r.lightProbeUsage!=LightProbeUsage.Off&&r.lightProbeUsage!=LightProbeUsage.BlendProbes)continue;
    if(r.reflectionProbeUsage!=ReflectionProbeUsage.Off&&r.reflectionProbeUsage!=ReflectionProbeUsage.Simple)continue;
    var p=r.bounds.center;var cell=new Vector2Int(Mathf.FloorToInt(p.x/16),Mathf.FloorToInt(p.z/16));
    var key=(f.sharedMesh,m,cell,r.gameObject.layer,r.renderingLayerMask,r.shadowCastingMode,r.receiveShadows,r.lightProbeUsage,r.reflectionProbeUsage);
    if(!groups.TryGetValue(key,out var group))groups.Add(key,group=new List<MeshRenderer>());
    group.Add(r);
   }
   foreach(var pair in groups){
    var g=pair.Value;if(g.Count<2)continue;
    for(int start=0;start<g.Count;start+=DecorBatchCapacity){
     int n=Mathf.Min(DecorBatchCapacity,g.Count-start);if(n<2)continue;
     var renderers=new MeshRenderer[n];var matrices=new Matrix4x4[n];var first=g[start];var bounds=first.bounds;
     for(int i=0;i<n;i++){var r=g[start+i];renderers[i]=r;matrices[i]=r.localToWorldMatrix;bounds.Encapsulate(r.bounds);}
     bounds.Expand(1f); // keep shader wind displacement within conservative group bounds
     var rp=new RenderParams(first.sharedMaterial){camera=cam,layer=first.gameObject.layer,renderingLayerMask=first.renderingLayerMask,shadowCastingMode=first.shadowCastingMode,receiveShadows=first.receiveShadows,lightProbeUsage=first.lightProbeUsage,reflectionProbeUsage=first.reflectionProbeUsage,worldBounds=bounds};
     decorBatches.Add(new DecorBatch{mesh=pair.Key.Item1,parameters=rp,matrices=matrices,originals=renderers});
    }
   }
   decorBatchesReady=true;
  }
  void RenderDecorInstancing(){
   // Preserve other cameras, probes, building transforms and all normal player worlds.
   bool allowed=decorInstancingRequested&&DeveloperWorld&&SystemInfo.supportsInstancing&&!HomeInside&&!titleOpen&&!cinematicActive&&!buildOpen&&pausePage==0&&!(titleQuality==3&&!LightweightRendering);
   if(!allowed){if(decorBatchesReady)RestoreDecorRenderers();return;}
   try{
    if(!decorBatchesReady)PrepareDecorBatches();
    decorInstancedCount=0;
    foreach(var b in decorBatches){
     bool intact=true;
     foreach(var r in b.originals)if(r==null||!r.enabled||!r.gameObject.activeInHierarchy){intact=false;break;}
     if(!intact){foreach(var r in b.originals)if(r!=null)r.forceRenderingOff=false;continue;}
     Graphics.RenderMeshInstanced(b.parameters,b.mesh,0,b.matrices);
     foreach(var r in b.originals)if(!r.forceRenderingOff)r.forceRenderingOff=true;
     decorInstancedCount+=b.matrices.Length;
    }
   }catch(Exception e){
    decorInstancingRequested=false;RestoreDecorRenderers();
    Debug.LogWarning("Evergrove decor instancing fallback: "+e.Message);
   }
  }
 }
}
