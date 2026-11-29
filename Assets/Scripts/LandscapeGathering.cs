using System;
using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // 0.2.0: real world resources; tool selection is independent of movement.
  enum GatherTool { Hand, Axe, Pick, Hoe, Water, Shovel, Rod, Net }
  sealed class GatherNode {
   public Transform root; public Bounds obstacle; public bool tree; public int hp=3;
   public Quaternion rotation; public float shake,fall; public Vector3 fallAxis;
  }
  sealed class GatherDrop { public Transform root; public int kind; public float age; public Vector3 point; }
  readonly List<GatherNode> gatherNodes=new List<GatherNode>();
  readonly List<GatherDrop> gatherDrops=new List<GatherDrop>();
  readonly Dictionary<string,Texture2D> gatherIcons=new Dictionary<string,Texture2D>();
  readonly int[] gathered=new int[3];
  readonly string[] resourceNames={"Troncos","Galhos","Pedras"};
  readonly string[] resourceIcons={"log","branch","stone"};
  readonly string[] toolIcons={"hand","axe","pick","hoe","water","shovel","rod","net"};
  GatherTool gatherTool;
  Transform axeVisual,pickVisual;
  float gatherCooldown,swingClock,gatherNoticeTimer; string gatherNotice="";
  bool inventoryOpen,actionQueued;
  AudioSource gatherAudio; AudioClip woodHit,rockHit,pickupClip;
  const float GatherRange=1.95f, PickupRange=1.25f;
  void RegisterGatherNode(Transform t,Bounds obstacle,bool tree){
   gatherNodes.Add(new GatherNode{root=t,obstacle=obstacle,tree=tree,rotation=t.rotation});
  }
  void ScatterGatherables(){
   // Mineable boulders are sparse; decorative river pebbles remain separate.
   const int rockLimit=10,branchLimit=66;
   const float rockSpacing=6f;
   var rockRng=new System.Random(9021);
   var rockPositions=new List<Vector2>();
   for(int i=0;i<900&&rockPositions.Count<rockLimit;i++){
    float x=(float)rockRng.NextDouble()*70-35,z=(float)rockRng.NextDouble()*52-26;
    var p=new Vector2(x,z);
    if(!Free(p,2.4f)||Bank(x,z)<4f||PathDistance(x,z)<2.8f||
       Vector2.Distance(p,new Vector2(-3,-1))<4f)continue;
    bool clear=true;
    foreach(var q in rockPositions)if((q-p).sqrMagnitude<rockSpacing*rockSpacing){clear=false;break;}
    if(!clear)continue;
    // Keep the entire visible rock cluster away from building footprints and obstacles.
    foreach(var obstacle in blockers){
     if(x>=obstacle.min.x-1.5f&&x<=obstacle.max.x+1.5f&&
        z>=obstacle.min.z-1.5f&&z<=obstacle.max.z+1.5f){clear=false;break;}
    }
    if(!clear)continue;
    if(Model("mineable_rock",p,.83f+(float)rockRng.NextDouble()*.36f,rockRng.Next(360))){
     occupied.Add(p);rockPositions.Add(p);
    }
   }
   // Branches retain their own population and initial village-area bias.
   var rng=new System.Random(9021);
   int branches=0;
   for(int i=0;i<900&&branches<branchLimit;i++){
    float x=(float)rng.NextDouble()*70-35,z=(float)rng.NextDouble()*52-26;
    if(i<100){x=(float)rng.NextDouble()*22-14;z=(float)rng.NextDouble()*20-9;}
    var p=new Vector2(x,z);
    if(!Free(p,1.75f)||Vector2.Distance(p,new Vector2(-3,-1))<1.5f)continue;
    SpawnGatherDrop(1,new Vector3(x,Ground(x,z),z));occupied.Add(p);branches++;
   }
  }
  Transform GatherPrimitive(PrimitiveType type,Transform parent,Vector3 local,Vector3 size,Quaternion rot,string color){
   var g=GameObject.CreatePrimitive(type);
   g.transform.SetParent(parent,false);g.transform.localPosition=local;
   g.transform.localRotation=rot;g.transform.localScale=size;
   var collider=g.GetComponent<Collider>();if(collider!=null)collider.enabled=false;
   g.GetComponent<Renderer>().sharedMaterial=AvatarMaterial(color);return g.transform;
  }
  void SpawnGatherDrop(int kind,Vector3 p){
   p.y=Ground(p.x,p.z)+.035f;
   var root=Pivot(resourceNames[kind],landscape,p);
   root.localRotation=Quaternion.Euler(0,UnityEngine.Random.Range(0,360),0);
   if(kind==0){
    GatherPrimitive(PrimitiveType.Cylinder,root,new Vector3(0,.105f,0),new Vector3(.22f,.27f,.22f),Quaternion.Euler(0,0,90),"94613d");
    for(int s=-1;s<=1;s+=2)GatherPrimitive(PrimitiveType.Cylinder,root,new Vector3(s*.275f,.105f,0),new Vector3(.19f,.012f,.19f),Quaternion.Euler(0,0,90),"e3bf89");
   }else if(kind==1){
    GatherPrimitive(PrimitiveType.Cylinder,root,new Vector3(0,.05f,0),new Vector3(.075f,.26f,.075f),Quaternion.Euler(0,0,90),"a57a4f");
    GatherPrimitive(PrimitiveType.Cylinder,root,new Vector3(.055f,.05f,.08f),new Vector3(.05f,.14f,.05f),Quaternion.Euler(80,0,35),"8f603e");
   }else{
    GatherPrimitive(PrimitiveType.Sphere,root,new Vector3(0,.10f,0),new Vector3(.26f,.20f,.32f),Quaternion.Euler(10,0,20),"989d91");
   }
   gatherDrops.Add(new GatherDrop{root=root,kind=kind,point=p});
  }
  void InitGathering(){
   axeVisual=Pivot("Equipped axe",rightArm,new Vector3(0,-.32f,.055f));
   GatherPrimitive(PrimitiveType.Cylinder,axeVisual,new Vector3(0,0,.18f),new Vector3(.052f,.25f,.052f),Quaternion.Euler(90,0,0),"a36e44");
   GatherPrimitive(PrimitiveType.Cube,axeVisual,new Vector3(-.05f,0,.39f),new Vector3(.23f,.12f,.09f),Quaternion.Euler(0,0,10),"b8c4bb");
   pickVisual=Pivot("Equipped pickaxe",rightArm,new Vector3(0,-.32f,.055f));
   GatherPrimitive(PrimitiveType.Cylinder,pickVisual,new Vector3(0,0,.18f),new Vector3(.052f,.25f,.052f),Quaternion.Euler(90,0,0),"a36e44");
   for(int s=-1;s<=1;s+=2)GatherPrimitive(PrimitiveType.Cube,pickVisual,new Vector3(s*.075f,0,.39f),new Vector3(.18f,.075f,.075f),Quaternion.Euler(0,s*25,0),"a4b5af");
   SelectGatherTool(0);
   foreach(var entry in GatheringArt.Png){
    var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
    if(tex.LoadImage(Convert.FromBase64String(entry.Value),true)){tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;gatherIcons.Add(entry.Key,tex);owned.Add(tex);}
    else Destroy(tex);
   }
   InitRootsArt();
   gatherAudio=SoundSource("Gathering effects",false,.45f);
   woodHit=GatherClip("Wood chop",160,false);rockHit=GatherClip("Rock strike",440,false);pickupClip=GatherClip("Pickup",790,true);
  }
  AudioClip GatherClip(string name,float pitch,bool bell){
   const int rate=22050;int n=rate/5;var data=new float[n];var rng=new System.Random((int)pitch);
   for(int i=0;i<n;i++){float t=(float)i/rate,env=Mathf.Min(1,t*550)*Mathf.Exp(-t*(bell?17:30));float tone=Mathf.Sin(2*Mathf.PI*pitch*t)+.35f*Mathf.Sin(2*Mathf.PI*pitch*1.8f*t);data[i]=env*(tone*.33f+(bell?0:((float)rng.NextDouble()*2-1)*.25f));}
   var c=AudioClip.Create(name,n,1,rate,false);c.SetData(data,0);owned.Add(c);return c;
  }
  void PlayGather(AudioClip clip){if(!soundMuted&&gatherAudio!=null&&clip!=null)gatherAudio.PlayOneShot(clip);}
  void SelectGatherTool(int i){
   i=Mathf.Clamp(i,0,7);if(!ToolUnlocked(i)){NotifyGather("Fabrique a ferramenta primeiro");return;}if((int)gatherTool!=i)CancelFishing();gatherTool=(GatherTool)i;if(i>=6)wildPage=true;else if(i>=4)wildPage=false;
   if(axeVisual!=null)axeVisual.gameObject.SetActive(gatherTool==GatherTool.Axe);
   if(pickVisual!=null)pickVisual.gameObject.SetActive(gatherTool==GatherTool.Pick);
   RefreshRootTools();RefreshWildTools();
  }
  void NotifyGather(string s){gatherNotice=s;gatherNoticeTimer=2.2f;}
  static float GatherDistance(Vector3 a,Vector3 b){return new Vector2(a.x-b.x,a.z-b.z).magnitude;}
  GatherNode NearestGatherNode(){
   GatherNode best=null;float score=GatherRange+1;
   foreach(var n in gatherNodes){
    if(n.hp<=0||n.root==null)continue;
    var delta=n.root.position-player.position;delta.y=0;float dist=delta.magnitude;
    if(dist>GatherRange)continue;
    float facing=Vector3.Dot(player.forward,delta.normalized);
    float rank=dist+(1-facing)*.55f;
    if(rank<score){score=rank;best=n;}
   }return best;
  }
  void GatherAction(){
   if(inventoryOpen||craftOpen||journalOpen||gatherCooldown>0)return;
   if(gatherTool==GatherTool.Rod||gatherTool==GatherTool.Net){WildAction();return;}
   if((int)gatherTool>=3||pendingBench){RootsAction();return;}
   GatherDrop drop=null;float distance=PickupRange;
   foreach(var d in gatherDrops){float dist=GatherDistance(d.point,player.position);if(dist<distance){distance=dist;drop=d;}}
   if(drop!=null){
    if(!AddItem(drop.kind,1)){NotifyGather("Mochila cheia");return;}Destroy(drop.root.gameObject);gatherDrops.Remove(drop);
    PlayGather(pickupClip);gatherCooldown=.18f;NotifyGather("+1 "+resourceNames[drop.kind]);return;
   }
   if(gatherTool==GatherTool.Hand&&RootsAction())return;
   var node=NearestGatherNode();
   if(node==null){NotifyGather("Aproxime-se de um recurso");return;}
   if(node.tree&&gatherTool!=GatherTool.Axe){NotifyGather("Equipe o machado");return;}
   if(!node.tree&&gatherTool!=GatherTool.Pick){NotifyGather("Equipe a picareta");return;}
   var dir=node.root.position-player.position;dir.y=0;
   if(dir.sqrMagnitude>.01f)player.rotation=Quaternion.LookRotation(dir);
   swingClock=.32f;gatherCooldown=.42f;node.hp--;node.shake=.22f;
   PlayGather(node.tree?woodHit:rockHit);
   NotifyGather(node.hp>0?(node.tree?"Árvore ":"Rocha ")+(3-node.hp)+"/3":(node.tree?"Árvore derrubada":"Rocha quebrada"));
   if(node.hp!=0)return;
   removedNodes.Add(NodeKey(node.root.position));blockers.Remove(node.obstacle);node.fall=.52f;
   var away=dir.normalized;if(away.sqrMagnitude<.01f)away=Vector3.forward;
   node.fallAxis=Vector3.Cross(Vector3.up,away);
   int count=node.tree?3:3;
   for(int i=0;i<count;i++){
    float angle=(i*120+30)*Mathf.Deg2Rad;var p=node.root.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*(.72f+i*.12f);
    if(Bank(p.x,p.z)<1.2f||!Walkable(p))p=node.root.position;
    SpawnGatherDrop(node.tree?0:2,p);
   }
  }
  Vector2 GatherSlotCenter(int i){var s=Screen.safeArea;return new Vector2(s.center.x+(i-2.5f)*72*UiScale,s.yMin+49*UiScale);}
  Vector2 GatherActionCenter()=>RunCenter()+new Vector2(-112*UiScale,0);
  Vector2 GatherBagCenter()=>RunCenter()+new Vector2(0,107*UiScale);
  bool GatherPointer(Vector2 p){
   float k=UiScale;
   if(WildPointer(p))return true;
   if(RootsPointer(p))return true;
   if(Vector2.Distance(p,GatherBagCenter())<43*k){inventoryOpen=!inventoryOpen;return true;}
   for(int i=0;i<6;i++)if(Vector2.Distance(p,GatherSlotCenter(i))<34*k){SelectGatherTool(SlotTool(i));return true;}
   if(Vector2.Distance(p,GatherActionCenter())<48*k){actionQueued=true;return true;}
   return false;
  }
  void UpdateGathering(float dt){
   gatherCooldown=Mathf.Max(0,gatherCooldown-dt);gatherNoticeTimer=Mathf.Max(0,gatherNoticeTimer-dt);
   if(Input.GetKeyDown(KeyCode.Alpha1))SelectGatherTool(0);
   if(Input.GetKeyDown(KeyCode.Alpha2))SelectGatherTool(1);
   if(Input.GetKeyDown(KeyCode.Alpha3))SelectGatherTool(2);
   if(Input.GetKeyDown(KeyCode.Alpha4))SelectGatherTool(3);
   if(Input.GetKeyDown(KeyCode.Alpha5))SelectGatherTool(SlotTool(4));
   if(Input.GetKeyDown(KeyCode.Alpha6))SelectGatherTool(SlotTool(5));
   if(Input.GetKeyDown(KeyCode.Alpha7))SelectGatherTool(6);
   if(Input.GetKeyDown(KeyCode.Alpha8))SelectGatherTool(7);
   if(Input.GetKeyDown(KeyCode.J))ToggleJournal();
   if(Input.GetKeyDown(KeyCode.I)||Input.GetKeyDown(KeyCode.Tab)){inventoryOpen=!inventoryOpen;craftOpen=false;journalOpen=false;CancelFishing();}
   if(Input.GetKeyDown(KeyCode.C)){craftOpen=!craftOpen;inventoryOpen=false;journalOpen=false;CancelFishing();}
   if(Input.GetKeyDown(KeyCode.Escape)){inventoryOpen=false;craftOpen=false;journalOpen=false;CancelFishing();}
   if(!Application.isMobilePlatform&&Input.GetMouseButtonDown(0))GatherPointer(Input.mousePosition);
   if(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Space))actionQueued=true;
   if(actionQueued){actionQueued=false;GatherAction();}
   if(swingClock>0){
    swingClock=Mathf.Max(0,swingClock-dt);
    rightArm.localRotation=Quaternion.Euler(-105*Mathf.Sin((1-swingClock/.32f)*Mathf.PI),0,-14);
   }
   for(int i=gatherNodes.Count-1;i>=0;i--){
    var n=gatherNodes[i];
    if(n.hp<=0){
     n.fall=Mathf.Max(0,n.fall-dt);float t=1-n.fall/.52f;
     if(n.tree)n.root.rotation=Quaternion.AngleAxis(85*t*t,n.fallAxis)*n.rotation;
     else n.root.localScale=Vector3.one*(1-.8f*t);
     if(n.fall<=0){Destroy(n.root.gameObject);gatherNodes.RemoveAt(i);}
    }else if(n.shake>0){
     n.shake=Mathf.Max(0,n.shake-dt);n.root.rotation=Quaternion.AngleAxis(Mathf.Sin(n.shake*74)*5*(n.shake/.22f),Vector3.forward)*n.rotation;
    }
   }
  }
  Vector2 GatherGuiPoint(Vector2 p)=>new Vector2(p.x,Screen.height-p.y)/UiScale;
  void GatherIcon(string name,Vector2 p,float size){
   if(!gatherIcons.TryGetValue(name,out var t))return;
   Color old=GUI.color;GUI.color=Color.white;Rect uv;if(iconUV.TryGetValue(name,out uv)){float ratio=(uv.width*t.width)/(uv.height*t.height);float w=size*Mathf.Min(1,ratio),h=size*Mathf.Min(1,1/ratio);GUI.DrawTextureWithTexCoords(new Rect(p.x-w/2,p.y-h/2,w,h),t,uv,true);}else GUI.DrawTexture(new Rect(p.x-size/2,p.y-size/2,size,size),t,ScaleMode.ScaleToFit,true);GUI.color=old;
  }
  void GatherHUD(){
   float k=UiScale;Rect safe=Screen.safeArea;float top=(Screen.height-safe.yMax)/k;
   Vector2 center=new Vector2(safe.center.x/k,top+32);
   for(int i=0;i<3;i++){
    var p=center+new Vector2((i-1)*86-17,0);
    Circle(p+new Vector2(17,0),32,new Color(.14f,.24f,.20f,.74f));
    GatherIcon(resourceIcons[i],p,32);
    GUI.Label(new Rect(p.x+20,p.y-14,36,28),gathered[i].ToString(),uiRun);
   }
   for(int i=0;i<6;i++){
    var p=GatherGuiPoint(GatherSlotCenter(i));int tool=SlotTool(i);bool active=(int)gatherTool==tool;
    Circle(p,33,active?C("f1dfae"):new Color(.84f,.90f,.76f,.46f));
    Circle(p,29,new Color(.14f,.24f,.20f,.92f));GatherIcon(toolIcons[tool],p,38);
    if(!ToolUnlocked(tool))Circle(p,29,new Color(0,0,0,.45f));
   }
   var action=GatherGuiPoint(GatherActionCenter());Circle(action,46,new Color(.14f,.24f,.20f,.74f));GatherIcon(toolIcons[(int)gatherTool],action,49);
   var bag=GatherGuiPoint(GatherBagCenter());Circle(bag,40,new Color(.14f,.24f,.20f,.74f));GatherIcon("bag",bag,42);
   var craft=GatherGuiPoint(CraftCenter());Circle(craft,40,new Color(.14f,.24f,.20f,.74f));GatherIcon("craft",craft,40);
   if(gatherNoticeTimer>0)GUI.Label(new Rect(center.x-220,top+66,440,28),gatherNotice,uiRun);
   RootsHUD();WildHUD();
  }
 }
}
