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
  void StampVillageRoad(Vector2 center,float radius){
   for(int x=Mathf.CeilToInt(center.x-radius);x<=center.x+radius;x++)
    for(int z=Mathf.CeilToInt(center.y-radius);z<=center.y+radius;z++){
     if((new Vector2(x,z)-center).sqrMagnitude>radius*radius)continue;
     var p=DevCityPoint(x,z);
     var cell=new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));
     if(PaintCellInBounds(cell)&&Bank(p.x,p.z)>2.5f)SetPaintPathCell(cell,1,false);
    }
  }
  void VillageLane(Vector2 start,Vector2 bend,Vector2 end,float radius){
   int steps=Mathf.CeilToInt((Vector2.Distance(start,bend)+Vector2.Distance(bend,end))*3);
   for(int i=0;i<=steps;i++){
    float t=(float)i/steps;
    StampVillageRoad(Vector2.Lerp(Vector2.Lerp(start,bend,t),Vector2.Lerp(bend,end,t),t),radius);
   }
  }
  void VillageTree(int x,int z){
   var p=DevCityPoint(x,z);
   if(!TreeGroundFree(p,.85f,false))return;
   var tree=new PlantedTree{x=Mathf.RoundToInt(p.x),z=Mathf.RoundToInt(p.z),plantedDay=day-3};
   if(GrowPlantedTree(tree))plantedTrees.Add(tree);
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
   EnsurePaintPathArt();
   StampVillageRoad(Vector2.zero,4.25f);
   VillageLane(new Vector2(1,-15),new Vector2(-2,-8),Vector2.zero,1.65f);
   VillageLane(new Vector2(-12,1),new Vector2(-7,3),Vector2.zero,1.40f);
   VillageLane(Vector2.zero,new Vector2(6,-2),new Vector2(13,1),1.40f);
   // Each branch starts at a doorstep and joins the commons or the nearest lane.
   var lots=new[]{
    (owner:HomeOwner,x:-11,z:10,yaw:2,bend:new Vector2(-10,5),join:new Vector2(-8,2)),
    (owner:TravelerId,x:-3,z:12,yaw:2,bend:new Vector2(-4,7),join:new Vector2(-1,3)),
    (owner:FisherId,x:13,z:8,yaw:2,bend:new Vector2(14,4),join:new Vector2(13,1)),
    (owner:GardenerId,x:5,z:10,yaw:2,bend:new Vector2(6,5),join:new Vector2(2,2)),
    (owner:CarpenterId,x:-12,z:-8,yaw:0,bend:new Vector2(-11,-2),join:new Vector2(-9,2)),
    (owner:CookId,x:-5,z:-11,yaw:0,bend:new Vector2(-5,-6),join:new Vector2(0,-6)),
    (owner:EntomologistId,x:5,z:-12,yaw:0,bend:new Vector2(6,-7),join:new Vector2(0,-6)),
    (owner:PirateId,x:13,z:-7,yaw:0,bend:new Vector2(12,-2),join:new Vector2(11,0)),
    (owner:DevMerchantId,x:-15,z:1,yaw:1,bend:new Vector2(-11,1),join:new Vector2(-8,2))
   };
   player.position=DevCityPoint(0,-5)+Vector3.up*.025f;player.rotation=Quaternion.identity;
   for(int i=0;i<lots.Length;i++){
    var plot=lots[i];int rot=plot.yaw;var p=DevCityPoint(plot.x,plot.z);
    if(Bank(p.x,p.z)<4||blockers.IntersectsCircle(p,2.6f)){Debug.LogError("Developer city house blocked: "+plot.owner);continue;}
    var house=new HouseLotSave{resident=plot.owner,position=p,rotation=rot,placedDay=day-3,exteriorStyle=0,interiorStyle=i==2?1:i==3||i==6?2:0,homeExpanded=i==0};
    DevCityFurniture(house);houseLots.Add(house);RegisterHouseLot(house);
    var door=HouseDoor(house);
    VillageLane(new Vector2(door.x-DevCityX,door.z-DevCityZ),plot.bend,plot.join,1.02f);
   }
   paintedPathMap.Apply(false,false);RefreshPaintPathGlobals();
   if(!DevCityDecor(62,0,0))Debug.LogError("Developer village fountain blocked");
   DevCityDecor(60,-3,2,1);DevCityDecor(60,3, -2,3);
   DevCityDecor(61,-3,-2);DevCityDecor(61,3,2);
   DevCityDecor(61,-9,3.7f);DevCityDecor(61,8,-2.6f);
   DevCityDecor(64,-3.8f,2.9f);DevCityDecor(64,3.8f,-2.9f);
   void Garden(string key,float x,float z,int yaw=0){
    int index=System.Array.IndexOf(CottageKeys,"cottage_"+key);
    if(index>=0)DevCityDecor(CottageFirst+index,x,z,yaw);
   }
   Garden("hedge",-14,9);Garden("birdhouse",-14,7.5f);
   Garden("camp_sign",-6,10);Garden("log_fence",-6,12);
   Garden("market_crate",15.7f,6);Garden("log_fence",16,8,1);
   Garden("planter",8,8);Garden("hedge",8.5f,10,1);
   Garden("firewood",-15,-8);Garden("log_fence",-15,-10);
   Garden("planter",-8,-10);Garden("market_crate",-8,-12);
   Garden("bee_box",8,-10);Garden("hedge",8.5f,-12,1);
   DevCityDecor(PirateFlagId,15.8f,-8);Garden("market_crate",16,-6);
   Garden("market_stall",-14,4.5f);Garden("market_crate",-12.5f,4.5f);
   DevCityDecor(CreativeFirst+27,4.5f,3.6f);DevCityDecor(CreativeFirst+12,-9.4f,-4.5f);
   VillageTree(-15,12);VillageTree(-8,14);VillageTree(2,14);
   VillageTree(10,12);VillageTree(-15,-12);VillageTree(9,-14);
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
   developerNotice="Praça da Fonte • "+houseLots.Count+" casas • "+npcActors.Count+" NPCs";
   Debug.Log("Developer village ready: "+houseLots.Count+" houses, "+npcActors.Count+" NPCs, "+paintedPaths.Count+" road cells, "+placedCrafts.Count+" decorations, "+farm.Count+" crops.");
  }
 }
}
