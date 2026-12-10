using System;
using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // No default residents and no automatic spawning. Future arrival/role systems call this API.
  [Serializable] public sealed class NpcSave {
   public int visitUntil, visitCount, announcedVisit, challengeShownDay;
   public bool invited, challengePaid, moveGreeting;
   public Vector3 visitPropPoint;
   public string id,displayName,skin,hair,shirt,shorts;
   public Vector3 position; public float yaw;
   public string[] dialogue;
   // Optional fields: absent in older saves; the existing JSON save remains compatible.
   public bool routineHomeSet,met,celebratedArrival,atHome,travelerSleeping;public float homeUntil;
   public Vector3 routineHome;
   public int lastGiftDay;public int friendship,lastTalkDay,talkCount,fishSeen,rareSeen,fishSold,lastTradeDay,purchases,lastSocialDay,socialBond;
   public string lastSoldFish;
   public string[] recentLines;
   public int travelerAdviceMask;public string travelerLastAdvice;public bool travelerFisherHintGiven;public int travelerAdviceDay,travelerCasualTalks;
  }
  sealed class NpcActor {
   public Transform visitorProp,netProp; public Bounds stallBounds; public float disembarkTime; public Mesh bodyMesh;
   public NpcSave data; public Transform root,visual,leftLeg,rightLeg,leftArm,rightArm;
   public bool travelerWaking;public float travelerWakeTime;public Quaternion travelerWakeYaw,travelerWakeTarget;
   public bool moving; public Vector3 destination; public float speed,gait;
   public float simulationDebt;public VillageStop visit,previousStop;
   public string activity;
   public Transform fountainTarget;
   public Vector3 fountainSpot;
   public int routineSeed;
   public int scheduleDay=-1,scheduleSlot=-1;
   public string scheduleActivity;
   public Vector3 scheduleGoal,scheduleLook;
   public bool scheduleGoalSet;
   public float scheduleRetry;
   public List<Vector3> route,routeBuffer;
   public int routeIndex;
   public Transform workProp;
   public string workPropKind;
   public Transform head,eyeL,eyeR,rodProp,waterProp,npcFloat;
   public LineRenderer npcLine;
   public LineRenderer[] wateringStreams;
   public bool fishingEffectVisible,wateringEffectVisible;
   public float motionBlend,actualSpeed,idleTime,actionTime,blinkTime=3f,arrivedTime,blockedTime;
   public int activityStep,failedRoutes;
   public bool scheduleFallback;
   public string lastPose;
   public NpcActor socialPartner;public double nextSocialTime;
    public bool returningHome,homeIndoorLeaving;public int homeDoorPhase,homeIndoorIndex,homeIndoorStep;public float homeDoorProgress,homeRouteRetry,homeIndoorWait;public Vector3 homeDoorStart,homeIndoorTarget;public List<Vector3> homeIndoorRoute;
  }
  readonly Dictionary<string,NpcActor> npcActors=new Dictionary<string,NpcActor>(StringComparer.Ordinal);
  NpcActor npcDialogue;
  readonly List<string> npcDialogueLines=new List<string>();
  int npcDialogueIndex;
  int dialogueVisible,dialoguePageLength,dialogueVoiceIndex;
  float dialogueRevealClock;
  AudioSource dialogueVoice;
  AudioClip[] dialogueSyllables;
  // Original short voiced syllables synthesized locally; no external audio assets.
  void InitDialogueVoice(){
   if(dialogueVoice!=null)return;
   dialogueVoice=SoundSource("NPC dialogue voice",false,.32f);
   dialogueSyllables=new AudioClip[7];
   float[] formant1={780,460,300,520,350,620,400};
   float[] formant2={1320,1850,2280,950,780,1550,1900};
   const int sampleRate=22050;
   for(int k=0;k<dialogueSyllables.Length;k++){
    int n=Mathf.RoundToInt(sampleRate*.075f);var samples=new float[n];
    float baseHz=178+k*7;
    for(int i=0;i<n;i++){
     float t=i/(float)sampleRate,u=i/(float)(n-1);
     float envelope=Mathf.SmoothStep(0,1,Mathf.Clamp01(u/.13f))*Mathf.Pow(1-u,1.2f);
     float phase=2*Mathf.PI*baseHz*(t+.045f*t*t);
     float sum=0,weight=0;
     for(int h=1;h<=14;h++){
      float hz=baseHz*h;
      float resonance=.12f+.85f*Mathf.Exp(-Mathf.Pow((hz-formant1[k])/240,2))+.48f*Mathf.Exp(-Mathf.Pow((hz-formant2[k])/370,2));
      float amplitude=resonance/Mathf.Sqrt(h);sum+=Mathf.Sin(phase*h)*amplitude;weight+=amplitude;
     }
     samples[i]=sum/Mathf.Max(.01f,weight)*envelope*.85f;
    }
    var clip=AudioClip.Create("Evergrove voiced syllable "+k,n,1,sampleRate,false);
    clip.SetData(samples,0);owned.Add(clip);dialogueSyllables[k]=clip;
   }
  }
  void PlayDialogueLetter(char letter){
   if(soundMuted||!char.IsLetterOrDigit(letter))return;
   InitDialogueVoice();
   char c=char.ToLowerInvariant(letter);
   int vowel="aáàâã".IndexOf(c)>=0?0:"eéê".IndexOf(c)>=0?1:"ií".IndexOf(c)>=0?2:"oóôõ".IndexOf(c)>=0?3:"uú".IndexOf(c)>=0?4:5+(c%2);
   string id=npcDialogue.data.id;
   float pitch=id==PirateId?.78f:id==FisherId?.95f:id==GardenerId?1.17f:1.34f;
   dialogueVoice.pitch=pitch*(1+.085f*Mathf.Sin(dialogueVoiceIndex++*2.17f));
   dialogueVoice.PlayOneShot(dialogueSyllables[vowel],.85f);
  }
  void ResetDialogueReveal(){
   dialogueVisible=0;dialoguePageLength=0;dialogueRevealClock=.05f;
   for(int i=0;i<3&&npcDialogueIndex+i<npcDialogueLines.Count;i++)dialoguePageLength+=npcDialogueLines[npcDialogueIndex+i].Length;
   if(dialogueVoice!=null)dialogueVoice.Stop();
  }
  char DialogueLetterAt(int index){
   for(int i=0;i<3&&npcDialogueIndex+i<npcDialogueLines.Count;i++){
    string line=npcDialogueLines[npcDialogueIndex+i];if(index<line.Length)return line[index];index-=line.Length;
   }
   return ' ';
  }
  void TickDialogueReveal(float dt){
   if(dialogueVisible>=dialoguePageLength)return;
   dialogueRevealClock-=dt;int steps=0;bool played=false;
   while(dialogueRevealClock<=0&&dialogueVisible<dialoguePageLength&&steps++<8){
    char c=DialogueLetterAt(dialogueVisible++);
    if(!played&&char.IsLetterOrDigit(c)){PlayDialogueLetter(c);played=true;}
    dialogueRevealClock+=c=='.'||c=='!'||c=='?'?.19f:c==','||c==';'||c==':'?.105f:char.IsWhiteSpace(c)?.018f:.034f;
   }
   if(steps>=8)dialogueRevealClock=Mathf.Max(0,dialogueRevealClock);
  }
  const float NpcTalkRange=2.2f,NpcSeparation=.62f;
  const string PirateId="evergrove.pirate";
  readonly string[] pirateGreeting={
   "Arrr! Uma tempestade levou meu navio direto para esta praia. Ainda bem que encontrei terra firme!",
   "Já viajei por muitos mares, mas esta ilha tem algo especial.",
   "Acho que vou ficar por aqui. Tenho um mapa do tesouro para vender a cada dia!"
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
   if(ResidentChatMember(a))ClearResidentChat(false);
   if(npcDialogue==a)CloseNpcDialogue();
   ClearVisitorProp(a);
   if(a.bodyMesh!=null){owned.Remove(a.bodyMesh);Destroy(a.bodyMesh);}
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
  bool NpcNearPoint(Vector3 p,float radius,NpcActor except=null){
   foreach(var a in npcActors.Values)if(a!=except&&ResidentOutdoor(a)&&GatherDistance(a.root.position,p)<radius)return true;
   return false;
  }
  bool NpcBlocksPlayer(Vector3 next,Vector3 previous){
   if(eventMerchantActor!=null&&eventMerchantActor.root!=null&&eventMerchantActor.root.gameObject.activeSelf){
    var p=eventMerchantActor.root.position;float d=GatherDistance(p,next);
    if(d<NpcSeparation&&d<GatherDistance(p,previous))return true;
   }
   foreach(var a in npcActors.Values)if(ResidentOutdoor(a)){
     float distance=GatherDistance(a.root.position,next);
    if(distance<NpcSeparation&&distance<GatherDistance(a.root.position,previous))return true;
   }
   return false;
  }
  bool NpcValidPoint(Vector3 p,NpcActor self,bool avoidPlayer){
   if(float.IsNaN(p.x)||float.IsNaN(p.z)||float.IsInfinity(p.x)||float.IsInfinity(p.z)||Mathf.Abs(p.x)>Extent||Mathf.Abs(p.z)>Extent||!Walkable(p))return false;
   if(avoidPlayer&&player!=null&&GatherDistance(player.position,p)<NpcSeparation)return false;
   foreach(var a in npcActors.Values)if(a!=self&&ResidentOutdoor(a)&&GatherDistance(a.root.position,p)<NpcSeparation)return false;
   return true;
  }
  bool CreateNpc(NpcSave data){
   if(data==null||string.IsNullOrWhiteSpace(data.id)||string.IsNullOrWhiteSpace(data.displayName)||npcActors.ContainsKey(data.id))return false;
    var savedHouse=data.atHome?ReadyHouse(data.id):null;
    if(savedHouse!=null)data.position=ResidentDoor(savedHouse);else {data.atHome=false;if(!NpcValidPoint(data.position,null,false))return false;}
   string skin=NpcColor(data.skin,"e9b58c"),hair=NpcColor(data.hair,"624332"),shirt=NpcColor(data.shirt,"438b81"),shorts=NpcColor(data.shorts,"415b6c");
   data.skin=skin;data.hair=hair;data.shirt=shirt;data.shorts=shorts;
   var p=data.position;p.y=WalkingGround(p)+.025f;
   if(IsLivingResident(data.id)||data.id==PirateId){
    if(!data.routineHomeSet||!NpcValidPoint(data.routineHome,null,false)){data.routineHome=p;data.routineHomeSet=true;}
    data.friendship=Mathf.Clamp(data.friendship,0,10);
   }
   int routineSeed=0;
   foreach(char letter in data.id)routineSeed=unchecked(routineSeed*31+letter);
   var a=new NpcActor{data=data,routineSeed=routineSeed,root=Pivot("NPC "+data.id,landscape,Vector3.zero)};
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
   npcActors.Add(data.id,a);RestoreResidentHome(a);if(TravelerSleeping(a))PoseSleepingTraveler(a,0);return true;
  }
  void UpdateNpcs(float dt){
   UpdateCommunityFair(dt);UpdateMovingSeats(dt);
   if(requestBoardIntroPhase==0)TickResidentSocial(dt);
   foreach(var a in npcActors.Values){
    if(a.root==null)continue;
    if(cinematicActive&&cinemaStaged.Contains(a.data.id)){a.idleTime+=dt;AnimateResidentActivity(a,false,dt);continue;}
     if(a.disembarkTime>0){TickDisembark(a,dt);continue;}
     bool detailed=!a.data.atHome&&(NeedsFullSimulation(a.root.position,7f)||npcDialogue==a||RequestIntroActor(a));
     a.simulationDebt+=dt;
     float interval=a.data.atHome?.5f:titleQuality<2?.24f:.16f;
     if(!detailed&&a.simulationDebt<interval)continue;
     float stepTime=a.simulationDebt;a.simulationDebt=0;
      if(TravelerSleeping(a)){PoseSleepingTraveler(a,stepTime);continue;}
     if(npcDialogue!=a&&!ResidentChatMember(a)&&!RequestIntroActor(a)){
      var lot=a.data.visitUntil==0?ReadyHouse(a.data.id):null;
      bool scheduled=IsLivingResident(a.data.id)||a.data.id==PirateId;
      string task=null;
      int slot=(scheduled||lot!=null)?RoutineSlot(a,lot!=null,out task):-1;
      if(TickResidentHouse(a,lot,task,stepTime))continue;
      if(scheduled&&!a.returningHome)TickResidentRoutine(a,slot,task,stepTime);
     }
    var p=a.root.position;var delta=a.destination-p;delta.y=0;bool walking=false;
    if(a.moving&&npcDialogue!=a){
     if(delta.sqrMagnitude<.0025f){if(a.route!=null&&++a.routeIndex<a.route.Count)a.destination=a.route[a.routeIndex];else{a.route=null;a.moving=false;}}
     else{
      float desired=a.speed*Mathf.Lerp(.35f,1,Mathf.Clamp01(delta.magnitude/.65f));
      a.actualSpeed=Mathf.MoveTowards(a.actualSpeed,desired,stepTime*3.6f);
      var step=Vector3.ClampMagnitude(delta,a.actualSpeed*stepTime);var next=p+step;
      int checks=Mathf.Max(1,Mathf.CeilToInt(step.magnitude/.15f));bool clear=true;
       for(int j=1;j<=checks;j++){var q=Vector3.Lerp(p,next,(float)j/checks);if(!NpcValidPoint(q,a,true)||((IsLivingResident(a.data.id)||a.data.id==PirateId)&&!ResidentPlotClear(q))){clear=false;break;}}
       if(clear){
       next.y=WalkingGround(next)+.025f;a.root.position=next;
       a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(delta),1-Mathf.Exp(-stepTime*12));walking=true;
      }else{a.blockedTime+=stepTime;if(a.blockedTime>.85f){a.moving=false;a.route=null;a.scheduleRetry=.8f;a.failedRoutes++;a.blockedTime=0;}}
      if(clear)a.blockedTime=0;
     }
    }
    float moved=GatherDistance(p,a.root.position);
    a.gait=Mathf.Repeat(a.gait+moved*(RequestIntroActor(a)?7.5f:5.6f),Mathf.PI*2);
    if(!walking)a.actualSpeed=Mathf.MoveTowards(a.actualSpeed,0,stepTime*4.2f);
    a.motionBlend=Mathf.MoveTowards(a.motionBlend,walking?1:0,stepTime*5);
    a.idleTime+=stepTime;
    if(!detailed){SetNpcWorkEffects(a,false,false);continue;}
    AnimateResidentActivity(a,walking,stepTime);
   }
  }

  bool IsLivingResident(string id)=>id==TravelerId||id==FisherId||id==GardenerId||Specialist(id);
  int ResidentHour=>(6+Mathf.FloorToInt(dayClock/DaySeconds*24))%24;
  bool ResidentPlotClear(Vector3 p){
   return !farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z)));
  }
  bool ResidentRouteClear(NpcActor a,Vector3 destination){
   int steps=Mathf.Max(1,Mathf.CeilToInt(GatherDistance(a.root.position,destination)/.25f));
   // ResidentStartMove already checked the destination.
   for(int i=1;i<steps;i++){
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
  // The island simulation calls searches synchronously. Only the finished route belongs to an actor.
  readonly List<Vector2Int> routeHeap=new List<Vector2Int>();
  struct RouteEntry { public Vector2Int parent; public float cost,priority; public int order,index; }
  readonly Dictionary<Vector2Int,RouteEntry> routeEntries=new Dictionary<Vector2Int,RouteEntry>();
  readonly List<Vector3> routeReverse=new List<Vector3>();
  int lastPathFrame=-1;
  bool RouteEarlier(Vector2Int a,Vector2Int b){
   var x=routeEntries[a];var y=routeEntries[b];
   return x.priority<y.priority||x.priority==y.priority&&x.order<y.order;
  }
  void SetHeapNode(int index,Vector2Int key){
   routeHeap[index]=key;var entry=routeEntries[key];entry.index=index;routeEntries[key]=entry;
  }
  void OfferRoute(Vector2Int key,Vector2Int parent,float cost,float priority){
   bool found=routeEntries.TryGetValue(key,out var entry);
   if(!found){entry.order=routeEntries.Count;entry.index=routeHeap.Count;routeHeap.Add(key);}
   entry.parent=parent;entry.cost=cost;entry.priority=priority;routeEntries[key]=entry;
   int at=entry.index;
   while(at>0){int up=(at-1)/2;var other=routeHeap[up];if(!RouteEarlier(key,other))break;SetHeapNode(at,other);at=up;}
   SetHeapNode(at,key);
  }
  Vector2Int PopRoute(){
   var first=routeHeap[0];var last=routeHeap[routeHeap.Count-1];routeHeap.RemoveAt(routeHeap.Count-1);
   if(routeHeap.Count>0){
    int at=0;
    while(at*2+1<routeHeap.Count){
     int child=at*2+1;if(child+1<routeHeap.Count&&RouteEarlier(routeHeap[child+1],routeHeap[child]))child++;
     if(!RouteEarlier(routeHeap[child],last))break;SetHeapNode(at,routeHeap[child]);at=child;
    }
    SetHeapNode(at,last);
   }
   var entry=routeEntries[first];entry.index=-1;routeEntries[first]=entry;return first;
  }
  bool ResidentStartMove(NpcActor a,Vector3 dest,float speed){
   if(!NpcValidPoint(dest,a,true)||!ResidentPlotClear(dest))return false;
   a.route=null;a.routeIndex=0;
   if(ResidentRouteClear(a,dest)){a.destination=dest;a.speed=speed;a.moving=true;return true;}
   const float grid=.85f;
   Vector2Int Key(Vector3 p)=>new Vector2Int(Mathf.RoundToInt(p.x/grid),Mathf.RoundToInt(p.z/grid));
   Vector3 Pos(Vector2Int k)=>new Vector3(k.x*grid,0,k.y*grid);
   Vector2Int from=Key(a.root.position),goal=Key(dest);
   routeHeap.Clear();routeEntries.Clear();lastPathFrame=Time.frameCount;
   float searchLimit=Vector2Int.Distance(goal,from)+18;
   // Start from reachable grid cells rather than snapping the NPC into an obstacle.
   for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
    var k=from+new Vector2Int(dx,dz);var p=Pos(k);
    if(!RouteTerrain(p)||!RouteSegment(a.root.position,p))continue;
    float initial=GatherDistance(a.root.position,p);OfferRoute(k,k,initial,initial+Vector2Int.Distance(k,goal)*grid);
   }
   for(int iteration=0;iteration<1000&&routeHeap.Count>0;iteration++){
    var current=PopRoute();
    var p=Pos(current);
    if(GatherDistance(p,dest)<=grid*1.5f&&RouteSegment(p,dest)){
     var route=routeReverse;route.Clear();var k=current;
     while(true){route.Add(Pos(k));var prev=routeEntries[k].parent;if(prev==k)break;k=prev;}
     route.Reverse();route.Add(dest);
     // Simplify the route without cutting corners through obstacles.
     var smooth=a.routeBuffer??=new List<Vector3>();
     smooth.Clear();Vector3 last=a.root.position;int i=0;
     while(i<route.Count){int j=route.Count-1;while(j>i&&!RouteSegment(last,route[j]))j--;smooth.Add(route[j]);last=route[j];i=j+1;}
     a.route=smooth;a.routeIndex=0;a.destination=smooth[0];a.speed=speed;a.moving=true;return true;
    }
    for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
     if(dx==0&&dz==0)continue;
     var next=current+new Vector2Int(dx,dz);
     bool known=routeEntries.TryGetValue(next,out var entry);if(known&&entry.index<0)continue;
     // Bound search around the journey so a remote inaccessible goal cannot stall the game.
     if(Vector2Int.Distance(next,from)>searchLimit)continue;
     float nextCost=routeEntries[current].cost+grid*(dx!=0&&dz!=0?1.4142f:1f);
     if(known&&entry.cost<=nextCost)continue;
     if(!RouteSegment(p,Pos(next)))continue;
     OfferRoute(next,current,nextCost,nextCost+Vector2Int.Distance(next,goal)*grid);
    }
   }
   return false;
  }
  // Different schedules overlap naturally instead of every NPC changing tasks together.
  int RoutineSlot(NpcActor a,bool hasHouse,out string task){
   float hour=Mathf.Repeat(6f+dayClock/DaySeconds*24f,24f);
   bool fisher=a.data.id==FisherId,gardener=a.data.id==GardenerId,pirate=a.data.id==PirateId;
   if(Stormy||hour<6||hour>=21){task="rest";return 0;}
   if(FairAttendance){task="party";return 9;}
   if(DetailVillageParty(hour)){task="party";return 8;}
   float shift=fisher?-.35f:a.data.id==EntomologistId?.4f:gardener?.15f:pirate?.55f:a.data.id==CookId?.65f:a.data.id==CarpenterId?-.15f:0;
   // Vary departure by up to twelve game minutes, consistently after a reload.
   int dailyOffset=(int)(unchecked((uint)(a.routineSeed*31+day*17))%25u)-12;
   float t=hour-shift-dailyOffset/60f;
   if(t<7.5f){task="home";return 1;}
   if(t<11.5f){task=a.data.id==CarpenterId?"carpentry":a.data.id==CookId?"cook":a.data.id==EntomologistId?"inspect":fisher?"fish":gardener?"garden":pirate?"shore":"explore";return 2;}
   if(t<13.3f){task=hasHouse?"lunch":"picnic";return 3;}
   if(t<15.8f){task=a.data.id==CookId?"market":a.data.id==CarpenterId?"carpentry":a.data.id==EntomologistId?"inspect":fisher?"fish":gardener?"garden":pirate?"shore":"explore";return 4;}
   if(t<18.2f){task="social";return 5;}
   if(t<20f){task="fountain";return 6;}
   task="home";return 7;
  }
  readonly List<Vector3> routinePoints=new List<Vector3>(9),routineFaces=new List<Vector3>(9);
  readonly List<float> routineScores=new List<float>(9);
  bool PickRoutineGoal(NpcActor a,string task,out Vector3 goal,out Vector3 look){
   Vector3 home=a.data.routineHome,here=a.root.position;goal=home;look=home;a.scheduleFallback=false;
   a.visit=null;if(task!="social"&&!(a.data.visitUntil>0&&task=="inspect")&&ChooseVillageStop(a,task,out goal,out look))return true;
   var candidates=routinePoints;var faces=routineFaces;var scores=routineScores;
   candidates.Clear();faces.Clear();scores.Clear();
   void Offer(Vector3 p,Vector3 face,float score){
    if(scores.Count==8&&score>=scores[7])return;
    if(!NpcValidPoint(p,a,true)||!ResidentPlotClear(p))return;
    foreach(var other in npcActors.Values)if(other!=a&&ResidentOutdoor(other)&&other.scheduleGoalSet&&GatherDistance(other.scheduleGoal,p)<.85f)return;
    int i=scores.Count;while(i>0&&scores[i-1]>score)i--;
    if(i>=8)return;candidates.Insert(i,p);faces.Insert(i,face);scores.Insert(i,score);
    if(scores.Count>8){scores.RemoveAt(8);candidates.RemoveAt(8);faces.RemoveAt(8);}
   }
   if(task=="rest"||task=="home"){
    Offer(home,home+Vector3.forward,0);
    for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;Offer(home+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*1.1f,home,1);}
   }else if(task=="party"){
    var center=FairAttendance?fairRoot.position:DetailPartyCenter();
    for(int i=0;i<24;i++){float angle=i*Mathf.PI/12;var p=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(2.5f+(i%2)*.65f);Offer(p,center,GatherDistance(here,p)*.4f);}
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
   }else if(task=="cook"&&a.data.visitUntil>0){
    Offer(home,a.data.visitPropPoint,0);
   }else if(task=="carpentry"){
    if(a.data.visitUntil>0)foreach(var tree in LocalGatherNodes(home,20)){
     if(!tree.tree||tree.hp<=0||tree.root==null)continue;
     var center=tree.root.position;if(GatherDistance(home,center)>20)continue;
     var spot=center+(here-center).normalized*(tree.obstacle.extents.x+1);
     Offer(spot,center,GatherDistance(here,spot)-8);
    }
     foreach(var center in benchPoints){if(GatherDistance(home,center)>24f)continue;for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;var p=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*1.25f;Offer(p,center,GatherDistance(here,p));}}
    }else if(task=="garden"||task=="inspect"){
    if(task=="inspect"&&a.data.visitUntil>0)foreach(var bug in insects){
     if(bug.root==null||GatherDistance(home,bug.home)>24)continue;
     Offer(bug.home+Vector3.forward*.65f,bug.home,GatherDistance(here,bug.home)-12);
    }
    foreach(var plot in farm.Values){
     var center=CellPoint(new Vector2Int(plot.x,plot.z));if(GatherDistance(home,center)>24f)continue;
     for(int i=0;i<4;i++){float angle=i*Mathf.PI/2;var p=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*1.25f;Offer(p,center,GatherDistance(here,p)+(plot.crop<0?4:(task=="inspect"||a.data.visitUntil>0)&&plot.crop==6?-6:0)+(a.activityStep>0&&GatherDistance(center,a.scheduleLook)<.6f?15:0));}
    }
   }else if(task=="social"){
    foreach(var other in npcActors.Values){
     if(other==a||!ResidentOutdoor(other)||GatherDistance(home,other.root.position)>24f||!ResidentChatAvailable(other))continue;
     var center=other.root.position;
     for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;var p=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*1.65f;Offer(p,center,GatherDistance(here,p)+(other.scheduleActivity=="social"?0:6));}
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
    int hash=unchecked(day*137+a.data.id.Length*79+a.scheduleSlot*31+a.activityStep*103);
    for(int i=0;i<16;i++){
     float angle=(hash+i*23)*Mathf.Deg2Rad;
     var p=home+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(6f+(i%3)*3f);
     if(Bank(p.x,p.z)>3)Offer(p,p+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*2,i);
    }
   }
   if(task=="social"&&candidates.Count==0&&ChooseVillageStop(a,task,out goal,out look))return true;
   // If an optional destination does not exist yet, use a quiet spot near home.
   if(candidates.Count==0){a.scheduleFallback=true;for(int i=0;i<8;i++){float ang=i*Mathf.PI/4;var p=home+new Vector3(Mathf.Cos(ang),0,Mathf.Sin(ang))*2f;Offer(p,home,i);}}
   for(int i=0;i<Mathf.Min(candidates.Count,3);i++){
    if(GatherDistance(here,candidates[i])>.25f&&!ResidentStartMove(a,candidates[i],task=="rest"?.85f:task=="explore"?1.05f:1.15f))continue;
    goal=candidates[i];look=faces[i];return true;
   }
   return false;
  }
  void TickResidentRoutine(NpcActor a,int slot,string task,float dt){
   if(a.scheduleDay!=day||a.scheduleSlot!=slot||a.scheduleActivity!=task||a.visit!=null&&a.visit.root==null){
    a.visit=null;
    a.scheduleDay=day;a.scheduleSlot=slot;a.scheduleActivity=task;a.scheduleGoalSet=false;
    a.moving=false;a.route=null;a.fountainTarget=null;a.socialPartner=null;
    a.activityStep=0;a.arrivedTime=0;a.failedRoutes=0;a.scheduleRetry=.3f+(a.data.id.Length%5)*.23f;
   }
   if(a.moving)return;
   a.scheduleRetry-=dt;
   if(!a.scheduleGoalSet){
    if(a.scheduleRetry>0||lastPathFrame==Time.frameCount)return;
    if(!PickRoutineGoal(a,task,out a.scheduleGoal,out a.scheduleLook)){a.scheduleRetry=6f+(a.data.id.Length%4);a.activity="rest";return;}
    a.scheduleGoalSet=true;a.activity=a.visit!=null?a.visit.action:a.scheduleFallback?"rest":task;a.arrivedTime=0;a.failedRoutes=0;
    if(task=="fountain"&&!a.scheduleFallback)foreach(var f in villageFountains)if(f.root!=null&&GatherDistance(f.root.position,a.scheduleLook)<.1f){a.fountainTarget=f.root;a.fountainSpot=a.scheduleGoal;break;}
    return;
   }
   if(GatherDistance(a.root.position,a.scheduleGoal)>.32f){
    if(a.scheduleRetry<=0){
     if(a.failedRoutes>=3||!ResidentStartMove(a,a.scheduleGoal,1.05f)){a.scheduleGoalSet=false;a.fountainTarget=null;a.scheduleRetry=4f;a.failedRoutes=0;}
     else a.scheduleRetry=2f;
    }
    return;
   }
   if(a.data.visitUntil>0&&task=="inspect"&&a.arrivedTime<2&&a.arrivedTime+dt>=2)CatchVisitorBug(a);
   a.arrivedTime+=dt;
   a.activity=a.visit!=null?a.visit.action:a.scheduleFallback?"rest":task;
   // Work at several plots/scenic stops, with a real pause between each.
   float stay=task=="inspect"?22f:task=="carpentry"?35f:task=="garden"?17f:task=="explore"?24f:task=="social"?24f:task=="fish"?52f:task=="shore"?32f:9999f;
   if(task=="party"&&FairAttendance)stay=20f+2*(a.data.id.Length%6);
   if(a.visit!=null)stay=14f+2*(a.data.id.Length%6);
   if(a.scheduleFallback)stay=16f;
   if(a.arrivedTime>=stay){
    a.activityStep++;a.scheduleGoalSet=false;a.socialPartner=null;a.fountainTarget=null;a.scheduleRetry=2f;a.arrivedTime=0;return;
   }
   Vector3 target=a.scheduleLook;
   Vector3 look=target-a.root.position;look.y=0;
   if(look.sqrMagnitude>.01f)a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(look),1-Mathf.Exp(-dt*3.5f));
  }
  readonly Vector3[] fishingLinePoints=new Vector3[10],wateringLinePoints=new Vector3[9];
  void SetNpcWorkEffects(NpcActor a,bool fishing,bool watering){
   if(a.fishingEffectVisible!=fishing&&a.npcLine!=null){
    a.npcLine.enabled=fishing;a.npcFloat.gameObject.SetActive(fishing);a.fishingEffectVisible=fishing;
   }
   if(a.wateringEffectVisible!=watering&&a.wateringStreams!=null){
    foreach(var line in a.wateringStreams)line.enabled=watering;
    a.wateringEffectVisible=watering;
   }
  }
  void SetNpcWorkProp(NpcActor a,string prop){
   if(a.rodProp==null&&prop=="rod"){
    a.rodProp=Pivot("Resident fishing rod",a.rightArm,new Vector3(0,-.32f,.055f));
    if(!DetailedToolModel("rod_0",a.rodProp)&&!ImportedWild("rod",a.rodProp))GatherPrimitive(PrimitiveType.Cylinder,a.rodProp,new Vector3(0,0,.48f),new Vector3(.045f,.48f,.045f),Quaternion.Euler(90,0,0),"a36e44");
    a.npcFloat=Pivot("Resident bobber",a.root,Vector3.zero);
    GatherPrimitive(PrimitiveType.Sphere,a.npcFloat,Vector3.zero,new Vector3(.10f,.13f,.10f),Quaternion.identity,"cf5540");
    a.npcLine=FountainLine(a.root,"Resident fishing line",10,.011f,false);a.npcLine.useWorldSpace=true;
    a.npcFloat.gameObject.SetActive(false);a.npcLine.enabled=false;
    a.npcLine.startColor=a.npcLine.endColor=new Color(.90f,.92f,.86f,.85f);
   }
   if(prop=="net"&&a.netProp==null){
    a.netProp=Pivot("Field net",a.rightArm,new Vector3(0,-.32f,.055f));ImportedWild("net",a.netProp);
   }
   if(a.netProp!=null)a.netProp.gameObject.SetActive(prop=="net");
   if(a.waterProp==null&&prop=="water"){
    a.waterProp=Pivot("Resident watering can",a.rightArm,new Vector3(0,-.32f,.055f));
    if(!DetailedToolModel("water",a.waterProp)&&!FarmModel("water",a.waterProp))GatherPrimitive(PrimitiveType.Cube,a.waterProp,new Vector3(0,0,.18f),new Vector3(.22f,.20f,.28f),Quaternion.identity,"91afb2");
    a.wateringStreams=new LineRenderer[3];
    for(int j=0;j<3;j++){var l=FountainLine(a.root,"Resident watering stream",9,.018f,false);l.useWorldSpace=true;l.enabled=false;l.startColor=new Color(.75f,.92f,1,.8f);l.endColor=new Color(.60f,.85f,1,.25f);a.wateringStreams[j]=l;}
   }
   if(a.rodProp!=null)a.rodProp.gameObject.SetActive(prop=="rod");
   if(a.waterProp!=null)a.waterProp.gameObject.SetActive(prop=="water");
   a.workPropKind=prop;
  }
  void AnimateResidentActivity(NpcActor a,bool walking,float dt){
   string kind=npcDialogue==a?"talk":ResidentChatSpeaking(a)?"chat_speak":ResidentChatListening(a)?"chat_listen":!a.moving&&a.scheduleGoalSet&&GatherDistance(a.root.position,a.scheduleGoal)<.35f?a.activity:"idle";
   bool fishing=kind=="fish"&&Bank(a.scheduleLook.x,a.scheduleLook.z)<0;
   bool gardening=kind=="tend"||kind=="garden"&&farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(a.scheduleLook.x),Mathf.RoundToInt(a.scheduleLook.z)));
   if(a.lastPose!=kind){a.lastPose=kind;a.actionTime=0;}else a.actionTime+=dt;
   string prop=fishing?"rod":gardening?"water":kind=="inspect"&&a.data.visitUntil>0?"net":"";
   if(a.workPropKind!=prop)SetNpcWorkProp(a,prop);
   float characterStride=a.data.id==TravelerId?32:a.data.id==CarpenterId?25:a.data.id==FisherId?23:a.data.id==CookId?24:a.data.id==EntomologistId?30:28;
   float blend=1-Mathf.Exp(-dt*12),swing=(Mathf.Sin(a.gait)+.065f*Mathf.Sin(a.gait*3))*characterStride*a.motionBlend;
   float la=-swing*.72f,ra=swing*.72f,legL=swing,legR=-swing,rollL=-4,rollR=4,lean=0,headPitch=0,headYaw=0;
   float t=a.actionTime,breath=Mathf.Sin(a.idleTime*1.9f);
   bool castLine=false,waterFlow=false;
   if(fishing){
    float cycle=Mathf.Repeat(t,14f);
    // Wind-up, cast, waiting, then reel in before repeating.
    if(cycle<.8f)ra=Mathf.Lerp(-12,-95,Mathf.SmoothStep(0,1,cycle/.8f));
    else if(cycle<1.45f)ra=Mathf.Lerp(-95,-20,Mathf.SmoothStep(0,1,(cycle-.8f)/.65f));
    else if(cycle<11.4f){ra=-20+breath*2;castLine=true;}
    else if(cycle<12.7f){ra=-25-Mathf.Sin((cycle-11.4f)/1.3f*Mathf.PI)*55;castLine=true;}
    else ra=-12;
    la=-10+Mathf.Sin(t*5)*((cycle>11.4f&&cycle<12.7f)?9:1);rollR=-12;headPitch=7;
   }else if(gardening){
    float cycle=Mathf.Repeat(t,6.5f);float pour=Mathf.SmoothStep(0,1,Mathf.Clamp01(cycle/.9f))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((cycle-3.5f)/.8f)));
    ra=-14-pour*43;la=-5-pour*12;rollR=-12;lean=8*pour;headPitch=12*pour;waterFlow=cycle>.9f&&cycle<3.5f;
    if(waterFlow&&kind=="garden"&&farm.TryGetValue(new Vector2Int(Mathf.RoundToInt(a.scheduleLook.x),Mathf.RoundToInt(a.scheduleLook.z)),out var plot)&&!plot.wet){plot.wet=true;RenderPlot(plot);}
   }else if(kind=="sit"||kind=="picnic"||kind=="swing"||kind=="hammock"){
    float wave=Mathf.Sin(t*2);
    legL=legR=kind=="hammock"?-42:-78;la=ra=-18;lean=kind=="hammock"?-42:-5;
    if(kind=="picnic"){ra=-35-35*Mathf.Max(0,Mathf.Sin(t*1.5f));headPitch=6;}
    if(kind=="swing"){la=ra=-85;legL-=wave*14;legR-=wave*14;lean+=wave*6;}
   }else if(kind=="shop"){lean=6;headYaw=Mathf.Sin(t*.9f)*12;ra=-22-18*Mathf.Max(0,Mathf.Sin(t*1.4f));}
   else if(kind=="basin"||kind=="admire"){headPitch=kind=="basin"?14:-3;headYaw=18*Mathf.Sin(t*.67f);la=-7;}
   else if(kind=="carpentry"){ra=-35-Mathf.Max(0,Mathf.Sin(t*4))*40;la=-20;headPitch=12;lean=5;}
   else if(kind=="inspect"){headPitch=18;headYaw=Mathf.Sin(t*1.1f)*16;lean=7;ra=-16-(a.data.visitUntil>0?Mathf.Max(0,Mathf.Sin(t*3))*58:0);}
   else if(kind=="party"){
    // Residents wave, clap and sway independently while facing the shared gathering.
    float beat=Mathf.Sin(t*3.3f+a.root.position.x*.7f);
    ra=-38-beat*25;la=-38+beat*25;rollR=-23;rollL=23;
    lean=beat*5;headYaw=Mathf.Sin(t*1.4f)*8;headPitch=beat*3;
   }else if(kind=="chat_speak"){
    // Turn-specific gestures and emphatic head movement; the other resident listens.
    float beat=Mathf.Max(0,Mathf.Sin(t*3.4f)),accent=Mathf.Max(0,Mathf.Sin(t*1.8f+.5f));
    bool left=residentChat!=null&&residentChat.turn%4==2;
    ra=-7-(left?accent*16:beat*39);la=-7-(left?beat*39:accent*14);
    rollR=4+beat*16;rollL=-4-accent*13;
    headPitch=Mathf.Sin(t*3.6f)*4-2;headYaw=Mathf.Sin(t*1.2f)*4;lean=-2+accent*3;
   }else if(kind=="chat_listen"){
    float nod=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*2.9f)),5);
    ra=-5;la=-4;headPitch=2+nod*13;headYaw=Mathf.Sin(t*.8f)*2.5f;lean=2+nod*2;
    if(t>1.3f&&Mathf.Sin(t*1.5f)>.8f){ra=-15;rollR=9;}
   }else if(kind=="social"){
    ra=-4;la=-4;headYaw=Mathf.Sin(t*.7f)*7;
   }else if(kind=="talk"){
    float gesture=Mathf.Max(0,Mathf.Sin(t*1.7f));ra=-8-gesture*28;la=-5-Mathf.Max(0,Mathf.Sin(t*1.7f+2))*18;rollR=10*gesture;headPitch=Mathf.Sin(t*2)*4;headYaw=Mathf.Sin(t*.9f)*3;
   }else if(kind=="fountain"||kind=="shore"||kind=="explore"){headYaw=Mathf.Sin(t*.65f)*9;headPitch=Mathf.Sin(t*.85f)*3;ra=-3;la=-3;}
   else if(kind=="rest"){ra=la=4;headPitch=9;lean=2;}
   // Interpolate actual joint rotations, including walk-to-idle and dialogue transitions.
   a.leftLeg.localRotation=Quaternion.Slerp(a.leftLeg.localRotation,Quaternion.Euler(legL,0,0),blend);
   a.rightLeg.localRotation=Quaternion.Slerp(a.rightLeg.localRotation,Quaternion.Euler(legR,0,0),blend);
   a.leftArm.localRotation=Quaternion.Slerp(a.leftArm.localRotation,Quaternion.Euler(la,0,rollL),blend);
   a.rightArm.localRotation=Quaternion.Slerp(a.rightArm.localRotation,Quaternion.Euler(ra,0,rollR),blend);
   float bob=(1-Mathf.Cos(a.gait*2))*.5f*.035f*a.motionBlend+breath*.008f*(1-a.motionBlend);
   a.visual.localPosition=Vector3.Lerp(a.visual.localPosition,new Vector3(Mathf.Sin(a.gait)*.013f*a.motionBlend,bob,0)+VisitOffset(a),blend);
   a.visual.localRotation=Quaternion.Slerp(a.visual.localRotation,Quaternion.Euler(lean,0,Mathf.Sin(a.gait)*2.4f*a.motionBlend),blend);
   if(a.head!=null)a.head.localRotation=Quaternion.Slerp(a.head.localRotation,Quaternion.Euler(headPitch,headYaw,0),blend);
   a.blinkTime-=dt;if(a.blinkTime<-.16f)a.blinkTime=2.4f+UnityEngine.Random.value*3.6f;
   float open=a.blinkTime>0?1:Mathf.Max(.07f,1-Mathf.Sin(Mathf.Clamp01(-a.blinkTime/.16f)*Mathf.PI));
   if(a.eyeL!=null)a.eyeL.localScale=new Vector3(1,open,1);if(a.eyeR!=null)a.eyeR.localScale=new Vector3(1,open,1);
   SetNpcWorkEffects(a,castLine,waterFlow);
   if(castLine&&a.npcLine!=null){
    Vector3 tip=a.rodProp.TransformPoint(new Vector3(0,0,1.05f));Vector3 end=a.scheduleLook;
    end.y=WaterSurfaceHeight(end.x,end.z)+.07f+Mathf.Sin(t*4)*.025f;a.npcFloat.position=end;
    for(int i=0;i<10;i++){float u=i/9f;Vector3 p=Vector3.Lerp(tip,end,u);p.y-=Mathf.Sin(u*Mathf.PI)*.09f;fishingLinePoints[i]=p;}
    a.npcLine.SetPositions(fishingLinePoints);
   }
   if(waterFlow&&a.wateringStreams!=null){
    Vector3 start=a.waterProp.TransformPoint(new Vector3(0,0,.40f));
    for(int j=0;j<a.wateringStreams.Length;j++){
     Vector3 end=a.scheduleLook+a.root.right*((j-1)*.13f);end.y=Ground(end.x,end.z)+.06f;
     float arc=.12f+Mathf.Sin(t*12+j)*.015f;
     for(int i=0;i<9;i++){float u=i/8f;Vector3 p=Vector3.Lerp(start,end,u);p.y+=Mathf.Sin(u*Mathf.PI)*arc;wateringLinePoints[i]=p;}
     a.wateringStreams[j].SetPositions(wateringLinePoints);
    }
   }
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
  int RareFishCaught(){long count=0;for(int i=0;i<FishSpeciesCount;i++)if(RareFishKind(i))count+=FishCaughtCount(i);return (int)Math.Min(int.MaxValue,count);}
  string[] ResidentDialogue(NpcActor a){
   if(a.data.id==TravelerId){
    foreach(var guest in npcActors.Values){
     var visiting=guest.data;
     if(visiting.visitUntil<=0||visiting.invited||visiting.announcedVisit==visiting.visitCount)continue;
     visiting.announcedVisit=visiting.visitCount;MarkResidentConversation(a);
     return new[]{visiting.displayName+" • "+VisitorLocation(visiting.id),"Converse e veja se gostaria de ter esse vizinho por aqui."};
    }
   }
   if(Specialist(a.data.id))return SpecialistDialogue(a);
   if(a.data.id==GardenerId)return GardenDialogue(a);
   var s=a.data;bool fisher=s.id==FisherId;int previousDay=s.lastTalkDay;
   bool first=!s.met;int caught=TotalFishCaught(),rare=RareFishCaught();
   bool newRare=rare>s.rareSeen&&s.met,newFish=caught>s.fishSeen&&s.met;
   if(previousDay!=day)s.friendship=Mathf.Clamp(s.friendship+1,0,10);
   s.lastTalkDay=day;s.met=true;if(s.talkCount<int.MaxValue)s.talkCount++;
   // Story messages take precedence over random chatter.
   if(!fisher&&day==2&&first){s.fishSeen=caught;s.rareSeen=rare;return travelerGreeting;}
   
   if(!fisher&&PermanentResident(FisherId)&&!s.celebratedArrival){s.celebratedArrival=true;s.fishSeen=caught;s.rareSeen=rare;return travelerSuccess;}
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
    Add("v13","Já vi ilhas inteiras mudarem com a passagem das estações.",3);
    Add("v14","Às vezes encontro conchas tão bonitas que tenho vontade de guardá-las.",3);
    Add("v15","O céu no fim da tarde é uma das minhas paisagens favoritas.",3);
    Add("v16","Quando viajo, gosto de imaginar as histórias que cada lugar esconde.",3);
    Add("v17","Não se preocupe em fazer tudo hoje. Amanhã a ilha ainda estará aqui.",3);
    if(goldenRuinPlaced)Add("vruin","Vi pedras antigas entre as árvores douradas. Quem será que viveu aqui antes de nós?",4);
    if(lighthousePlaced)Add("vlighthouse","Há um farol antigo na costa. Fico imaginando os barcos que ele já guiou.",4);
    if(goldenRuinClaimed)Add("vsail","Às vezes, um pedaço de tecido guarda mais história do que parece.",3);
    if(ReadyHouse(TravelerId)==null)Add("vhome",ReservedHouse(TravelerId)?"Obrigado pelo lote! Estou ansioso para ver a casa pronta.":"Você acha que conseguiria construir uma moradia para mim?",2);
    if(!WebDemo&&!HasNpc(PirateId))Add("wreck","Depois de uma tempestade, procure um naufrágio na praia. Talvez ele esteja lá!",2);
    if(!WebDemo)Add("merchant","Um vendedor ambulante visita ilhas de vez em quando.",2);
    if(PermanentResident(FisherId)){Add("vf1","É bom ter mais alguém vivendo na ilha.",5);Add("vf2","O Pescador sabe muito sobre as águas daqui.",4);}
    if(s.friendship>=5){Add("vf3","Fico feliz de ver você de novo. Já me sinto em casa.",5);Add("vf4","É bom ter alguém com quem compartilhar minhas histórias.",5);}
    if(s.friendship>=9)Add("vf5","Mesmo quando eu viajar pelo mundo, vou lembrar desta ilha e da nossa amizade.",6);
    if(s.socialBond>0)Add("vv1","Conversei um pouco com o Pescador. É bom ouvir histórias diferentes.",4);
   }
   return new[]{SelectResidentLine(s,pool)};
  }
  void RecordFishingTrade(int soldKind){
   if(!npcActors.TryGetValue(FisherId,out var a))return;
   var s=a.data;
   if(soldKind>=0&&soldKind<FishSpeciesCount){
    if(s.fishSold<int.MaxValue)s.fishSold++;
    s.lastSoldFish=FishName(soldKind);
   }else if(s.purchases<int.MaxValue)s.purchases++;
   if(s.lastTradeDay!=day){s.lastTradeDay=day;s.friendship=Mathf.Clamp(s.friendship+1,0,10);}
  }

  NpcSave[] CaptureNpcState(){
   var result=new List<NpcSave>(npcActors.Count);
   foreach(var a in npcActors.Values)if(a.root!=null){
    var lot=ReadyHouse(a.data.id);a.data.position=lot!=null&&(a.data.atHome||a.homeDoorPhase!=0)?ResidentDoor(lot):a.root.position;a.data.yaw=a.root.eulerAngles.y;result.Add(a.data);
   }
   return result.ToArray();
  }
  void RestoreNpcState(NpcSave[] saved){
   if(saved==null)return; // old saves intentionally have zero residents.
   foreach(var data in saved){
    if(data==null||string.IsNullOrWhiteSpace(data.id)||HasNpc(data.id))continue;
    if(CreateNpc(data))continue;
    // World updates may put an obstacle over an old saved NPC position.
    // Recover the original resident and all friendship/dialogue progress.
    var home=ReadyHouse(data.id);
    Vector3 point=home!=null?ResidentDoor(home):data.routineHome;
    if(!NpcValidPoint(point,null,false)||!ResidentPlotClear(point)){
     if(!VillageArrivalPoint(out point)){Debug.LogWarning("Evergrove: NPC snapshot could not be relocated: "+data.id);continue;}
    }
    data.position=point;data.atHome=false;
    if(!CreateNpc(data))Debug.LogWarning("Evergrove: NPC snapshot could not be restored: "+data.id);
   }
  }
  bool NpcCanTalk(NpcActor a){
   if(a==null||a.root==null||a.disembarkTime>0||a.data.dialogue==null||!(HomeInside?ResidentInVisitedHouse(a):ResidentOutdoor(a)))return false;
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
   var point=cam.WorldToScreenPoint(a.root.position+Vector3.up*(TravelerSleeping(a)?.85f:1.95f));
   if(point.z<=0)return new Rect(0,0,0,0);
   var gui=GatherGuiPoint(point);
   return new Rect(Mathf.Clamp(gui.x-83,safe.xMin/k+8,safe.xMax/k-174),Mathf.Clamp(gui.y-34,(Screen.height-safe.yMax)/k+200,(Screen.height-safe.yMin)/k-180),166,38);
  }
  void DrawNpcPrompt(){
   var a=NearbyNpc();if(a==null)return;
   var rect=NpcPromptRect(a);if(rect.width<=0)return;
   UiBox(rect,UiPanelColor,10);UiLabel(rect,TravelerSleeping(a)?(TouchControls?"Acordar":"E • Acordar"):(TouchControls?"Conversar":"E • Conversar"),uiSmall);
  }
  bool NpcPointer(Vector2 screen){
   var a=NearbyNpc();if(a==null||!NpcPromptRect(a).Contains(GatherGuiPoint(screen)))return false;
   return BeginNpcDialogue(a);
  }
  bool TryTalkToNpc(){var a=NearbyNpc();return a!=null&&BeginNpcDialogue(a);}
  bool BeginNpcDialogue(NpcActor a,string[] forcedLines=null){
   if(!NpcCanTalk(a))return false;
   if(residentChat!=null)ClearResidentChat(false);
   bool waking=TravelerSleeping(a);
    string[] lines=forcedLines??(waking?travelerWakeGreeting:a.data.visitUntil>0?VisitorTalk(a):a.data.id==PirateId?PirateDialogue(a):IsLivingResident(a.data.id)?ResidentDialogue(a):a.data.dialogue);
   if(forcedLines==null&&!waking&&fairRoot!=null&&GatherDistance(a.root.position,fairRoot.position)<8){
    var atFair=new List<string>(lines){FairGreeting};lines=atFair.ToArray();
   }
   if(forcedLines==null&&!waking&&IsLivingResident(a.data.id)&&a.data.id!=TravelerId)
    lines=AppendVisitNews(a,lines);
   npcDialogueLines.Clear();
   foreach(var original in lines){
    string raw=Localize(original);
    if(string.IsNullOrWhiteSpace(raw))continue;
    // Split on whitespace, preserving authored words and explicit newlines.
    foreach(var paragraph in raw.Replace("\r","").Split('\n')){
     string line="";
     if(Language>=3){int width=Mathf.Max(12,Mathf.FloorToInt((NpcDialogueRect().width-36)/17f));for(int at=0;at<paragraph.Length;at+=width)npcDialogueLines.Add(paragraph.Substring(at,Mathf.Min(width,paragraph.Length-at)));continue;}
     foreach(var word in paragraph.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)){
      if(line.Length>0&&line.Length+word.Length+1>45){npcDialogueLines.Add(line);line="";}
      if(line.Length>0)line+=" ";
      string rest=word;while(rest.Length>45){if(line.Length>0){npcDialogueLines.Add(line.TrimEnd());line="";}npcDialogueLines.Add(rest.Substring(0,45));rest=rest.Substring(45);}line+=rest;
     }
     if(line.Length>0)npcDialogueLines.Add(line);
    }
   }
   if(npcDialogueLines.Count==0)return false;
   npcDialogue=a;npcDialogueIndex=0;dialogueVoiceIndex=0;ResetDialogueReveal();moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;CancelBagDrag();
   if(waking){StartTravelerWake(a);MarkResidentConversation(a);}else{var direction=player.position-a.root.position;direction.y=0;if(direction.sqrMagnitude>.001f)a.root.rotation=Quaternion.LookRotation(direction);}
   if(forcedLines!=null&&IsLivingResident(a.data.id))MarkResidentConversation(a);
   if(IsLivingResident(a.data.id))SaveRoots();
   return true;
  }
  void CloseNpcDialogue(){if(requestBoardIntroDialogue){requestBoardIntroDialogue=false;requestBoardIntroRetry=4f;}if(dialogueVoice!=null)dialogueVoice.Stop();dialogueVisible=dialoguePageLength=0;npcDialogue=null;npcDialogueLines.Clear();npcDialogueIndex=0;moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;}
  Rect NpcDialogueRect(){
   var safe=Screen.safeArea;float k=UiScale,w=Mathf.Min(680,safe.width/k-32);return new Rect(safe.center.x/k-w/2,(Screen.height-safe.yMin)/k-180,w,156);
  }
  Rect NpcDialogueNext(Rect r)=>new Rect(r.xMax-150,r.yMax-42,134,32);
  Rect NpcDialogueClose(Rect r)=>new Rect(r.xMax-50,r.y+8,40,36);
  void NextNpcDialogue(){
   if(dialogueVisible<dialoguePageLength){dialogueVisible=dialoguePageLength;if(dialogueVoice!=null)dialogueVoice.Stop();return;}
   npcDialogueIndex+=3;
   if(npcDialogueIndex>=npcDialogueLines.Count){string id=npcDialogue!=null?npcDialogue.data.id:"";bool visiting=npcDialogue!=null&&npcDialogue.data.visitUntil>0;CompleteRequestIntro();CloseNpcDialogue();if(visiting)return;if(id==FisherId)OpenFishingShop();else if(id==PirateId)OpenPirateShop();else if(id==GardenerId)OpenGardenShop();else if(Specialist(id))OpenSpecialist(id);}
   else ResetDialogueReveal();
  }
  void UpdateNpcDialogue(){
   if(npcDialogue.root==null){CloseNpcDialogue();return;}
   float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
   if(AdvanceTravelerWake(npcDialogue,dt))return;
    if(Input.GetKeyDown(KeyCode.Escape)){if(!requestBoardIntroDialogue)CloseNpcDialogue();return;}
    TickDialogueReveal(dt);
   npcDialogue.motionBlend=Mathf.MoveTowards(npcDialogue.motionBlend,0,dt*5f);npcDialogue.idleTime+=dt;
   AnimateResidentActivity(npcDialogue,false,dt);
   if(CanInviteNow&&Input.GetKeyDown(KeyCode.I)){InviteVisitor(npcDialogue);return;}
   if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space)){NextNpcDialogue();return;}
   var r=NpcDialogueRect();
   if(!TouchControls&&Input.GetMouseButtonDown(0)){
    var p=GatherGuiPoint(Input.mousePosition);if(CanInviteNow&&InviteButton(r).Contains(p)){InviteVisitor(npcDialogue);return;}if(!requestBoardIntroDialogue&&NpcDialogueClose(r).Contains(p))CloseNpcDialogue();else if(r.Contains(p))NextNpcDialogue();return;
   }
   for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase!=TouchPhase.Began)continue;var p=GatherGuiPoint(t.position);if(CanInviteNow&&InviteButton(r).Contains(p)){InviteVisitor(npcDialogue);return;}if(!requestBoardIntroDialogue&&NpcDialogueClose(r).Contains(p)){CloseNpcDialogue();return;}if(r.Contains(p)){NextNpcDialogue();return;}}
  }
  void DrawNpcDialogue(){
    if(TravelerWaking(npcDialogue))return;
   var r=NpcDialogueRect();UiPanel(r);
   UiLabel(new Rect(r.x+18,r.y+6,r.width-76,32),npcDialogue.data.displayName,uiHeading);
   if(!requestBoardIntroDialogue)UiClose(new Vector2(r.xMax-30,r.y+26));
   int remaining=dialogueVisible;
   for(int i=0;i<3&&npcDialogueIndex+i<npcDialogueLines.Count;i++){
    string line=npcDialogueLines[npcDialogueIndex+i];int count=Mathf.Clamp(remaining,0,line.Length);
    if(count>0)UiLabel(new Rect(r.x+18,r.y+42+i*23,r.width-36,23),line.Substring(0,count),uiSecondary,false);
    remaining-=count;
   }
   if(CanInviteNow)PauseButton(InviteButton(r),"Convidar para morar",true);
   var next=NpcDialogueNext(r);UiTile(next,true);UiLabel(next,dialogueVisible<dialoguePageLength?"Mostrar tudo":npcDialogueIndex+3>=npcDialogueLines.Count?(npcDialogue.data.visitUntil>0?"Fechar":(npcDialogue.data.id==FisherId||npcDialogue.data.id==GardenerId||Specialist(npcDialogue.data.id))?"Negociar":"Fechar"):"Continuar",uiDarkCenter);
  }
 }
}
