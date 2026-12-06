using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  enum Biome { Beach,Forest,Meadow,River,Highland,Golden,Swamp }
  int biomeResourceDay;
  readonly string[] biomeNames={"Praia costeira","Floresta densa","Planícies verdes","Região fluvial","Terras altas","Bosque Dourado","Pântano Esmeralda"};
  // Smooth fields, not rigid square borders. Preserve the original village clearing.
  static float ForestField(float x,float z){
   float a=worldMap*.73f;
   return Mathf.Clamp01(.65f*Mathf.PerlinNoise(x*.038f+17+a,z*.038f+26)+.35f*Smooth(-4,30,-x));
  }
  static float HighlandField(float x,float z){
   float a=(worldMap-2)*.12f;
   float dx=x-22,dz=z-30;
   return Mathf.Clamp01(.76f*Mathf.Exp(-(dx*dx+dz*dz)/740f)+.24f*Mathf.PerlinNoise(x*.05f+7+a,z*.05f+15));
  }
  static float OuterHill(float x,float z)=>ProceduralIsland?0:Smooth(0,10,-OriginalCoast(x,z))*HighlandField(x,z)*2.2f;
  static Biome BiomeAt(float x,float z){if(ProceduralIsland)return NewBiomeAt(x,z);
   float coast=OriginalCoast(x,z)+9;
   if(coast<4.2f)return Biome.Beach;
   if(Inland(x,z)<5.4f)return Biome.River;
   if(Vector2.Distance(new Vector2(x,z),new Vector2(-3,-1))<12)return Biome.Meadow;
   if(HighlandField(x,z)>.55f)return Biome.Highland;
   if(ForestField(x,z)>.53f)return Biome.Forest;
   return Biome.Meadow;
  }
  static Color BiomeTerrainColor(float x,float z,float noise){if(ProceduralIsland)return NewBiomeColor(x,z,noise);
   Color meadow=Color.Lerp(C("78a34f"),C("a5bf70"),noise);
   Color forest=Color.Lerp(C("3e703f"),C("749a53"),noise);
   Color high=Color.Lerp(C("7e8970"),C("a8ab85"),noise);
   Color river=Color.Lerp(C("60935a"),C("90b97e"),noise);
   float center=Smooth(8,17,Vector2.Distance(new Vector2(x,z),new Vector2(-3,-1)));
   Color c=Color.Lerp(meadow,forest,Smooth(.44f,.62f,ForestField(x,z))*center);
   c=Color.Lerp(c,high,Smooth(.46f,.68f,HighlandField(x,z))*center);
   c=Color.Lerp(c,river,1-Smooth(3.8f,7.2f,Inland(x,z)));
   return Color.Lerp(c,Color.Lerp(C("b3b779"),C("d6cc91"),noise),1-Smooth(3.1f,6.1f,OriginalCoast(x,z)+9));
  }
  // Preserve FBX axis conversion and align the actual mesh foot, not its imported pivot.
  Bounds BiomeMeshBounds(Transform space,MeshRenderer[] renderers){
   Bounds b=new Bounds();bool first=true;
   foreach(var rr in renderers){
    var local=rr.localBounds;
    for(int x=0;x<2;x++)for(int y=0;y<2;y++)for(int z=0;z<2;z++){
     var q=new Vector3(x==0?local.min.x:local.max.x,y==0?local.min.y:local.max.y,z==0?local.min.z:local.max.z);
     q=space.InverseTransformPoint(rr.transform.TransformPoint(q));
     if(first){b=new Bounds(q,Vector3.zero);first=false;}else b.Encapsulate(q);
    }
   }
   return b;
  }
  readonly Dictionary<string,GameObject> biomePropPrefabs=new Dictionary<string,GameObject>();
  GameObject BiomePropPrefab(string name){
   if(biomePropPrefabs.TryGetValue(name,out var cached))return cached;
   var prefab=Resources.Load<GameObject>("TreeArt/"+name);
   if(prefab==null)prefab=Resources.Load<GameObject>("BeyondArt/"+name);
   if(prefab==null)prefab=Resources.Load<GameObject>("BiomeArt/"+name);
   if(prefab==null)prefab=Resources.Load<GameObject>("FarmArt/"+name);
   biomePropPrefabs.Add(name,prefab);return prefab;
  }
  bool BiomeProp(string name,Vector2 p,float scale,float rotation,bool solid){
   // Count skipped ornamental rocks toward their original decor quota to avoid respawn saturation.
   if((name.EndsWith("_rock")||name=="biome_rock")&&ResourceHash(new Vector3(p.x,0,p.y))%100u<50u)return true;
   string rockId=name=="isle_coastal_rock"?"rock_coastal":name=="isle_wood_rock"?"rock_wood":name=="isle_river_rock"?"rock_river":name=="isle_moss_rock"?"rock_moss":name=="biome_rock"?"rock_biome":null;
   var prefab=rockId==null?null:ArtPrefab(rockId);bool upgradedRock=prefab!=null;
   if(prefab==null)prefab=BiomePropPrefab(name);if(prefab==null)return false;
   bool palm=name=="biome_palm";
   if(palm&&(Coast(p.x,p.y)<2.15f||Inland(p.x,p.y)<4.2f))return false;
   var root=Pivot(name,landscape,new Vector3(p.x,Ground(p.x,p.y),p.y));
   var fit=Pivot("Grounded Blender model",root,Vector3.zero);
   var orientation=Pivot("Imported orientation",fit,Vector3.zero);
   var obj=Instantiate(prefab,orientation,false);
   // Do not reset imported localRotation: some FBX assets carry the Blender Z-up conversion there.
   var rs=obj.GetComponentsInChildren<MeshRenderer>(true);
   if(rs.Length==0){Destroy(root.gameObject);return false;}
   var b=BiomeMeshBounds(fit,rs);
   if(palm&&b.size.y<Mathf.Max(b.size.x,b.size.z)*.82f){
    bool alongX=b.size.x>b.size.z;
    Vector3 axis=alongX?Vector3.right:Vector3.forward;
    float positive=alongX?b.max.x:b.max.z,negative=alongX?-b.min.x:-b.min.z;
    if(negative>positive)axis=-axis;
    orientation.localRotation=Quaternion.FromToRotation(axis,Vector3.up);
    b=BiomeMeshBounds(fit,rs);
   }
   if(b.size.y<.0001f||float.IsNaN(b.size.sqrMagnitude)||float.IsInfinity(b.size.sqrMagnitude)){Destroy(root.gameObject);return false;}
   float factor=palm?3.25f*scale/b.size.y:scale;
   fit.localScale=Vector3.one*factor;
   // Keep the exported trunk origin horizontally; fit only the vertical contact.
   fit.localPosition=new Vector3(0,-b.min.y*factor+.012f,0);
   root.localRotation=Quaternion.Euler(0,rotation,0);
   foreach(var col in obj.GetComponentsInChildren<Collider>(true))col.enabled=false;
   foreach(var rr in rs){
    var ms=rr.sharedMaterials;
    for(int i=0;i<ms.Length;i++){string raw=ms[i]!=null?ms[i].name:"";string hex=raw.Length>=7&&raw[0]=='C'?raw.Substring(1,6):"739b50";ms[i]=upgradedRock?ModelMaterial(rockId,ms[i],i):raw.StartsWith("FLeaf_")||raw.StartsWith("FWood_")||raw.StartsWith("FFruit_")?TreeSurfaceMaterial(raw):AvatarMaterial(hex);}
    rr.sharedMaterials=ms;rr.enabled=true;
   }
   if(palm)RegisterTreeLod(name,prefab,rs,root.position);
   else if(!solid){RegisterDecorInstancingCandidates(rs);RegisterStreamDecor(root,prefab,obj.transform,rs,true);}
   if(solid)blockers.Add(new Bounds(root.position+Vector3.up*.6f,new Vector3(.7f*scale,1.2f,.7f*scale)));
   occupied.Add(p);return true;
  }
  void PopulateBiomes(){
   if(ProceduralIsland){PopulateProceduralDecor();return;}
   // New solid props only in newly opened terrain, keeping old save footprints clear.
   var rng=new System.Random(4187+worldMap*93);
   int[] count=new int[5],limits={28,28,18,32,22};
   for(int i=0;i<4200;i++){
    float x=(float)rng.NextDouble()*120-60,z=(float)rng.NextDouble()*112-56;
    var p=new Vector2(x,z);float bank=Bank(x,z);
    if(bank<1.4f||OriginalCoast(x,z)>-.8f)continue;
    var biome=BiomeAt(x,z);int b=(int)biome;
    if(count[b]>=limits[b])continue;
    if(occupied.AnyWithinSquared(p,5.3f)||!Walkable(new Vector3(x,0,z)))continue;
    string id=b==0?"biome_palm":b==1?"biome_fern":b==2?"biome_wildflowers":b==3?"biome_reeds":"biome_rock";
    bool solid=b==0||b==4;
    if(BiomeProp(id,p,.8f+(float)rng.NextDouble()*.45f,rng.Next(360),solid))count[b]++;
   }
   // Riverbank reeds also follow the existing inland water, below the buildable bank threshold.
   for(int i=0,added=0;i<1400&&added<30;i++){
    float x=(float)rng.NextDouble()*85-42.5f,z=(float)rng.NextDouble()*85-42.5f;
    float b=Inland(x,z);if(b<1.4f||b>2.6f||Coast(x,z)<6||OriginalCoast(x,z)<0)continue;
    var p=new Vector2(x,z);bool near=occupied.AnyWithinSquared(p,3.5f);
    if(!near&&BiomeProp("biome_reeds",p,.75f+(float)rng.NextDouble()*.45f,rng.Next(360),false))added++;
   }
   // Add removable trees to the new western woodland, without relocating legacy nodes.
   for(int i=0,added=0;i<1600&&added<35;i++){
    float x=(float)rng.NextDouble()*120-60,z=(float)rng.NextDouble()*112-56;var p=new Vector2(x,z);
    if(OriginalCoast(x,z)>-1||BiomeAt(x,z)!=Biome.Forest||!Free(p,3.4f))continue;
    if(Model(i%3==0?"pine":"tree",p,2.8f+(float)rng.NextDouble()*.8f,rng.Next(360))){occupied.Add(p);added++;}
   }
  }
  void RefreshBiomeResources(){
   if(!rootsReady||biomeResourceDay==day)return;
   // Keep uncollected resources and cap replenishment. Old saves load without a day marker.
   var rng=new System.Random(unchecked(6113+worldMap*1949+day*7919));
   for(int b=0;b<5;b++){
    int kind=4+b;if(kind==8)continue;int existing=0;foreach(var d in gatherDrops)if(d.kind==kind)existing++;
    int cap=LargeIsland?9:5;
    if(existing>=cap||Resources.Load<GameObject>("FarmArt/"+resourceIcons[kind])==null)continue;
    for(int i=0;i<(LargeIsland?4600:2800)&&existing<cap;i++){
     float x=((float)rng.NextDouble()*120-60)*IslandSizeScale,z=((float)rng.NextDouble()*112-56)*IslandSizeScale;
     var q=new Vector3(x,Ground(x,z),z);
     if((int)BiomeAt(x,z)!=b||Bank(x,z)<1.6f||!Walkable(q)||NpcNearPoint(q,1.3f))continue;
     bool near=gatherDrops.AnyWithin(q,2.5f,false);
     if(near||farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(x),Mathf.RoundToInt(z))))continue;
     int before=gatherDrops.Count;SpawnGatherDrop(kind,q);if(gatherDrops.Count>before)existing++;
    }
   }
   bool artReady=true;for(int i=4;i<9;i++)if(Resources.Load<GameObject>("FarmArt/"+resourceIcons[i])==null)artReady=false;
   if(artReady)biomeResourceDay=day;
  }
  int BiomeBugKind(Vector3 p,float bank){
   var b=BiomeAt(p.x,p.z);float r=UnityEngine.Random.value;
   if(b==Biome.River||b==Biome.Swamp)return BugKind(true);
   if(b==Biome.Golden)return r<.50f?3:r<.78f?1:0;
   if(b==Biome.Forest)return r<.55f?3:r<.8f?1:0;
   if(b==Biome.Highland)return r<.62f?3:4;
   if(b==Biome.Beach)return r<.7f?0:4;
   return BugKind(bank<3.5f);
  }
  void DrawBiomeHUD(){
   if(inventoryOpen||craftOpen||journalOpen||player==null)return;
   var s=Screen.safeArea;float k=UiScale;var r=new Rect(s.center.x/k-102,(Screen.height-s.yMax)/k+66,204,27);
   UiBox(r,UiPanelColor,8);UiLabel(r,BiomeLabel(BiomeAt(player.position.x,player.position.z)),uiSmall);
  }
  void InitBiomeIcons(){
   ItemArt("biome_coconut",p=>{p.Ell(50,55,34,36,"976943",-18);p.Ell(39,41,10,16,"b58b5d",-18);p.Ell(59,29,4,5,"5d412e");p.Ell(69,33,4,5,"5d412e");});
   ItemArt("biome_hardwood",p=>{p.Poly("835237",18,38,68,16,88,46,34,82);p.Ell(31,58,19,23,"dbaf7d",-25);p.Ell(31,58,12,16,"aa7045",-25);p.Ell(31,58,6,8,"deb183",-25);});
   ItemArt("biome_herb",p=>{p.Line(49,89,51,19,5,"557c43");for(int i=0;i<3;i++){p.Ell(35,30+i*17,13,8,"81b466",35);p.Ell(66,36+i*17,13,8,"60974e",-35);}});
   ItemArt("biome_clay",p=>{p.Poly("ba795c",14,61,29,33,61,21,88,51,74,78,36,83);p.Poly("dfa58a",29,33,61,21,74,42,43,51);});
   ItemArt("biome_copper",p=>{p.Poly("646f70",15,55,32,22,67,18,88,53,66,83,28,76);p.Poly("c17b50",28,41,49,25,65,44,44,59);p.Poly("dc9561",55,61,71,44,82,58,66,73);});
  }
 }
}
