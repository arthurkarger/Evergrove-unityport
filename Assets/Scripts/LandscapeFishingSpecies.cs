using System;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int FishSpeciesCount=13,ExtraFishBase=89,LastFishItem=95;
  readonly string[] extraFishNames={"Tilápia","Dourado","Piranha","Carpa koi","Salmão","Peixe-lua","Peixe-fantasma"};
  readonly string[] extraFishIcons={"fish_tilapia","fish_dourado","fish_piranha","fish_koi","fish_salmon","fish_moon","fish_ghost"};
  readonly string[] extraFishColors={"809797","d6ac43","b85643","efaa82","d98177","a1b7ce","bad9e7"};
  readonly int[] extraFishCounts=new int[7];
  readonly float[] fishRecordLength=new float[FishSpeciesCount],fishRecordWeight=new float[FishSpeciesCount],fishMeanSize=new float[FishSpeciesCount];
  readonly float[] fishBaseCm={16,42,28,48,18,98,32,64,27,55,76,115,68};
  readonly float[] fishBaseKg={.08f,1.8f,.45f,1.5f,.12f,16,1.0f,4.5f,.7f,3.2f,5.5f,28,4.0f};
  readonly float[] extraFishShadow={.83f,1.14f,.76f,1.02f,1.16f,1.38f,1.18f};
  int fishJournalPage,fishShopPage;
  int FishItemId(int kind)=>kind<6?12+kind:ExtraFishBase+kind-6;
  int FishCaughtCount(int kind)=>kind<6?discoveries[kind]:extraFishCounts[kind-6];
  string FishName(int kind)=>kind<6?itemNames[12+kind]:extraFishNames[kind-6];
  string FishIcon(int kind)=>kind<6?itemIcons[12+kind]:extraFishIcons[kind-6];
  string FishRarity(int kind)=>kind<6?rarity[kind]:kind==6?"Comum":kind==8?"Incomum":kind==11?"Muito raro":kind==12?"Lendário":"Raro";
  bool RareFishKind(int kind)=>kind==3||kind==5||kind==7||kind>=9;
  int FishSellPrice(int kind)=>Mathf.RoundToInt(fishPrices[kind]*(fishMeanSize[kind]>0?Mathf.Clamp(fishMeanSize[kind],.75f,1.65f):1));
  void RecordFishSize(int kind,int previousCount){
   float lengthFactor=UnityEngine.Random.Range(.82f,1.23f);
   float cm=Mathf.Round(fishBaseCm[kind]*lengthFactor*10)/10;
   float kg=Mathf.Round(fishBaseKg[kind]*lengthFactor*lengthFactor*lengthFactor*100)/100;
   fishRecordLength[kind]=Mathf.Max(fishRecordLength[kind],cm);fishRecordWeight[kind]=Mathf.Max(fishRecordWeight[kind],kg);
   float factor=Mathf.Clamp(lengthFactor*lengthFactor,.75f,1.65f);
   float old=fishMeanSize[kind]>0?fishMeanSize[kind]:1;
   fishMeanSize[kind]=(old*previousCount+factor)/(previousCount+1f);
   NotifyGather(Localize(FishName(kind))+" • "+cm.ToString("0.0")+" cm • "+kg.ToString("0.00")+" kg");
  }
  int ExtendedFishChoice(Vector3 p,int original){
   bool sea=Coast(p.x,p.z)<Inland(p.x,p.z);float roll=UnityEngine.Random.value;
   if(sea)return roll<(CanoeActive?.085f:.022f)?11:original;
   bool swamp=BiomeAt(p.x,p.z)==Biome.Swamp;
   if(swamp&&EventNight&&roll<.035f)return 12;
   if(swamp&&roll<.18f)return 8;
   if(SeasonIndex(day)==2&&roll<.095f)return 10;
   if(roll<.035f)return 7;
   if(roll<.075f)return 9;
   if(roll<.25f)return 6;
   return original;
  }
  void InitExtraFishIcons(){
   for(int i=0;i<extraFishIcons.Length;i++){
    string tint=extraFishColors[i];int kind=i;
    ItemArt(extraFishIcons[i],p=>{p.Poly(tint,23,50,6,27,8,73);p.Ell(54,50,68,39,tint);p.Poly(tint,37,34,52,15,66,32);p.Ell(75,43,7,7,"293a37");p.Ell(76,42,2,2,"ffffff");if(kind==3){p.Ell(44,48,16,23,"f5ebd5",-20);p.Ell(62,54,13,17,"ce6355");}else p.Ell(42,58,27,9,"d7e1d6",-9);});
   }
  }
  void ShowExtendedFish(int kind){
   if(catchDisplay!=null)Destroy(catchDisplay.gameObject);
   catchDisplay=Pivot("New fish catch",landscape,player.position+Vector3.up*1.65f);
   if(!ImportedWild(FishIcon(kind),catchDisplay)){
    string color=extraFishColors[kind-6];float length=FishLength(kind);
    GatherPrimitive(PrimitiveType.Sphere,catchDisplay,Vector3.zero,new Vector3(.53f*length,.24f,.19f),Quaternion.identity,color);
    GatherPrimitive(PrimitiveType.Cube,catchDisplay,new Vector3(-.28f*length,0,0),new Vector3(.22f,.22f,.045f),Quaternion.Euler(0,0,45),color);
    GatherPrimitive(PrimitiveType.Sphere,catchDisplay,new Vector3(.18f*length,.045f,.085f),Vector3.one*.045f,Quaternion.identity,"263632");
   }
   catchTime=2.1f;
  }
  void RestoreFishStats(RootsSave s){
   if(s.extraFishCounts!=null)Array.Copy(s.extraFishCounts,extraFishCounts,Math.Min(7,s.extraFishCounts.Length));
   if(s.fishRecordLength!=null)Array.Copy(s.fishRecordLength,fishRecordLength,Math.Min(FishSpeciesCount,s.fishRecordLength.Length));
   if(s.fishRecordWeight!=null)Array.Copy(s.fishRecordWeight,fishRecordWeight,Math.Min(FishSpeciesCount,s.fishRecordWeight.Length));
   if(s.fishMeanSize!=null)Array.Copy(s.fishMeanSize,fishMeanSize,Math.Min(FishSpeciesCount,s.fishMeanSize.Length));
   for(int i=0;i<7;i++)extraFishCounts[i]=Mathf.Max(0,extraFishCounts[i]);
   for(int i=0;i<FishSpeciesCount;i++){
    fishRecordLength[i]=FiniteSaveValue(fishRecordLength[i])?Mathf.Clamp(fishRecordLength[i],0,1000):0;
    fishRecordWeight[i]=FiniteSaveValue(fishRecordWeight[i])?Mathf.Clamp(fishRecordWeight[i],0,1000):0;
    fishMeanSize[i]=FiniteSaveValue(fishMeanSize[i])?Mathf.Clamp(fishMeanSize[i],0,1.65f):0;
   }
  }
 }
}
