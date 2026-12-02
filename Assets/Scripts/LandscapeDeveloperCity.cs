using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Repeatable late-game preset, isolated from the three campaign saves.
  static bool pendingDevCity,devCityActive;
  const float DevCityX=-5f,DevCityZ=0f;
  static bool DevCityReserved(float x,float z,float margin=0f)=>devCityActive&&Mathf.Abs(x-DevCityX)<=17f+margin&&Mathf.Abs(z-DevCityZ)<=15f+margin;
  static float DevCityFlatten(float x,float z)=>1-Smooth(0,3,Mathf.Max(Mathf.Abs(x-DevCityX)-17f,Mathf.Abs(z-DevCityZ)-15f));
  Vector3 DevCityPoint(float x,float z){x+=DevCityX;z+=DevCityZ;return new Vector3(x,Ground(x,z),z);}
  void DevCityPath(int x0,int z0,int x1,int z1,int style){
   for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){
    var p=DevCityPoint(x,z);var cell=new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));
    if(PaintCellInBounds(cell)&&Bank(p.x,p.z)>2.5f)SetPaintPathCell(cell,style,false);
   }
  }
  bool DevCityDecor(int id,float x,float z,int rotation=0){
   var p=DevCityPoint(x,z);if(!VillageDecorValid(id,p,rotation))return false;
   PlaceCraft(id,p,rotation);return true;
  }
  // Keep interiors functional, not a showroom full of loose props.
  void DevCityFurniture(HouseLotSave lot){
   lot.furniture=new List<HomeFurnitureSave>();
   void Add(int id,float x,float z,int r=0){
    var h=HomeHalf(id,r);float width=lot.homeExpanded?5.55f:3.7f;
    if(Mathf.Abs(x)+h.x>width||Mathf.Abs(z)+h.y>3f||Mathf.Abs(x)-h.x<.85f)return;
    foreach(var o in lot.furniture){var q=HomeHalf(o.id,o.rotation);if(Mathf.Abs(x-o.x)<h.x+q.x+.16f&&Mathf.Abs(z-o.z)<h.y+q.y+.16f)return;}
    lot.furniture.Add(new HomeFurnitureSave{id=id,x=x,z=z,rotation=r});
   }
   Add(66,-2.55f,1.65f);Add(71,-2.85f,-1.95f);
   Add(68,2.25f,1.65f);Add(67,2.25f,.05f,2);
   lot.interiorInitialized=true;
  }
  void BuildDeveloperCity(){
   if(!DeveloperWorld||!devCityActive||houseLots.Count>0)return;
   day=45;dayClock=DaySeconds*.25f;developerSeason=0;
   developerWeather[day]=WeatherKind.Clear;developerEvents[day]=IslandEvent.None;developerEvents[day-1]=IslandEvent.None;
   GrantDevResources();leaves=50000;rodTier=2;netTier=2;fishingBait=80;
   canoeRecipe=true;canoeFishingUnlocked=true;pirateRecipeFlags=3;travelerHint=true;harvested=120;lifetimeFurniture=100;lifetimeLogs=300;
   for(int i=0;i<discoveries.Length;i++)discoveries[i]=Mathf.Max(discoveries[i],5);
   for(int i=0;i<extraFishCounts.Length;i++)extraFishCounts[i]=5;
   ApplyRodUpgrade();SyncBag();
   // One continuous dirt-road network, with a small central square.
   const int dirt=1;
   DevCityPath(-12,-8,12,-6,dirt);DevCityPath(-12,6,12,8,dirt);
   DevCityPath(-1,-15,1,8,dirt);DevCityPath(-12,-1,12,1,dirt);
   DevCityPath(-3,-3,3,3,dirt);
   foreach(int x in new[]{-12,-4,4,12}){
    DevCityPath(x-1,8,x+1,9,dirt);DevCityPath(x-1,-9,x+1,-8,dirt);
   }
   EnsurePaintPathArt();paintedPathMap.Apply(false,false);RefreshPaintPathGlobals();
   player.position=DevCityPoint(0,-5)+Vector3.up*.025f;player.rotation=Quaternion.identity;
   string[] owners={HomeOwner,TravelerId,FisherId,GardenerId,CarpenterId,CookId,EntomologistId,PirateId,DevMerchantId};
   for(int i=0;i<owners.Length;i++){
    float x=i==8?-14:-12+(i%4)*8,z=i==8?0:i<4?11:-11;
    int rot=i==8?1:i<4?2:0;var p=DevCityPoint(x,z);
    if(Bank(p.x,p.z)<4||blockers.IntersectsCircle(p,2.6f)){Debug.LogError("Developer city house blocked: "+owners[i]);continue;}
    var house=new HouseLotSave{resident=owners[i],position=p,rotation=rot,placedDay=day-3,exteriorStyle=4,interiorStyle=i==2?1:i==3||i==6?2:0,homeExpanded=i==0};
    DevCityFurniture(house);houseLots.Add(house);RegisterHouseLot(house);
   }
   // The fountain and six lamps are the only outdoor placed decorations.
   if(!DevCityDecor(62,0,0))Debug.LogError("Developer village fountain blocked");
   foreach(int s in new[]{-1,1}){
    DevCityDecor(61,s*3.8f,2.4f);
    DevCityDecor(61,s*7.8f,5.0f);
    DevCityDecor(61,s*7.8f,-5.0f);
   }
   for(int i=0;i<cinemaNpcIds.Length;i++){
    string id=cinemaNpcIds[i];var lot=ReadyHouse(id);Vector3 p=lot!=null?ResidentDoor(lot):DevCityPoint(0,3);
    if(!NpcValidPoint(p,null,true)||!ResidentPlotClear(p)){
     bool found=false;
     for(int ring=1;ring<=12&&!found;ring++)for(int j=0;j<24;j++){
      float a=j*Mathf.PI/12;var q=DevCityPoint(Mathf.Cos(a)*ring*.8f,Mathf.Sin(a)*ring*.8f);
      if(!NpcValidPoint(q,null,true)||!ResidentPlotClear(q))continue;p=q;found=true;break;
     }
     if(!found){Debug.LogError("Developer city NPC blocked: "+id);continue;}
    }
    if(CreateNpc(new NpcSave{id=id,displayName=cinemaNpcNames[i],position=p,met=true,friendship=10,celebratedArrival=true,dialogue=new[]{"Que bom ver você na cidade!"}})){npcActors[id].data.atHome=false;}
   }
   AssignResidentHouses();
   developerNotice="Vila normal • "+houseLots.Count+" casas • "+npcActors.Count+" NPCs";
   Debug.Log("Developer village ready: "+houseLots.Count+" houses, "+npcActors.Count+" NPCs, "+paintedPaths.Count+" road cells, "+placedCrafts.Count+" decorations, "+farm.Count+" crops.");
  }
 }
}
