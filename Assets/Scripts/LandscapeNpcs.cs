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
   a.destination=destination;a.speed=Mathf.Clamp(speed,.2f,3f);a.moving=true;return true;
  }
  public bool StopNpc(string id){
   if(id==null||!npcActors.TryGetValue(id,out var a))return false;
   a.moving=false;return true;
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
   if(IsLivingResident(data.id)){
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
    if(npcDialogue!=a){
     bool resident=IsLivingResident(a.data.id);
     if(resident||a.data.id==PirateId){
      if(!TickFountainVisit(a,dt,resident)&&resident)TickResidentRoutine(a,dt);
     }
    }
     bool detailed=NeedsFullSimulation(a.root.position,7f)||npcDialogue==a;
     a.simulationDebt+=dt;
     if(!detailed&&a.simulationDebt<.12f)continue;
     float stepTime=a.simulationDebt;a.simulationDebt=0;
    var p=a.root.position;var delta=a.destination-p;delta.y=0;bool walking=false;
    if(a.moving&&npcDialogue!=a){
     if(delta.sqrMagnitude<.0025f)a.moving=false;
     else{
      var step=Vector3.ClampMagnitude(delta,a.speed*stepTime);var next=p+step;
      int checks=Mathf.Max(1,Mathf.CeilToInt(step.magnitude/.15f));bool clear=true;
       for(int j=1;j<=checks;j++){var q=Vector3.Lerp(p,next,(float)j/checks);if(!NpcValidPoint(q,a,true)||(IsLivingResident(a.data.id)&&!ResidentPlotClear(q))){clear=false;break;}}
       if(clear){
       next.y=Ground(next.x,next.z)+.025f;a.root.position=next;
       a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(delta),1-Mathf.Exp(-stepTime*12));walking=true;
      }else a.moving=false; // caller may supply a new route; no autonomous pathfinding or schedule.
     }
    }
    a.gait+=stepTime*(walking?9:2);if(!detailed)continue;float swing=walking?Mathf.Sin(a.gait)*30:0;
    a.leftLeg.localRotation=Quaternion.Euler(swing,0,0);a.rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
    a.leftArm.localRotation=Quaternion.Euler(-swing*.75f,0,0);a.rightArm.localRotation=Quaternion.Euler(swing*.75f,0,0);
    a.visual.localPosition=Vector3.up*(walking?Mathf.Abs(Mathf.Sin(a.gait))*.035f:Mathf.Sin(a.gait)*.012f);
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
  bool ResidentStartMove(NpcActor a,Vector3 dest,float speed){
   if(!ResidentRouteClear(a,dest))return false;
   a.destination=dest;a.speed=speed;a.moving=true;return true;
  }
  // Fountains are optional leisure destinations, not replacements for homes or jobs.
  bool TickFountainVisit(NpcActor a,float dt,bool resident){
   a.fountainCooldown=Mathf.Max(0,a.fountainCooldown-dt);
   int hour=ResidentHour;bool leisure=hour>=8&&hour<20&&!Stormy;
   if(a.fountainTarget!=null){
    if(!leisure){
     a.moving=false;FinishFountainVisit(a,resident);return false;
    }
    if(a.moving)return true;
    if(GatherDistance(a.root.position,a.fountainSpot)>.28f){
     FinishFountainVisit(a,resident);return false;
    }
    a.activity="fountain";
    var dir=a.fountainTarget.position-a.root.position;dir.y=0;
    if(dir.sqrMagnitude>.01f)a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(dir),1-Mathf.Exp(-dt*5f));
    a.fountainStay-=dt;
    if(a.fountainStay<=0){FinishFountainVisit(a,resident);return false;}
    return true;
   }
   if(!leisure||a.moving||a.fountainCooldown>0||villageFountains.Count==0)return false;
   a.fountainCooldown=UnityEngine.Random.Range(8f,15f);
   float chance=a.data.id==FisherId?.65f:a.data.id==GardenerId?.45f:.55f;
   if(Rainy)chance*=.45f;
   if(UnityEngine.Random.value>chance)return false;
   Vector3 here=a.root.position;
   Transform best=null;Vector3 spot=Vector3.zero;float bestScore=float.MaxValue;
   foreach(var fountain in villageFountains){
    var center=fountain.root;if(center==null)continue;
    float distance=GatherDistance(here,center.position);
    if(distance>16f)continue;
    if(resident&&GatherDistance(a.data.routineHome,center.position)>19f)continue;
    int visitors=0;
    foreach(var other in npcActors.Values)if(other!=a&&other.fountainTarget==center)visitors++;
    if(visitors>=3)continue;
    int offset=UnityEngine.Random.Range(0,16);
    for(int i=0;i<16;i++){
     float angle=(i+offset)*Mathf.PI/8;
     float radius=i%2==0?1.75f:2.15f;
     var q=center.position+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
     bool reserved=false;
     foreach(var other in npcActors.Values)if(other!=a&&other.fountainTarget!=null&&GatherDistance(other.fountainSpot,q)<1.15f){reserved=true;break;}
     if(reserved||!ResidentRouteClear(a,q))continue;
     float score=GatherDistance(here,q)+visitors*.8f+UnityEngine.Random.value*.45f;
     if(score<bestScore){best=center;spot=q;bestScore=score;}
    }
   }
   if(best==null||!ResidentStartMove(a,spot,1.05f))return false;
   a.fountainOrigin=here;a.fountainTarget=best;a.fountainSpot=spot;
   a.fountainStay=UnityEngine.Random.Range(20f,38f);a.activity="fountain";
   return true;
  }
  void FinishFountainVisit(NpcActor a,bool resident){
   a.fountainTarget=null;a.fountainCooldown=UnityEngine.Random.Range(35f,65f);
   a.activity="walk";a.routineTimer=0;
   // The pirate has no normal work/home routine; return to his original area.
   if(!resident&&GatherDistance(a.root.position,a.fountainOrigin)>.4f)ResidentStartMove(a,a.fountainOrigin,.95f);
  }
  void TickResidentRoutine(NpcActor a,float dt){
   a.routineTimer-=dt;if(a.routineTimer>0)return;
   a.routineTimer=UnityEngine.Random.Range(7f,13f);
   if(a.moving)return;
   int hour=ResidentHour;bool fisher=a.data.id==FisherId;
   var here=a.root.position;var home=a.data.routineHome;
   if(hour<6||hour>=21||Stormy){
    a.activity="rest";
    if(GatherDistance(here,home)>1.5f&&ResidentStartMove(a,home,.85f))return;
    // If the route is blocked, try short safe steps toward the resting area.
    if(GatherDistance(here,home)>1.5f){
     var towards=home-here;towards.y=0;
     for(int i=0;i<5;i++){
      var direction=Quaternion.Euler(0,i==0?0:(i%2==1?1:-1)*((i+1)/2)*40,0)*towards.normalized;
      if(ResidentStartMove(a,here+direction*Mathf.Min(2f,towards.magnitude),.85f))return;
     }
    }
    return;
   }
   // Sometimes visit the other resident; proximity and eye contact simulate a social encounter.
   if(hour>=11&&hour<17&&UnityEngine.Random.value<.30f&&npcActors.TryGetValue(fisher?TravelerId:FisherId,out var other)&&other.root!=null){
    var diff=other.root.position-here;diff.y=0;float distance=diff.magnitude;
    if(distance>.9f&&distance<10f){
     a.activity="visit";
     if(distance<=2.2f){
      a.root.rotation=Quaternion.LookRotation(diff);
      if(!other.moving&&npcDialogue!=other)other.root.rotation=Quaternion.LookRotation(-diff);
      if(a.data.lastSocialDay!=day){a.data.lastSocialDay=day;a.data.socialBond=Mathf.Min(10,a.data.socialBond+1);}
      return;
     }
     if(ResidentStartMove(a,other.root.position-diff.normalized*1.5f,1.05f))return;
    }
   }
   bool shore=fisher&&((hour>=6&&hour<11)||(hour>=15&&hour<20));
   a.activity=shore?"shore":"walk";
   float currentBank=Bank(here.x,here.z);
   if(shore&&currentBank>=1.05f&&currentBank<3.1f&&UnityEngine.Random.value<.65f){
    // Face the water without walking into it; does not spawn fish or affect player catches.
    Vector3 best=Vector3.zero;float lowest=currentBank;
    for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;var dir=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
     var q=here+dir*1.5f;float b=Bank(q.x,q.z);if(b<lowest){lowest=b;best=dir;}}
    if(best.sqrMagnitude>.01f)a.root.rotation=Quaternion.LookRotation(best);
    return;
   }
   Vector3 target=here;float bestScore=float.MaxValue;
   for(int i=0;i<12;i++){
    float angle=UnityEngine.Random.Range(0f,Mathf.PI*2);
    float distance=UnityEngine.Random.Range(1.8f,shore?8f:4.5f);
    var q=here+new Vector3(Mathf.Sin(angle)*distance,0,Mathf.Cos(angle)*distance);
    if(GatherDistance(q,home)>14f||!ResidentRouteClear(a,q))continue;
    float bank=Bank(q.x,q.z);
    float score=shore?Mathf.Abs(bank-1.8f)+distance*.08f:UnityEngine.Random.value;
    if(score<bestScore){target=q;bestScore=score;}
   }
   if(bestScore<float.MaxValue)ResidentStartMove(a,target,fisher ? .95f : 1.2f);
   else a.activity="rest";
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
