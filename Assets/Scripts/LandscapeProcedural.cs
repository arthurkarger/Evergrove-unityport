using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Keep existing island geometry immutable. New map IDs encode river layout v2.
  const int RiverSeedOffset=900000,LargeSeedOffset=1800000,BeyondSeedOffset=2700000,NavigationSeedOffset=3600000,WhiteFieldsSeedOffset=4500000;
  static bool WhiteFieldsIsland=>worldMap>=WhiteFieldsSeedOffset+10000;
  static bool ValidIslandId(int id)=>(id>=0&&id<=4)||(id>=10000&&id<=900000)||(id>=910000&&id<=1800000)||(id>=1810000&&id<=2700000)||(id>=2710000&&id<=3600000)||(id>=3610000&&id<=4500000)||(id>=4510000&&id<=5400000);
  static bool LargeIsland=>worldMap>=LargeSeedOffset+10000;
  static bool BeyondIsland=>worldMap>=BeyondSeedOffset+10000;
  static float IslandSizeScale=>WhiteFieldsIsland?2.20f:BeyondIsland?1.82f:LargeIsland?1.4f:1f;
  static bool ProceduralIsland=>worldMap>=10000;
  static IslandShape cachedIsland;
  static IslandShape Island {get {if(cachedIsland==null||cachedIsland.seed!=worldMap)cachedIsland=new IslandShape(worldMap);return cachedIsland;}}
  readonly int[] islandChoices=new int[4];
  readonly HashSet<int> seenIslandChoices=new HashSet<int>();
  void RerollIslands(){
   selectedMap=1;
   for(int i=0;i<4;i++){
    if(mapPreviews[i]!=null){owned.Remove(mapPreviews[i]);Destroy(mapPreviews[i]);mapPreviews[i]=null;}
    int seed;do{seed=UnityEngine.Random.Range(WebDemo?LargeSeedOffset+10000:WhiteFieldsSeedOffset+10000,WebDemo?LargeSeedOffset+900001:WhiteFieldsSeedOffset+900001);}while(!seenIslandChoices.Add(seed));
    islandChoices[i]=seed;
   }
   EnsureMapPreviews();
  }
  sealed class IslandShape {
   public readonly int seed;
   public readonly float rx,rz,angle,phase,phase2,lakeX,lakeZ,lakeRX,lakeRZ,riverWidth,riverBend,forestAngle,jungleAngle,relief,noiseX,noiseZ;
   public readonly bool fullRiver;
   public readonly float sizeScale;
   readonly float southFord,northFord;
   public IslandShape(int id){
    seed=id;fullRiver=id>=RiverSeedOffset+10000;sizeScale=id>=WhiteFieldsSeedOffset+10000?2.20f:id>=BeyondSeedOffset+10000?1.82f:id>=LargeSeedOffset+10000?1.4f:1f;
    var r=new System.Random(id>=WhiteFieldsSeedOffset+10000?id-WhiteFieldsSeedOffset:id>=NavigationSeedOffset+10000?id-NavigationSeedOffset:id>=BeyondSeedOffset+10000?id-BeyondSeedOffset:id>=LargeSeedOffset+10000?id-LargeSeedOffset:fullRiver?id-RiverSeedOffset:id);
    float Range(float a,float b)=>a+(float)r.NextDouble()*(b-a);
    rx=Range(38,48);rz=Range(31,42);angle=Range(-.7f,.7f);phase=Range(0,6.28f);phase2=Range(0,6.28f);
    lakeX=Range(13,23);lakeZ=Range(5,17);lakeRX=Range(4.8f,8.5f);lakeRZ=Range(4.6f,8.4f);
    riverWidth=Range(1.5f,2.4f)*(id>=NavigationSeedOffset+10000?1.55f:1f);riverBend=Range(2.6f,6.5f);
    forestAngle=Range(2.35f,3.85f);jungleAngle=Range(.45f,1.45f);relief=Range(.75f,1.3f);
    noiseX=Range(10,180);noiseZ=Range(10,180);
    if(fullRiver){
     lakeX=Mathf.Lerp(14f,19f,(lakeX-13f)/10f);lakeZ=Mathf.Lerp(3f,9f,(lakeZ-5f)/12f);
     // Find dry approaches on both sides, away from the lake and ocean.
     southFord=FindFord(-1);northFord=FindFord(1);
    }else{southFord=northFord=float.NaN;}
   }
   public float Coast(float x,float z)=>sizeScale*CoastLocal(x/sizeScale,z/sizeScale);
   float CoastLocal(float x,float z){
    float c=Mathf.Cos(angle),s=Mathf.Sin(angle),u=(x*c-z*s)/rx,v=(x*s+z*c)/rz;
    float a=Mathf.Atan2(v,u);
    float lobes=4.4f*Mathf.Sin(3*a+phase)+2.1f*Mathf.Cos(5*a+phase2)+.85f*Mathf.Sin(9*a-phase);
    return (1-Mathf.Sqrt(u*u+v*v))*Mathf.Min(rx,rz)+lobes;
   }
   public float RiverX(float z)=>sizeScale*RiverXLocal(z/sizeScale);
   float RiverXLocal(float z){
    float t=z-lakeZ;
    if(!fullRiver)return lakeX+riverBend*Mathf.Sin(t*.12f)+2.2f*Mathf.Sin(t*.055f);
    float bend=Mathf.Lerp(3.1f,5.1f,(riverBend-2.6f)/3.9f);
    return lakeX+bend*(Mathf.Sin(t*.092f+phase)-Mathf.Sin(phase))
       +1.8f*(Mathf.Sin(t*.171f+phase2)-Mathf.Sin(phase2));
   }
   float RiverHalfWidth(float z){
    float width=riverWidth+.53f*Mathf.Sin(z*.105f+phase)+.34f*Mathf.Sin(z*.26f+phase2);
    // Gradual estuaries at both mouths, with narrow and wide stretches inland.
    return Mathf.Max(1.30f,width)+1.30f*(1-Smooth(0,8,CoastLocal(RiverXLocal(z),z)));
   }
   float FindFord(int sign){
    float best=float.NaN,score=float.MinValue;
    for(int j=0;j<29;j++){
     float z=lakeZ+sign*(lakeRZ+5f+j*.65f),x=RiverXLocal(z),w=RiverHalfWidth(z)+3.0f;
     float c=Mathf.Min(CoastLocal(x-w,z),CoastLocal(x+w,z));
     if(c<3.2f)continue;
     float s=c-j*.55f;if(s>score){score=s;best=z;}
    }
    return best;
   }
   public float FordBlend(float x,float z){
    if(!fullRiver||Coast(x,z)<2f)return 0;
    z/=sizeScale;
    float a=float.IsNaN(southFord)?0:1-Smooth(.85f,2.1f,Mathf.Abs(z-southFord));
    float b=float.IsNaN(northFord)?0:1-Smooth(.85f,2.1f,Mathf.Abs(z-northFord));
    return Mathf.Max(a,b);
   }
   public float Inland(float x,float z)=>sizeScale*InlandLocal(x/sizeScale,z/sizeScale);
   float InlandLocal(float x,float z){
    float u=(x-lakeX)/lakeRX,v=(z-lakeZ)/lakeRZ;
    float a=Mathf.Atan2(v,u);
    float lake=(Mathf.Sqrt(u*u+v*v)-1)*Mathf.Min(lakeRX,lakeRZ)+.6f*Mathf.Sin(3*a+phase2);
    float river;
    if(fullRiver){
     // Continuous centreline through both sides of the lake, past the island boundary.
     float center=RiverXLocal(z),slope=(RiverXLocal(z+.35f)-RiverXLocal(z-.35f))/.7f;
     float across=(x-center)/Mathf.Sqrt(1+slope*slope);
     float edge=.19f*Mathf.Sin(z*.44f+phase+Mathf.Sign(across)*1.7f);
     river=Mathf.Abs(across)-RiverHalfWidth(z)-edge;
    }else{
     float zz=Mathf.Min(z,lakeZ),dx=x-RiverXLocal(zz),dz=Mathf.Max(0,z-lakeZ);
     river=Mathf.Sqrt(dx*dx+dz*dz)-(riverWidth+.28f*Mathf.Sin(z*.19f+phase));
    }
    if(seed>=BeyondSeedOffset+10000){
     float sz=-17f+2f*Mathf.Sin(phase),sx=RiverXLocal(sz)-3.8f;
     float pu=(x-sx)/5.6f,pv=(z-sz)/6.2f;
     float wet=(Mathf.Sqrt(pu*pu+pv*pv)-1)*5.6f+.30f*Mathf.Sin(z*.8f+phase);
     // A connected wetland cove, with the existing fords kept unobstructed.
     float clearance=Mathf.Max(float.IsNaN(southFord)?0:1-Smooth(2.2f,5f,Mathf.Abs(z-southFord)),float.IsNaN(northFord)?0:1-Smooth(2.2f,5f,Mathf.Abs(z-northFord)));
     river=Mathf.Min(river,wet+clearance*12f);
    }
    float k=1.8f,h=Mathf.Max(k-Mathf.Abs(lake-river),0)/k;
    return Mathf.Min(lake,river)-h*h*k*.25f;
   }
  }
  string IslandDescription(int seed){var s=new IslandShape(seed);return s.lakeRX*s.lakeRZ>48?"Lago amplo":s.relief<.98f?"Relevo suave":s.rx/s.rz>1.25f?"Costa alongada":"Vales ondulados";}
  // Shared profiles own visual palette, relief, density, atmosphere and the Blender asset set.
  sealed class BiomeVisual {
   public readonly Color dark,light,ambient;
   public readonly float spacing,height,grass,relief;
   public readonly string[] trees,props;
   public BiomeVisual(string lo,string hi,string amb,float gap,float h,float g,float r,string[] trees,string[] props){
    dark=C(lo);light=C(hi);ambient=C(amb);spacing=gap;height=h;grass=g;relief=r;this.trees=trees;this.props=props;
   }
  }
  static readonly BiomeVisual[] islandBiomes={
   new BiomeVisual("c1a77b","e0cfa1","f9e2bb",5.8f,3.5f,.72f,.06f,new[]{"isle_palm","isle_coastal_tree"},new[]{"isle_dune_grass","isle_coastal_rock"}),
   new BiomeVisual("42683e","829c53","d4d8a6",2.8f,3.6f,.42f,1.45f,new[]{"isle_oak","isle_birch","isle_pine"},new[]{"isle_wood_fern","isle_wood_rock","isle_wood_flowers"}),
   new BiomeVisual("85ad50","c0cb78","f4e7b5",7.2f,2.5f,.27f,.32f,new[]{"isle_meadow_tree"},new[]{"isle_meadow_flowers","isle_meadow_grass"}),
   new BiomeVisual("4e8070","92bda0","c2e4da",4.1f,3.5f,.49f,.18f,new[]{"isle_willow","isle_river_tree"},new[]{"isle_river_reeds","isle_river_rock"}),
   new BiomeVisual("284c31","527a3d","a8cba3",2.3f,5.4f,.63f,.92f,new[]{"isle_kapok","isle_banyan","isle_tropical_tree"},new[]{"isle_jungle_fern","isle_monstera","isle_heliconia","isle_moss_rock"}),
   new BiomeVisual("966b42","d5ad5a","f4c987",3.8f,3.7f,.60f,.70f,new[]{"isle_golden_oak","isle_golden_birch"},new[]{"isle_autumn_shrub","isle_mushroom_cluster","isle_leaf_pile","isle_autumn_rock"}),
   new BiomeVisual("385f49","729578","b8d6ba",4.5f,4.0f,.49f,.06f,new[]{"isle_swamp_willow","isle_swamp_twisted","isle_swamp_mangrove"},new[]{"isle_swamp_reeds","isle_swamp_moss","isle_swamp_log","isle_swamp_fern"}),
   new BiomeVisual("8f9d68","cbd2a2","e7e9d2",12f,2.7f,.8f,.18f,new[]{"isle_meadow_tree"},new[]{"isle_meadow_grass"})
  };
  // Domain-warped regional fields and smooth shore/river priorities.
  static Vector2 RegionFields(float x,float z){
   var s=Island;
   x/=s.sizeScale;z/=s.sizeScale;
   float wx=x+5*(Mathf.PerlinNoise(x*.047f+s.noiseX,z*.047f+s.noiseZ)-.5f);
   float wz=z+5*(Mathf.PerlinNoise(x*.047f+s.noiseZ,z*.047f+s.noiseX)-.5f);
   float fx=22*Mathf.Cos(s.forestAngle),fz=22*Mathf.Sin(s.forestAngle);
   float jx=24*Mathf.Cos(s.jungleAngle),jz=24*Mathf.Sin(s.jungleAngle);
   float f=Mathf.Exp(-((wx-fx)*(wx-fx)+(wz-fz)*(wz-fz))/520f);
   float j=Mathf.Exp(-((wx-jx)*(wx-jx)+(wz-jz)*(wz-jz))/460f);
   float n=Mathf.PerlinNoise(x*.08f+s.noiseX,z*.08f+s.noiseZ);
   float clear=Smooth(7,15,Vector2.Distance(new Vector2(x,z),new Vector2(-3,-1)));
   return new Vector2(Smooth(.32f,.75f,f*.82f+n*.18f)*clear,Smooth(.32f,.75f,j*.82f+(1-n)*.18f)*clear);
  }
  static void IslandWeights(float x,float z,out float beach,out float forest,out float meadow,out float river,out float jungle,out float golden,out float swamp){
   var r=RegionFields(x,z);
   beach=1-Smooth(2.2f,6.8f,Island.Coast(x,z));
   river=(1-Smooth(2.5f,8f,Island.Inland(x,z)))*(1-beach);
   float land=Mathf.Max(0,1-beach-river);
   golden=swamp=0;
   if(BeyondIsland){
    var s=Island;float u=x/s.sizeScale,v=z/s.sizeScale;
    float warp=4f*(Mathf.PerlinNoise(u*.075f+s.noiseX,v*.075f+s.noiseZ)-.5f);
    float gx=-19f,gz=-19f,sx=s.RiverX(-17*s.sizeScale)/s.sizeScale-5f,sz=-19f;
    float gd=(u-gx+warp)*(u-gx+warp)+(v-gz-warp)*(v-gz-warp);
    float sd=(u-sx-warp)*(u-sx-warp)+(v-sz+warp)*(v-sz+warp);
    float g=1-Smooth(85f,350f,gd),w=1-Smooth(48f,250f,sd);
    float clear=Smooth(9f,17f,new Vector2(u+3,v+1).magnitude);
    // Wetland can replace the ordinary riverbank but never the coastal beach.
    swamp=w*clear*(1-beach);
    river*=1-w*clear;
    land=Mathf.Max(0,1-beach-river-swamp);
    golden=g*clear*land;land-=golden;
   }
   jungle=r.y*land;forest=r.x*(land-jungle);meadow=Mathf.Max(0,land-jungle-forest);
  }
  // A broad southern meadow with a noise-warped edge. New seeds only.
  static float WhiteFieldsWeight(float x,float z){
   if(!WhiteFieldsIsland)return 0;
   var s=Island;float u=x/s.sizeScale,v=z/s.sizeScale;
   float dx=u-1.5f,dz=v+22f;
   float warp=(Mathf.PerlinNoise(u*.085f+s.noiseX,v*.085f+s.noiseZ)-.5f)*5f;
   float d=(dx+warp)*(dx+warp)/225f+(dz-warp*.45f)*(dz-warp*.45f)/140f;
   return (1-Smooth(.42f,1.12f,d))*Smooth(5f,9f,s.Coast(x,z))*Smooth(4f,8f,s.Inland(x,z));
  }
  static Biome NewBiomeAt(float x,float z){
   IslandWeights(x,z,out float a,out float b,out float c,out float d,out float e,out float f,out float g);
   float best=a;int index=0;if(b>best){best=b;index=1;}if(c>best){best=c;index=2;}if(d>best){best=d;index=3;}if(e>best){best=e;index=4;}if(f>best){best=f;index=5;}if(g>best)index=6;if(WhiteFieldsWeight(x,z)>.47f&&index!=0&&index!=3&&index!=6)return Biome.WhiteFields;return (Biome)index;
  }
  string BiomeLabel(Biome b)=>ProceduralIsland&&((int)b==4)?"Selva tropical":biomeNames[(int)b];
  static Color NewBiomeColor(float x,float z,float n){
   IslandWeights(x,z,out float a,out float b,out float c,out float d,out float e,out float f,out float g);
   Color P(int i)=>Color.Lerp(islandBiomes[i].dark,islandBiomes[i].light,n);
   return Color.Lerp(P(0)*a+P(1)*b+P(2)*c+P(3)*d+P(4)*e+P(5)*f+P(6)*g,P(7),WhiteFieldsWeight(x,z)*.85f);
  }
  static float ProceduralRelief(float x,float z){
   IslandWeights(x,z,out float a,out float b,out float c,out float d,out float e,out float f,out float g);
   var s=Island;float n=Mathf.PerlinNoise(x*.045f+s.noiseX,z*.045f+s.noiseZ);
   return Mathf.Lerp((a*islandBiomes[0].relief+b*islandBiomes[1].relief+c*islandBiomes[2].relief+d*islandBiomes[3].relief+e*islandBiomes[4].relief+f*islandBiomes[5].relief+g*islandBiomes[6].relief)*s.relief*(.25f+2.1f*n),.32f+.42f*n,WhiteFieldsWeight(x,z));
  }
  static float GrassThreshold(float x,float z){
   IslandWeights(x,z,out float a,out float b,out float c,out float d,out float e,out float f,out float g);
   return a*islandBiomes[0].grass+b*islandBiomes[1].grass+c*islandBiomes[2].grass+d*islandBiomes[3].grass+e*islandBiomes[4].grass+f*islandBiomes[5].grass+g*islandBiomes[6].grass;
  }
  static string TreeArt(Vector2 p,string id){
   var profile=islandBiomes[(int)NewBiomeAt(p.x,p.y)];
   if(id=="fruit_tree")return "fruit_tree"; // preserve harvestable fruit art
   int v=Mathf.Abs(Mathf.RoundToInt(p.x*67+p.y*101))%profile.trees.Length;return profile.trees[v];
  }
  void PopulateProceduralIsland(){
   var r=new System.Random(731+worldMap*173);
   // Stratified jittered sampling creates groves and clearings, not a uniform scatter.
   int zRange=Mathf.CeilToInt(44*IslandSizeScale),xRange=Mathf.CeilToInt(52*IslandSizeScale);
   int stride=WhiteFieldsIsland?4:BeyondIsland?3:2;
   for(int z=-zRange;z<=zRange;z+=stride)for(int x=-xRange;x<=xRange;x+=stride){
    var p=new Vector2(x+(float)r.NextDouble()*1.9f,z+(float)r.NextDouble()*1.9f);
    if(Vector2.Distance(p,new Vector2(-3,-1))<8f||p.magnitude>58*IslandSizeScale)continue;
    var b=NewBiomeAt(p.x,p.y);var profile=islandBiomes[(int)b];
    float probability=b==Biome.WhiteFields?.09f:b==Biome.Meadow?.15f:b==Biome.Beach?.24f:b==Biome.River?.45f:b==Biome.Forest?.76f:b==Biome.Golden?.66f:b==Biome.Swamp?.55f:.90f;
    if(r.NextDouble()>probability||!Free(p,profile.spacing*(BeyondIsland?1.08f:1f)))continue;
    string id=(b==Biome.Forest||b==Biome.Meadow)&&r.Next(7)==0?"fruit_tree":"tree";
    if(Model(id,p,profile.height*(.82f+(float)r.NextDouble()*.32f),r.Next(360)))occupied.Add(p);
   }
  }
  void PopulateProceduralDecor(){
   var r=new System.Random(4187+worldMap*93);int[] counts=new int[8],caps={30,52,55,60,100,42,42,0};
   if(LargeIsland)for(int i=0;i<caps.Length;i++)caps[i]=Mathf.RoundToInt(caps[i]*(BeyondIsland?1.45f:1.65f));
   for(int i=0;i<(BeyondIsland?8500:LargeIsland?7200:3800);i++){
    var p=new Vector2(((float)r.NextDouble()*110-55)*IslandSizeScale,((float)r.NextDouble()*100-50)*IslandSizeScale);
    if(GoldenRuinReserved(new Vector3(p.x,0,p.y),.8f)||Bank(p.x,p.y)<.9f||Vector2.Distance(p,new Vector2(-3,-1))<7f)continue;
    int b=(int)NewBiomeAt(p.x,p.y);if(counts[b]>=caps[b])continue;
    float gap=b==4?1.05f:b==2?1.7f:1.4f;bool near=false;
    foreach(var q in occupied)if((q-p).sqrMagnitude<gap*gap){near=true;break;}if(near)continue;
    var props=islandBiomes[b].props;string id=props[r.Next(props.Length)];
    if(BiomeProp(id,p,.75f+(float)r.NextDouble()*.55f,r.Next(360),false))counts[b]++;
   }
   if(BeyondIsland)PopulateWetlandPads();
  }
  void ApplyIslandAtmosphere(float daylight){
   IslandWeights(player.position.x,player.position.z,out float a,out float b,out float c,out float d,out float e,out float f,out float g);
   Color hue=islandBiomes[0].ambient*a+islandBiomes[1].ambient*b+islandBiomes[2].ambient*c+islandBiomes[3].ambient*d+islandBiomes[4].ambient*e+islandBiomes[5].ambient*f+islandBiomes[6].ambient*g;
   float weight=.18f*Mathf.Clamp01(daylight);
   RenderSettings.ambientEquatorColor=Color.Lerp(RenderSettings.ambientEquatorColor,hue,weight);
   RenderSettings.ambientGroundColor=Color.Lerp(RenderSettings.ambientGroundColor,hue*.5f,weight);
   if(RenderSettings.sun!=null)RenderSettings.sun.intensity*=1-(.16f*e+.12f*g)*Mathf.Clamp01(daylight);
  }
 }
}
