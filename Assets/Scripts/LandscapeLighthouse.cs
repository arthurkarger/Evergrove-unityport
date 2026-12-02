using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  bool lighthousePlaced;
  Vector3 lighthousePoint;
  float lighthouseYaw;
  Transform lighthouseRoot;
  const float LighthouseRadius=2.35f;
  bool LighthouseReserved(Vector3 p,float margin=0f)=>lighthousePlaced&&GatherDistance(p,lighthousePoint)<LighthouseRadius+margin;

  bool LighthouseTerrain(Vector3 p){
   float coast=Coast(p.x,p.z),inland=Inland(p.x,p.z);
   if(coast<2.75f||coast>7f||inland<coast+1.1f||Path(p.x,p.z)||p.y<WaterY+.06f)return false;
   if(Mathf.Abs(p.x)>Extent-4||Mathf.Abs(p.z)>Extent-4)return false;
   // Full dry footprint and a walkable annulus; no placement on river mouths or cliffs.
   for(int i=0;i<12;i++){
    float a=i*Mathf.PI/6;var q=p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*2.1f;
    float height=Ground(q.x,q.z);
    if(Bank(q.x,q.z)<1.3f||height<WaterY+.015f||Mathf.Abs(height-p.y)>.46f)return false;
   }
   return true;
  }
  bool LighthouseClear(Vector3 p){
   if(DevCityReserved(p.x,p.z,LighthouseRadius)||!LighthouseTerrain(p)||GoldenRuinReserved(p,3f)||blockers.IntersectsCircle(p,LighthouseRadius)||BridgeReserved(p,LighthouseRadius))return false;
   foreach(var f in farm.Values)if(GatherDistance(p,new Vector3(f.x,0,f.z))<LighthouseRadius+.8f)return false;
   foreach(var c in placedCrafts)if(GatherDistance(p,c.position)<LighthouseRadius+1.4f)return false;
   foreach(var b in benchPoints)if(GatherDistance(p,b)<LighthouseRadius+.8f)return false;
   foreach(var d in gatherDrops)if(d.root!=null&&GatherDistance(p,d.point)<LighthouseRadius+.25f)return false;
   if(player!=null&&GatherDistance(p,player.position)<LighthouseRadius+.6f)return false;
   // Do not erase decorative rocks, palms or other existing scenery.
   foreach(var q in occupied)if(Vector2.Distance(q,new Vector2(p.x,p.z))<LighthouseRadius+.4f)return false;
   return true;
  }
  bool FindLighthouse(){
   // Choose one of four remote coastal corners from the map seed. Prefer its
   // outermost dry beach, not the river bank, and fall back to other corners.
   int quadrant=(int)((uint)worldMap%4u);
   Vector2 preferred=new Vector2((quadrant&1)==0?-1:1,(quadrant&2)==0?-1:1).normalized;
   float best=float.NegativeInfinity;Vector3 winner=Vector3.zero;
   float extent=Extent-4;
   for(float z=-extent;z<=extent;z+=1.25f)for(float x=-extent;x<=extent;x+=1.25f){
    float coast=Coast(x,z);
    if(coast<2.75f||coast>7f||Inland(x,z)<coast+1.1f)continue;
    Vector2 v=new Vector2(x,z);
    if(v.magnitude<25f*IslandSizeScale)continue;
    float score=v.magnitude+Vector2.Dot(v.normalized,preferred)*12f*IslandSizeScale-Mathf.Abs(coast-4.2f)*2;
    if(score<=best)continue;
    var p=new Vector3(x,Ground(x,z),z);
    if(!LighthouseClear(p))continue;
    best=score;winner=p;
   }
   if(float.IsNegativeInfinity(best))return false;
   lighthousePoint=winner;lighthousePlaced=true;
   // Orient entrance roughly inland, using the local coastline gradient.
   float dx=Coast(winner.x+1,winner.z)-Coast(winner.x-1,winner.z);
   float dz=Coast(winner.x,winner.z+1)-Coast(winner.x,winner.z-1);
   lighthouseYaw=Mathf.Atan2(dx,dz)*Mathf.Rad2Deg;
   return true;
  }
  void RestoreLighthouse(RootsSave s){
   lighthousePlaced=s.lighthousePlaced&&ValidSavedPoint(s.lighthousePoint)&&FiniteSaveValue(s.lighthouseYaw);
   if(lighthousePlaced){lighthousePoint=s.lighthousePoint;lighthousePoint.y=Ground(lighthousePoint.x,lighthousePoint.z);lighthouseYaw=s.lighthouseYaw;}
  }
  MeshRenderer[] LighthouseModel(GameObject asset,Transform parent){
   var root=Pivot("Lighthouse mesh",parent,Vector3.zero);
   var model=Instantiate(asset,root,false);
   var renderers=model.GetComponentsInChildren<MeshRenderer>(true);
   if(renderers.Length==0){Destroy(root.gameObject);return renderers;}
   // The two exports use the same original ground origin; fit only Y.
   var bounds=BiomeMeshBounds(root,renderers);
   root.localPosition=Vector3.up*(-bounds.min.y-.18f);
   foreach(var rr in renderers){
    var ms=rr.sharedMaterials;
    for(int i=0;i<ms.Length;i++){
     string raw=ms[i]!=null?ms[i].name:"";
     ms[i]=AvatarMaterial(raw.Length>=7&&raw[0]=='C'?raw.Substring(1,6):"d6cbb1");
    }
    rr.sharedMaterials=ms;
   }
   foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
   return renderers;
  }
  void SpawnAbandonedLighthouse(){
   if(WebDemo||lighthouseRoot!=null)return;
   var asset=Resources.Load<GameObject>("CoastalArt/abandoned_lighthouse");
   if(asset==null)return;
   if(lighthousePlaced&&!LighthouseTerrain(lighthousePoint))lighthousePlaced=false;
   if(!lighthousePlaced&&!FindLighthouse())return;
   lighthouseRoot=Pivot("Abandoned coastal lighthouse",landscape,lighthousePoint);
   lighthouseRoot.localRotation=Quaternion.Euler(0,lighthouseYaw,0);
   var near=LighthouseModel(asset,lighthouseRoot);
   if(near.Length==0){Destroy(lighthouseRoot.gameObject);lighthouseRoot=null;lighthousePlaced=false;return;}
   var farAsset=Resources.Load<GameObject>("CoastalArt/abandoned_lighthouse_lod");
   if(farAsset!=null){
    var far=LighthouseModel(farAsset,lighthouseRoot);
    if(far.Length>0){
     var lod=lighthouseRoot.gameObject.AddComponent<LODGroup>();
     lod.SetLODs(new[]{new LOD(.18f,near),new LOD(.015f,far)});
     lod.RecalculateBounds();
    }
   }
   // Round foundation approximated with overlapping axis-aligned blockers:
   // preserve the beach route around it without expensive mesh colliders.
   blockers.Add(new Bounds(lighthousePoint+Vector3.up*.9f,new Vector3(3.45f,1.8f,2.35f)));
   blockers.Add(new Bounds(lighthousePoint+Vector3.up*.9f,new Vector3(2.35f,1.8f,3.45f)));
   if(player!=null&&!Walkable(player.position)&&LighthouseReserved(player.position)){
    for(int i=0;i<24;i++){
     float a=i*Mathf.PI/12;
     var p=lighthousePoint+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*2.7f;
     if(!Walkable(p))continue;
     p.y=WalkingGround(p)+.025f;player.position=p;break;
    }
   }
   // Deliberately no operating lamp, entrance, quest or reward yet.
  }
 }
}
