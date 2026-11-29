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
  }
  sealed class NpcActor {
   public NpcSave data; public Transform root,visual,leftLeg,rightLeg,leftArm,rightArm;
   public bool moving; public Vector3 destination; public float speed,gait;
  }
  readonly Dictionary<string,NpcActor> npcActors=new Dictionary<string,NpcActor>(StringComparer.Ordinal);
  NpcActor npcDialogue;
  readonly List<string> npcDialogueLines=new List<string>();
  int npcDialogueIndex;
  const float NpcTalkRange=2.2f,NpcSeparation=.62f;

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
   var a=new NpcActor{data=data,root=Pivot("NPC "+data.id,landscape,Vector3.zero)};
   a.root.position=p;a.root.rotation=Quaternion.Euler(0,float.IsNaN(data.yaw)||float.IsInfinity(data.yaw)?0:data.yaw,0);
   a.visual=Pivot("Character visual",a.root,Vector3.zero);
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
   npcActors.Add(data.id,a);return true;
  }
  void UpdateNpcs(float dt){
   foreach(var a in npcActors.Values){
    if(a.root==null)continue;
    var p=a.root.position;var delta=a.destination-p;delta.y=0;bool walking=false;
    if(a.moving&&npcDialogue!=a){
     if(delta.sqrMagnitude<.0025f)a.moving=false;
     else{
      var step=Vector3.ClampMagnitude(delta,a.speed*dt);var next=p+step;
      if(NpcValidPoint(next,a,true)){
       next.y=Ground(next.x,next.z)+.025f;a.root.position=next;
       a.root.rotation=Quaternion.Slerp(a.root.rotation,Quaternion.LookRotation(delta),1-Mathf.Exp(-dt*12));walking=true;
      }else a.moving=false; // caller may supply a new route; no autonomous pathfinding or schedule.
     }
    }
    a.gait+=dt*(walking?9:2);float swing=walking?Mathf.Sin(a.gait)*30:0;
    a.leftLeg.localRotation=Quaternion.Euler(swing,0,0);a.rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
    a.leftArm.localRotation=Quaternion.Euler(-swing*.75f,0,0);a.rightArm.localRotation=Quaternion.Euler(swing*.75f,0,0);
    a.visual.localPosition=Vector3.up*(walking?Mathf.Abs(Mathf.Sin(a.gait))*.035f:Mathf.Sin(a.gait)*.012f);
   }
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
  NpcActor NearbyNpc(){
   if(player==null||inventoryOpen||craftOpen||journalOpen||buildOpen||fishingState>0)return null;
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
   UiBox(rect,UiPanelColor,10);UiLabel(rect,a.data.id==FisherId?(Application.isMobilePlatform?"Negociar":"E • Negociar"):(Application.isMobilePlatform?"Conversar":"E • Conversar"),uiSmall);
  }
  bool NpcPointer(Vector2 screen){
   var a=NearbyNpc();if(a==null||!NpcPromptRect(a).Contains(GatherGuiPoint(screen)))return false;
   return BeginNpcDialogue(a);
  }
  bool TryTalkToNpc(){var a=NearbyNpc();return a!=null&&BeginNpcDialogue(a);}
  bool BeginNpcDialogue(NpcActor a){
   if(!NpcCanTalk(a))return false;
   if(a.data.id==FisherId){OpenFishingShop();return true;}
   if(a.data.id==TravelerId&&day>=3&&!travelerHint){travelerHint=true;SaveRoots();}
   npcDialogueLines.Clear();
   foreach(var raw in a.data.dialogue){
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
   return true;
  }
  void CloseNpcDialogue(){npcDialogue=null;npcDialogueLines.Clear();npcDialogueIndex=0;moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;}
  Rect NpcDialogueRect(){
   var safe=Screen.safeArea;float k=UiScale,w=Mathf.Min(680,safe.width/k-32);return new Rect(safe.center.x/k-w/2,(Screen.height-safe.yMin)/k-180,w,156);
  }
  Rect NpcDialogueNext(Rect r)=>new Rect(r.xMax-150,r.yMax-42,134,32);
  Rect NpcDialogueClose(Rect r)=>new Rect(r.xMax-50,r.y+8,40,36);
  void NextNpcDialogue(){npcDialogueIndex+=3;if(npcDialogueIndex>=npcDialogueLines.Count)CloseNpcDialogue();}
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
   var next=NpcDialogueNext(r);UiTile(next,true);UiLabel(next,npcDialogueIndex+3>=npcDialogueLines.Count?"Fechar":"Continuar",uiDarkCenter);
  }
 }
}
