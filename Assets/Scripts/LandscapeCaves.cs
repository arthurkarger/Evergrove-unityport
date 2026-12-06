using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Temporary release feature switch. Keep cave assets and saved sites intact.
  static readonly bool CavesEnabled=false;
  const float CaveRadius=3.3f;
  Vector3[] caveSites;
  readonly List<Vector3> activeCaveSites=new List<Vector3>();
  readonly List<Vector3> caveMouths=new List<Vector3>();
  bool CaveReserved(Vector3 p,float margin=0f){
   foreach(var q in activeCaveSites)if(GatherDistance(p,q)<CaveRadius+margin)return true;
   return false;
  }
  bool CaveSiteClear(Vector3 p,bool restoring){
   if(!ValidSavedPoint(p)||Vector2.Distance(new Vector2(p.x,p.z),new Vector2(-3,-1))<12f||
      Bank(p.x,p.z)<CaveRadius+2f||PathDistance(p.x,p.z)<CaveRadius+1.5f||
      GoldenRuinReserved(p,CaveRadius)||LighthouseReserved(p,CaveRadius)||BridgeReserved(p,CaveRadius)||
      blockers.IntersectsCircle(p,CaveRadius)||CaveReserved(p,8f)||DevCityReserved(p.x,p.z,CaveRadius))return false;
   float h=Ground(p.x,p.z);
   for(int z=-3;z<=3;z++)for(int x=-3;x<=3;x++){
    if(x*x+z*z>11)continue;
    var q=p+new Vector3(x,0,z);
    if(Bank(q.x,q.z)<2f||Path(q.x,q.z)||Mathf.Abs(Ground(q.x,q.z)-h)>.55f||
       PaintedPathAt(new Vector2Int(Mathf.RoundToInt(q.x),Mathf.RoundToInt(q.z)))!=0)return false;
   }
   foreach(var f in farm.Values)if(GatherDistance(p,new Vector3(f.x,0,f.z))<CaveRadius+.7f)return false;
   foreach(var lot in houseLots)if(GatherDistance(p,HouseDoor(lot))<CaveRadius+4f)return false;
   foreach(var q in occupied)if((q-new Vector2(p.x,p.z)).sqrMagnitude<2.7f*2.7f)return false;
   if(!restoring){
    if(player!=null&&GatherDistance(player.position,p)<CaveRadius+2f)return false;
    foreach(var d in gatherDrops)if(d.root!=null&&GatherDistance(p,d.point)<CaveRadius+.3f)return false;
   }
   return true;
  }
  int CaveVariant(Vector3 p){
   var b=BiomeAt(p.x,p.z);
   return b==Biome.Golden||b==Biome.Beach?1:b==Biome.Swamp||b==Biome.River?2:0;
  }
  Renderer[] CaveVisual(GameObject prefab,Transform parent){
   if(prefab==null)return new Renderer[0];
   var fit=Pivot("Cave mesh alignment",parent,Vector3.zero);
   var model=Instantiate(prefab,fit,false);
   var rs=model.GetComponentsInChildren<MeshRenderer>(true);
   if(rs.Length==0){Destroy(fit.gameObject);return new Renderer[0];}
   var b=BiomeMeshBounds(fit,rs);
   if(b.size.x<.01f||b.size.y<.01f||b.size.z<.01f){Destroy(fit.gameObject);return new Renderer[0];}
   float scale=4.8f/b.size.x;
   fit.localScale=Vector3.one*scale;
   fit.localPosition=new Vector3(-b.center.x,-b.min.y,-b.center.z)*scale;
   var marker=System.Array.Find(model.GetComponentsInChildren<Transform>(true),t=>t.name=="CaveMouthMarker");
   if(marker!=null){
    var direction=parent.InverseTransformPoint(marker.position);direction.y=0;
    if(direction.sqrMagnitude>.01f){
     var rotation=Quaternion.FromToRotation(direction.normalized,Vector3.back);
     fit.localPosition=rotation*fit.localPosition;fit.localRotation=rotation;
    }
   }
   foreach(var r in rs){
    var ms=r.sharedMaterials;
    for(int i=0;i<ms.Length;i++){
     string raw=ms[i]!=null?ms[i].name:"";
     ms[i]=AvatarMaterial(raw.Length>=7&&raw[0]=='C'?raw.Substring(1,6):"85877b");
    }
    r.sharedMaterials=ms;
   }
   foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
   return rs;
  }
  bool SpawnCave(Vector3 p,GameObject[,] prefabs){
   p.y=Ground(p.x,p.z)-.16f;
   int v=CaveVariant(p);
   var root=Pivot("Natural cave entrance",landscape,p);
   var r0=CaveVisual(prefabs[v,0],root);
   if(r0.Length==0){Destroy(root.gameObject);return false;}
   var r1=CaveVisual(prefabs[v,1],root);
   if(r1.Length>0){
    var lod=root.gameObject.AddComponent<LODGroup>();
    lod.fadeMode=LODFadeMode.None;
    lod.SetLODs(new[]{new LOD(.16f,r0),new LOD(.025f,r1)});
    lod.RecalculateBounds();
   }
   // Closed until interior generation ships: use existing movement blocker grid.
   // A single footprint avoids expensive mesh colliders or physics updates.
   blockers.Add(new Bounds(p+new Vector3(0,1.5f,0),new Vector3(4.85f,3.4f,3.9f)));
   activeCaveSites.Add(p);caveMouths.Add(p+new Vector3(0,0,-2.05f));
   return true;
  }
  void SpawnCaveEntrances(){
   if(!CavesEnabled||WebDemo||devCityActive||activeCaveSites.Count>0)return;
   var prefabs=new GameObject[3,2];
   for(int v=0;v<3;v++)for(int l=0;l<2;l++){
    prefabs[v,l]=Resources.Load<GameObject>("CaveArt/cave_"+v+"_lod"+l);
    if(prefabs[v,l]==null)return; // Never write incomplete cave state if art isn't published yet.
   }
   // Saves created while caves are disabled may deserialize an empty array.
   if(caveSites!=null&&caveSites.Length>0){
    foreach(var p in caveSites)if(activeCaveSites.Count<5&&CaveSiteClear(p,true))SpawnCave(p,prefabs);
    return;
   }
   int target=BeyondIsland?5:LargeIsland?4:3;
   var rng=new System.Random(unchecked(worldMap*1093+71291));
   var chosen=new List<Vector3>();
   for(int i=0;i<1800&&chosen.Count<target;i++){
    float extent=41f*IslandSizeScale;
    float x=((float)rng.NextDouble()*2-1)*extent,z=((float)rng.NextDouble()*2-1)*extent;
    var p=new Vector3(x,Ground(x,z),z);
    if(!CaveSiteClear(p,false))continue;
    if(SpawnCave(p,prefabs))chosen.Add(p);
   }
   caveSites=chosen.ToArray();
  }
  void DrawCavePrompt(){
   if(!CavesEnabled||player==null||HomeInside||CanoeActive||buildOpen||NearbyNpc()!=null)return;
   foreach(var p in caveMouths){
    if(GatherDistance(p,player.position)>1.8f)continue;
    var r=RequestPrompt(p+Vector3.up*.7f);if(r.width<=0)return;
    UiTile(CaveButton(),true);UiLabel(CaveButton(),"Entrar na caverna",uiDarkCenter);return;
   }
  }
 }
}
