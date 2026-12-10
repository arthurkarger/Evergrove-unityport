using System;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  sealed class ResidentChat {
   public NpcActor a,b;
   public bool approaching;
   public float elapsed,turnTime,turnLength,voiceTimer;
   public int turn,letter;
   public string[] lines;
   public string localized;
  }
  ResidentChat residentChat;
  float residentSocialScan=2f;
  double residentSocialTime;
  readonly System.Collections.Generic.List<NpcActor> chatCandidates=new System.Collections.Generic.List<NpcActor>();
  readonly System.Random residentSocialRandom=new System.Random();
  AudioSource residentSocialVoice;
  string[] lastResidentChat;
  readonly string[][] residentChatTopics={
   new[]{"A ilha está ficando tão bonita!","Sim! Gosto de passear por aqui.","Cada dia encontro algo novo.","Ainda temos muito para descobrir!"},
   new[]{"Já viu as flores perto do rio?","Vi! É um ótimo lugar para descansar.","Vamos passar por lá outro dia?","Combinado!"},
   new[]{"Gosto do som das árvores ao vento.","Também! Dá uma sensação de paz.","Podíamos sentar perto da fonte depois.","Seria muito bom!"},
   new[]{"Como foi sua manhã?","Foi tranquila, e a sua?","Passeei um pouco pela ilha.","Que bom encontrar você por aqui!"},
   new[]{"O que acha de morar nesta ilha?","Estou gostando cada vez mais.","É bom ter companhia.","Concordo! Até mais!"},
   new[]{"Ouvi os pássaros logo cedo.","Eu também! Estavam animados.","A natureza nunca fica parada.","É verdade!"}
  };
  readonly string[][] fisherChatTopics={
   new[]{"Hoje a água está cheia de vida.","Encontrou algum peixe interessante?","Sempre tem uma surpresa perto do rio.","Boa sorte na próxima pescaria!"},
   new[]{"Acho que vou pescar mais tarde.","Qual é o seu lugar preferido?","Gosto de ficar perto da margem tranquila.","Depois me conte o que encontrou!"}
  };
  readonly string[] rainyResidentChat={"A chuva deixa a ilha tão tranquila.","Sim, e as plantas agradecem.","Espero que as trilhas não fiquem muito molhadas.","Vamos caminhar com cuidado!"};
  readonly string[] gardenResidentChat={"As flores estão crescendo muito bem.","Você tem cuidado delas?","Um pouco de água faz toda a diferença.","Vou prestar mais atenção nas minhas plantas."};
  bool ResidentChatAvailable(NpcActor a){
   if(cinematicActive&&a!=null&&cinemaStaged.Contains(a.data.id))return false;
   if(!ResidentOutdoor(a)||a==npcDialogue||TravelerSleeping(a)||TravelerWaking(a)||a.returningHome||ResidentWantsHouse(a))return false;
   if(!IsLivingResident(a.data.id)&&a.data.id!=PirateId)return false;
   if(residentSocialTime<a.nextSocialTime||a.moving)return false;
   string task=a.activity;
   return task==null||task=="idle"||task=="social"||task=="fountain"||task=="explore"||task=="shore"||task=="party"||task=="rest";
  }
  bool ResidentChatMember(NpcActor a)=>residentChat!=null&&(residentChat.a==a||residentChat.b==a);
  NpcActor ResidentChatSpeaker()=>residentChat==null?null:residentChat.turn%2==0?residentChat.a:residentChat.b;
  bool ResidentChatSpeaking(NpcActor a)=>residentChat!=null&&!residentChat.approaching&&ResidentChatSpeaker()==a&&residentChat.turnTime<residentChat.turnLength-.25f;
  bool ResidentChatListening(NpcActor a)=>ResidentChatMember(a)&&!residentChat.approaching&&!ResidentChatSpeaking(a);
  bool ResidentChatValid(NpcActor a)=>ResidentOutdoor(a)&&!TravelerSleeping(a)&&!TravelerWaking(a)&&!a.returningHome&&npcDialogue!=a&&!ResidentWantsHouse(a);
  void ClearResidentChat(bool completed){
   var c=residentChat;if(c==null)return;residentChat=null;
   if(residentSocialVoice!=null)residentSocialVoice.Stop();
   foreach(var a in new[]{c.a,c.b}){
    if(a==null)continue;
    a.socialPartner=null;a.nextSocialTime=residentSocialTime+(completed?30+residentSocialRandom.NextDouble()*30:9);
    a.moving=false;a.route=null;a.scheduleGoalSet=false;a.fountainTarget=null;a.scheduleRetry=.7f;
    a.arrivedTime=0;a.lastPose=null;
    if(completed&&a.data.lastSocialDay!=day){a.data.lastSocialDay=day;a.data.socialBond=Mathf.Min(10,a.data.socialBond+1);}
   }
  }
  string[] ChooseResidentChat(NpcActor a,NpcActor b){
   string[] lines=null;
   if(Rainy&&lastResidentChat!=rainyResidentChat&&residentSocialRandom.NextDouble()<.6)lines=rainyResidentChat;
   else if((a.data.id==FisherId||b.data.id==FisherId)&&residentSocialRandom.NextDouble()<.65)lines=fisherChatTopics[residentSocialRandom.Next(fisherChatTopics.Length)];
   else if((a.data.id==GardenerId||b.data.id==GardenerId)&&lastResidentChat!=gardenResidentChat&&residentSocialRandom.NextDouble()<.65)lines=gardenResidentChat;
   if(lines==null||lines==lastResidentChat){
    int i=residentSocialRandom.Next(residentChatTopics.Length);
    if(residentChatTopics[i]==lastResidentChat)i=(i+1)%residentChatTopics.Length;
    lines=residentChatTopics[i];
   }
   lastResidentChat=lines;return lines;
  }
  void StartResidentChatTurn(ResidentChat c){
   c.localized=Localize(c.lines[c.turn]);c.letter=0;c.voiceTimer=.12f;c.turnTime=0;
   float length=0;foreach(char ch in c.localized)length+=char.IsWhiteSpace(ch)?.036f:ch=='.'||ch=='!'||ch=='?'?.19f:.055f;
   c.turnLength=Mathf.Max(2.5f,length+.65f);
   if(residentSocialVoice!=null)residentSocialVoice.Stop();
  }
  void BeginResidentChat(NpcActor a,NpcActor b,bool approaching){
   residentChat=new ResidentChat{a=a,b=b,approaching=approaching,lines=ChooseResidentChat(a,b)};
   a.socialPartner=b;b.socialPartner=a;
   b.moving=false;b.route=null;b.fountainTarget=null;
   if(!approaching){a.moving=false;a.route=null;a.fountainTarget=null;StartResidentChatTurn(residentChat);}
  }
  void FaceResidentChat(NpcActor a,NpcActor b,float dt){
   var d=b.root.position-a.root.position;d.y=0;
   if(d.sqrMagnitude>.01f)a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(d),1-Mathf.Exp(-dt*6));
  }
  void PlayResidentChatVoice(ResidentChat c,float dt){
   c.voiceTimer-=dt;if(c.voiceTimer>0||c.letter>=c.localized.Length)return;
   char letter=c.localized[c.letter++];
   c.voiceTimer+=char.IsWhiteSpace(letter)?.036f:letter=='.'||letter=='!'||letter=='?'?.19f:.055f;
   if(!char.IsLetterOrDigit(letter)||soundMuted||player==null)return;
   var speaker=ResidentChatSpeaker();float distance=GatherDistance(player.position,speaker.root.position);
   if(distance>7f||HomeInside||CanoeActive)return;
   InitDialogueVoice();
   if(residentSocialVoice==null){
    residentSocialVoice=SoundSource("Nearby resident conversation",false,.43f);
    residentSocialVoice.spatialBlend=0;residentSocialVoice.playOnAwake=false;
   }
   // Manual proximity and stereo position use the player's ears, not the overhead camera.
   float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.6f,7f,distance));
   var d=speaker.root.position-player.position;d.y=0;
   residentSocialVoice.panStereo=cam!=null&&d.sqrMagnitude>.01f?Mathf.Clamp(Vector3.Dot(d.normalized,cam.transform.right)*.70f,-.7f,.7f):0;
   string id=speaker.data.id;
   float pitch=id==PirateId?.78f:id==FisherId?.95f:id==GardenerId?1.17f:id==CookId?1.10f:id==CarpenterId?.87f:id==EntomologistId?1.25f:1.34f;
   residentSocialVoice.pitch=pitch*(1+.08f*Mathf.Sin(c.letter*2.17f));
   char ch=char.ToLowerInvariant(letter);
   int syllable="aáàâã".IndexOf(ch)>=0?0:"eéê".IndexOf(ch)>=0?1:"ií".IndexOf(ch)>=0?2:"oóôõ".IndexOf(ch)>=0?3:"uú".IndexOf(ch)>=0?4:5+ch%2;
   residentSocialVoice.PlayOneShot(dialogueSyllables[syllable],fade*.85f);
  }
  void TickResidentSocial(float dt){
   residentSocialTime+=dt;
   var c=residentChat;
   if(c!=null){
    if(!ResidentChatValid(c.a)||!ResidentChatValid(c.b)||Stormy||ResidentHour>=21||ResidentHour<7){ClearResidentChat(false);return;}
    c.elapsed+=dt;float dist=GatherDistance(c.a.root.position,c.b.root.position);
    if(c.approaching){
     FaceResidentChat(c.b,c.a,dt);
     if(dist<=2.1f&&dist>=.95f){c.approaching=false;c.a.moving=false;c.a.route=null;c.a.fountainTarget=null;StartResidentChatTurn(c);}
     else if(c.elapsed>8f||!c.a.moving){ClearResidentChat(false);}
     return;
    }
    if(dist>2.8f||dist<.65f){ClearResidentChat(false);return;}
    FaceResidentChat(c.a,c.b,dt);FaceResidentChat(c.b,c.a,dt);
    c.turnTime+=dt;PlayResidentChatVoice(c,dt);
    if(c.turnTime>=c.turnLength){c.turn++;if(c.turn>=c.lines.Length){ClearResidentChat(true);return;}StartResidentChatTurn(c);}
    return;
   }
   residentSocialScan-=dt;if(residentSocialScan>0)return;residentSocialScan=2.5f+(float)residentSocialRandom.NextDouble()*2f;
   if(Stormy||ResidentHour<7||ResidentHour>=21||npcDialogue!=null||HomeInside)return;
   NpcActor first=null,second=null;float nearest=4.8f;
   chatCandidates.Clear();
   foreach(var actor in npcActors.Values)if(ResidentChatAvailable(actor))chatCandidates.Add(actor);
   for(int i=0;i<chatCandidates.Count;i++)
    for(int j=i+1;j<chatCandidates.Count;j++){
     var a=chatCandidates[i];var b=chatCandidates[j];
     float d=GatherDistance(a.root.position,b.root.position);
     if(d>.95f&&d<nearest){first=a;second=b;nearest=d;}
    }
   chatCandidates.Clear();
   if(first==null)return;
   if(nearest<=2.1f){BeginResidentChat(first,second,false);return;}
   var dir=first.root.position-second.root.position;dir.y=0;
   var target=second.root.position+dir.normalized*1.65f;
   if(ResidentStartMove(first,target,1.05f))BeginResidentChat(first,second,true);
   else {first.nextSocialTime=second.nextSocialTime=residentSocialTime+5;}
  }
  void DrawResidentSocial(){
   var c=residentChat;if(c==null||c.approaching||cam==null||player==null||inventoryOpen||craftOpen||journalOpen||npcDialogue!=null)return;
   var a=ResidentChatSpeaker();if(a==null||a.root==null||GatherDistance(player.position,a.root.position)>5.5f)return;
   Vector3 p=cam.WorldToScreenPoint(a.root.position+Vector3.up*2.0f);
   if(p.z<=0||!Screen.safeArea.Contains(new Vector2(p.x,p.y)))return;
   var g=GatherGuiPoint(new Vector2(p.x,p.y));var safe=Screen.safeArea;float k=UiScale;
   float w=Mathf.Min(345f,Mathf.Max(145f,c.localized.Length*7.5f+28));
   w=Mathf.Min(w,safe.width/k-16);
   float x=Mathf.Clamp(g.x-w*.5f,safe.xMin/k+8,safe.xMax/k-w-8);
   float y=Mathf.Max((Screen.height-safe.yMax)/k+8,g.y-48);
   var r=new Rect(x,y,w,44);
   UiBox(r,new Color(.13f,.23f,.19f,.92f),11);
   UiLabel(new Rect(r.x+7,r.y+2,r.width-14,40),c.localized,new UiTextStyle(uiSmall){alignment=TextAnchor.MiddleCenter},false);
  }
 }
}
