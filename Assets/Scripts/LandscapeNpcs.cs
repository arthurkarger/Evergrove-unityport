using System;
using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // No default residents and no automatic spawning. Future arrival/role systems call this API.
  [Serializable] public sealed class NpcSave {
   public string id,displayName,skin,hair,shirt,shorts;
   public Vector3 position; public float yaw;
   public string[] dialogue;
   // Optional fields: absent in older saves; the existing JSON save remains compatible.
   public bool routineHomeSet,met,celebratedArrival;
   public Vector3 routineHome;
   public int lastGiftDay;public int friendship,lastTalkDay,talkCount,fishSeen,rareSeen,fishSold,lastTradeDay,purchases,lastSocialDay,socialBond;
   public string lastSoldFish;
   public string[] recentLines;
  }
  sealed class NpcActor {
   public NpcSave data; public Transform root,visual,leftLeg,rightLeg,leftArm,rightArm;
   public bool moving; public Vector3 destination; public float speed,gait;
   public float routineTimer,simulationDebt;
   public string activity;
   public Transform fountainTarget;
   public Vector3 fountainSpot,fountainOrigin;
   public float fountainStay,fountainCooldown;
   public int scheduleDay=-1,scheduleSlot=-1;
   public string scheduleActivity;
   public Vector3 scheduleGoal,scheduleLook;
   public bool scheduleGoalSet;
   public float scheduleRetry;
   public List<Vector3> route;
   public int routeIndex;
   public Transform workProp;
   public string workPropKind;
  }
  readonly Dictionary<string,NpcActor> npcActors=new Dictionary<string,NpcActor>(StringComparer.Ordinal);
  NpcActor npcDialogue;
  readonly List<string> npcDialogueLines=new List<string>();
  int npcDialogueIndex;
  const float NpcTalkRange=2.2f,NpcSeparation=.62f;
  const string PirateId="evergrove.pirate";
  readonly string[] pirateGreeting={
   "Arrr! Uma tempestade levou meu navio direto para esta praia. Ainda bem que encontrei terra firme!",
   "Já viajei por muitos mares, mas esta ilha tem algo especial.",
   "Acho que vou ficar por aqui. Se quiser ouvir histórias do mar, é só falar comigo!"
  };
  readonly string[] pirateStories={
   "Meu antigo navio já enfrentou ondas maiores que aquelas árvores!",
   "O segredo de um bom capitão é saber quando deixar o vento escolher o caminho.",
   "Às vezes um naufrágio é só o começo de uma nova aventura, marujo.",
   "Sinto falta do meu navio, mas esta ilha está começando a parecer meu lar.",
   "Nem todo tesouro precisa ser de ouro. Um lugar tranquilo também vale muito.",
   "O mar está cheio de histórias. Um dia conto como perdi meu chapéu numa tempestade."
  };
  string[] PirateDialogue(NpcActor a){
   if(!a.data.met){a.data.met=true;a.data.talkCount=1;SaveRoots();return pirateGreeting;}
   int index=(Mathf.Max(1,a.data.talkCount)-1)%pirateStories.Length;
   a.data.talkCount=index+2;SaveRoots();return new[]{pirateStories[index]};
  }
  void AddPirateCostume(Transform visual){
   // Original pirate accessories on the existing articulated character rig.
   GatherPrimitive(PrimitiveType.Cylinder,visual,new Vector3(0,1.66f,-.015f),new Vector3(.92f,.045f,.81f),Quaternion.identity,"30252d");
   GatherPrimitive(PrimitiveType.Sphere,visual,new Vector3(0,1.78f,-.015f),new Vector3(.76f,.37f,.52f),Quaternion.identity,"42303a");
   foreach(int side in new[]{-1,1}){
    GatherPrimitive(PrimitiveType.Sphere,visual,new Vector3(side*.32f,1.74f,-.015f),new Vector3(.44f,.20f,.52f),Quaternion.Euler(0,0,side*24),"30252d");
   }
   GatherPrimitive(PrimitiveType.Cylinder,visual,new Vector3(0,1.65f,-.015f),new Vector3(.80f,.022f,.63f),Quaternion.identity,"a57c43");
   GatherPrimitive(PrimitiveType.Cube,visual,new Vector3(.15f,1.32f,.395f),new Vector3(.145f,.125f,.045f),Quaternion.Euler(0,0,-12),"26222a");
   GatherPrimitive(PrimitiveType.Cube,visual,new Vector3(0,1.37f,.365f),new Vector3(.64f,.028f,.045f),Quaternion.Euler(0,0,12),"26222a");
   GatherPrimitive(PrimitiveType.Sphere,visual,new Vector3(0,1.12f,.29f),new Vector3(.30f,.20f,.17f),Quaternion.identity,"50332d");
   GatherPrimitive(PrimitiveType.Cube,visual,new Vector3(0,.55f,.175f),new Vector3(.46f,.075f,.045f),Quaternion.identity,"483029");
   GatherPrimitive(PrimitiveType.Cube,visual,new Vector3(0,.55f,.205f),new Vector3(.115f,.092f,.035f),Quaternion.identity,"c79c52");
  }

  public bool SpawnNpc(string id,string displayName,Vector3 position,string[] dialogue=null,
    string skin="e9b58c",string hair="624332",string shirt="438b81",string shorts="415b6c"){
   if(!rootsReady||titleOpen||string.IsNullOrWhiteSpace(id)||string.IsNullOrWhiteSpace(displayName))return false;
   var data=new NpcSave{id=id,displayName=displayName,position=position,dialogue=dialogue==null?null:(string[])dialogue.Clone(),skin=skin,hair=hair,shirt=shirt,shorts=shorts};
   if(!NpcValidPoint(position,null,true)||!CreateNpc(data))return false;
   SaveRoots();return true;
  }
  public bool RemoveNpc(string id){
   if(!rootsReady||titleOpen||id==null||!npcActors.TryGetValue(id,out var a))return false;
   if(npcDialogue==a)CloseNpcDialogue();
   npcActors.Remove(id);if(a.root!=null){a.root.gameObject.SetActive(false);Destroy(a.root.gameObject);}
   SaveRoots();return true;
  }
  public bool SetNpcDialogue(string id,string[] lines){
   if(!rootsReady||titleOpen||id==null||!npcActors.TryGetValue(id,out var a))return false;
   a.data.dialogue=lines==null?null:(string[])lines.Clone();SaveRoots();return true;
  }
  public bool MoveNpcTo(string id,Vector3 destination,float speed=1.35f){
   if(!rootsReady||titleOpen||id==null||!npcActors.TryGetValue(id,out var a)||!NpcValidPoint(destination,a,false)||float.IsNaN(speed)||float.IsInfinity(speed))return false;
   a.route=null;a.destination=destination;a.speed=Mathf.Clamp(speed,.2f,3f);a.moving=true;return true;
  }
  public bool StopNpc(string id){
   if(id==null||!npcActors.TryGetValue(id,out var a))return false;
   a.route=null;a.moving=false;return true;
  }
  public bool HasNpc(string id)=>id!=null&&npcActors.ContainsKey(id);
  public int NpcCount=>npcActors.Count;
  static string NpcColor(string value,string fallback){
   if(string.IsNullOrEmpty(value))return fallback;
   value=value.TrimStart('#');
   return value.Length==6&&ColorUtility.TryParseHtmlString("#"+value,out _)?value:fallback;
  }
  bool NpcNearPoint(Vector3 p,float radius){
   foreach(var a in npcActors.Values)if(a.root!=null&&GatherDistance(a.root.position,p)<radius)return true;
   return false;
  }
  bool NpcBlocksPlayer(Vector3 next,Vector3 previous){
   if(eventMerchantActor!=null&&eventMerchantActor.root!=null&&eventMerchantActor.root.gameObject.activeSelf){
    var p=eventMerchantActor.root.position;float d=GatherDistance(p,next);
    if(d<NpcSeparation&&d<GatherDistance(p,previous))return true;
   }
   foreach(var a in npcActors.Values)if(a.root!=null){
    float distance=GatherDistance(a.root.position,next);
    if(distance<NpcSeparation&&distance<GatherDistance(a.root.position,previous))return true;
   }
   return false;
  }
  bool NpcValidPoint(Vector3 p,NpcActor self,bool avoidPlayer){
   if(float.IsNaN(p.x)||float.IsNaN(p.z)||float.IsInfinity(p.x)||float.IsInfinity(p.z)||Mathf.Abs(p.x)>Extent||Mathf.Abs(p.z)>Extent||!Walkable(p))return false;
   if(avoidPlayer&&player!=null&&GatherDistance(player.position,p)<NpcSeparation)return false;
   foreach(var a in npcActors.Values)if(a!=self&&a.root!=null&&GatherDistance(a.root.position,p)<NpcSeparation)return false;
   return true;
  }
  bool CreateNpc(NpcSave data){
   if(data==null||string.IsNullOrWhiteSpace(data.id)||string.IsNullOrWhiteSpace(data.displayName)||npcActors.ContainsKey(data.id)||!NpcValidPoint(data.position,null,false))return false;
   string skin=NpcColor(data.skin,"e9b58c"),hair=NpcColor(data.hair,"624332"),shirt=NpcColor(data.shirt,"438b81"),shorts=NpcColor(data.shorts,"415b6c");
   data.skin=skin;data.hair=hair;data.shirt=shirt;data.shorts=shorts;
   var p=data.position;p.y=Ground(p.x,p.z)+.025f;
   if(IsLivingResident(data.id)||data.id==PirateId){
    if(!data.routineHomeSet||!NpcValidPoint(data.routineHome,null,false)){data.routineHome=p;data.routineHomeSet=true;}
    data.friendship=Mathf.Clamp(data.friendship,0,10);
   }
   var a=new NpcActor{data=data,root=Pivot("NPC "+data.id,landscape,Vector3.zero)};
   a.root.position=p;a.root.rotation=Quaternion.Euler(0,float.IsNaN(data.yaw)||float.IsInfinity(data.yaw)?0:data.yaw,0);
   a.visual=Pivot("Character visual",a.root,Vector3.zero);
   bool loadedSculpt=TryResidentModel(a);
   if(!loadedSculpt){
   Part("character_head",a.visual,new Vector3(0,1.30f,0),new Vector3(.76f,.72f,.72f),skin);
   Part("character_hair",a.visual,new Vector3(0,1.57f,-.045f),new Vector3(.82f,.45f,.76f),hair);
   foreach(float x in new[]{-.15f,.15f}){
    Part("eye",a.visual,new Vector3(x,1.31f,.355f),new Vector3(.093f,.117f,.046f),"302c28");
    Part("eye_highlight",a.visual,new Vector3(x-.012f,1.333f,.376f),new Vector3(.023f,.023f,.018f),"ffffff");
   }
   Part("nose",a.visual,new Vector3(0,1.19f,.36f),new Vector3(.09f,.075f,.075f),skin);
   Part("mouth",a.visual,new Vector3(0,1.12f,.337f),new Vector3(.074f,.021f,.019f),"9e6250");
   Part("character_garment_shirt",a.visual,new Vector3(0,.72f,0),new Vector3(.50f,.53f,.34f),shirt);
   Part("character_garment_shorts",a.visual,new Vector3(0,.43f,0),new Vector3(.43f,.27f,.30f),shorts);
   a.leftArm=Pivot("Left arm",a.visual,new Vector3(-.30f,.91f,0));a.rightArm=Pivot("Right arm",a.visual,new Vector3(.30f,.91f,0));
   foreach(var arm in new[]{a.leftArm,a.rightArm}){
    Part("character_garment_sleeve",arm,new Vector3(0,-.10f,0),new Vector3(.20f,.24f,.20f),shirt);
    Part("character_limb",arm,new Vector3(0,-.27f,0),new Vector3(.15f,.26f,.15f),skin);
   }
   a.leftLeg=Pivot("Left leg",a.visual,new Vector3(-.115f,.39f,0));a.rightLeg=Pivot("Right leg",a.visual,new Vector3(.115f,.39f,0));
   foreach(var leg in new[]{a.leftLeg,a.rightLeg}){
    Part("character_limb",leg,new Vector3(0,-.13f,0),new Vector3(.17f,.26f,.17f),skin);
    Part("character_shoe",leg,new Vector3(0,-.31f,.045f),new Vector3(.23f,.16f,.33f),"594438");
   }
   }
   if(data.id==PirateId&&!loadedSculpt)AddPirateCostume(a.visual);
   npcActors.Add(data.id,a);return true;
  }
  void UpdateNpcs(float dt){
   foreach(var a in npcActors.Values){
    if(a.root==null)continue;
    if(npcDialogue!=a&&(IsLivingResident(a.data.id)||a.data.id==PirateId))TickResidentRoutine(a,dt);
     bool detailed=NeedsFullSimulation(a.root.position,7f)||npcDialogue==a;
     a.simulationDebt+=dt;
     if(!detailed&&a.simulationDebt<.12f)continue;
     float stepTime=a.simulationDebt;a.simulationDebt=0;
    var p=a.root.position;var delta=a.destination-p;delta.y=0;bool walking=false;
    if(a.moving&&npcDialogue!=a){
     if(delta.sqrMagnitude<.0025f){if(a.route!=null&&++a.routeIndex<a.route.Count)a.destination=a.route[a.routeIndex];else{a.route=null;a.moving=false;}}
     else{
      var step=Vector3.ClampMagnitude(delta,a.speed*stepTime);var next=p+step;
      int checks=Mathf.Max(1,Mathf.CeilToInt(step.magnitude/.15f));bool clear=true;
       for(int j=1;j<=checks;j++){var q=Vector3.Lerp(p,next,(float)j/checks);if(!NpcValidPoint(q,a,true)||((IsLivingResident(a.data.id)||a.data.id==PirateId)&&!ResidentPlotClear(q))){clear=false;break;}}
       if(clear){
       next.y=Ground(next.x,next.z)+.025f;a.root.position=next;
       a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(delta),1-Mathf.Exp(-stepTime*12));walking=true;
      }else{a.moving=false;a.route=null;a.scheduleRetry=.7f;}
     }
    }
    a.gait+=stepTime*(walking?9:2);if(!detailed)continue;float swing=walking?Mathf.Sin(a.gait)*30:0;
    a.leftLeg.localRotation=Quaternion.Euler(swing,0,0);a.rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
    a.leftArm.localRotation=Quaternion.Euler(-swing*.75f,0,0);a.rightArm.localRotation=Quaternion.Euler(swing*.75f,0,0);
    a.visual.localPosition=Vector3.up*(walking?Mathf.Abs(Mathf.Sin(a.gait))*.035f:Mathf.Sin(a.gait)*.012f);
    AnimateResidentActivity(a,walking||a.moving);
   }
  }

  // Lightweight local behavior: only these two residents opt in.
  bool IsLivingResident(string id)=>id==TravelerId||id==FisherId||id==GardenerId;
  int ResidentHour=>(6+Mathf.FloorToInt(dayClock/DaySeconds*24))%24;
  bool ResidentPlotClear(Vector3 p){
   return !farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z)));
  }
  bool ResidentRouteClear(NpcActor a,Vector3 destination){
   if(!NpcValidPoint(destination,a,true)||!ResidentPlotClear(destination))return false;
   int steps=Mathf.Max(1,Mathf.CeilToInt(GatherDistance(a.root.position,destination)/.45f));
   for(int i=1;i<=steps;i++){
    var q=Vector3.Lerp(a.root.position,destination,i/(float)steps);
    if(!NpcValidPoint(q,a,true)||!ResidentPlotClear(q))return false;
   }
   return true;
  }
  // Bounded grid A*: used only when the direct route is obstructed.
  // Dynamic actors are checked during movement; terrain and placed props are checked here.
  bool RouteTerrain(Vector3 p)=>Mathf.Abs(p.x)<Extent-1&&Mathf.Abs(p.z)<Extent-1&&Walkable(p)&&ResidentPlotClear(p);
  bool RouteSegment(Vector3 a,Vector3 b){
   int n=Mathf.Max(1,Mathf.CeilToInt(GatherDistance(a,b)/.30f));
   for(int i=1;i<=n;i++)if(!RouteTerrain(Vector3.Lerp(a,b,(float)i/n)))return false;
   return true;
  }
  bool ResidentStartMove(NpcActor a,Vector3 dest,float speed){
   if(!NpcValidPoint(dest,a,true)||!ResidentPlotClear(dest))return false;
   a.route=null;a.routeIndex=0;
   if(ResidentRouteClear(a,dest)){a.destination=dest;a.speed=speed;a.moving=true;return true;}
   const float grid=.85f;
   Vector2Int Key(Vector3 p)=>new Vector2Int(Mathf.RoundToInt(p.x/grid),Mathf.RoundToInt(p.z/grid));
   Vector3 Pos(Vector2Int k)=>new Vector3(k.x*grid,0,k.y*grid);
   Vector2Int from=Key(a.root.position),goal=Key(dest);
   var open=new List<Vector2Int>();var closed=new HashSet<Vector2Int>();
   var parents=new Dictionary<Vector2Int,Vector2Int>();var cost=new Dictionary<Vector2Int,float>();
   // Start from reachable grid cells rather than snapping the NPC into an obstacle.
   for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
    var k=from+new Vector2Int(dx,dz);var p=Pos(k);
    if(!RouteTerrain(p)||!RouteSegment(a.root.position,p))continue;
    open.Add(k);cost[k]=GatherDistance(a.root.position,p);parents[k]=k;
   }
   for(int iteration=0;iteration<1400&&open.Count>0;iteration++){
    int best=0;float priority=float.MaxValue;
    for(int j=0;j<open.Count;j++){float score=cost[open[j]]+Vector2Int.Distance(open[j],goal)*grid;if(score<priority){priority=score;best=j;}}
    var current=open[best];open.RemoveAt(best);if(!closed.Add(current))continue;
    var p=Pos(current);
    if(GatherDistance(p,dest)<=grid*1.5f&&RouteSegment(p,dest)){
     var route=new List<Vector3>();var k=current;
     while(true){route.Add(Pos(k));var prev=parents[k];if(prev==k)break;k=prev;}
     route.Reverse();route.Add(dest);
     // Simplify the route without cutting corners through obstacles.
     var smooth=new List<Vector3>();Vector3 last=a.root.position;int i=0;
     while(i<route.Count){int j=route.Count-1;while(j>i&&!RouteSegment(last,route[j]))j--;smooth.Add(route[j]);last=route[j];i=j+1;}
     a.route=smooth;a.routeIndex=0;a.destination=smooth[0];a.speed=speed;a.moving=true;return true;
    }
    for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
     if(dx==0&&dz==0)continue;
     var next=current+new Vector2Int(dx,dz);if(closed.Contains(next))continue;
     // Bound search around the journey so a remote inaccessible goal cannot stall the game.
     if(Vector2Int.Distance(next,from)>Vector2Int.Distance(goal,from)+18)continue;
     float nextCost=cost[current]+grid*(dx!=0&&dz!=0?1.4142f:1f);
     if(cost.TryGetValue(next,out float old)&&old<=nextCost)continue;
     if(!RouteSegment(p,Pos(next)))continue;
     parents[next]=current;cost[next]=nextCost;if(!open.Contains(next))open.Add(next);
    }
   }
   return false;
  }
  int RoutineSlot(NpcActor a,int h,out string task){
   if(Stormy||h<6||h>=21){task="rest";return 0;}
   bool fisher=a.data.id==FisherId,gardener=a.data.id==GardenerId,pirate=a.data.id==PirateId;
   if(h<8){task="home";return 1;}
   if(h<12){task=fisher?"fish":gardener?"garden":pirate?"shore":"explore";return 2;}
   if(h<14){task="fountain";return 3;}
   if(h<17){task=fisher?"fish":gardener?"garden":pirate?"shore":"social";return 4;}
   if(h<19){task="social";return 5;}
   task="fountain";return 6;
  }
  bool PickRoutineGoal(NpcActor a,string task,out Vector3 goal,out Vector3 look){
   Vector3 home=a.data.routineHome,here=a.root.position;goal=home;look=home;
   var candidates=new List<Vector3>();var faces=new List<Vector3>();var scores=new List<float>();
   void Offer(Vector3 p,Vector3 face,float score){
    if(!NpcValidPoint(p,a,true)||!ResidentPlotClear(p))return;
    int i=scores.Count;while(i>0&&scores[i-1]>score)i--;
    if(i>=8)return;candidates.Insert(i,p);faces.Insert(i,face);scores.Insert(i,score);
    if(scores.Count>8){scores.RemoveAt(8);candidates.RemoveAt(8);faces.RemoveAt(8);}
   }
   if(task=="rest"||task=="home"){
    Offer(home,home+Vector3.forward,0);
    for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;Offer(home+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*1.1f,home,1);}
   }else if(task=="fountain"){
    foreach(var f in villageFountains){
     if(f.root==null||GatherDistance(home,f.root.position)>24f)continue;
     int visitors=0;foreach(var other in npcActors.Values)if(other!=a&&other.fountainTarget==f.root)visitors++;
     if(visitors>=3)continue;
     for(int i=0;i<16;i++){
      float angle=i*Mathf.PI/8;var p=f.root.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*2f;
      bool reserved=false;foreach(var other in npcActors.Values)if(other!=a&&other.fountainTarget!=null&&GatherDistance(other.fountainSpot,p)<1.15f){reserved=true;break;}
      if(!reserved)Offer(p,f.root.position,GatherDistance(here,p)+visitors*.8f);
     }
    }
   }else if(task=="garden"){
    foreach(var plot in farm.Values){
     var center=CellPoint(new Vector2Int(plot.x,plot.z));if(GatherDistance(home,center)>24f)continue;
     for(int i=0;i<4;i++){float angle=i*Mathf.PI/2;var p=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*1.25f;Offer(p,center,GatherDistance(here,p)+(plot.crop<0?4:0));}
    }
   }else if(task=="social"){
    foreach(var other in npcActors.Values){
     if(other==a||other.root==null||GatherDistance(home,other.root.position)>24f)continue;
     var center=other.root.position;
     for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;var p=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*1.65f;Offer(p,center,GatherDistance(here,p));}
    }
   }else if(task=="fish"||task=="shore"){
    // Survey the actual shoreline around home; choose a dry spot with water directly ahead.
    for(int ring=1;ring<=12;ring++)for(int i=0;i<24;i++){
     float angle=i*Mathf.PI/12;var p=home+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*ring*2f;
     float bank=Bank(p.x,p.z);if(bank<1.15f||bank>3.0f)continue;
     Vector3 face=p;float low=bank;
     for(int j=0;j<8;j++){float ang=j*Mathf.PI/4;var q=p+new Vector3(Mathf.Cos(ang),0,Mathf.Sin(ang))*2f;float b=Bank(q.x,q.z);if(b<low){low=b;face=q;}}
     if(low<-.35f)Offer(p,face,GatherDistance(here,p)+Mathf.Abs(bank-1.65f)*2);
    }
   }else if(task=="explore"){
    // A fixed daily scenic stop, not a new random destination every few seconds.
    int hash=unchecked(day*137+a.data.id.Length*79+a.scheduleSlot*31);
    for(int i=0;i<16;i++){
     float angle=(hash+i*23)*Mathf.Deg2Rad;
     var p=home+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(6f+(i%3)*3f);
     if(Bank(p.x,p.z)>3)Offer(p,p+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*2,i);
    }
   }
   // If an optional destination does not exist yet, use a quiet spot near home.
   if(candidates.Count==0){for(int i=0;i<8;i++){float ang=i*Mathf.PI/4;var p=home+new Vector3(Mathf.Cos(ang),0,Mathf.Sin(ang))*2f;Offer(p,home,i);}}
   for(int i=0;i<candidates.Count;i++){
    if(GatherDistance(here,candidates[i])>.25f&&!ResidentStartMove(a,candidates[i],task=="rest"?.85f:1.15f))continue;
    goal=candidates[i];look=faces[i];return true;
   }
   return false;
  }
  void TickResidentRoutine(NpcActor a,float dt){
   int slot=RoutineSlot(a,ResidentHour,out string task);
   if(a.scheduleDay!=day||a.scheduleSlot!=slot){
    a.scheduleDay=day;a.scheduleSlot=slot;a.scheduleActivity=task;a.scheduleGoalSet=false;
    a.moving=false;a.route=null;a.fountainTarget=null;a.scheduleRetry=0;
   }
   if(a.moving)return;
   a.scheduleRetry-=dt;
   if(!a.scheduleGoalSet){
    if(a.scheduleRetry>0)return;
    if(!PickRoutineGoal(a,task,out a.scheduleGoal,out a.scheduleLook)){a.scheduleRetry=5f;a.activity="rest";return;}
    a.scheduleGoalSet=true;a.activity=task;
    if(task=="fountain")foreach(var f in villageFountains)if(f.root!=null&&GatherDistance(f.root.position,a.scheduleLook)<.1f){a.fountainTarget=f.root;a.fountainSpot=a.scheduleGoal;break;}
    return;
   }
   if(GatherDistance(a.root.position,a.scheduleGoal)>.32f){
    if(a.scheduleRetry<=0){if(!ResidentStartMove(a,a.scheduleGoal,1.05f)){a.scheduleGoalSet=false;a.fountainTarget=null;a.scheduleRetry=4f;}else a.scheduleRetry=2f;}
    return;
   }
   a.activity=task;
   Vector3 look=a.scheduleLook-a.root.position;look.y=0;
   if(look.sqrMagnitude>.01f)a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(look),1-Mathf.Exp(-dt*4f));
   if(task=="social"){
    foreach(var other in npcActors.Values)if(other!=a&&other.root!=null&&GatherDistance(a.root.position,other.root.position)<2.2f&&!other.moving){
     if(a.data.lastSocialDay!=day){a.data.lastSocialDay=day;a.data.socialBond=Mathf.Min(10,a.data.socialBond+1);}break;
    }
   }
  }
  void AnimateResidentActivity(NpcActor a,bool moving){
   string kind=!moving&&npcDialogue!=a&&a.scheduleGoalSet&&GatherDistance(a.root.position,a.scheduleGoal)<.35f?a.activity:"";
   bool fishing=kind=="fish"&&Bank(a.scheduleLook.x,a.scheduleLook.z)<0;
   bool gardening=kind=="garden"&&farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(a.scheduleLook.x),Mathf.RoundToInt(a.scheduleLook.z)));
   string prop=fishing?"rod":gardening?"water":"";
   if(a.workPropKind!=prop){
    if(a.workProp!=null){a.workProp.gameObject.SetActive(false);Destroy(a.workProp.gameObject);}
    a.workProp=null;a.workPropKind=prop;
    if(prop!=""){
     a.workProp=Pivot("NPC work "+prop,a.rightArm,new Vector3(0,-.32f,.055f));
     if(fishing){if(!ImportedWild("rod",a.workProp))GatherPrimitive(PrimitiveType.Cylinder,a.workProp,new Vector3(0,0,.48f),new Vector3(.045f,.48f,.045f),Quaternion.Euler(90,0,0),"a36e44");}
     else if(!FarmModel("water",a.workProp))GatherPrimitive(PrimitiveType.Cube,a.workProp,new Vector3(0,0,.18f),new Vector3(.22f,.20f,.28f),Quaternion.identity,"91afb2");
    }
   }
   if(fishing){float cycle=Mathf.Repeat(Time.time+a.gait*.1f,12f);float cast=cycle<1.2f?Mathf.Sin(cycle/1.2f*Mathf.PI):0;a.rightArm.localRotation=Quaternion.Euler(-20-cast*75,0,-12);a.leftArm.localRotation=Quaternion.Euler(-12,0,12);}
   else if(gardening){a.rightArm.localRotation=Quaternion.Euler(-32-Mathf.Sin(Time.time*1.8f)*18,0,-10);}
   else if(kind=="rest"){a.leftArm.localRotation=Quaternion.Euler(4,0,-5);a.rightArm.localRotation=Quaternion.Euler(4,0,5);}
  }
  sealed class ResidentLine {
   public string key,text;public int weight;
   public ResidentLine(string key,string text,int weight){this.key=key;this.text=text;this.weight=weight;}
  }
  string SelectResidentLine(NpcSave s,List<ResidentLine> lines){
   var recent=new List<string>(s.recentLines??Array.Empty<string>());
   int sum=0;foreach(var line in lines)if(!recent.Contains(line.key))sum+=line.weight;
   // Exhaustion: release oldest entries, not the most recent line.
   while(sum==0&&recent.Count>0){recent.RemoveAt(0);foreach(var line in lines)if(!recent.Contains(line.key))sum+=line.weight;}
   if(sum==0)return lines[0].text;
   int roll=UnityEngine.Random.Range(0,sum);ResidentLine chosen=lines[0];
   foreach(var line in lines)if(!recent.Contains(line.key)){roll-=line.weight;if(roll<0){chosen=line;break;}}
   recent.Add(chosen.key);while(recent.Count>10)recent.RemoveAt(0);s.recentLines=recent.ToArray();
   return chosen.text;
  }
  int RareFishCaught()=>(int)Math.Min(int.MaxValue,(long)Mathf.Max(0,discoveries[3])+Mathf.Max(0,discoveries[5]));
  string[] ResidentDialogue(NpcActor a){
   if(a.data.id==GardenerId)return GardenDialogue(a);
   var s=a.data;bool fisher=s.id==FisherId;int previousDay=s.lastTalkDay;
   bool first=!s.met;int caught=TotalFishCaught(),rare=RareFishCaught();
   bool newRare=rare>s.rareSeen&&s.met,newFish=caught>s.fishSeen&&s.met;
   if(previousDay!=day)s.friendship=Mathf.Clamp(s.friendship+1,0,10);
   s.lastTalkDay=day;s.met=true;if(s.talkCount<int.MaxValue)s.talkCount++;
   // Story messages take precedence over random chatter.
   if(!fisher&&day==2&&first){s.fishSeen=caught;s.rareSeen=rare;return travelerGreeting;}
   if(!fisher&&day>=3&&!travelerHint&&!HasNpc(FisherId)){travelerHint=true;s.fishSeen=caught;s.rareSeen=rare;return travelerAdvice;}
   if(!fisher&&HasNpc(FisherId)&&!s.celebratedArrival){s.celebratedArrival=true;s.fishSeen=caught;s.rareSeen=rare;return travelerSuccess;}
   if(fisher&&first){s.fishSeen=caught;s.rareSeen=rare;return new[]{"Olá! Sou o Pescador. Ouvi dizer que esta ilha tem gente boa de pesca!","Traga seus peixes para mim. Também tenho varas melhores e iscas especiais."};}
   // A real change in the saved catch journal is acknowledged once.
   if(fisher&&newRare){s.rareSeen=rare;s.fishSeen=caught;return new[]{"Uma captura rara entrou no seu diário desde nossa última conversa. Muito bem!"};}
   if(newFish&&UnityEngine.Random.value<.45f){s.fishSeen=caught;s.rareSeen=rare;return new[]{fisher?"Vejo que suas pescarias renderam desde a última vez!":"Você andou pescando desde que conversamos. A ilha guarda boas surpresas!"};}
   if(previousDay>0&&day-previousDay>=3){s.fishSeen=caught;s.rareSeen=rare;return new[]{fisher?"Faz alguns dias que não nos vemos. Como vão as pescarias?":"Faz tempo que não conversamos! O que você descobriu por aqui?"};}
   var pool=new List<ResidentLine>();
   void Add(string key,string line,int weight=2){pool.Add(new ResidentLine(key,line,weight));}
   int hour=ResidentHour;
   if(a.activity=="fountain"&&a.fountainTarget!=null&&!a.moving){Add("fountain1","O som desta fonte é tão tranquilo. Gosto de descansar aqui.",9);Add("fountain2","A vila ficou mais acolhedora com esta fonte!",8);}
   if(fisher){
    Add("f01","Uma boa pescaria começa com paciência.");Add("f02","Observe a sombra do peixe antes de lançar a linha.");
    Add("f03","O mar e os rios guardam peixes diferentes.");Add("f04","Nem todo peixe raro aparece no mesmo lugar.");
    Add("f05","Se perder uma captura, respire e tente de novo.");Add("f06","Uma vara melhor ajuda a alcançar peixes mais distantes.");
    Add("f07","As iscas especiais são usadas quando você lança a linha.");Add("f08","Pode trazer seus peixes quando quiser negociar.");
    Add("f09","Gosto de ouvir o som da água enquanto espero.");Add("f10","O melhor equipamento não substitui a prática.");
    Add("f11","Já passei manhãs inteiras esperando um único peixe.");Add("f12","Não tenha pressa quando a água estiver quieta.");
    if(hour<11&&hour>=6){Add("fm1","Bom dia! Gosto de visitar as margens cedo.",5);Add("fm2","O começo do dia é perfeito para observar a água.",5);}
    else if(hour>=21||hour<6){Add("fn1","A noite chegou. Hoje vou descansar um pouco.",5);Add("fn2","Até um pescador precisa de uma noite tranquila.",5);}
    else{Add("fa1","Vou dar uma olhada nas margens mais tarde.",4);Add("fa2","Ainda temos bastante dia para uma boa pescaria.",4);}
    if(Rainy){Add("fr1","A chuva não me incomoda. Vale observar os peixes.",6);Add("fr2","As gotas deixam a superfície da água diferente.",5);}
    if(Stormy)Add("fs1","A tempestade traz mais peixes, mas prefiro esperar em terra firme.",8);
    if(Windy)Add("fw1","Com esse vento, preste atenção na hora de lançar a linha.",6);
    if(s.fishSold>0){Add("ft1","Obrigado pelos "+s.fishSold+" peixes que já negociamos!",5);
     if(!string.IsNullOrEmpty(s.lastSoldFish))Add("ft2","Lembro do último peixe que você me vendeu: "+s.lastSoldFish+".",5);}
    if(s.purchases>0)Add("fp1","Espero que o equipamento e as iscas que comprou estejam ajudando.",4);
    if(rodTier>0)Add("fp2","Como está se adaptando à sua vara melhorada?",4);
    if(s.friendship>=5){Add("ff1","Você tem jeito para isso. Gosto de conversar com você.",5);Add("ff2","Com o tempo, aprenderemos muito sobre os peixes desta ilha.",5);}
    if(s.friendship>=9)Add("ff3","Sempre fico contente quando você passa para conversar, meu amigo!",6);
    if(s.socialBond>0)Add("fv1","O Viajante e eu já nos encontramos por aqui. Ele conhece boas histórias.",3);
   }else{
    Add("v01","Cada caminho desta ilha parece guardar uma surpresa.");Add("v02","Gosto de explorar sem decidir antes o destino.");
    Add("v03","Um lugar vira lar aos poucos.");Add("v04","Já reparou como a paisagem muda conforme o dia passa?");
    Add("v05","Às vezes vale parar só para observar a ilha.");Add("v06","Conhecer lugares novos é uma das minhas coisas favoritas.");
    Add("v07","Imagine quantas histórias ainda vão começar aqui.");Add("v08","Sempre encontro algo diferente quando volto a um caminho antigo.");
    Add("v09","Não precisa construir tudo de uma vez.");Add("v10","Uma caminhada sempre me ajuda a organizar as ideias.");
    Add("v11","Gosto de ver como você está transformando este lugar.");Add("v12","Os melhores encontros acontecem quando menos se espera.");
    if(hour>=6&&hour<11){Add("vm1","Bom dia! Estou pensando em explorar um caminho novo.",5);Add("vm2","A ilha tem um encanto especial de manhã.",5);}
    else if(hour>=21||hour<6){Add("vn1","Já está escuro. Amanhã teremos mais aventuras.",5);Add("vn2","Vou descansar e continuar minhas andanças depois.",5);}
    else{Add("va1","Que tal explorar um cantinho diferente hoje?",4);Add("va2","O dia passou rápido por aqui!",4);}
    if(Rainy){Add("vr1","O cheiro da terra depois da chuva é maravilhoso.",6);Add("vr2","As plantas devem estar adorando esse tempo.",5);}
    if(Stormy)Add("vs1","Com essa tempestade, melhor ficar longe das margens.",8);
    if(Windy)Add("vw1","O vento parece querer me levar para outra aventura.",6);
    if(day>=3&&!HasNpc(FisherId)){
     Add("vp1",caught>=20&&ReadyHouse(FisherId)==null?"Já pescou o suficiente! Agora precisamos de uma casa para ele.":"Já foram "+Mathf.Min(20,caught)+" de 20 peixes. Continue, estamos chegando lá!",8);
     Add("vp2","Acho que um pescador famoso adoraria conhecer esta ilha.",5);
    }
    if(HasNpc(FisherId)){Add("vf1","É bom ter mais alguém vivendo na ilha.",5);Add("vf2","O Pescador sabe muito sobre as águas daqui.",4);}
    if(s.friendship>=5){Add("vf3","Fico feliz de ver você de novo. Já me sinto em casa.",5);Add("vf4","É bom ter alguém com quem compartilhar minhas histórias.",5);}
    if(s.friendship>=9)Add("vf5","Mesmo quando eu viajar pelo mundo, vou lembrar desta ilha e da nossa amizade.",6);
    if(s.socialBond>0)Add("vv1","Conversei um pouco com o Pescador. É bom ouvir histórias diferentes.",4);
   }
   return new[]{SelectResidentLine(s,pool)};
  }
  void RecordFishingTrade(int soldKind){
   if(!npcActors.TryGetValue(FisherId,out var a))return;
   var s=a.data;
   if(soldKind>=0&&soldKind<6){
    if(s.fishSold<int.MaxValue)s.fishSold++;
    s.lastSoldFish=itemNames[12+soldKind];
   }else if(s.purchases<int.MaxValue)s.purchases++;
   if(s.lastTradeDay!=day){s.lastTradeDay=day;s.friendship=Mathf.Clamp(s.friendship+1,0,10);}
  }

  NpcSave[] CaptureNpcState(){
   var result=new List<NpcSave>(npcActors.Count);
   foreach(var a in npcActors.Values)if(a.root!=null){
    a.data.position=a.root.position;a.data.yaw=a.root.eulerAngles.y;result.Add(a.data);
   }
   return result.ToArray();
  }
  void RestoreNpcState(NpcSave[] saved){
   if(saved==null)return; // old saves intentionally have zero residents.
   foreach(var data in saved)if(!CreateNpc(data))Debug.LogWarning("Evergrove: NPC snapshot skipped (invalid position or duplicate ID).");
  }
  bool NpcCanTalk(NpcActor a){
   if(a==null||a.root==null||a.data.dialogue==null)return false;
   foreach(var line in a.data.dialogue)if(!string.IsNullOrWhiteSpace(line))return true;
   return false;
  }
  NpcActor NearbyNpc(bool allowBag=false){
   if(player==null||inventoryOpen&&!allowBag||craftOpen||journalOpen||buildOpen||fishingState>0)return null;
   float distance=NpcTalkRange;NpcActor best=null;
   foreach(var a in npcActors.Values)if(NpcCanTalk(a)){
    float d=GatherDistance(player.position,a.root.position);if(d<distance){distance=d;best=a;}
   }
   return best;
  }
  Rect NpcPromptRect(NpcActor a){
   var safe=Screen.safeArea;float k=UiScale;
   var point=cam.WorldToScreenPoint(a.root.position+Vector3.up*1.95f);
   if(point.z<=0)return new Rect(0,0,0,0);
   var gui=GatherGuiPoint(point);
   return new Rect(Mathf.Clamp(gui.x-83,safe.xMin/k+8,safe.xMax/k-174),Mathf.Clamp(gui.y-34,(Screen.height-safe.yMax)/k+200,(Screen.height-safe.yMin)/k-180),166,38);
  }
  void DrawNpcPrompt(){
   var a=NearbyNpc();if(a==null)return;
   var rect=NpcPromptRect(a);if(rect.width<=0)return;
   UiBox(rect,UiPanelColor,10);UiLabel(rect,Application.isMobilePlatform?"Conversar":"E • Conversar",uiSmall);
  }
  bool NpcPointer(Vector2 screen){
   var a=NearbyNpc();if(a==null||!NpcPromptRect(a).Contains(GatherGuiPoint(screen)))return false;
   return BeginNpcDialogue(a);
  }
  bool TryTalkToNpc(){var a=NearbyNpc();return a!=null&&BeginNpcDialogue(a);}
  bool BeginNpcDialogue(NpcActor a){
   if(!NpcCanTalk(a))return false;
   string[] lines=a.data.id==PirateId?PirateDialogue(a):IsLivingResident(a.data.id)?ResidentDialogue(a):a.data.dialogue;
   npcDialogueLines.Clear();
   foreach(var raw in lines){
    if(string.IsNullOrWhiteSpace(raw))continue;
    // Split on whitespace, preserving authored words and explicit newlines.
    foreach(var paragraph in raw.Replace("\r","").Split('\n')){
     string line="";
     foreach(var word in paragraph.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)){
      if(line.Length>0&&line.Length+word.Length+1>45){npcDialogueLines.Add(line);line="";}
      if(line.Length>0)line+=" ";
      string rest=word;while(rest.Length>45){if(line.Length>0){npcDialogueLines.Add(line.TrimEnd());line="";}npcDialogueLines.Add(rest.Substring(0,45));rest=rest.Substring(45);}line+=rest;
     }
     if(line.Length>0)npcDialogueLines.Add(line);
    }
   }
   if(npcDialogueLines.Count==0)return false;
   npcDialogue=a;npcDialogueIndex=0;moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;CancelBagDrag();
   var direction=player.position-a.root.position;direction.y=0;if(direction.sqrMagnitude>.001f)a.root.rotation=Quaternion.LookRotation(direction);
   if(IsLivingResident(a.data.id))SaveRoots();
   return true;
  }
  void CloseNpcDialogue(){if(npcDialogue!=null&&IsLivingResident(npcDialogue.data.id))npcDialogue.routineTimer=0;npcDialogue=null;npcDialogueLines.Clear();npcDialogueIndex=0;moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;}
  Rect NpcDialogueRect(){
   var safe=Screen.safeArea;float k=UiScale,w=Mathf.Min(680,safe.width/k-32);return new Rect(safe.center.x/k-w/2,(Screen.height-safe.yMin)/k-180,w,156);
  }
  Rect NpcDialogueNext(Rect r)=>new Rect(r.xMax-150,r.yMax-42,134,32);
  Rect NpcDialogueClose(Rect r)=>new Rect(r.xMax-50,r.y+8,40,36);
  void NextNpcDialogue(){
   npcDialogueIndex+=3;
   if(npcDialogueIndex>=npcDialogueLines.Count){string id=npcDialogue!=null?npcDialogue.data.id:"";CloseNpcDialogue();if(id==FisherId)OpenFishingShop();else if(id==GardenerId)OpenGardenShop();}
  }
  void UpdateNpcDialogue(){
   if(npcDialogue.root==null||Input.GetKeyDown(KeyCode.Escape)){CloseNpcDialogue();return;}
   if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space)){NextNpcDialogue();return;}
   var r=NpcDialogueRect();
   if(!Application.isMobilePlatform&&Input.GetMouseButtonDown(0)){
    var p=GatherGuiPoint(Input.mousePosition);if(NpcDialogueClose(r).Contains(p))CloseNpcDialogue();else if(NpcDialogueNext(r).Contains(p))NextNpcDialogue();return;
   }
   for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase!=TouchPhase.Began)continue;var p=GatherGuiPoint(t.position);if(NpcDialogueClose(r).Contains(p)){CloseNpcDialogue();return;}if(NpcDialogueNext(r).Contains(p)){NextNpcDialogue();return;}}
  }
  void DrawNpcDialogue(){
   var r=NpcDialogueRect();UiPanel(r);
   UiLabel(new Rect(r.x+18,r.y+6,r.width-76,32),npcDialogue.data.displayName,uiHeading);
   UiClose(new Vector2(r.xMax-30,r.y+26));
   for(int i=0;i<3&&npcDialogueIndex+i<npcDialogueLines.Count;i++)UiLabel(new Rect(r.x+18,r.y+42+i*23,r.width-36,23),npcDialogueLines[npcDialogueIndex+i],uiSecondary);
   var next=NpcDialogueNext(r);UiTile(next,true);UiLabel(next,npcDialogueIndex+3>=npcDialogueLines.Count?((npcDialogue.data.id==FisherId||npcDialogue.data.id==GardenerId)?"Negociar":"Fechar"):"Continuar",uiDarkCenter);
  }
 }
}
