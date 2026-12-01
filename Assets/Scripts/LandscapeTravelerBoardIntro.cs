using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  bool requestBoardIntroDone,requestBoardIntroDialogue;
  NpcActor requestBoardIntroActor;
  int requestBoardIntroPhase;
  float requestBoardIntroClock,requestBoardIntroRetry;
  bool OwnsRequestBoard()=>ItemCount(RequestBoardId)>0||placedCrafts.Exists(p=>p.id==RequestBoardId);
  readonly string[] requestBoardIntroLines={
   "Ei! Espere um pouquinho! Tive uma ideia para a nossa ilha.",
   "Quanto mais moradores chegarem, mais animada a vila ficará. Continue preparando casas e realizando atividades pela ilha!",
   "Que tal construir um mural de pedidos? Assim, os moradores poderão pedir coisas de que precisam.",
   "Entregue os itens pelo mural e receba folhas. Às vezes, eles também oferecem presentes especiais!",
   "Use a bancada de trabalho: são 8 tábuas, 2 cordas e 2 ferros. Depois, coloque o mural onde preferir."
  };
  bool RequestIntroActor(NpcActor a)=>requestBoardIntroPhase!=0&&requestBoardIntroActor==a;
  void FaceRequestIntro(NpcActor a,float dt){
   var d=player.position-a.root.position;d.y=0;
   if(d.sqrMagnitude>.01f){
    a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(d),1-Mathf.Exp(-dt*12));
    player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(-d),1-Mathf.Exp(-dt*12));
   }
  }
  bool RouteRequestIntro(NpcActor a){
   var d=a.root.position-player.position;d.y=0;
   if(d.sqrMagnitude<.01f)d=-player.forward;
   float angle=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
   for(int i=0;i<7;i++){
    float offset=i==0?0:((i+1)/2)*45*(i%2==1?1:-1);
    var point=player.position+Quaternion.Euler(0,angle+offset,0)*Vector3.forward*1.45f;
    if(ResidentStartMove(a,point,3f))return true;
   }
   return false;
  }
  void ResetRequestIntro(float retry){
   if(requestBoardIntroActor!=null){
    var a=requestBoardIntroActor;a.moving=false;a.route=null;a.scheduleGoalSet=false;a.scheduleRetry=.8f;a.lastPose=null;
   }
   requestBoardIntroActor=null;requestBoardIntroPhase=0;requestBoardIntroClock=0;requestBoardIntroRetry=retry;
   HomeResetInput();actionQueued=false;
  }
  bool TickRequestIntro(float dt){
   if(requestBoardIntroDone||WebDemo||DeveloperWorld)return false;
   if(OwnsRequestBoard()){requestBoardIntroDone=true;ResetRequestIntro(0);SaveRoots();return false;}
   if(day<3)return false;
   if(requestBoardIntroPhase==0){
    requestBoardIntroRetry-=dt;if(requestBoardIntroRetry>0)return false;
    requestBoardIntroRetry=.5f;
    if(inventoryOpen||craftOpen||journalOpen||buildOpen||fishingState>0||CanoeActive||HomeInside||homeTransition!=0)return false;
    if(!npcActors.TryGetValue(TravelerId,out var a)||!ResidentOutdoor(a)||TravelerSleeping(a)||TravelerWaking(a))return false;
    float distance=GatherDistance(player.position,a.root.position);
    if(distance>7.5f)return false;
    // Do not interrupt the approach with competing resident schedules.
    if(ResidentChatMember(a))ClearResidentChat(false);
    // Route is checked before locking the player. Keep the route reserved while reacting.
    if(!RouteRequestIntro(a)){a.moving=false;a.route=null;a.scheduleGoalSet=false;a.scheduleRetry=.8f;return false;}
    a.returningHome=false;a.actualSpeed=0;a.blockedTime=0;
    if(residentChat!=null)ClearResidentChat(false);
    requestBoardIntroActor=a;requestBoardIntroPhase=1;requestBoardIntroClock=0;
    HomeResetInput();CancelFishing();actionQueued=false;AnimateLivingPlayer(0,dt);return true;
   }
   var actor=requestBoardIntroActor;
   if(!ResidentOutdoor(actor)){ResetRequestIntro(3f);return false;}
   HomeResetInput();actionQueued=false;AnimateLivingPlayer(0,dt);
   requestBoardIntroClock+=dt;
   if(requestBoardIntroPhase==1){
    FaceRequestIntro(actor,dt);
    if(requestBoardIntroClock<.75f){actor.motionBlend=Mathf.MoveTowards(actor.motionBlend,0,dt*8);actor.idleTime+=dt;AnimateResidentActivity(actor,false,dt);return true;}
    requestBoardIntroPhase=2;requestBoardIntroClock=0;
   }
   if(GatherDistance(actor.root.position,player.position)<=1.8f&&RouteSegment(actor.root.position,player.position)){
    FaceRequestIntro(actor,dt);actor.moving=false;actor.route=null;actor.scheduleGoalSet=false;
    requestBoardIntroActor=null;requestBoardIntroPhase=0;
    requestBoardIntroDialogue=true;
    if(!BeginNpcDialogue(actor,requestBoardIntroLines)){requestBoardIntroDialogue=false;ResetRequestIntro(3f);}
    return true;
   }
   if(requestBoardIntroClock>9f){ResetRequestIntro(4f);return false;}
   if(!actor.moving&&!RouteRequestIntro(actor)){ResetRequestIntro(4f);return false;}
   UpdateNpcs(dt);
   return true;
  }
  void DrawRequestIntro(){
   if(requestBoardIntroPhase==0||requestBoardIntroActor==null||cam==null)return;
   var p=cam.WorldToScreenPoint(requestBoardIntroActor.root.position+Vector3.up*2.25f);
   if(p.z<=0)return;
   var g=GatherGuiPoint(p);float bounce=Mathf.Sin(requestBoardIntroClock*8)*4;
   var r=new Rect(g.x-19,g.y-40-bounce,38,38);
   UiBox(r,new Color(.99f,.85f,.42f,.98f),19);UiLabel(r,"!",uiDarkCenter);
  }
  void CompleteRequestIntro(){
   if(!requestBoardIntroDialogue)return;
   requestBoardIntroDialogue=false;requestBoardIntroDone=true;SaveRoots();
  }
 }
}
