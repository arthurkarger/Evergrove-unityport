using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  enum IslandEvent { None, Meteors, Wreck, Merchant, Migration, Glow, Bottle }
  int eventDay,eventMask,eventRenderedDay=-1;
  Vector3[] eventPoints;
  readonly Transform[] eventObjects=new Transform[8];
  NpcActor eventMerchantActor;
  bool eventShopOpen;
  string eventShopMessage="";
  LineRenderer meteorTrail,meteorCoreTrail,meteorShock;
  Transform meteorBody;
  Light meteorLight;
  ParticleSystem meteorSparks,meteorDust;
  Material meteorHotMaterial,meteorTrailMaterial;
  float meteorTimer=5,meteorLife,meteorImpactFx;
  Vector3 meteorOrigin,meteorDestination,meteorImpactPosition;
  int meteorFlightSlot=-1;
  const float MeteorFlightSeconds=2.2f;
  readonly Transform[] meteorCraters=new Transform[4];
  readonly Mesh[] meteorCraterMeshes=new Mesh[4];
  float[] meteorLandedClock=new float[4];
  int meteorStateVersion;
  bool MeteorLanded(int i)=>(eventMask&(1<<(i+4)))!=0;
  bool MeteorExpired(int i){
   if(!MeteorLanded(i))return false;
   return EventForDay(day-1)==IslandEvent.Meteors&&EventForDay(day)!=IslandEvent.Meteors
     &&dayClock>=meteorLandedClock[i-4];
  }
  bool MeteorSite(int i)=>i>=4&&eventPoints!=null&&eventPoints.Length==8&&eventPoints[i]!=Vector3.zero&&MeteorLanded(i)&&!MeteorExpired(i);
  bool MeteorEventToday=>EventForDay(day)==IslandEvent.Meteors;
  bool MeteorEventYesterday=>EventForDay(day-1)==IslandEvent.Meteors;
  void ClearMeteorVisuals(){
   for(int i=0;i<4;i++){
    if(meteorCraters[i]!=null){meteorCraters[i].gameObject.SetActive(false);Destroy(meteorCraters[i].gameObject);}
    if(meteorCraterMeshes[i]!=null){owned.Remove(meteorCraterMeshes[i]);Destroy(meteorCraterMeshes[i]);}
    meteorCraters[i]=null;meteorCraterMeshes[i]=null;
   }
   StopMeteorFlight();
   meteorImpactFx=0;
   if(meteorShock!=null)meteorShock.enabled=false;
   if(meteorLight!=null)meteorLight.enabled=false;
   if(meteorSparks!=null)meteorSparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   if(meteorDust!=null)meteorDust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
  }
  // A fixed pool of visible fireflies; only the closest organisms receive actual point lights.
  const int BioFlyCount=32,BioLightCount=4;
  sealed class BioFly {
   public Transform root;
   public MeshRenderer renderer;
   public MaterialPropertyBlock block;
   public Vector3 home;
   public float phase,fade,pulse;
   public bool placed;
  }
  readonly BioFly[] bioFlies=new BioFly[BioFlyCount];
  readonly Light[] bioLights=new Light[BioLightCount];
  readonly int[] bioTargets=new int[BioLightCount];
  System.Random bioRandom;
  float bioScan,bioClock,bioFade;
  bool bioInitialized;
  static bool BioForest(float x,float z){
   var b=BiomeAt(x,z);
   return b==Biome.Forest||(ProceduralIsland&&b==Biome.Highland);
  }
  void InitBioPool(){
   if(bioInitialized||moteMesh==null)return;
   var material=Resources.Load<Material>("LandscapeMote");
   if(material==null)return;
   bioRandom=new System.Random(EventHash(day,711));
   for(int i=0;i<BioFlyCount;i++){
    var t=Pivot("Bioluminescent firefly",landscape,Vector3.zero);
    t.gameObject.AddComponent<MeshFilter>().sharedMesh=moteMesh;
    var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=material;
    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;r.enabled=false;
    var block=new MaterialPropertyBlock();block.SetFloat("_BioGlow",1);
    bioFlies[i]=new BioFly{root=t,renderer=r,block=block};
   }
   for(int i=0;i<BioLightCount;i++){
    var t=Pivot("Living blue point light",landscape,Vector3.zero);
    var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;
    l.color=new Color(.17f,.58f,1f);l.range=4.1f;l.intensity=0;
    l.shadows=LightShadows.None;l.renderMode=LightRenderMode.ForcePixel;l.enabled=false;
    bioLights[i]=l;bioTargets[i]=-1;
   }
   bioInitialized=true;
  }
  bool PlaceBioFly(BioFly fly){
   for(int a=0;a<16;a++){
    float angle=(float)bioRandom.NextDouble()*Mathf.PI*2;
    float radius=Mathf.Lerp(3.3f,19f,(float)bioRandom.NextDouble());
    Vector3 p=player.position+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
    if(Mathf.Abs(p.x)>Extent-2||Mathf.Abs(p.z)>Extent-2||Bank(p.x,p.z)<2.1f||!BioForest(p.x,p.z))continue;
    bool close=false;
    foreach(var other in bioFlies)if(other!=fly&&other.placed&&(other.home-p).sqrMagnitude<2.25f){close=true;break;}
    if(close)continue;
    p.y=Ground(p.x,p.z);
    fly.home=p;fly.phase=(float)bioRandom.NextDouble()*Mathf.PI*2;fly.fade=0;fly.placed=true;
    return true;
   }
   return false;
  }
  bool BioTarget(int id,out Vector3 p,out float strength){
   p=Vector3.zero;strength=0;
   if(id<0)return false;
   if(id<BioFlyCount){
    var f=bioFlies[id];if(f==null||!f.placed||!f.renderer.enabled)return false;
    p=f.root.position;strength=f.pulse*f.fade;
   }else{
    int index=id-BioFlyCount;
    if(index>=4||!EventVisible(index)||eventObjects[index]==null||!eventObjects[index].gameObject.activeSelf)return false;
    p=eventObjects[index].position+Vector3.up*.48f;
    strength=.82f+.12f*Mathf.Sin(bioClock*1.4f+index*2.3f);
   }
   return true;
  }
  void SelectBioLights(int limit){
   // Stable nearest-source selection, refreshed only a few times per second.
   for(int i=0;i<BioLightCount;i++){
    int best=-1;float bestScore=13f*13f;
    if(i<limit)for(int j=0;j<BioFlyCount+4;j++){
     bool used=false;for(int k=0;k<i;k++)if(bioTargets[k]==j){used=true;break;}
     if(used||!BioTarget(j,out var p,out var strength)||strength<.10f)continue;
     float score=(p-player.position).sqrMagnitude;
     if(j>=BioFlyCount)score*=.72f;
     if(bioTargets[i]==j)score*=.78f;
     if(score<bestScore){bestScore=score;best=j;}
    }
    bioTargets[i]=best;
   }
  }
  void UpdateBioluminescence(float dt){
   bool active=EventForDay(day)==IslandEvent.Glow&&EventNight&&!Stormy;
   if(!active&&!bioInitialized)return;
   if(active&&player!=null&&cam!=null)InitBioPool();
   if(!bioInitialized)return;
   bioFade=dt<=0?(active?1:0):Mathf.MoveTowards(bioFade,active?1:0,dt*1.4f);
   if(!active&&bioFade<=0){
    foreach(var f in bioFlies){f.renderer.enabled=false;f.placed=false;f.fade=0;}
    for(int i=0;i<BioLightCount;i++){bioLights[i].enabled=false;bioLights[i].intensity=0;bioTargets[i]=-1;}
    bioScan=0;return;
   }
   if(player==null||cam==null)return;
   int flyLimit=titleQuality==0?12:titleQuality==1?18:titleQuality==2?26:32;
   int lightLimit=titleQuality==0?2:titleQuality==1?3:4;
   bioClock+=dt;bioScan-=dt;bool scan=bioScan<=0;
   if(scan)bioScan=.40f;
   int placedThisScan=0;
   for(int i=0;i<BioFlyCount;i++){
    var f=bioFlies[i];
    if(f.placed&&(i>=flyLimit||GatherDistance(f.home,player.position)>25f)){
     f.placed=false;f.renderer.enabled=false;f.fade=0;
    }
    if(!f.placed&&active&&i<flyLimit&&scan&&placedThisScan<8){
     if(PlaceBioFly(f))placedThisScan++;
    }
    if(!f.placed)continue;
    float t=bioClock*.68f+f.phase;
    Vector3 p=f.home+new Vector3(Mathf.Sin(t)*.83f,.65f+Mathf.Sin(t*1.7f+f.phase)*.32f,Mathf.Cos(t*.79f)*.78f);
    p.y+=Mathf.Sin(t*.43f)*.25f;
    f.root.position=p;f.root.rotation=cam.transform.rotation;
    f.fade=dt<=0?1:Mathf.MoveTowards(f.fade,1,dt*1.1f);
    f.pulse=.36f+.64f*Mathf.Pow(.5f+.5f*Mathf.Sin(t*2.7f+f.phase),2);
    f.root.localScale=Vector3.one*(.34f+.15f*f.pulse);
    f.block.SetColor("_MoteColor",new Color(.12f,.55f,1f,bioFade*f.fade*f.pulse));
    f.renderer.SetPropertyBlock(f.block);f.renderer.enabled=true;
   }
   if(scan||dt<=0)SelectBioLights(lightLimit);
   for(int i=0;i<BioLightCount;i++){
    var l=bioLights[i];
    if(i>=lightLimit||!BioTarget(bioTargets[i],out var p,out var strength)){l.enabled=false;l.intensity=0;continue;}
    l.transform.position=p;l.intensity=2.6f*strength*bioFade;l.enabled=l.intensity>.015f;
   }
  }
  readonly string[] eventLabels={"","Chuva de meteoros","Naufrágio na praia","Mercador ambulante","Migração de peixes","Noite bioluminescente","Garrafa misteriosa"};
  int EventHash(int d,int salt){
   uint n=unchecked((uint)weatherSeed+(uint)d*747796405u+(uint)salt*2891336453u);
   n=unchecked((n^(n>>16))*2246822519u);n=unchecked((n^(n>>13))*3266489917u);return (int)((n^(n>>16))&0x7fffffffu);
  }
  IslandEvent RawIslandEvent(int d){
   if(d<2||weatherSeed==0||EventHash(d,19)%100>=35)return IslandEvent.None;
   int roll=EventHash(d,41)%100;
   if(d>2&&WeatherForDay(d-1)==WeatherKind.Storm&&roll<48)return IslandEvent.Wreck;
   if(roll<17)return IslandEvent.Meteors;
   if(roll<36)return IslandEvent.Merchant;
   if(roll<60)return IslandEvent.Migration;
   if(roll<80)return IslandEvent.Glow;
   return IslandEvent.Bottle;
  }
  IslandEvent EventForDay(int d){
   if(WebDemo)return IslandEvent.None;
   if(DeveloperWorld&&developerEvents.TryGetValue(d,out var forced))return forced;
   IslandEvent e=RawIslandEvent(d);
   if(e!=IslandEvent.None&&e==RawIslandEvent(d-1))return IslandEvent.None;
   if((e==IslandEvent.Meteors||e==IslandEvent.Glow)&&WeatherForDay(d)==WeatherKind.Storm)return IslandEvent.Bottle;
   return e;
  }
  bool MigrationActive=>EventForDay(day)==IslandEvent.Migration;
  float EventHour=>(6+dayClock/DaySeconds*24)%24;
  bool EventNight=>EventHour>=19||EventHour<5;
  bool EventClaimed(int i)=>(eventMask&(1<<i))!=0;
  bool EventPointValid(Vector3 p,bool beach){
   float b=Bank(p.x,p.z);
   if(Mathf.Abs(p.x)>Extent-1||Mathf.Abs(p.z)>Extent-1)return false;
   if(beach?(Coast(p.x,p.z)<1.1f||Coast(p.x,p.z)>5f||Inland(p.x,p.z)<2f):b<1.4f)return false;
   if(!Walkable(p)||NpcNearPoint(p,1.4f))return false;
   foreach(var obstacle in blockers)if(p.x>obstacle.min.x-.7f&&p.x<obstacle.max.x+.7f&&p.z>obstacle.min.z-.7f&&p.z<obstacle.max.z+.7f)return false;
   foreach(var plot in farm.Values)if(GatherDistance(CellPoint(new Vector2Int(plot.x,plot.z)),p)<1.4f)return false;
   return true;
  }
  bool EventSeparated(Vector3 p,int i){
   for(int j=0;j<eventPoints.Length;j++)if(j!=i&&eventPoints[j]!=Vector3.zero&&GatherDistance(p,eventPoints[j])<3.5f)return false;
   return true;
  }
  Vector3 EventPoint(int i,bool beach){
   var rng=new System.Random(EventHash(day,100+i));
   Vector3 origin=player!=null?player.position:Vector3.zero;
   if(i==1&&EventForDay(day)==IslandEvent.Bottle&&eventPoints[0]!=Vector3.zero)origin=eventPoints[0];
   // Search nearby first, then broaden to the island. Evaluate expensive obstacle checks only on dry candidates.
   for(int attempt=0;attempt<1200;attempt++){
    float x,z;
    if(attempt<480){
     float a=(float)rng.NextDouble()*Mathf.PI*2;
     float radius=Mathf.Lerp(5,attempt<240?16:32,(float)rng.NextDouble());
     x=origin.x+Mathf.Cos(a)*radius;z=origin.z+Mathf.Sin(a)*radius;
    }else{x=(float)rng.NextDouble()*(Extent-2)*2-Extent+2;z=(float)rng.NextDouble()*(Extent-2)*2-Extent+2;}
    var p=new Vector3(x,0,z);
    if(i<4&&EventForDay(day)==IslandEvent.Glow&&attempt<900&&!BioForest(x,z))continue;
    if(!(i>=4?MeteorGroundSafe(p):EventPointValid(p,beach))||!EventSeparated(p,i))continue;
    p.y=Ground(x,z);return p;
   }
   // Deterministic grid fallback, with nearest valid point preferred.
   Vector3 best=Vector3.zero;float dist=float.MaxValue;
   for(float z=-Extent+2;z<Extent-1;z+=2f)for(float x=-Extent+2;x<Extent-1;x+=2f){
    var p=new Vector3(x,0,z);float d=GatherDistance(origin,p);
    if(d>=dist||!(i>=4?MeteorGroundSafe(p):EventPointValid(p,beach))||!EventSeparated(p,i))continue;
    p.y=Ground(x,z);best=p;dist=d;
   }
   return best;
  }
  bool RepairEventPoints(){
   bool changed=false;
   for(int i=0;i<8;i++){
    string model=EventModel(i);
    if(model==null||EventClaimed(i))continue;
    bool beach=model=="event_wreck"||model=="event_bottle";
    if(eventPoints[i]!=Vector3.zero&&(i>=4?(MeteorLanded(i)||MeteorGroundSafe(eventPoints[i])):EventPointValid(eventPoints[i],beach)))continue;
    Vector3 next=EventPoint(i,beach);
    if(next==eventPoints[i])continue;
    eventPoints[i]=next;changed=true;
   }
   return changed;
  }
  void ResetEventDay(){
   var oldPoints=eventPoints;int oldMask=eventMask,oldDay=eventDay;
   var oldClock=meteorLandedClock;
   eventDay=day;eventMask=0;eventPoints=new Vector3[8];meteorLandedClock=new float[4];
   if(MeteorEventYesterday&&!MeteorEventToday){
    // Preserve the actual impact coordinates and collection flags across dawn.
    if(oldDay==day-1&&oldPoints!=null&&oldPoints.Length==8){
     for(int i=4;i<8;i++){
      eventPoints[i]=oldPoints[i];
      if((oldMask&(1<<i))!=0)eventMask|=1<<i;
      if((oldMask&(1<<(i+4)))!=0){
       eventMask|=1<<(i+4);
       meteorLandedClock[i-4]=oldClock!=null&&oldClock.Length==4?oldClock[i-4]:DaySeconds*.8f;
      }
     }
    }
    // Sleeping before the shower simulates missed impacts at night, not a lost event.
    for(int i=4;i<8;i++){
     if(!MeteorLanded(i)&&(eventPoints[i]==Vector3.zero||!MeteorGroundSafe(eventPoints[i])))eventPoints[i]=EventPoint(i,false);
     if(eventPoints[i]!=Vector3.zero&&!MeteorLanded(i)){
      eventMask|=1<<(i+4);meteorLandedClock[i-4]=DaySeconds*(.66f+(i-4)*.055f);
     }
    }
   }
   meteorStateVersion=1;
   RepairEventPoints();SaveRoots();
  }
  void MigrateMeteorSave(){
   if(meteorLandedClock==null||meteorLandedClock.Length!=4)meteorLandedClock=new float[4];
   if(meteorStateVersion!=0)return;
   meteorStateVersion=1;
   if(MeteorEventYesterday&&!MeteorEventToday)for(int i=4;i<8;i++){
    if(eventPoints[i]==Vector3.zero)continue;
    eventMask|=1<<(i+4);meteorLandedClock[i-4]=DaySeconds*.85f;
   }
   SaveRoots();
  }
  string EventModel(int i){
   if(i>=4)return MeteorEventToday||MeteorEventYesterday?"event_star":null;
   switch(EventForDay(day)){
    case IslandEvent.Wreck:return i==0?"event_wreck":null;
    case IslandEvent.Merchant:return i==0?"event_merchant":null;
    case IslandEvent.Glow:return "event_mushroom";
    case IslandEvent.Bottle:return i==0?"event_bottle":i==1?"event_treasure":null;
   }return null;
  }
  bool EventVisible(int i){
   if(eventPoints==null||eventPoints.Length!=8||eventPoints[i]==Vector3.zero||EventClaimed(i)||EventModel(i)==null)return false;
   if(i>=4)return MeteorSite(i);
   var e=EventForDay(day);
   if(e==IslandEvent.Glow)return EventNight;
   if(e==IslandEvent.Bottle&&i==1)return EventClaimed(0);
   if(e==IslandEvent.Merchant)return EventHour>=7&&EventHour<19;
   return true;
  }
  const float WreckVisualScale=2.5f;
  readonly Dictionary<(Material,bool),Material> eventGlowMaterials=new Dictionary<(Material,bool),Material>();
  Material EventGlowMaterial(Material source,bool star){
   var key=(source,star);
   if(eventGlowMaterials.TryGetValue(key,out var material))return material;
   material=new Material(source);material.EnableKeyword("_EMISSION");
   material.SetColor("_EmissionColor",star?new Color(.6f,.35f,.08f):new Color(.12f,.65f,1.2f));
   eventGlowMaterials.Add(key,material);owned.Add(material);return material;
  }
  Transform MakeEventObject(int i,string model){
   var t=Pivot(model,landscape,eventPoints[i]);
   t.localRotation=Quaternion.Euler(0,EventHash(day,200+i)%360,0);
   if(model=="event_merchant"){
    CreateEventMerchant(t);
    return t;
   }
   if(!FarmModel(model,t)){
    string color=model=="event_star"?"f7ce71":model=="event_mushroom"?"65cfff":model=="event_bottle"?"80b7a0":"aa7850";
    var type=model=="event_mushroom"||model=="event_bottle"?PrimitiveType.Capsule:model=="event_star"?PrimitiveType.Sphere:PrimitiveType.Cube;
    Vector3 size=model=="event_merchant"?new Vector3(1.5f,1.3f,.8f):model=="event_wreck"?new Vector3(1.8f,.7f,.8f):new Vector3(.35f,.32f,.35f);
    GatherPrimitive(type,t,Vector3.up*size.y*.5f,size,Quaternion.identity,color);
   }
   if(model=="event_wreck")t.localScale=Vector3.one*WreckVisualScale;
   if(model=="event_star"){
    var second=Pivot("Second stellar fragment",t,new Vector3(.30f,.045f,.14f));
    second.localRotation=Quaternion.Euler(8,73,18);second.localScale=Vector3.one*.65f;
    if(!FarmModel(model,second))GatherPrimitive(PrimitiveType.Sphere,second,new Vector3(0,.15f,0),new Vector3(.25f,.30f,.23f),Quaternion.identity,"f7ce71");
   }
   if(model=="event_star"||model=="event_mushroom"){
    foreach(var r in t.GetComponentsInChildren<Renderer>()){
     var ms=r.sharedMaterials;
     for(int j=0;j<ms.Length;j++)if(ms[j]!=null&&ms[j].HasProperty("_EmissionColor")){
      ms[j]=EventGlowMaterial(ms[j],model=="event_star");
     }r.sharedMaterials=ms;
    }
   }
   return t;
  }
  void CreateEventMerchant(Transform root){
   var visual=Pivot("Standing merchant character",root,Vector3.zero);
   eventMerchantActor=new NpcActor{root=root,visual=visual};
   // Use the same upright EVG1 skeletal format as the permanent villagers.
   if(!LoadApprovedBody(visual,"ResidentArtV2/merchant",eventMerchantActor)&&!LoadApprovedBody(visual,"HousingArt/merchant",eventMerchantActor)){
    if(!LoadApprovedBody(visual,"CharacterApproved/villager",eventMerchantActor)){
     Part("character_head",visual,new Vector3(0,1.30f,0),new Vector3(.76f,.72f,.72f),"e9b58c");
     Part("character_hair",visual,new Vector3(0,1.57f,-.045f),new Vector3(.82f,.45f,.76f),"624332");
     Part("character_garment_shirt",visual,new Vector3(0,.72f,0),new Vector3(.50f,.53f,.34f),"b58c57");
     Part("character_garment_shorts",visual,new Vector3(0,.43f,0),new Vector3(.43f,.27f,.30f),"70513b");
     foreach(float x in new[]{-.15f,.15f}){
      Part("eye",visual,new Vector3(x,1.31f,.355f),new Vector3(.093f,.117f,.046f),"302c28");
      Part("character_limb",visual,new Vector3(x,.27f,0),new Vector3(.17f,.38f,.17f),"e9b58c");
      Part("character_shoe",visual,new Vector3(x,.10f,.045f),new Vector3(.23f,.16f,.33f),"594438");
     }
     foreach(float x in new[]{-.33f,.33f})Part("character_limb",visual,new Vector3(x,.67f,0),new Vector3(.15f,.38f,.15f),"e9b58c");
    }
    // Recognizable temporary hat if the dedicated Blender asset is not yet published.
    GatherPrimitive(PrimitiveType.Cylinder,visual,new Vector3(0,1.62f,0),new Vector3(.92f,.025f,.80f),Quaternion.identity,"b38a4e");
    GatherPrimitive(PrimitiveType.Sphere,visual,new Vector3(0,1.72f,0),new Vector3(.60f,.30f,.57f),Quaternion.identity,"d2aa65");
   }
  }
  void UpdateEventMerchant(float dt){
   var a=eventMerchantActor;
   if(a==null||a.root==null||!a.root.gameObject.activeSelf||player==null)return;
   var p=a.root.position;p.y=Ground(p.x,p.z)+.025f;a.root.position=p;
   Vector3 direction=player.position-p;direction.y=0;
   if(direction.sqrMagnitude>.01f&&direction.sqrMagnitude<49f)
    a.root.rotation=Quaternion.RotateTowards(a.root.rotation,Quaternion.LookRotation(direction),180f*dt);
   float sway=Mathf.Sin(Time.time*1.7f)*2.2f;
   if(a.leftArm!=null)a.leftArm.localRotation=Quaternion.Euler(sway,0,0);
   if(a.rightArm!=null)a.rightArm.localRotation=Quaternion.Euler(-sway,0,0);
  }
  float pirateArrivalRetry;
  void UpdatePirateArrival(float dt){
   if(EventForDay(day)!=IslandEvent.Wreck||HasNpc(PirateId)||player==null||titleOpen)return;
   pirateArrivalRetry-=dt;if(pirateArrivalRetry>0&&dt>0)return;
   pirateArrivalRetry=1.5f;
   // The pirate is a regular saved NPC, not part of the daily event object pool.
   // Even after looting the wreck or changing days, the NPC remains on the island.
   if(eventPoints==null||eventPoints.Length!=8)return;
   if(eventPoints[0]==Vector3.zero)eventPoints[0]=EventPoint(0,true);
   Vector3 wreck=eventPoints[0];if(wreck==Vector3.zero)return;
   for(int ring=0;ring<6;ring++)for(int j=0;j<24;j++){
    float a=(j+EventHash(day,833)%24)*Mathf.PI/12;
    float radius=3.4f+ring*.65f;
    Vector3 p=wreck+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
    if(!EventPointValid(p,false)||!NpcValidPoint(p,null,true))continue;
    p.y=Ground(p.x,p.z)+.025f;
    if(SpawnNpc(PirateId,"Pirata",p,pirateGreeting,"c99368","50332d","903b39","393c4c")){
     if(npcActors.TryGetValue(PirateId,out var actor)){
      Vector3 facing=wreck-actor.root.position;facing.y=0;
      if(facing.sqrMagnitude>.01f)actor.root.rotation=Quaternion.LookRotation(facing);
     }
     NotifyGather("Um pirata sobreviveu ao naufrágio!");
     SaveRoots();return;
    }
   }
  }
  void UpdateEvents(float dt){
   if(!rootsReady)return;
   bool newDay=eventDay!=day||eventPoints==null||eventPoints.Length!=8;
   if(newDay)ResetEventDay();else MigrateMeteorSave();
   if(eventRenderedDay!=day){
    ClearMeteorVisuals();
    if(!newDay&&RepairEventPoints())SaveRoots();
    foreach(var t in eventObjects)if(t!=null){t.gameObject.SetActive(false);Destroy(t.gameObject);}
    Array.Clear(eventObjects,0,eventObjects.Length);eventMerchantActor=null;eventRenderedDay=day;meteorTimer=3;
    if(EventForDay(day)!=IslandEvent.None)NotifyGather("Evento: "+eventLabels[(int)EventForDay(day)]);
    else if(EventForDay(day-1)==IslandEvent.Meteors)NotifyGather("Fragmentos estelares caíram na ilha!");
   }
   for(int i=0;i<8;i++){
    bool active=EventVisible(i);string model=active?EventModel(i):null;
    if(model!=null&&eventObjects[i]==null)eventObjects[i]=MakeEventObject(i,model);
    if(eventObjects[i]!=null&&eventObjects[i].gameObject.activeSelf!=(model!=null))eventObjects[i].gameObject.SetActive(model!=null);
   }
   UpdateEventMerchant(dt);
   UpdatePirateArrival(dt);
   UpdateMeteorTrail(dt);
   UpdateMeteorCraters();
   UpdateBioluminescence(dt);
  }
  Material MeteorHot(){
   if(meteorHotMaterial!=null)return meteorHotMaterial;
   meteorHotMaterial=Copy("LandscapeLit");meteorHotMaterial.SetColor("_BaseColor",new Color(.44f,.19f,.09f));
   meteorHotMaterial.EnableKeyword("_EMISSION");meteorHotMaterial.SetColor("_EmissionColor",new Color(3.2f,.75f,.15f));
   meteorHotMaterial.SetFloat("_Smoothness",.12f);return meteorHotMaterial;
  }
  LineRenderer MeteorLine(string name,int count,float width,Color color,bool loop=false){
   if(meteorTrailMaterial==null){
    var shader=Shader.Find("Sprites/Default");if(shader==null)shader=Resources.Load<Material>("LandscapeMote").shader;
    meteorTrailMaterial=new Material(shader);owned.Add(meteorTrailMaterial);
   }
   var root=Pivot(name,landscape,Vector3.zero);var line=root.gameObject.AddComponent<LineRenderer>();
   line.sharedMaterial=meteorTrailMaterial;line.useWorldSpace=true;line.positionCount=count;line.loop=loop;
   line.startWidth=width;line.endWidth=width*.08f;line.numCapVertices=4;line.numCornerVertices=3;
   line.startColor=color;line.endColor=new Color(color.r,color.g,color.b,0);
   line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;line.enabled=false;
   return line;
  }
  ParticleSystem MeteorParticles(string name,Color tint,float size,float speed,float life,float gravity){
   var root=Pivot(name,landscape,Vector3.zero);
   var ps=root.gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.loop=false;main.playOnAwake=false;main.duration=.35f;main.startLifetime=new ParticleSystem.MinMaxCurve(life*.45f,life);
   main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.30f,speed);main.startSize=new ParticleSystem.MinMaxCurve(size*.35f,size);
   main.gravityModifier=gravity;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=96;
   var emission=ps.emission;emission.enabled=false;
   var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Hemisphere;shape.radius=.16f;
   root.rotation=Quaternion.Euler(-90,0,0);
   var render=ps.GetComponent<ParticleSystemRenderer>();render.renderMode=ParticleSystemRenderMode.Billboard;
   var mat=Copy("LandscapeMote");mat.SetColor("_MoteColor",tint);mat.SetFloat("_BioGlow",0);render.sharedMaterial=mat;
   render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;render.receiveShadows=false;
   var sizeOverLife=ps.sizeOverLifetime;sizeOverLife.enabled=true;sizeOverLife.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.7f),new Keyframe(.25f,1),new Keyframe(1,0)));
   return ps;
  }
  void InitMeteorFx(){
   if(meteorBody!=null)return;
   meteorBody=Pivot("Physical falling meteor",landscape,Vector3.zero);
   var rock=GatherPrimitive(PrimitiveType.Sphere,meteorBody,Vector3.zero,new Vector3(.48f,.39f,.42f),Quaternion.Euler(25,18,34),"3d2723");
   rock.GetComponent<Renderer>().sharedMaterial=MeteorHot();
   for(int j=0;j<5;j++){
    float a=j*2.4f;var chunk=GatherPrimitive(PrimitiveType.Sphere,meteorBody,new Vector3(Mathf.Cos(a)*.17f,(j%2-.5f)*.18f,Mathf.Sin(a)*.17f),new Vector3(.24f,.19f,.20f),Quaternion.Euler(j*24,j*63,j*17),"352828");
    chunk.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   meteorBody.gameObject.SetActive(false);
   meteorTrail=MeteorLine("Meteor incandescent trail",22,.83f,new Color(1,.31f,.06f,.82f));
   meteorCoreTrail=MeteorLine("Meteor white-hot core trail",22,.28f,new Color(1,.86f,.47f,1));
   meteorShock=MeteorLine("Impact shockwave",48,.12f,new Color(1,.58f,.18f,.9f),true);
   var light=Pivot("Meteor dynamic light",landscape,Vector3.zero);
   meteorLight=light.gameObject.AddComponent<Light>();meteorLight.type=LightType.Point;meteorLight.color=new Color(1,.36f,.11f);
   meteorLight.shadows=LightShadows.None;meteorLight.renderMode=LightRenderMode.ForcePixel;meteorLight.enabled=false;
   meteorSparks=MeteorParticles("Meteor incandescent debris",new Color(1,.64f,.15f,.95f),.21f,7.5f,1.6f,1.1f);
   meteorDust=MeteorParticles("Meteor impact dust",new Color(.60f,.35f,.22f,.36f),1.2f,2.6f,2.5f,.12f);
  }
  void StopMeteorFlight(){
   meteorLife=0;meteorFlightSlot=-1;
   if(meteorBody!=null)meteorBody.gameObject.SetActive(false);
   if(meteorTrail!=null)meteorTrail.enabled=false;
   if(meteorCoreTrail!=null)meteorCoreTrail.enabled=false;
  }
  bool MeteorSafe(Vector3 p){
   if(!MeteorGroundSafe(p)||GatherDistance(p,player.position)<3.5f)return false;
   return true;
  }
  bool MeteorGroundSafe(Vector3 p){
   if(!EventPointValid(p,false)||Bank(p.x,p.z)<2.6f||NpcNearPoint(p,2f))return false;
   foreach(var b in blockers)if(p.x>b.min.x-1.4f&&p.x<b.max.x+1.4f&&p.z>b.min.z-1.4f&&p.z<b.max.z+1.4f)return false;
   foreach(var plot in farm.Values)if(GatherDistance(CellPoint(new Vector2Int(plot.x,plot.z)),p)<2f)return false;
   return true;
  }
  bool MeteorLandingMatchesView(Vector3 p,bool offscreen){
   var v=cam.WorldToViewportPoint(p);
   if(offscreen)return v.z<=0||v.x<-.05f||v.x>1.05f||v.y<-.05f||v.y>1.05f;
   return v.z>0&&v.x>.08f&&v.x<.92f&&v.y>.09f&&v.y<.86f;
  }
  bool FindMeteorLanding(int i,out Vector3 target){
   target=Vector3.zero;
   // Alternate nearby and off-camera impacts; day parity changes which comes first.
   bool offscreen=((i-4+day)&1)!=0;
   for(int pass=0;pass<2;pass++){
    bool preferOffscreen=pass==0?offscreen:!offscreen;
    for(int a=0;a<192;a++){
     Vector3 p;
     if(preferOffscreen&&a>=128){
      p=new Vector3(UnityEngine.Random.Range(-Extent+2,Extent-2),0,UnityEngine.Random.Range(-Extent+2,Extent-2));
     }else{
      float angle=UnityEngine.Random.Range(0,Mathf.PI*2);
      float radius=preferOffscreen?UnityEngine.Random.Range(10f,34f):UnityEngine.Random.Range(4f,12f);
      p=player.position+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
     }
     if(!MeteorSafe(p)||!EventSeparated(p,i))continue;
     p.y=Ground(p.x,p.z);
     if(MeteorLandingMatchesView(p,preferOffscreen)){target=p;return true;}
    }
    var planned=eventPoints[i];
    if(planned!=Vector3.zero&&MeteorSafe(planned)&&EventSeparated(planned,i)){
     planned.y=Ground(planned.x,planned.z);
     if(MeteorLandingMatchesView(planned,preferOffscreen)){target=planned;return true;}
    }
   }
   // Keep a safe fallback even if it is near the camera boundary.
   var fallback=eventPoints[i];
   if(fallback!=Vector3.zero&&MeteorSafe(fallback)&&EventSeparated(fallback,i)){
    fallback.y=Ground(fallback.x,fallback.z);target=fallback;return true;
   }
   return false;
  }
  Vector3 MeteorPath(float u){
   return Vector3.Lerp(meteorOrigin,meteorDestination,u*u*.35f+u*.65f);
  }
  void BeginMeteor(int i,Vector3 target){
   InitMeteorFx();eventPoints[i]=target;meteorFlightSlot=i;meteorDestination=target+Vector3.up*.10f;
   Vector3 direction=cam.transform.right*UnityEngine.Random.Range(7f,11f);
   if(UnityEngine.Random.value<.5f)direction=-direction;
   direction.y=0;
   meteorOrigin=meteorDestination+Vector3.up*23f+direction;
   meteorLife=MeteorFlightSeconds;meteorBody.position=meteorOrigin;meteorBody.gameObject.SetActive(true);
   meteorTrail.enabled=meteorCoreTrail.enabled=true;meteorLight.enabled=true;meteorLight.range=7;
   meteorLight.intensity=4;meteorImpactFx=0;meteorShock.enabled=false;
  }
  void LandMeteor(){
   int i=meteorFlightSlot;if(i<4||i>=8)return;
   var p=eventPoints[i];eventMask|=1<<(i+4);meteorLandedClock[i-4]=dayClock;
   StopMeteorFlight();meteorImpactPosition=p;meteorImpactFx=1.45f;
   meteorLight.transform.position=p+Vector3.up*.6f;meteorLight.range=8;meteorLight.intensity=9;meteorLight.enabled=true;
   meteorSparks.transform.position=p+Vector3.up*.20f;meteorDust.transform.position=p+Vector3.up*.12f;
   meteorSparks.Play();meteorDust.Play();meteorSparks.Emit(58);meteorDust.Emit(30);
   NotifyGather("Meteoro caiu! Fragmento disponível por 24 horas.");
   SaveRoots();
  }
  void UpdateMeteorTrail(float dt){
   if(meteorImpactFx>0){
    meteorImpactFx=Mathf.Max(0,meteorImpactFx-dt);
    float u=1-meteorImpactFx/1.45f;
    meteorLight.intensity=9*Mathf.Pow(1-u,3);meteorLight.enabled=meteorImpactFx>0;
    meteorShock.enabled=u<.58f;
    if(meteorShock.enabled){
     float radius=.18f+u*5.4f;
     var color=new Color(1,.53f,.13f,(1-u/.58f)*.72f);
     meteorShock.startColor=meteorShock.endColor=color;
     meteorShock.startWidth=meteorShock.endWidth=.10f*(1-u/.58f)+.025f;
     for(int j=0;j<meteorShock.positionCount;j++){
      float a=j*Mathf.PI*2/meteorShock.positionCount;
      float x=meteorImpactPosition.x+Mathf.Cos(a)*radius,z=meteorImpactPosition.z+Mathf.Sin(a)*radius;
      meteorShock.SetPosition(j,new Vector3(x,Ground(x,z)+.09f,z));
     }
    }
   }
   if(!MeteorEventToday||!EventNight||Stormy){StopMeteorFlight();if(meteorImpactFx<=0&&meteorLight!=null)meteorLight.enabled=false;return;}
   if(meteorFlightSlot>=4){
    meteorLife=Mathf.Max(0,meteorLife-dt);
    float u=1-meteorLife/MeteorFlightSeconds;
    meteorBody.position=MeteorPath(u);meteorBody.Rotate(90*dt,145*dt,70*dt,Space.Self);
    for(int j=0;j<22;j++){
     float q=j/21f;var pos=MeteorPath(Mathf.Max(0,u-q*.38f));
     meteorTrail.SetPosition(j,pos);meteorCoreTrail.SetPosition(j,pos);
    }
    meteorLight.transform.position=meteorBody.position;meteorLight.intensity=4+u*2;
    if(meteorLife<=0){
     // Buildings or farms placed during flight must never receive the impact.
     if(!MeteorGroundSafe(eventPoints[meteorFlightSlot])){StopMeteorFlight();meteorLight.enabled=false;meteorTimer=1;}
     else{LandMeteor();meteorTimer=5.5f;}
    }
    return;
   }
   if(dt<=0)return;
   meteorTimer-=dt;if(meteorTimer>0||meteorImpactFx>0)return;
   meteorTimer=2.5f;
   for(int i=4;i<8;i++)if(!MeteorLanded(i)&&!EventClaimed(i)&&FindMeteorLanding(i,out var target)){BeginMeteor(i,target);break;}
  }
  Transform CreateMeteorCrater(int i){
   var p=eventPoints[i];var root=Pivot("Temporary meteor crater",landscape,p);
   const int n=32,rings=5;
   var vertices=new Vector3[n*rings];var tris=new System.Collections.Generic.List<int>[4];
   for(int j=0;j<4;j++)tris[j]=new System.Collections.Generic.List<int>();
   float[] radii={.015f,.36f,.76f,.99f,1.32f},heights={.025f,.04f,.12f,.24f,.025f};
   for(int ring=0;ring<rings;ring++)for(int j=0;j<n;j++){
    float a=j*Mathf.PI*2/n,warp=1+.08f*Mathf.Sin(a*5+i)+.055f*Mathf.Cos(a*9+i*2);
    float x=Mathf.Cos(a)*radii[ring]*warp,z=Mathf.Sin(a)*radii[ring]*warp;
    float y=Ground(p.x+x,p.z+z)-p.y+heights[ring];
    vertices[ring*n+j]=new Vector3(x,y,z);
    if(ring==rings-1)continue;
    int k=ring*n+j,next=ring*n+(j+1)%n;
    tris[ring].Add(k);tris[ring].Add(next);tris[ring].Add(k+n);
    tris[ring].Add(next);tris[ring].Add(next+n);tris[ring].Add(k+n);
   }
   var mesh=new Mesh{name="Scorched crater bowl and raised rim"};mesh.vertices=vertices;mesh.subMeshCount=4;
   for(int j=0;j<4;j++)mesh.SetTriangles(tris[j],j);
   mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);meteorCraterMeshes[i-4]=mesh;
   root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
   var renderer=root.gameObject.AddComponent<MeshRenderer>();
   renderer.sharedMaterials=new[]{AvatarMaterial("251a1b"),AvatarMaterial("3c2924"),AvatarMaterial("71513d"),AvatarMaterial("4b352a")};
   renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   for(int j=0;j<9;j++){
    float a=j*2.39996f+i,rad=.90f+.16f*Mathf.Sin(j*7.2f);
    float x=Mathf.Cos(a)*rad,z=Mathf.Sin(a)*rad,y=Ground(p.x+x,p.z+z)-p.y+.19f;
    float s=.12f+.09f*(.5f+.5f*Mathf.Sin(j*4.3f));
    var stone=GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(x,y,z),new Vector3(s*1.7f,s,s*1.3f),Quaternion.Euler(j*19,j*41,j*13),j%2==0?"48342c":"735344");
    stone.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   return root;
  }
  void UpdateMeteorCraters(){
   for(int i=4;i<8;i++){
    bool visible=MeteorSite(i);
    if(visible&&meteorCraters[i-4]==null)meteorCraters[i-4]=CreateMeteorCrater(i);
    if(meteorCraters[i-4]!=null&&meteorCraters[i-4].gameObject.activeSelf!=visible)meteorCraters[i-4].gameObject.SetActive(visible);
   }
  }
  int NearbyEvent(){
   if(player==null||inventoryOpen||craftOpen||journalOpen||fishingState!=0||buildOpen||npcDialogue!=null||eventShopOpen||fishingShopOpen)return -1;
   int best=-1;float distance=2.25f;
   for(int i=0;i<8;i++)if(eventObjects[i]!=null&&eventObjects[i].gameObject.activeSelf&&EventVisible(i)){
    float d=GatherDistance(player.position,eventObjects[i].position);
    if(EventModel(i)=="event_wreck")d=Mathf.Max(0,d-1.25f);
    if(d<distance){distance=d;best=i;}
   }return best;
  }
  Rect EventActionRect(int i){
   float height=EventModel(i)=="event_merchant"?1.98f:EventModel(i)=="event_wreck"?2.3f:1.15f;
   var q=GatherGuiPoint(cam.WorldToScreenPoint(eventObjects[i].position+Vector3.up*height));
   return new Rect(q.x-72,q.y-24,144,42);
  }
  bool EventPointer(Vector2 p){if(FairNear&&FairButton().Contains(GatherGuiPoint(p)))return TryEventAction();int i=NearbyEvent();return i>=0&&EventActionRect(i).Contains(GatherGuiPoint(p))&&TryEventAction();}
  bool TryEventAction(){
   if(FairNear){fairShopping=true;eventShopOpen=true;eventShopMessage=Localize(FairGreeting)+FairChallengeStatus();CancelFishing();moveFinger=runFinger=-1;stick=Vector2.zero;actionQueued=false;return true;}
   int i=NearbyEvent();if(i<0)return false;
   string model=EventModel(i);
   if(model=="event_merchant"){eventShopOpen=true;eventShopMessage="";CancelFishing();moveFinger=runFinger=-1;stick=Vector2.zero;actionQueued=false;return true;}
   int reward=model=="event_star"?50:model=="event_mushroom"?51:model=="event_wreck"?37:model=="event_treasure"?35:-1;
   int count=model=="event_wreck"?3:model=="event_star"?2:1;
   if(reward>=0&&!AddItem(reward,count)){NotifyGather("Mochila cheia");return true;}
   eventMask|=1<<i;
   if(model=="event_bottle"){
    if(eventPoints[1]==Vector3.zero)eventPoints[1]=EventPoint(1,false);
    NotifyGather(eventPoints[1]!=Vector3.zero?"Mapa encontrado! Siga a direção no painel.":"Mapa encontrado! + 300 folhas");
    if(eventPoints[1]==Vector3.zero){eventMask|=2;leaves=(int)Math.Min(int.MaxValue,(long)leaves+300);}
   }else{
    int coins=model=="event_wreck"?180:model=="event_treasure"?300:model=="event_star"?60:45;
    leaves=(int)Math.Min(int.MaxValue,(long)leaves+coins);
    NotifyGather(model=="event_star"?"2 fragmentos estelares + 60 folhas":model=="event_mushroom"?"Cogumelo luminoso + 45 folhas":model=="event_wreck"?"Destroços: 3 ferros + 180 folhas":"Tesouro: floreira + 300 folhas!");
   }
   if(eventObjects[i]!=null)eventObjects[i].gameObject.SetActive(false);
   PlayGather(pickupClip);SaveRoots();return true;
  }
  string EventDirection(Vector3 target){
   Vector3 delta=target-player.position;
   float d=GatherDistance(player.position,target);
   if(d<2.25f)return "aqui";
   string dir=Mathf.Abs(delta.x)>Mathf.Abs(delta.z)?(delta.x>0?"leste":"oeste"):(delta.z>0?"norte":"sul");
   return dir+" • "+Mathf.CeilToInt(d)+" m";
  }
  string EventTargetName(int i){
   string model=EventModel(i);
   return model=="event_star"?"Fragmento":model=="event_mushroom"?"Cogumelo":model=="event_wreck"?"Destroços":model=="event_merchant"?"Mercador":model=="event_bottle"?"Garrafa":"Tesouro";
  }
  void DrawEventHUD(){
   if(player==null||inventoryOpen||craftOpen||journalOpen||fishingState!=0||npcDialogue!=null)return;
   var kind=EventForDay(day);
   bool fragments=EventForDay(day-1)==IslandEvent.Meteors;
   string message=kind==IslandEvent.None?"":eventLabels[(int)kind];
   string detail="";
   if(kind==IslandEvent.Meteors)detail=EventNight?"Meteoros caindo • procure as crateras":"Começa às 19h • impactos reais";
   if(kind==IslandEvent.Glow)detail=EventNight?"Vaga-lumes azuis nas florestas":"Começa às 19h • 45 folhas por cogumelo";
   if(kind==IslandEvent.Merchant&&(EventHour<7||EventHour>=19))detail="Atendimento das 7h às 19h";
   if(kind==IslandEvent.Migration)detail="Mais peixes raros • bônus por captura";
   int nearest=-1,remaining=0,stars=0,glow=0;float distance=float.MaxValue;
   if(eventPoints!=null&&eventPoints.Length==8){
    for(int j=0;j<8;j++){
     if(EventModel(j)==null||EventClaimed(j)||eventPoints[j]==Vector3.zero||(j>=4&&!MeteorSite(j)))continue;
     remaining++;if(j>=4)stars++;else if(kind==IslandEvent.Glow)glow++;
     if(!EventVisible(j))continue;
     float d=GatherDistance(player.position,eventPoints[j]);
     if(d<distance){nearest=j;distance=d;}
    }
   }
   if(fragments&&kind==IslandEvent.None&&stars>0)message="Fragmentos estelares • duram 24h";
   if(nearest>=0){
    string progress=nearest>=4?" ("+stars+" restantes)":kind==IslandEvent.Glow?" ("+glow+" restantes)":"";
    string target=EventTargetName(nearest)+progress+": "+EventDirection(eventPoints[nearest]);
    detail=detail==""?target:detail+" • "+target;
   }else if((kind==IslandEvent.Wreck||kind==IslandEvent.Bottle||kind==IslandEvent.Glow)&&remaining==0&&detail=="")detail="Coleta concluída ou sem locais disponíveis";
   if(message!=""||detail!=""){
    var s=Screen.safeArea;float k=UiScale,w=Mathf.Min(450,s.width/k-40);
    var r=new Rect(s.center.x/k-w/2,(Screen.height-s.yMax)/k+136,w,detail==""?30:56);
    UiBox(r,UiPanelColor,8);UiLabel(new Rect(r.x+5,r.y,r.width-10,27),message,uiSmall);
    if(detail!="")UiLabel(new Rect(r.x+5,r.y+26,r.width-10,26),detail,uiSmall);
   }
   if(FairNear){var button=FairButton();UiTile(button,true);UiLabel(button,festival?fairNames[fairSeason]:"Feira comunitária",uiDarkCenter);return;}
   int i=NearbyEvent();if(i<0)return;var a=EventActionRect(i);UiTile(a,true);
   string model=EventModel(i);string action=model=="event_merchant"?"Mercador":model=="event_wreck"||model=="event_treasure"?"Vasculhar":"Pegar";UiLabel(a,(TouchControls?"":"E • ")+action,uiDarkCenter);
  }
  Rect EventShopRow(Rect p,int i)=>new Rect(p.x+20,p.y+82+i*65,p.width-40,58);
  void DrawEventShop(){
   var p=FishingShopPanel();UiScrim();UiPanel(p);UiLabel(new Rect(p.x+20,p.y+12,p.width-260,42),fairShopping?(festival?fairNames[fairSeason]:"Feira comunitária"):"Mercador ambulante",uiHeading);
   UiLabel(new Rect(p.xMax-218,p.y+12,165,42),leaves+" folhas",uiLabel);UiClose(new Vector2(p.xMax-30,p.y+28));
   string[] names={"Sementes de morango ×3 • 45 folhas","Iscas especiais ×5 • 50 folhas","Fertilizante ×3 • 60 folhas","Trocar fragmento estelar • +150 folhas"};
   if(fairShopping)for(int i=0;i<4;i++)names[i]=StackName(FairItem(i))+" • "+(FairSold(i)?"Esgotado":FairPrice(i)+" folhas");
   for(int i=0;i<4;i++){var r=EventShopRow(p,i);UiTile(r);UiLabel(new Rect(r.x+12,r.y,r.width-150,r.height),names[i],uiLabel);var b=FishingShopAction(r);UiTile(b,true);UiLabel(b,fairShopping&&FairSold(i)?"Esgotado":!fairShopping&&i==3?"Trocar":"Comprar",uiDarkCenter);}
   UiLabel(new Rect(p.x+20,p.yMax-50,p.width-40,35),eventShopMessage,uiSmall);
  }
  void CloseEventShop(){fairShopping=false;eventShopOpen=false;moveFinger=runFinger=-1;stick=Vector2.zero;actionQueued=false;}
  void UpdateEventShop(){
   if(Input.GetKeyDown(KeyCode.Escape)){CloseEventShop();return;}
   Vector2 s=Vector2.zero;bool click=false;
   if(!TouchControls&&Input.GetMouseButtonDown(0)){s=Input.mousePosition;click=true;}
   for(int i=0;i<Input.touchCount&&!click;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began){s=t.position;click=true;}}
   if(!click)return;var p=FishingShopPanel();var q=GatherGuiPoint(s);
   if(FishingShopClose(p).Contains(q)||!p.Contains(q)){CloseEventShop();return;}
   for(int i=0;i<4;i++)if(FishingShopAction(EventShopRow(p,i)).Contains(q)){
    if(fairShopping){if(FairSold(i)){eventShopMessage="Produto esgotado nesta feira.";return;}int price=FairPrice(i);if(leaves<price){eventShopMessage="Folhas insuficientes.";return;}if(!AddItem(FairItem(i),1)){eventShopMessage="Mochila cheia.";return;}leaves-=price;fairSoldMask|=1<<i;}
    else if(i==3){if(ItemCount(50)<1){eventShopMessage="Você precisa de um fragmento.";return;}if(leaves>int.MaxValue-150){eventShopMessage="Carteira cheia.";return;}SetCount(50,ItemCount(50)-1);leaves+=150;}
    else{int cost=i==0?45:i==1?50:60;if(leaves<cost){eventShopMessage="Folhas insuficientes.";return;}
     if(i==1){if(fishingBait>994){eventShopMessage="Limite de iscas.";return;}fishingBait+=5;}
     else if(!AddItem(i==0?41:46,3)){eventShopMessage="Mochila cheia.";return;}leaves-=cost;}
    SyncBag();SaveRoots();PlayGather(pickupClip);eventShopMessage="Negócio concluído!";return;
   }
  }
 }
}
