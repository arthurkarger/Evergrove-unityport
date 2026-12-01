using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  static bool VillageDecor(int id)=>id>=60&&id<=64||id==PirateFlagId||id==FakeChestId||id==RequestBoardId;
  readonly string[] decorNames={"Banco de praça","Poste de luz","Fonte de pedra","Placa de madeira","Vaso de flores"};
  readonly string[] decorIcons={"decor_bench","decor_lamp","decor_fountain","decor_sign","decor_pot"};
  readonly List<Light> villageLamps=new List<Light>();
  sealed class VillageFountainFx {
   public Transform root,fx;
   public LineRenderer[] jets,ripples;
   public ParticleSystem spray;
   public float phase;
  }
  readonly List<VillageFountainFx> villageFountains=new List<VillageFountainFx>();
  Material villageWaterFxMaterial;
  Material VillageWaterFxMaterial(){
   if(villageWaterFxMaterial!=null)return villageWaterFxMaterial;
   var shader=Shader.Find("Sprites/Default");
   if(shader==null)shader=Resources.Load<Material>("LandscapeMote").shader;
   villageWaterFxMaterial=new Material(shader);owned.Add(villageWaterFxMaterial);return villageWaterFxMaterial;
  }
  LineRenderer FountainLine(Transform root,string name,int count,float width,bool loop){
   var t=Pivot(name,root,Vector3.zero);var line=t.gameObject.AddComponent<LineRenderer>();
   line.useWorldSpace=false;line.loop=loop;line.positionCount=count;line.numCornerVertices=2;line.numCapVertices=2;
   line.sharedMaterial=VillageWaterFxMaterial();line.startWidth=width;line.endWidth=width;
   line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
   return line;
  }
  void CreateVillageFountain(Transform root){
   var fx=Pivot("Animated fountain water",root,Vector3.zero);
   var f=new VillageFountainFx{root=root,fx=fx,jets=new LineRenderer[5],ripples=new LineRenderer[2],phase=Mathf.Repeat(root.position.x*.53f+root.position.z*.37f,6.28f)};
   for(int i=0;i<f.jets.Length;i++){
    f.jets[i]=FountainLine(fx,"Flowing water jet",19,i==0?.055f:.035f,false);
    f.jets[i].startColor=new Color(.75f,.95f,1,.88f);f.jets[i].endColor=new Color(.54f,.84f,.94f,.55f);
    f.jets[i].endWidth=.018f;
   }
   for(int i=0;i<f.ripples.Length;i++)f.ripples[i]=FountainLine(fx,"Basin ripple",32,.016f,true);
   var spray=Pivot("Fountain droplets",fx,new Vector3(0,1.23f,0));spray.localRotation=Quaternion.Euler(-90,0,0);
   var ps=spray.gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.loop=true;main.playOnAwake=false;main.duration=2f;main.startLifetime=new ParticleSystem.MinMaxCurve(.48f,.72f);
   main.startSpeed=new ParticleSystem.MinMaxCurve(1.05f,1.85f);main.startSize=new ParticleSystem.MinMaxCurve(.022f,.048f);
   main.startColor=new Color(.78f,.96f,1,.8f);main.gravityModifier=.85f;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.maxParticles=64;
   var emission=ps.emission;emission.rateOverTime=42f;
   var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=24f;shape.radius=.035f;
   var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.sharedMaterial=VillageWaterFxMaterial();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
   var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.6f),new Keyframe(.25f,1),new Keyframe(1,0)));
   f.spray=ps;villageFountains.Add(f);
   AnimateVillageFountain(f,Time.time);fx.gameObject.SetActive(false);
  }
  void AnimateVillageFountain(VillageFountainFx f,float time){
   float t=time+f.phase;
   for(int j=0;j<f.jets.Length;j++){
    float a=(j-1)*Mathf.PI*.5f+.35f;
    float radius=j==0?.22f:.69f,landY=j==0?.935f:.275f;
    for(int i=0;i<19;i++){
     float u=i/18f;
     float rise=(j==0?.65f:.54f)*4*u*(1-u);
     float wobble=.024f*Mathf.Sin(u*20-t*8+j)*Mathf.Sin(Mathf.PI*u);
     float r=radius*u+wobble;
     f.jets[j].SetPosition(i,new Vector3(Mathf.Cos(a)*r,Mathf.Lerp(1.23f,landY,u)+rise,Mathf.Sin(a)*r));
    }
    float width=(j==0?.055f:.035f)*(1+.14f*Mathf.Sin(t*6+j));
    f.jets[j].startWidth=width;
   }
   for(int j=0;j<f.ripples.Length;j++){
    float u=Mathf.Repeat(t*.72f+j*.5f,1f),radius=Mathf.Lerp(.42f,.79f,u);
    var c=new Color(.78f,.95f,1,.55f*Mathf.Sin(u*Mathf.PI));f.ripples[j].startColor=c;f.ripples[j].endColor=c;
    for(int i=0;i<32;i++){float a=i*Mathf.PI*2/32;f.ripples[j].SetPosition(i,new Vector3(Mathf.Cos(a)*radius,.36f,Mathf.Sin(a)*radius));}
   }
  }
  void UpdateVillageFountains(){
   if(player==null)return;
   Vector3 p=buildOpen?buildFocus:player.position;
   for(int i=villageFountains.Count-1;i>=0;i--){
    var f=villageFountains[i];if(f.root==null){villageFountains.RemoveAt(i);continue;}
    bool active=(f.root.position-p).sqrMagnitude<256f;
    if(f.fx.gameObject.activeSelf!=active){
     f.fx.gameObject.SetActive(active);
     if(active)f.spray.Play();else f.spray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
    }
    if(active)AnimateVillageFountain(f,Time.time);
   }
  }

  static Vector2 DecorHalf(int id,int rotation){
   Vector2 h=id==RequestBoardId?new Vector2(.96f,.38f):id==PirateFlagId?new Vector2(.55f,.40f):id==FakeChestId?new Vector2(.72f,.52f):id==60?new Vector2(.95f,.48f):id==62?new Vector2(1.05f,1.05f):new Vector2(.5f,.5f);
   return rotation%2==0?h:new Vector2(h.y,h.x);
  }
  bool VillageDecorValid(int id,Vector3 p,int rotation){
   var h=DecorHalf(id,rotation);
   for(float x=-h.x;x<=h.x+.01f;x+=h.x)for(float z=-h.y;z<=h.y+.01f;z+=h.y){
    Vector3 q=p+new Vector3(x,0,z);
    if(Bank(q.x,q.z)<3.3f||!Walkable(q)||NpcNearPoint(q,.65f)||GatherDistance(q,player.position)<.65f||farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(q.x),Mathf.RoundToInt(q.z)))||Mathf.Abs(Ground(q.x,q.z)-p.y)>.30f)return false;
    foreach(var drop in gatherDrops)if(drop.root!=null&&GatherDistance(q,drop.point)<.48f)return false;
   }
   return true;
  }
  void PlaceVillageDecor(int id,Vector3 p,int rotation){
   p.y=Ground(p.x,p.z);placedCrafts.Add(new PlacedCraft{id=id,position=p,rotation=rotation});
   var t=Pivot(StackName(id),landscape,p);t.localRotation=Quaternion.Euler(0,90*rotation,0);
   RenderVillageDecor(id,t);
   var h=DecorHalf(id,rotation);blockers.Add(new Bounds(p+Vector3.up*.4f,new Vector3(h.x*1.75f,.8f,h.y*1.75f)));
   if(id==62)CreateVillageFountain(t);
   if(id==61){
    var bulb=Pivot("Warm village lamp",t,new Vector3(0,1.68f,0));
    var light=bulb.gameObject.AddComponent<Light>();light.type=LightType.Point;light.range=5.5f;light.color=new Color(1,.76f,.38f);light.intensity=2.2f;light.shadows=LightShadows.None;light.enabled=false;villageLamps.Add(light);
   }
  }
  void UpdateVillageDecorLights(){
   UpdateVillageFountains();
   if(player==null)return;
   // Only the four closest lamps cast real light, preventing large decorated villages from overloading the renderer.
   for(int i=0;i<villageLamps.Count;i++){
    var l=villageLamps[i];if(l==null)continue;
    float d=(l.transform.position-player.position).sqrMagnitude;
    bool active=EventNight&&d<225f;
    if(active){int nearer=0;for(int j=0;j<villageLamps.Count;j++)if(i!=j&&villageLamps[j]!=null){float q=(villageLamps[j].transform.position-player.position).sqrMagnitude;if(q<d||q==d&&j<i)nearer++;if(nearer>=4){active=false;break;}}}
    l.enabled=active;
   }
  }
  void RenderVillageDecor(int id,Transform t){
   if(id==RequestBoardId){RenderRequestBoard(t);return;}
   var prefab=Resources.Load<GameObject>("VillageArt/"+(id==PirateFlagId?"pirate_flag":id==FakeChestId?"fake_chest":decorIcons[id-60]));
   if(prefab!=null){
    var obj=Instantiate(prefab,t,false);obj.transform.localPosition=Vector3.zero;obj.transform.localRotation=Quaternion.identity;
    foreach(var col in obj.GetComponentsInChildren<Collider>())col.enabled=false;
    foreach(var rr in obj.GetComponentsInChildren<MeshRenderer>()){var ms=rr.sharedMaterials;for(int j=0;j<ms.Length;j++){string n=ms[j]!=null?ms[j].name:"";ms[j]=AvatarMaterial(n.Length>=7&&n[0]=='C'?n.Substring(1,6):"ab8c67");}rr.sharedMaterials=ms;}
    return;
   }
   if(id==PirateFlagId||id==FakeChestId){Debug.LogError("Missing Blender pirate decoration "+id);return;}
   void Box(Vector3 p,Vector3 s,string c)=>GatherPrimitive(PrimitiveType.Cube,t,p,s,Quaternion.identity,c);
   void Cylinder(Vector3 p,Vector3 s,string c)=>GatherPrimitive(PrimitiveType.Cylinder,t,p,s,Quaternion.identity,c);
   if(id==60){
    for(int x=-1;x<=1;x+=2){Box(new Vector3(x*.66f,.26f,0),new Vector3(.13f,.52f,.52f),"59645e");Box(new Vector3(x*.66f,.66f,-.25f),new Vector3(.11f,.85f,.11f),"59645e");}
    for(int j=0;j<3;j++){Box(new Vector3(0,.51f,(j-1)*.17f),new Vector3(1.76f,.09f,.15f),"bc8957");Box(new Vector3(0,.75f+j*.16f,-.25f),new Vector3(1.76f,.12f,.09f),"bc8957");}
   }else if(id==61){
    Cylinder(new Vector3(0,.12f,0),new Vector3(.43f,.12f,.43f),"66746e");Cylinder(new Vector3(0,.83f,0),new Vector3(.12f,.73f,.12f),"4b5854");Box(new Vector3(0,1.67f,0),new Vector3(.32f,.38f,.32f),"f5cf83");Box(new Vector3(0,1.9f,0),new Vector3(.45f,.10f,.45f),"4b5854");
   }else if(id==62){
    Cylinder(new Vector3(0,.12f,0),new Vector3(1.9f,.12f,1.9f),"929d99");Cylinder(new Vector3(0,.26f,0),new Vector3(1.74f,.09f,1.74f),"72b9c2");Cylinder(new Vector3(0,.56f,0),new Vector3(.33f,.35f,.33f),"b8c4bf");Cylinder(new Vector3(0,.9f,0),new Vector3(.80f,.08f,.80f),"929d99");
   }else if(id==63){Box(new Vector3(0,.50f,0),new Vector3(.12f,1f,.12f),"79533b");Box(new Vector3(0,.91f,0),new Vector3(.82f,.35f,.12f),"bc8957");}
   else{Cylinder(new Vector3(0,.20f,0),new Vector3(.65f,.20f,.65f),"b97851");for(int j=-1;j<=1;j++){Cylinder(new Vector3(j*.15f,.46f,0),new Vector3(.045f,.16f,.045f),"66934a");GatherPrimitive(PrimitiveType.Sphere,t,new Vector3(j*.15f,.64f,0),Vector3.one*.18f,Quaternion.identity,j==0?"edc96c":"e2959a");}}
  }
  void InitVillageDecorIcons(){
   ItemArt("decor_bench",p=>{p.Box(19,49,8,36,"59645e");p.Box(74,49,8,36,"59645e");p.Box(13,48,74,12,"bc8957");p.Box(13,26,74,18,"bc8957");});
   ItemArt("decor_lamp",p=>{p.Box(46,36,8,49,"4b5854");p.Box(29,17,42,25,"f5cf83");p.Poly("4b5854",23,17,50,5,77,17);p.Box(33,83,34,8,"66746e");});
   ItemArt("decor_fountain",p=>{p.Ell(50,76,42,15,"929d99");p.Ell(50,70,34,10,"72b9c2");p.Box(45,28,10,42,"b8c4bf");p.Ell(50,30,24,9,"929d99");p.Ell(50,24,19,5,"72b9c2");});
   ItemArt("decor_sign",p=>{p.Box(45,22,10,65,"79533b");p.Box(12,19,76,33,"bc8957");p.Poly("79533b",31,30,61,30,61,24,76,36,61,47,61,40,31,40);});
   ItemArt("decor_pot",p=>{p.Poly("b97851",23,54,77,54,66,88,34,88);for(int i=-1;i<=1;i++){p.Line(50,60,50+i*17,25,4,"66934a");p.Ell(50+i*17,26,10,10,i==0?"edc96c":"e2959a");}});
  }
 }
}
