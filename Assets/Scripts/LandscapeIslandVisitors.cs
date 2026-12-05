using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // visitUntil == 0 is the historical permanent-resident format.
  readonly List<NpcSave> pastVisitors=new List<NpcSave>();
  int nextVisitDay;
  string lastVisitor;

  bool PermanentResident(string id)=>npcActors.TryGetValue(id,out var actor)&&actor.data.visitUntil==0;
  bool NeedsResidentHouse(string id)=>npcActors.TryGetValue(id,out var actor)&&(actor.data.visitUntil==0||actor.data.invited);
  bool CanInviteNow=>npcDialogue!=null&&npcDialogue.data.visitUntil>day&&!npcDialogue.data.invited&&
    npcDialogueIndex+3>=npcDialogueLines.Count&&dialogueVisible>=dialoguePageLength;
  Rect InviteButton(Rect r)=>new Rect(r.x+16,r.yMax-42,Mathf.Min(205,r.width-178),32);

  void InviteVisitor(NpcActor actor){
   if(!CanInviteNow||actor!=npcDialogue)return;
   actor.data.invited=true;
   CloseNpcDialogue();
   SaveRoots();
   BeginNpcDialogue(actor,new[]{"Vou ficar! Quando minha casa estiver pronta, trago as malas."});
   villageCheckClock=0;
  }

  void UpdateIslandVisits(){
   if(npcDialogue!=null||player==null)return;
   bool guestPresent=false;
   foreach(string id in residentRoles){
    if(!npcActors.TryGetValue(id,out var actor)||actor.data.visitUntil==0)continue;
    var data=actor.data;
    if(data.invited){
     var house=ReadyHouse(id);
     if(house!=null&&ResidentExitClear(actor,house)){
      ClearVisitorProp(actor);
      data.visitUntil=0;data.invited=false;data.moveGreeting=true;
      if(ResidentChatMember(actor))ClearResidentChat(false);
      // Use the existing threshold-to-door walk and character gait for the welcome.
      ResidentBeginExit(actor,house);
      NotifyGather(data.displayName+" • Mudança concluída");SaveRoots();
      continue;
     }
    }else if(day>=data.visitUntil){
     pastVisitors.RemoveAll(previous=>previous.id==id);
     pastVisitors.Add(data);
     RemoveNpc(id);
     continue;
    }else guestPresent=true;
    if(actor.visitorProp==null)BuildVisitorProp(actor);
   }
   if(nextVisitDay==0){nextVisitDay=day+Random.Range(1,4);SaveRoots();return;}
   if(day<nextVisitDay||guestPresent)return;
   string choice=ChooseIslandVisitor();
   if(choice==null)return;
   if(!VisitorLanding(choice,out var shore,out var propPoint)){
    villageCheckClock=12f;return;
   }
   var guest=pastVisitors.Find(previous=>previous.id==choice)??new NpcSave{id=choice,displayName=ResidentRoleName(choice)};
   guest.position=shore;guest.routineHome=shore;guest.routineHomeSet=true;guest.visitPropPoint=propPoint;
   guest.dialogue=new[]{VisitorLocation(choice)};guest.visitUntil=day+Random.Range(2,4);guest.atHome=false;
   if(!CreateNpc(guest))return;
   guest.visitCount++;pastVisitors.Remove(guest);
   lastVisitor=choice;nextVisitDay=day+Random.Range(1,4);
   var actorOnShore=npcActors[choice];BuildVisitorProp(actorOnShore);
   if(choice==FisherId)actorOnShore.disembarkTime=1.2f;
   NotifyGather(guest.displayName+" • Visita à ilha");SaveRoots();
  }

  string ChooseIslandVisitor(){
   string choice=null;int candidates=0;
   // Reservoir sampling gives each eligible role equal odds without a temporary list.
   foreach(string id in residentRoles){
    if(id==TravelerId||HasNpc(id)||(WebDemo&&id!=FisherId)||id==lastVisitor)continue;
    if(Random.Range(0,++candidates)==0)choice=id;
   }
   if(choice==null&&lastVisitor!=null&&!HasNpc(lastVisitor)&&
      !pastVisitors.Exists(p=>p.id==lastVisitor&&p.visitUntil>=day)&&
      (lastVisitor==FisherId||!WebDemo&&(lastVisitor==GardenerId||Specialist(lastVisitor))))return lastVisitor;
   return choice;
  }

  bool FindNatureStop(string id,out Vector3 spot){
   Vector3 center=Vector3.zero;float nearest=22;bool found=false;
   void Consider(Vector3 candidate){
    float distance=GatherDistance(player.position,candidate);
    if(distance>=nearest)return;
    nearest=distance;center=candidate;found=true;
   }
   if(id==EntomologistId)foreach(var bug in insects){if(bug.root!=null)Consider(bug.home);}
   if(id==GardenerId){
    foreach(var plot in farm.Values)if(plot.crop==6)Consider(CellPoint(new Vector2Int(plot.x,plot.z)));
    foreach(var stop in villageStops)if(stop.action=="tend"&&stop.root!=null)Consider(stop.root.position);
   }
   if(id==CarpenterId||id==GardenerId&&!found)
    foreach(var node in LocalGatherNodes(player.position,22))if(node.tree&&node.hp>0&&node.root!=null)Consider(node.root.position);
   if(found)for(int i=0;i<16;i++){
    float angle=i*Mathf.PI/8;
    var p=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*2f;
    if(NpcValidPoint(p,null,true)&&ResidentPlotClear(p)&&RouteSegment(player.position,p)){
     p.y=WalkingGround(p)+.025f;spot=p;return true;
    }
   }
   return VillageArrivalPoint(out spot);
  }

  bool VisitorLanding(string id,out Vector3 spot,out Vector3 prop){
   prop=Vector3.zero;
   if(id!=FisherId&&id!=CookId)return FindNatureStop(id,out spot);
   spot=Vector3.zero;
   // Only run when a visit is due. Prefer the closest usable ring around the player.
   for(int ring=1;ring<=32;ring++)for(int i=0;i<24;i++){
    float angle=(i*15+ring*7)*Mathf.Deg2Rad;
    var p=player.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*ring*2;
    if(!ValidSavedPoint(p)||!NpcValidPoint(p,null,true)||!ResidentPlotClear(p))continue;
    if(id==FisherId){
     float bank=Bank(p.x,p.z);
     if(bank<1||bank>2.4f||!FindCanoeWater(p,out prop))continue;
     prop.y=WaterSurfaceHeight(prop.x,prop.z);
    }else{
     prop=p-Vector3.forward*2;var half=DecorHalf(CreativeFirst+13,0);
     if(!FairPad(prop,Mathf.Max(half.x,half.y),true))continue;
     prop.y=Ground(prop.x,prop.z);
    }
    p.y=WalkingGround(p)+.025f;spot=p;return true;
   }
   return false;
  }

  void BuildVisitorProp(NpcActor a){
   var data=a.data;
   if(data.id!=FisherId&&data.id!=CookId)return;
   a.visitorProp=Pivot(data.id==FisherId?"Visiting fisher's canoe":"Visiting cook's stall",landscape,data.visitPropPoint);
   if(data.id==FisherId){
    var prefab=Resources.Load<GameObject>("BoatArt/canoe");
    if(prefab!=null)BoatModel(prefab,a.visitorProp);
   }else{
    int item=CreativeFirst+13;RenderVillageDecor(item,a.visitorProp);
    var half=DecorHalf(item,0);
    a.stallBounds=new Bounds(data.visitPropPoint+Vector3.up*.5f,new Vector3(2*half.x,1,2*half.y));
    blockers.Add(a.stallBounds);
   }
  }
  void TickDisembark(NpcActor a,float dt){
   a.disembarkTime=Mathf.Max(0,a.disembarkTime-dt);
   float t=1-a.disembarkTime/1.2f;
   var aboard=a.data.visitPropPoint+Vector3.up*.28f;
   a.visual.position=Vector3.Lerp(aboard,a.root.position,t)+Vector3.up*(.35f*Mathf.Sin(t*Mathf.PI));
   if(a.disembarkTime<=0)a.visual.localPosition=Vector3.zero;
  }
  void ClearVisitorProp(NpcActor a){
   if(a.visitorProp==null)return;
   if(a.data.id==CookId)blockers.Remove(a.stallBounds);
   a.visitorProp.gameObject.SetActive(false);Destroy(a.visitorProp.gameObject);a.visitorProp=null;
  }
  void CatchVisitorBug(NpcActor a){
   for(int i=insects.Count-1;i>=0;i--){
    var bug=insects[i];
    if(bug.root==null||GatherDistance(a.root.position,bug.root.position)>1.8f)continue;
    Destroy(bug.root.gameObject);insects.RemoveAt(i);break;
   }
  }

  string VisitorLocation(string id){
   if(id==FisherId)return "Vi uma canoa amarrada na margem.";
   if(id==GardenerId)return "Está dando uma olhada nas flores da ilha.";
   if(id==CarpenterId)return "Foi examinar a madeira das árvores.";
   if(id==CookId)return "Trouxe uma barraca de comida para a ilha.";
   return "Trouxe uma rede para observar os insetos.";
  }
  string[] VisitorTalk(NpcActor a){
   MarkResidentConversation(a);var data=a.data;
   if(data.invited)return new[]{"Já escolhi o que levar na mudança. Como anda a casa?"};
   string line=data.id==FisherId?"Amarrei a canoa logo ali. Viu as sombras na água?":
    data.id==GardenerId?"Olha as cores dessas pétalas! Vou desenhá-las no meu caderno.":
    data.id==CarpenterId?"Esse tronco daria um belo banco. Gosto de conhecer as árvores antes de trabalhar.":
    data.id==CookId?"Sinta o cheirinho! Montei a barraca para experimentar receitas com os ingredientes daqui.":
    "Uma borboleta! Vou pegá-la com cuidado para ver as marcas nas asas.";
   return new[]{data.visitCount>1?"Que bom voltar à ilha!":"Vou passar uns dias por aqui.",line};
  }
  string[] AppendVisitNews(NpcActor a,string[] lines){
   var data=a.data;
   if(data.moveGreeting){data.moveGreeting=false;return new[]{"As malas já estão em casa. Que bom ter você como vizinho!"};}
   if(data.challengePaid)return lines;
   var result=new List<string>(lines);
   if(VisitorChallengeComplete(data.id)&&leaves<=int.MaxValue-150){
    leaves+=150;data.challengePaid=true;result.Add("Desafio concluído! +150 folhas");
   }else{
    if(data.challengeShownDay==day||data.invited)return lines;
    data.challengeShownDay=day;
    result.Add("Desafio opcional • "+ResidentRequirementText(data.id));
   }
   return result.ToArray();
  }
 }
}
