using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Repeatable late-game preset, isolated from the three campaign saves.
  static bool pendingDevCity,devCityActive;
  const int DevCityMapId=WhiteFieldsSeedOffset+13377;
  const float DevCityX=-14f,DevCityZ=0f,DevCityHalfX=24f,DevCityHalfZ=24f;
  static bool DevCityReserved(float x,float z,float margin=0f)=>devCityActive&&Mathf.Abs(x-DevCityX)<=DevCityHalfX+margin&&Mathf.Abs(z-DevCityZ)<=DevCityHalfZ+margin;
  static float DevCityFlatten(float x,float z)=>1-Smooth(0,3,Mathf.Max(Mathf.Abs(x-DevCityX)-DevCityHalfX,Mathf.Abs(z-DevCityZ)-DevCityHalfZ));
  Vector3 DevCityPoint(float x,float z){x+=DevCityX;z+=DevCityZ;return new Vector3(x,Ground(x,z),z);}
  void StampVillageRoad(Vector2 center,float radius,int style=1){
   for(int x=Mathf.CeilToInt(center.x-radius);x<=center.x+radius;x++)
    for(int z=Mathf.CeilToInt(center.y-radius);z<=center.y+radius;z++){
     if((new Vector2(x,z)-center).sqrMagnitude>radius*radius)continue;
     var p=DevCityPoint(x,z);
     var cell=new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));
     if(PaintCellInBounds(cell)&&Bank(p.x,p.z)>2.5f&&!blockers.ContainsExpandedXZ(p,.15f)&&!farm.ContainsKey(cell))SetPaintPathCell(cell,style,false);
    }
  }
  void VillageLane(Vector2 start,Vector2 bend,Vector2 end,float radius,int style=1){
   int steps=Mathf.Max(1,Mathf.CeilToInt((Vector2.Distance(start,bend)+Vector2.Distance(bend,end))*3));
   for(int i=0;i<=steps;i++){
    float t=(float)i/steps;
    StampVillageRoad(Vector2.Lerp(Vector2.Lerp(start,bend,t),Vector2.Lerp(bend,end,t),t),radius,style);
   }
  }
  void VillageTree(int x,int z){
   var p=DevCityPoint(x,z);
   if(!TreeGroundFree(p,.85f,false))return;
   var tree=new PlantedTree{x=Mathf.RoundToInt(p.x),z=Mathf.RoundToInt(p.z),plantedDay=day-3};
   if(GrowPlantedTree(tree))plantedTrees.Add(tree);
  }
  bool DevCityDecor(int id,float x,float z,int rotation=0,string sign=null){
   var p=DevCityPoint(x,z);
   if(!VillageDecorValid(id,p,rotation))return false;
   if(sign!=null&&id==CreativeFirst+25)PlaceVillageDecor(id,p,rotation,sign);
   else PlaceCraft(id,p,rotation);
   return true;
  }
  void DevCityGarden(string key,float x,float z,int yaw=0){
   int index=System.Array.IndexOf(CottageKeys,"cottage_"+key);
   if(index>=0)DevCityDecor(CottageFirst+index,x,z,yaw);
  }
  void DevCityCrop(int x,int z,int crop,int growth){
   var p=DevCityPoint(x,z);var cell=new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));
   if(farm.ContainsKey(cell)||PaintedPathAt(cell)!=0||!SoilValid(cell))return;
   var f=new FarmPlot{x=cell.x,z=cell.y,crop=crop,growth=Mathf.Clamp(growth,0,CropDays(crop)),wet=true};
   farm.Add(cell,f);RenderPlot(f);
  }
  void DevCityUtility(int id,float x,float z,int rotation=0){
   var p=DevCityPoint(x,z);var cell=new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));
   if(!SoilValid(cell)||blockers.IntersectsCircle(p,.8f)||farm.ContainsKey(cell))return;
   if(id==11)PlaceBench(p,rotation);else PlaceCraft(id,p,rotation);
  }
  // Locate real, usable decks with the normal construction validators; never
  // fabricate a bridge on dry ground or force a pier through blocked terrain.
  void DevCityDecks(){
   WoodenBridge crossing=null;
   for(int ring=0;ring<=24&&crossing==null;ring++){
    for(int sign=-1;sign<=1&&crossing==null;sign+=2){
     int z=sign*ring*3;int x=Mathf.RoundToInt(Island.RiverX(z));
     for(int dx=-2;dx<=2&&crossing==null;dx++)
      if(FindBridge(new Vector2Int(x+dx,z),1,out var bridge))crossing=bridge;
    }
   }
   if(crossing!=null){
    PlaceWoodenBridge(crossing);
    var end=new Vector2(crossing.start.x-DevCityX,crossing.start.z-DevCityZ);
    VillageLane(new Vector2(20,2),new Vector2(end.x*.8f,2),end,1.05f,1);
   }else Debug.LogWarning("Dev village: no valid bridge site for this seed.");
   WoodenBridge pier=null;
   // West-facing harbour, on the same side of the river as the village.
   for(int ring=24;ring<=125&&pier==null;ring+=2){
    for(int i=0;i<=24&&pier==null;i++){
     float angle=Mathf.PI*.65f+i*Mathf.PI*.70f/24;
     int x=Mathf.RoundToInt(DevCityX+Mathf.Cos(angle)*ring);
     int z=Mathf.RoundToInt(DevCityZ+Mathf.Sin(angle)*ring);
     if(Coast(x,z)<1.05f||Coast(x,z)>5.5f)continue;
     for(int r=0;r<4&&pier==null;r++)if(FindPier(new Vector2Int(x,z),r,out var candidate))pier=candidate;
    }
   }
   if(pier!=null){
    PlaceWoodenBridge(pier);
    var end=new Vector2(pier.start.x-DevCityX,pier.start.z-DevCityZ);
    var gate=new Vector2(-19,1);
    VillageLane(gate,new Vector2((gate.x+end.x)*.5f,gate.y),end,1.1f,1);
   }
   else Debug.LogWarning("Dev harbour: no valid pier site for this seed.");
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
   // Role-specific accents, with footprint tests and a clear middle aisle.
   string key=lot.resident==FisherId?"market_crate":lot.resident==GardenerId?"cherry_bonsai":lot.resident==CarpenterId?"bookcase":lot.resident==CookId?"cupboard":lot.resident==EntomologistId?"birdhouse":lot.resident==PirateId?"books":lot.resident==DevMerchantId?"counter":"tea_table";
   int index=System.Array.IndexOf(CottageKeys,"cottage_"+key);
   if(index>=0)Add(CottageFirst+index,-2.5f,-.2f);
   Add(69,2.35f,-1.85f);
   if(lot.homeExpanded){Add(70,-4.75f,1.4f,1);Add(69,4.55f,1.2f,1);Add(71,4.6f,-1.7f);}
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
   requestBoardIntroDone=true;apiaryHoney=8;
   // Grant usable equipment through the ordinary inventory API (capacity still applies).
   AddItem(CanoeId,1);AddItem(WeatherRadioId,1);AddItem(StoneSwordId,1);
   EnsurePaintPathArt();
   // Town plan: civic square, west market, northern housing, eastern gardens,
   // southern farms and woodland. Curved lanes connect each district.
   StampVillageRoad(Vector2.zero,4.6f,3);
   VillageLane(new Vector2(0,-21),new Vector2(0,-9),Vector2.zero,1.55f,2);
   VillageLane(Vector2.zero,new Vector2(-8,1),new Vector2(-19,1),1.5f,3);
   VillageLane(Vector2.zero,new Vector2(8,-1),new Vector2(20,2),1.5f,2);
   VillageLane(Vector2.zero,new Vector2(0,8),new Vector2(-1,20),1.4f,1);
   VillageLane(new Vector2(-18,-5),new Vector2(-15,-8),new Vector2(0,-10),1.2f);
   VillageLane(new Vector2(0,-10),new Vector2(12,-7),new Vector2(18,-6),1.2f);
   VillageLane(new Vector2(-16,8),new Vector2(-4,9),new Vector2(15,8),1.1f);
   StampVillageRoad(new Vector2(-10,1),3.1f,3);
   StampVillageRoad(new Vector2(12,2),3.1f,2);
   // Nine homes, including the player's expanded home and all eight NPCs.
   var lots=new[]{
    (owner:HomeOwner,x:-17,z:14,yaw:2,bend:new Vector2(-16,9),join:new Vector2(-12,8)),
    (owner:TravelerId,x:-8,z:16,yaw:2,bend:new Vector2(-8,11),join:new Vector2(-7,9)),
    (owner:FisherId,x:14,z:14,yaw:2,bend:new Vector2(14,10),join:new Vector2(13,8)),
    (owner:GardenerId,x:3,z:16,yaw:2,bend:new Vector2(3,11),join:new Vector2(2,9)),
    (owner:CarpenterId,x:-17,z:-11,yaw:0,bend:new Vector2(-17,-6),join:new Vector2(-16,-6)),
    (owner:CookId,x:-8,z:-14,yaw:0,bend:new Vector2(-8,-10),join:new Vector2(-6,-9)),
    (owner:EntomologistId,x:5,z:-15,yaw:0,bend:new Vector2(5,-11),join:new Vector2(5,-9)),
    (owner:PirateId,x:17,z:-11,yaw:0,bend:new Vector2(17,-7),join:new Vector2(16,-6)),
    (owner:DevMerchantId,x:-20,z:1,yaw:1,bend:new Vector2(-16,1),join:new Vector2(-12,1))
   };
   player.position=DevCityPoint(0,-6)+Vector3.up*.025f;player.rotation=Quaternion.identity;
   for(int i=0;i<lots.Length;i++){
    var plot=lots[i];int rot=plot.yaw;var p=DevCityPoint(plot.x,plot.z);
    bool valid=HouseLotValid(p,rot);
    // Small deterministic fallback for seed/terrain changes, not random overlap.
    for(int ring=1;ring<=3&&!valid;ring++)for(int j=0;j<8&&!valid;j++){
     float angle=j*Mathf.PI/4;var q=DevCityPoint(plot.x+Mathf.RoundToInt(Mathf.Cos(angle)*ring),plot.z+Mathf.RoundToInt(Mathf.Sin(angle)*ring));
     if(HouseLotValid(q,rot)){p=q;valid=true;}
    }
    if(!valid){Debug.LogError("Developer city house blocked: "+plot.owner);continue;}
    var house=new HouseLotSave{resident=plot.owner,position=p,rotation=rot,placedDay=day-3,exteriorStyle=0,interiorStyle=i==2||i==7?1:i==3||i==6?2:i==5?3:0,homeExpanded=i==0};
    DevCityFurniture(house);houseLots.Add(house);RegisterHouseLot(house);
    var door=HouseDoor(house);
    VillageLane(new Vector2(door.x-DevCityX,door.z-DevCityZ),plot.bend,plot.join,1.02f,1);
    DevCityDecor(CreativeFirst+24,p.x-DevCityX+2.8f,p.z-DevCityZ+(rot==2?-2.4f:2.4f));
   }
   // Civic square: flower fountain, community services and lights around edges.
   DevCityDecor(62,0,0);
   DevCityDecor(60,-3,2,1);DevCityDecor(60,3,-2,3);
   DevCityDecor(61,-3,-3);DevCityDecor(61,3,3);
   DevCityDecor(CreativeFirst+27,4.5f,3.6f);
   DevCityDecor(CreativeFirst+28,-4.5f,3.6f);
   DevCityDecor(RequestBoardId,-4.4f,-3.5f);
   DevCityDecor(CreativeFirst+26,4.4f,-3.6f);
   DevCityDecor(CreativeFirst+7,-4.7f,5.8f);
   DevCityDecor(CreativeFirst+7,4.7f,5.8f);
   // Covered market and cafe facing the pedestrian street.
   DevCityDecor(CreativeFirst+9,-13,4.4f,2);
   DevCityDecor(CreativeFirst+10,-10,4.4f,2);
   DevCityDecor(CreativeFirst+12,-7,4.4f,2);
   DevCityDecor(CreativeFirst+13,-10,-3.8f,0);
   DevCityDecor(CreativeFirst+11,-14,-3.8f,0);
   DevCityDecor(CreativeFirst+16,-7,-3.5f,1);
   DevCityDecor(CreativeFirst+17,-5.6f,-3.5f,3);
   DevCityDecor(CreativeFirst+0,-12,1.0f,1);
   DevCityDecor(CreativeFirst+0,-8,1.0f,1);
   DevCityDecor(CreativeFirst+25,-15,2.8f,0,"Mercado e cafe");
   DevCityGarden("market_crate",-14,5.8f);
   DevCityGarden("market_stall",-16,4.5f);
   // Public garden: planted edges and an open walking route.
   DevCityDecor(CreativeFirst+6,7,1,1);
   DevCityDecor(CreativeFirst+23,12,2);
   DevCityDecor(CreativeFirst+20,18,4);
   DevCityDecor(CreativeFirst+19,18,-1);
   DevCityDecor(CreativeFirst+14,13,-3.2f);
   DevCityDecor(CreativeFirst+15,16,-3.5f);
   DevCityDecor(CreativeFirst+18,10,5.5f);
   DevCityDecor(CreativeFirst+16,14,5.7f);
   DevCityDecor(CreativeFirst+17,15.4f,5.7f,3);
   DevCityDecor(CreativeFirst+5,9,-4);
   DevCityDecor(CreativeFirst+8,9,4.8f);
   DevCityDecor(CreativeFirst+8,15.5f,7);
   DevCityDecor(CreativeFirst+4,19,6);
   DevCityDecor(CreativeFirst+21,20,6.5f);
   DevCityDecor(CreativeFirst+22,20,1,1);
   DevCityDecor(CreativeFirst+25,8,-2.8f,0,"Jardim comunitario");
   // Gardens and role-specific yards.
   DevCityGarden("hedge",-20,14,1);DevCityGarden("birdhouse",-20,11);
   DevCityGarden("firewood",-20,-11);DevCityGarden("log_fence",-20,-13,1);
   DevCityGarden("planter",6,15);DevCityGarden("planter",6,18);
   DevCityGarden("market_crate",17,13);DevCityGarden("log_fence",18,15,1);
   DevCityDecor(PirateFlagId,20,-11);DevCityDecor(FakeChestId,20,-14);
   DevCityUtility(11,-14,-13);DevCityUtility(11,-13,-16);
   // Farm rows have every crop, staggered growth, a usable apiary and paths.
   VillageLane(new Vector2(0,-18),new Vector2(8,-18),new Vector2(20,-18),1.05f,1);
   for(int crop=0;crop<7;crop++)for(int row=0;row<3;row++)
    DevCityCrop(5+crop*2,-22+row,crop,row==0?1:CropDays(crop));
   DevCityUtility(ApiaryId,21,-18);DevCityUtility(ApiaryId,21,-15);
   DevCityDecor(CreativeFirst+25,3,-19,0,"Fazenda e apiario");
   DevCityGarden("bee_box",20,-23);DevCityGarden("log_fence",3,-23,1);
   DevCityGarden("market_crate",3,-16);
   // Orchard and quiet picnic grove: actual planted trees, not fake static props.
   for(int x=-20;x<=-8;x+=4)for(int z=-22;z<=-18;z+=4)VillageTree(x,z);
   VillageLane(new Vector2(-14,-10),new Vector2(-10,-16),new Vector2(-9,-21),1.0f);
   DevCityDecor(CreativeFirst+16,-7,-19);DevCityDecor(CreativeFirst+18,-5,-21);
   DevCityDecor(CreativeFirst+2,-6,-17);DevCityDecor(CreativeFirst+3,-5,-19);
   DevCityDecor(CreativeFirst+25,-12,-16,0,"Pomar");
   foreach(var p in new[]{new Vector2(-21,8),new Vector2(-11,20),new Vector2(-1,21),new Vector2(10,20),new Vector2(19,20),new Vector2(22,9),new Vector2(-21,-5),new Vector2(-3,-21)})VillageTree((int)p.x,(int)p.y);
   // A small number of lamps at junctions; keep the mobile light budget modest.
   DevCityDecor(CreativeFirst+1,-15,7);DevCityDecor(CreativeFirst+1,7,8);
   DevCityDecor(CreativeFirst+1,-10,-8);DevCityDecor(CreativeFirst+1,11,-8);
   DevCityDecor(CreativeFirst+1,0,-16);
   DevCityDecks();
   paintedPathMap.Apply(false,false);RefreshPaintPathGlobals();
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
   developerNotice="Vila do Bosque Branco • "+houseLots.Count+" casas • "+npcActors.Count+" NPCs";
   Debug.Log("Developer White Fields village ready: "+houseLots.Count+" houses, "+npcActors.Count+" NPCs, "+paintedPaths.Count+" road cells, "+placedCrafts.Count+" decorations, "+farm.Count+" crops.");
  }
 }
}
