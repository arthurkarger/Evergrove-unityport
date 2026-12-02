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
  void DevCityFurniture(HouseLotSave lot,int[] extra){
   lot.furniture=new List<HomeFurnitureSave>();
   void Add(int id,float x,float z,int r=0){
    var h=HomeHalf(id,r);float width=lot.homeExpanded?5.55f:3.7f;
    if(Mathf.Abs(x)+h.x>width||Mathf.Abs(z)+h.y>3f||Mathf.Abs(x)-h.x<.85f)return;
    foreach(var o in lot.furniture){var q=HomeHalf(o.id,o.rotation);if(Mathf.Abs(x-o.x)<h.x+q.x+.16f&&Mathf.Abs(z-o.z)<h.y+q.y+.16f)return;}
    lot.furniture.Add(new HomeFurnitureSave{id=id,x=x,z=z,rotation=r});
   }
   Add(66,-2.55f,1.65f);Add(71,-2.85f,-1.95f);
   foreach(int n in extra){
    // Until surface/wall placement is implemented, don't scatter tabletop and
    // hanging decorations on the floor of the showcase houses.
    if(n==2||n==7||n==8||n==9||n==11||n==12||n==14||n==21||n==27||n==28||n==32||n==34||n==35||n==36||n==37||n==41||n==49)continue;
    int id=CottageFirst+n,before=lot.furniture.Count;
    for(int i=0;i<48&&lot.furniture.Count==before;i++){
     float x=(i%2==0?1:-1)*(2.65f-(i/24)*.55f),z=2.45f-(i/2%12)*.43f;
     Add(id,x,z,i>=24?1:0);
    }
   }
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
   DevCityPath(-15,-8,15,-6,3);DevCityPath(-15,6,15,8,3);
   DevCityPath(-1,-8,1,8,3);DevCityPath(-12,-1,12,1,3);
   DevCityPath(-4,-4,4,4,2);DevCityPath(-10,-5,-7,5,1);DevCityPath(7,-5,10,5,2);
   foreach(int x in new[]{-12,-4,4,12}){DevCityPath(x-1,8,x+1,9,3);DevCityPath(x-1,-9,x+1,-8,3);}
   EnsurePaintPathArt();paintedPathMap.Apply(false,false);RefreshPaintPathGlobals();
   player.position=DevCityPoint(0,-5)+Vector3.up*.025f;player.rotation=Quaternion.identity;
   string[] owners={HomeOwner,TravelerId,FisherId,GardenerId,CarpenterId,CookId,EntomologistId,PirateId,DevMerchantId};
   int[][] interiors={new[]{20,33,0,40,24,34,35,4,3,10,13},new[]{23,32,37,19,2,12,34},new[]{17,8,9,36,1,24},new[]{30,31,15,49,13,2,28},new[]{1,10,19,50,6,23},new[]{41,5,4,11,7,27,21},new[]{29,32,33,15,30,14},new[]{42,37,8,9,19,36},new[]{18,44,4,5,12,28}};
   for(int i=0;i<owners.Length;i++){
    float x=i==8?-14:-12+(i%4)*8,z=i==8?0:i<4?11:-11;
    int rot=i==8?1:i<4?2:0;var p=DevCityPoint(x,z);
    if(Bank(p.x,p.z)<4||blockers.IntersectsCircle(p,2.6f)){Debug.LogError("Developer city house blocked: "+owners[i]);continue;}
    var house=new HouseLotSave{resident=owners[i],position=p,rotation=rot,placedDay=day-3,exteriorStyle=4,interiorStyle=i==2?1:i==3||i==6?2:0,homeExpanded=i==0};
    DevCityFurniture(house,interiors[i]);houseLots.Add(house);RegisterHouseLot(house);
    if(i!=8){float front=z+(i<4?-3:3);DevCityDecor(CottageFirst+15,x-2.15f,front);DevCityDecor(64,x+2.15f,front);}
   }
   DevCityDecor(62,0,0);
   foreach(int s in new[]{-1,1}){
    DevCityDecor(60,s*3,2,1);DevCityDecor(CottageFirst+48,s*3,-2,1);
    DevCityDecor(61,s*4.5f,4.5f);DevCityDecor(61,s*4.5f,-4.5f);
    DevCityDecor(CottageFirst+31,s*4.5f,2.8f);DevCityDecor(CottageFirst+30,s*4.5f,-2.8f);
    DevCityDecor(CottageFirst+46,s*5.5f,0,1);
   }
   DevCityDecor(RequestBoardId,-2.8f,4.6f,2);
   // Market and café.
   DevCityDecor(CottageFirst+43,7.4f,3.6f,2);DevCityDecor(CottageFirst+43,10,3.6f,2);
   DevCityDecor(CottageFirst+44,11.7f,3.6f);DevCityDecor(CottageFirst+0,7.2f,-3.5f);
   DevCityDecor(CottageFirst+40,7.2f,-4.8f,2);DevCityDecor(CottageFirst+39,8.8f,-3.5f,1);
   DevCityDecor(CottageFirst+17,9.5f,-5.1f);DevCityDecor(CottageFirst+45,6.1f,5);DevCityDecor(CottageFirst+45,11.9f,5);
   // Park, garden and picnic area.
   DevCityDecor(CottageFirst+48,-8.6f,3.2f);DevCityDecor(CottageFirst+13,-8.6f,-3.2f);
   DevCityDecor(CottageFirst+40,-8.6f,-4.4f);DevCityDecor(CottageFirst+22,-11.8f,3.6f);
   DevCityDecor(CottageFirst+16,-11.8f,-3.6f);DevCityDecor(CottageFirst+29,-13.9f,4.4f);
   DevCityDecor(CottageFirst+38,-13.9f,-4.4f);DevCityDecor(CottageFirst+15,-6.5f,4.5f);
   DevCityDecor(CottageFirst+25,-15,4.5f,1);DevCityDecor(CottageFirst+25,-15,-4.5f,1);
   for(int x=12;x<=15;x++)for(int z=-4;z<=-2;z++){
    var p=DevCityPoint(x,z);var cell=new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));
    if(!Walkable(p)||PaintedPathAt(cell)!=0||Bank(p.x,p.z)<3f)continue;
    int crop=(x-12)*2%7;var plot=new FarmPlot{x=cell.x,z=cell.y,crop=crop,growth=CropDays(crop),wet=false};farm[cell]=plot;RenderPlot(plot);
   }
   var work=DevCityPoint(14,3);if(Walkable(work))PlaceBench(work,2);
   var hive=DevCityPoint(14,5);if(Walkable(hive))PlaceApiary(hive,2);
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
   developerNotice="Cidade completa • "+houseLots.Count+" casas • "+npcActors.Count+" NPCs";
   Debug.Log("Developer city ready: "+houseLots.Count+" houses, "+npcActors.Count+" NPCs, "+paintedPaths.Count+" road cells, "+placedCrafts.Count+" decorations, "+farm.Count+" crops.");
  }
 }
}
