using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int BridgeId=65,PierId=78;
  const float PierLength=8f;
  const float BridgeHalfWidth=.93f,BridgeWalkHalf=.69f;
  sealed class WoodenBridge {
   public Vector3 start,end; public int rotation;public bool pier;
   public Vector3 Axis=>(end-start).normalized;
   public float Length=>Vector2.Distance(new Vector2(start.x,start.z),new Vector2(end.x,end.z));
  }
  readonly List<WoodenBridge> woodenBridges=new List<WoodenBridge>();
  Vector2Int bridgePreviewCell;
  int bridgePreviewRotation=-1;
  bool bridgePreviewValid;int bridgePreviewItem=-1;
  GameObject bridgePreviewObject;
  Vector3 BridgeAxis(int rotation)=>rotation%2==0?Vector3.forward:Vector3.right;
  Vector3 PierAxis(int rotation)=>Quaternion.Euler(0,90*rotation,0)*Vector3.forward;
  Vector3 DeckAxis(WoodenBridge b)=>b.pier?PierAxis(b.rotation):BridgeAxis(b.rotation);
  bool DeckItem(int id)=>id==BridgeId||id==PierId;
  float BridgeDeck(WoodenBridge b,float t){
   float span=b.Length,dist=Mathf.Clamp(t,0,span);
   float top=Mathf.Max(Mathf.Max(b.start.y,b.end.y),WaterY+.24f);
   float ramp=Mathf.Min(1.8f,span*.45f);
   if(dist<ramp)return Mathf.Lerp(b.start.y,top,dist/ramp);
   if(!b.pier&&dist>span-ramp)return Mathf.Lerp(b.end.y,top,(span-dist)/ramp);
   return top;
  }
  bool BridgeCoordinates(WoodenBridge b,Vector3 p,out float along,out float side){
   Vector3 axis=DeckAxis(b),d=p-b.start;
   along=Vector3.Dot(d,axis);side=Vector3.Dot(d,Vector3.Cross(Vector3.up,axis));
   return along>=0&&along<=b.Length;
  }
  bool BridgeDeckAt(Vector3 p,out float height){
   foreach(var b in woodenBridges)if(BridgeCoordinates(b,p,out float along,out float side)&&Mathf.Abs(side)<=BridgeWalkHalf){
    height=BridgeDeck(b,along);return true;
   }
   height=0;return false;
  }
  bool BridgeReserved(Vector3 p,float margin){
   foreach(var b in woodenBridges){
    BridgeCoordinates(b,p,out float along,out float side);
    if(along>=-margin&&along<=b.Length+margin&&Mathf.Abs(side)<=BridgeHalfWidth+margin)return true;
   }
   return false;
  }
  float WalkingGround(Vector3 p)=>BridgeDeckAt(p,out float h)?h:Highlands&&Island.StairSurface(p,out h)?h:Ground(p.x,p.z);
  bool FindBridge(Vector2Int cell,int rotation,out WoodenBridge bridge){
   bridge=null;Vector3 axis=BridgeAxis(rotation),side=Vector3.Cross(Vector3.up,axis);
   Vector3 center=new Vector3(cell.x,0,cell.y);
   // Aim at the water, not at an arbitrary dry construction tile.
   if(Inland(center.x,center.z)>=-.10f||Coast(center.x,center.z)<1.5f)return false;
   Vector3 a=center,b=center;
   for(int sign=-1;sign<=1;sign+=2){
    bool found=false;
    for(float d=.25f;d<=9f;d+=.25f){
     Vector3 p=center+axis*(sign*d);
     if(Coast(p.x,p.z)<1.5f)return false;
     if(Bank(p.x,p.z)<1.2f)continue;
     p+=axis*(sign*.35f);
     if(Bank(p.x,p.z)<1.1f||!Walkable(p))continue;
     p.y=Ground(p.x,p.z)+.035f;
     if(sign<0)a=p;else b=p;found=true;break;
    }
    if(!found)return false;
   }
   var candidate=new WoodenBridge{start=a,end=b,rotation=rotation};
   float length=candidate.Length;
   if(length<3||length>15||Mathf.Abs(a.y-b.y)>1.25f)return false;
   int samples=Mathf.CeilToInt(length/.25f);bool water=false;
   for(int i=0;i<=samples;i++){
    float along=length*i/samples;Vector3 p=a+axis*along;
    if(Inland(p.x,p.z)<-.10f)water=true;
    for(int j=-1;j<=1;j++){
     var q=p+side*(j*.84f);
     if(Coast(q.x,q.z)<1.3f||BridgeReserved(q,.12f)||blockers.IntersectsCircle(q,.23f)||farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(q.x),Mathf.RoundToInt(q.z))))return false;
     if(Ground(q.x,q.z)>BridgeDeck(candidate,along)+.12f)return false;
     if((i==0||i==samples)&&Bank(q.x,q.z)<.95f)return false;
    }
   }
   if(!water)return false;
   if(GatherDistance(player.position,a)<1f||GatherDistance(player.position,b)<1f||NpcNearPoint(a,1f)||NpcNearPoint(b,1f))return false;
   bridge=candidate;return true;
  }
  bool FindPier(Vector2Int cell,int rotation,out WoodenBridge pier){
   pier=null;Vector3 a=CellPoint(cell),axis=PierAxis(rotation),side=Vector3.Cross(Vector3.up,axis);
   // One dry beach entrance, with the opposite end in open ocean.
   float coast=Coast(a.x,a.z);
   if(coast<1.05f||coast>5.5f||Inland(a.x,a.z)<1.05f||!Walkable(a))return false;
   Vector3 b=a+axis*PierLength;
   if(!ValidSavedPoint(b)||Coast(b.x,b.z)>-1.4f||Inland(b.x,b.z)<-.1f)return false;
   a.y=Ground(a.x,a.z)+.035f;b.y=Mathf.Max(a.y,WaterY+.32f);
   var candidate=new WoodenBridge{start=a,end=b,rotation=rotation,pier=true};
   for(int i=0;i<=32;i++){
    float along=PierLength*i/32f;Vector3 p=a+axis*along;
    for(int j=-1;j<=1;j++){
     Vector3 q=p+side*(j*.84f);
     if(!ValidSavedPoint(q)||BridgeReserved(q,.20f)||blockers.IntersectsCircle(q,.25f)||farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(q.x),Mathf.RoundToInt(q.z))))return false;
     if(Inland(q.x,q.z)<-.1f||Ground(q.x,q.z)>BridgeDeck(candidate,along)+.18f)return false;
     if(i==0&&Bank(q.x,q.z)<.95f)return false;
    }
   }
   if(GatherDistance(player.position,a)<1f||NpcNearPoint(a,1f))return false;
   pier=candidate;return true;
  }
  bool FindSelectedDeck(out WoodenBridge deck)=>buildSelected==PierId?FindPier(buildCell,buildRotation,out deck):FindBridge(buildCell,buildRotation,out deck);
  void BridgeFallbackSegment(Transform t){
   for(int i=0;i<5;i++)GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,-.075f,-.4f+i*.2f),new Vector3(1.84f,.15f,.19f),Quaternion.identity,i%2==0?"b88a56":"c59a62");
   foreach(float x in new[]{-.86f,.86f}){
    GatherPrimitive(PrimitiveType.Cube,t,new Vector3(x,.36f,0),new Vector3(.095f,.10f,1),Quaternion.identity,"94623d");
    GatherPrimitive(PrimitiveType.Cube,t,new Vector3(x,.18f,0),new Vector3(.13f,.55f,.13f),Quaternion.identity,"805332");
    GatherPrimitive(PrimitiveType.Cube,t,new Vector3(x,-.54f,0),new Vector3(.13f,.9f,.13f),Quaternion.identity,"805332");
   }
  }
  Material BridgeWoodMaterial(string hex){
   string key="bridge/"+hex;
   if(materials.TryGetValue(key,out var found))return found;
   var m=Copy("LandscapeLit");m.SetColor("_BaseColor",C(hex));m.SetTexture("_BaseMap",SurfaceTexture("Wood"));
   m.SetFloat("_Smoothness",.20f);m.enableInstancing=true;materials[key]=m;return m;
  }
  void RenderWoodenBridge(WoodenBridge b,Transform root,Material preview=null){
   var prefab=b.pier?Resources.Load<GameObject>("PierArt/wood_pier_segment"):null;
   if(prefab==null)prefab=Resources.Load<GameObject>("BridgeArt/wood_bridge_segment");
   Vector3 axis=DeckAxis(b);float length=b.Length;
   int count=Mathf.Max(1,Mathf.CeilToInt(length));
   for(int i=0;i<count;i++){
    float from=length*i/count,to=length*(i+1)/count;
    Vector3 p=b.start+axis*from,q=b.start+axis*to;
    p.y=BridgeDeck(b,from);q.y=BridgeDeck(b,to);
    var t=Pivot("Wooden bridge module",root,Vector3.zero);
    t.position=(p+q)*.5f;t.rotation=Quaternion.LookRotation(q-p,Vector3.up);
    t.localScale=new Vector3(1,1,Vector3.Distance(p,q));
    if(prefab!=null){
     var model=Instantiate(prefab,t,false);
     foreach(var col in model.GetComponentsInChildren<Collider>(true))col.enabled=false;
     foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
      var ms=r.sharedMaterials;
      for(int j=0;j<ms.Length;j++){string name=ms[j]!=null?ms[j].name:"";string hex=name.Length>=7&&name[0]=='C'?name.Substring(1,6):"b78b55";ms[j]=preview!=null?preview:BridgeWoodMaterial(hex);}
      r.sharedMaterials=ms;
     }
    }else BridgeFallbackSegment(t);
   }
   if(preview!=null)foreach(var r in root.GetComponentsInChildren<MeshRenderer>()){var ms=r.sharedMaterials;for(int i=0;i<ms.Length;i++)ms[i]=preview;r.sharedMaterials=ms;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;}
  }
  bool BridgeCanPlace(){
   if(!DeckItem(buildSelected)||ItemCount(buildSelected)<=0)return false;
   return bridgePreviewObject!=null&&bridgePreviewItem==buildSelected&&bridgePreviewCell==buildCell&&bridgePreviewRotation==buildRotation&&bridgePreviewValid;
  }
  void RefreshBridgeGhost(){
   if(buildGhost!=null)buildGhost.SetActive(false);
   buildPreview.SetActive(false);
   bool valid=FindSelectedDeck(out var candidate);
   if(bridgePreviewObject!=null&&bridgePreviewItem==buildSelected&&bridgePreviewCell==buildCell&&bridgePreviewRotation==buildRotation&&bridgePreviewValid==valid){bridgePreviewObject.SetActive(true);return;}
   if(bridgePreviewObject!=null){bridgePreviewObject.SetActive(false);Destroy(bridgePreviewObject);}
   bridgePreviewCell=buildCell;bridgePreviewRotation=buildRotation;bridgePreviewValid=valid;bridgePreviewItem=buildSelected;
   if(!valid){
    var center=CellPoint(buildCell);center.y=Mathf.Max(center.y,WaterY+.28f);
    bool pier=buildSelected==PierId;Vector3 axis=pier?PierAxis(buildRotation):BridgeAxis(buildRotation);
    candidate=new WoodenBridge{start=pier?center:center-axis*1.5f,end=center+axis*(pier?PierLength:1.5f),rotation=buildRotation,pier=pier};
   }
   bridgePreviewObject=new GameObject("Bridge placement preview");bridgePreviewObject.transform.SetParent(landscape,false);
   RenderWoodenBridge(candidate,bridgePreviewObject.transform,valid?buildValidMaterial:buildInvalidMaterial);
  }
  void HideBridgeGhost(){if(bridgePreviewObject!=null)bridgePreviewObject.SetActive(false);}
  void PlaceWoodenBridge(WoodenBridge b){
   woodenBridges.Add(b);
   placedCrafts.Add(new PlacedCraft{id=b.pier?PierId:BridgeId,position=b.start,rotation=b.rotation,bridgeEnd=b.end});
   var root=Pivot(b.pier?"Píer de madeira":"Ponte de madeira",landscape,Vector3.zero);RenderWoodenBridge(b,root);
   // Rail collision keeps walkers inside the deck without blocking its entrances.
   Vector3 axis=DeckAxis(b),side=Vector3.Cross(Vector3.up,axis),mid=(b.start+b.end)*.5f;
   foreach(int sign in new[]{-1,1}){
    var p=mid+side*(sign*.91f);p.y=BridgeDeck(b,b.Length*.5f)+.25f;
    blockers.Add(new Bounds(p,b.rotation%2==0?new Vector3(.12f,.8f,b.Length-.1f):new Vector3(b.Length-.1f,.8f,.12f)));
   }
  }
  void RestoreWoodenBridge(PlacedCraft obj){
   var b=new WoodenBridge{start=obj.position,end=obj.bridgeEnd,rotation=((obj.rotation%4)+4)%4,pier=obj.id==PierId};
   Vector3 d=b.end-b.start,axis=DeckAxis(b);
   if(b.pier&&Mathf.Abs(b.Length-PierLength)>.05f)return;
   if(b.Length<3||b.Length>15||Vector3.Dot(d,axis)<=0||Mathf.Abs(Vector3.Dot(d,Vector3.Cross(Vector3.up,axis)))>.05f)return;
   PlaceWoodenBridge(b);
  }
 }
}
