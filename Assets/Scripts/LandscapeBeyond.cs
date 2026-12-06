using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  void PopulateWetlandPads(){
   var prefab=Resources.Load<GameObject>("BeyondArt/isle_lily_pad");if(prefab==null)return;
   var rng=new System.Random(unchecked(91813+worldMap*317));int n=0;
   var s=Island;float scale=s.sizeScale,z0=(-17f+2f*Mathf.Sin(s.phase))*scale,x0=s.RiverX(z0)-3.8f*scale;
   for(int i=0;i<450&&n<28;i++){
    float x=x0+((float)rng.NextDouble()*12-6)*scale,z=z0+((float)rng.NextDouble()*13-6.5f)*scale;
    if(BiomeAt(x,z)!=Biome.Swamp||Island.Coast(x,z)<5f||Island.Inland(x,z)>-.18f||Island.Inland(x,z)<-3.6f||Island.FordBlend(x,z)>.05f)continue;
    var p=new Vector2(x,z);if(occupied.AnyWithinSquared(p,1.5f))continue;
    var t=Pivot("Wetland lily pad",landscape,new Vector3(x,WaterY+.025f,z));t.localRotation=Quaternion.Euler(0,rng.Next(360),0);
    var obj=Instantiate(prefab,t,false);
    foreach(var col in obj.GetComponentsInChildren<Collider>(true))col.enabled=false;
    var renderers=obj.GetComponentsInChildren<MeshRenderer>(true);
    foreach(var rr in renderers){var ms=rr.sharedMaterials;for(int j=0;j<ms.Length;j++)ms[j]=ModelMaterial("isle_lily_pad",ms[j],j);rr.sharedMaterials=ms;rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
    RegisterStreamDecor(t,prefab,obj.transform,renderers,false);
    occupied.Add(p);n++;
   }
  }
 }
}
