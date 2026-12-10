using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  static bool VillageDecor(int id)=>CreativeItem(id)||CottageItem(id)||id>=60&&id<=64||id==PirateFlagId||id==FakeChestId||id==RequestBoardId;
  readonly string[] decorNames={"Banco de praça","Poste de luz","Fonte de pedra","Placa de madeira","Vaso de flores"};
  readonly string[] decorIcons={"decor_bench","decor_lamp","decor_fountain","decor_sign","decor_pot"};
  readonly List<Light> villageLamps=new List<Light>();
  sealed class VillageFountainFx {
   public Transform root,fx;
   public LineRenderer[] jets,ripples,falls;
   public ParticleSystem spray;
   public float phase;public bool lotus;
  }
  readonly List<VillageFountainFx> villageFountains=new List<VillageFountainFx>();
  // Reused sequentially for every active fountain. SetPositions copies the buffer.
  readonly Vector3[] jetPoints=new Vector3[19],fallPoints=new Vector3[16],ringPoints=new Vector3[32];
  readonly Vector2[] rippleCircle=new Vector2[32];
  float nextFountainUpdate,nextLampUpdate;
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
  void CreateVillageFountain(Transform root,bool lotus=false){
   var fx=Pivot("Animated fountain water",root,Vector3.zero);
   var f=new VillageFountainFx{root=root,fx=fx,lotus=lotus,jets=new LineRenderer[lotus?2:4],ripples=new LineRenderer[lotus?2:4],falls=new LineRenderer[lotus?0:8],phase=Mathf.Repeat(root.position.x*.53f+root.position.z*.37f,6.28f)};
   for(int i=0;i<f.jets.Length;i++){
    f.jets[i]=FountainLine(fx,"Flowing water jet",19,i==0?.055f:.035f,false);
    f.jets[i].startColor=new Color(.75f,.95f,1,.88f);f.jets[i].endColor=new Color(.54f,.84f,.94f,.55f);
    f.jets[i].endWidth=.018f;
   }
   for(int i=0;i<rippleCircle.Length;i++){float angle=i*Mathf.PI*2/rippleCircle.Length;rippleCircle[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));}
   for(int i=0;i<f.ripples.Length;i++)f.ripples[i]=FountainLine(fx,"Basin ripple",32,.016f,true);
   for(int i=0;i<f.falls.Length;i++){
    bool highlight=i%2==1;
    var line=FountainLine(fx,highlight?"Cascade highlight":"Overflow curtain",16,highlight?.024f:.22f,false);
    line.startColor=highlight?new Color(.85f,.99f,1,.6f):new Color(.27f,.83f,.91f,.66f);
    line.endColor=highlight?new Color(.82f,.98f,1,.20f):new Color(.50f,.90f,.95f,.45f);
    line.endWidth=highlight?.013f:.16f;
    f.falls[i]=line;
   }
   var spray=Pivot("Fountain droplets",fx,new Vector3(0,lotus?1.19f:1.82f,0));spray.localRotation=Quaternion.Euler(-90,0,0);
   var ps=spray.gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.loop=true;main.playOnAwake=false;main.duration=2f;main.startLifetime=new ParticleSystem.MinMaxCurve(.48f,.72f);
   main.startSpeed=new ParticleSystem.MinMaxCurve(.75f,1.3f);main.startSize=new ParticleSystem.MinMaxCurve(.022f,.048f);
   main.startColor=new Color(.78f,.96f,1,.8f);main.gravityModifier=.85f;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.maxParticles=64;
   var emission=ps.emission;emission.rateOverTime=lotus?8f:28f;
   var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=24f;shape.radius=.035f;
   var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.sharedMaterial=VillageWaterFxMaterial();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
   var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.6f),new Keyframe(.25f,1),new Keyframe(1,0)));
   f.spray=ps;villageFountains.Add(f);
   AnimateVillageFountain(f,Time.time);fx.gameObject.SetActive(false);
  }
  void AnimateVillageFountain(VillageFountainFx f,float time){
   float t=time+f.phase;
   for(int j=0;j<f.jets.Length;j++){
    float a=j*Mathf.PI*.5f+.35f;
    for(int i=0;i<19;i++){
     float u=i/18f;
     float rise=.52f*4*u*(1-u);
     float wobble=.012f*Mathf.Sin(u*20-t*8+j)*Mathf.Sin(Mathf.PI*u);
     float r=.49f*u+wobble;
     jetPoints[i]=new Vector3(Mathf.Cos(a)*r,Mathf.Lerp(f.lotus?1.19f:1.82f,f.lotus?.83f:1.53f,u)+rise*(f.lotus?.44f:1),Mathf.Sin(a)*r);
    }
    f.jets[j].SetPositions(jetPoints);
    f.jets[j].startWidth=.064f*(1+.10f*Mathf.Sin(t*6+j));
    f.jets[j].endWidth=.038f;
   }
   for(int j=0;j<f.falls.Length;j++){
    bool highlight=j%2==1;
    float a=(j/2)*Mathf.PI*.5f+.35f;
    var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var side=new Vector3(-radial.z,0,radial.x);
    var line=f.falls[j];
    for(int i=0;i<16;i++){
     float u=i/15f;
     // Overflow rolls out over the lip and accelerates into the lower basin.
     float r=.685f+.105f*Mathf.Sin(u*Mathf.PI*.5f);
     float y=Mathf.Lerp(1.557f,.726f,Mathf.Pow(u,1.30f));
     float wobble=.008f*Mathf.Sin(u*23-t*9+j)*Mathf.Sin(u*Mathf.PI);
     fallPoints[i]=radial*(r+wobble)+Vector3.up*y+side*(highlight?.035f+wobble:0);
    }
    line.SetPositions(fallPoints);
    line.startWidth=highlight?.024f:.23f;
    line.endWidth=highlight?.014f:.16f;
   }
   for(int j=0;j<f.ripples.Length;j++){
    bool upper=j<2;
    float u=Mathf.Repeat(t*.72f+(j%2)*.5f,1f),radius=upper?Mathf.Lerp(.15f,.60f,u):Mathf.Lerp(.34f,.85f,u);
    var c=new Color(.78f,.95f,1,.55f*Mathf.Sin(u*Mathf.PI));f.ripples[j].startColor=c;f.ripples[j].endColor=c;
    for(int i=0;i<ringPoints.Length;i++){var xy=rippleCircle[i]*radius;ringPoints[i]=new Vector3(xy.x,f.lotus?.827f:upper?1.535f:.725f,xy.y);}
    f.ripples[j].SetPositions(ringPoints);
   }
  }
  void UpdateVillageFountains(){
   if(player==null||Time.unscaledTime<nextFountainUpdate)return;
   nextFountainUpdate=Time.unscaledTime+(cinematicActive?0:titleQuality<=1?1f/24:1f/40);
   Vector3 p=cinematicActive?VillageFocus:buildOpen?buildFocus:player.position;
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
   Vector2 h=CreativeItem(id)?creativeHalf[id-CreativeFirst]:CottageItem(id)?CottageHalf[id-CottageFirst]:id==RequestBoardId?new Vector2(.96f,.38f):id==PirateFlagId?new Vector2(.55f,.40f):id==FakeChestId?new Vector2(.72f,.52f):id==60?new Vector2(.95f,.48f):id==62?new Vector2(1.05f,1.05f):new Vector2(.5f,.5f);
   return rotation%2==0?h:new Vector2(h.y,h.x);
  }
  bool VillageDecorValid(int id,Vector3 p,int rotation){
   var h=DecorHalf(id,rotation);
   for(float x=-h.x;x<=h.x+.01f;x+=h.x)for(float z=-h.y;z<=h.y+.01f;z+=h.y){
    Vector3 q=p+new Vector3(x,0,z);
    if(Bank(q.x,q.z)<3.3f||!Walkable(q)||NpcNearPoint(q,.65f)||GatherDistance(q,player.position)<.65f||farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(q.x),Mathf.RoundToInt(q.z)))||Mathf.Abs(Ground(q.x,q.z)-p.y)>.30f)return false;
    if(gatherDrops.AnyWithin(q,.48f))return false;
   }
   return true;
  }
  void PlaceVillageDecor(int id,Vector3 p,int rotation,string sign=null){
   p.y=Ground(p.x,p.z);var craft=new PlacedCraft{id=id,position=p,rotation=rotation,sign=sign};placedCrafts.Add(craft);
   var t=Pivot(StackName(id),landscape,p);t.localRotation=Quaternion.Euler(0,90*rotation,0);
   RenderVillageDecor(id,t);IndexVillageStop(id,t);
   var h=DecorHalf(id,rotation);
   if(id==CreativeFirst+6||id==CreativeFirst||id==CreativeFirst+19||id==CreativeFirst+20){
    float span=id==CreativeFirst+6?.93f:id==CreativeFirst?1:1.24f;
    int rows=id==CreativeFirst+19||id==CreativeFirst+20?2:1;
    for(int row=0;row<rows;row++)foreach(float side in new[]{-span,span}){
     var post=t.TransformPoint(new Vector3(side,.55f,rows==1?0:row==0?-.68f:.68f));
     blockers.Add(new Bounds(post,new Vector3(.24f,1.1f,.24f)));
    }
   }else if(id!=CreativeFirst+22&&!CottageWalkable(id))blockers.Add(new Bounds(p+Vector3.up*.4f,new Vector3(h.x*1.75f,.8f,h.y*1.75f)));
   if(id==CreativeFirst+25)MountSign(craft,t);
   if(id>=CreativeFirst&&id<CreativeFirst+4)CreateVillageLamp(t,id==CreativeFirst?1.48f:id==CreativeFirst+1?.85f:id==CreativeFirst+2?1.35f:.4f);
   if(id==62||id==CreativeFirst+23)CreateVillageFountain(t,id==CreativeFirst+23);
   if(id==61||CottageItem(id)&&CottageKeys[id-CottageFirst]=="cottage_globe_lamp")CreateVillageLamp(t);
  }
  readonly Dictionary<Material,Material> villageLampGlass=new Dictionary<Material,Material>();
  readonly List<Light> selectedVillageLamps=new List<Light>(8);
  readonly List<float> selectedVillageLampDistances=new List<float>(8);
  readonly List<Light> previouslyLitLamps=new List<Light>(8);
  float lastLampNight=-1f;
  static readonly Color VillageLampColor=new Color(1f,.81f,.52f);
  float VillageLampNight {
   get {
    float hour=EventHour;
    return hour<12?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(5f,6.25f,hour)):Mathf.SmoothStep(0,1,Mathf.InverseLerp(17.75f,19f,hour));
   }
  }
  void CreateVillageLamp(Transform root,float height=1.70f){
   var bulb=Pivot("Warm village lamp",root,new Vector3(0,height,0));
   var light=bulb.gameObject.AddComponent<Light>();
   light.type=LightType.Point;light.range=7.5f;light.color=VillageLampColor;
   light.intensity=0;light.shadows=LightShadows.None;light.renderMode=LightRenderMode.ForcePixel;
   light.enabled=false;villageLamps.Add(light);
   // Clone only the lantern glass, not the shared ceramic/metal materials on other props.
   foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true)){
    var materials=renderer.sharedMaterials;bool changed=false;
    for(int i=0;i<materials.Length;i++){
     var source=materials[i];if(source==null||!source.HasProperty("_BaseColor")||!source.HasProperty("_EmissionColor"))continue;
     var c=source.GetColor("_BaseColor");
     if(!LampGlassColor(c,C("f5dfad"))&&!LampGlassColor(c,C("efe5d2"))&&!LampGlassColor(c,C("f5cf83"))&&!LampGlassColor(c,C("efcb80")))continue;
     if(!villageLampGlass.TryGetValue(source,out var glass)||glass==null){
      glass=new Material(source);glass.name="Night lantern glass";glass.EnableKeyword("_EMISSION");
      glass.SetColor("_EmissionColor",VillageLampColor*(VillageLampNight*1.65f));
      villageLampGlass[source]=glass;owned.Add(glass);
     }
     materials[i]=glass;changed=true;
    }
    if(changed)renderer.sharedMaterials=materials;
   }
  }
  static bool LampGlassColor(Color a,Color b){
   return Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)<.075f;
  }
  void UpdateVillageDecorLights(){
   UpdateVillageFountains();
   UpdateVillageLampLighting();
  }
  void UpdateVillageLampLighting(){
   if(player==null||Time.unscaledTime<nextLampUpdate)return;
   nextLampUpdate=Time.unscaledTime+(cinematicActive?.05f:.12f);
   float night=VillageLampNight;
   UpdateVillageAtmosphere(night);
   if(night!=lastLampNight){
    foreach(var pane in villageWindowGlass)pane.SetColor("_EmissionColor",VillageLampColor*(night*2.4f));
    foreach(var glass in villageLampGlass.Values)if(glass!=null)glass.SetColor("_EmissionColor",VillageLampColor*(night*1.65f));
    lastLampNight=night;
   }
   if(night<=.001f){
    foreach(var lamp in previouslyLitLamps)if(lamp!=null)lamp.enabled=false;
    previouslyLitLamps.Clear();return;
   }
   Vector3 focus=buildOpen?buildFocus:player.position;
   if(cinematicActive&&cam!=null){
    var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
    float distance;
    var groundPlane=new Plane(Vector3.up,new Vector3(0,player.position.y,0));
    focus=groundPlane.Raycast(ray,out distance)&&distance<100?ray.GetPoint(distance):cam.transform.position+cam.transform.forward*8f;
   }
   int budget=cinematicActive?8:titleQuality==0?2:titleQuality==1?3:titleQuality==2?4:6;
   float radius=cinematicActive?40f:20f;
   selectedVillageLamps.Clear();selectedVillageLampDistances.Clear();
   for(int i=villageLamps.Count-1;i>=0;i--){
    var lamp=villageLamps[i];if(lamp==null){villageLamps.RemoveAt(i);continue;}
    if(!lamp.gameObject.activeInHierarchy)continue;
    var delta=lamp.transform.position-focus;delta.y=0;
    float d=delta.sqrMagnitude;
    if(d>radius*radius)continue;
    int index=0;while(index<selectedVillageLampDistances.Count&&selectedVillageLampDistances[index]<=d)index++;
    if(index>=budget)continue;
    selectedVillageLamps.Insert(index,lamp);selectedVillageLampDistances.Insert(index,d);
    if(selectedVillageLamps.Count>budget){selectedVillageLamps.RemoveAt(budget);selectedVillageLampDistances.RemoveAt(budget);}
   }
   foreach(var lamp in previouslyLitLamps)if(lamp!=null&&!selectedVillageLamps.Contains(lamp))lamp.enabled=false;
   previouslyLitLamps.Clear();
   foreach(var lamp in selectedVillageLamps){
    lamp.intensity=night*5f;
    if(!lamp.enabled)lamp.enabled=true;
    previouslyLitLamps.Add(lamp);
   }
  }
  void RenderVillageDecor(int id,Transform t){
    if(CreativeItem(id)){
     string key=creativeKeys[id-CreativeFirst];
     if(!LoadHouseMesh(t,key,"CreativeArt/"))return;
     if(key=="ch_hammock"||key=="ch_produce_stall"||key=="ch_coffee_kiosk"||key=="ch_showcase"||key=="ch_community_board"){
      var close=t.GetChild(t.childCount-1).GetComponent<Renderer>();
      if(LoadHouseMesh(t,key+"_lod","CreativeArt/")){
       var far=t.GetChild(t.childCount-1).GetComponent<Renderer>();var group=t.gameObject.AddComponent<LODGroup>();
       group.SetLODs(new[]{new LOD(.12f,new[]{close}),new LOD(.008f,new[]{far})});group.RecalculateBounds();
      }
     }
     return;
    }
    if(CottageItem(id)){RenderCottage(id,t);return;}
   if(id==RequestBoardId){RenderRequestBoard(t);return;}
   var prefab=Resources.Load<GameObject>("VillageArt/"+(id==PirateFlagId?"pirate_flag":id==FakeChestId?"fake_chest":id==62?"decor_fountain_v2":decorIcons[id-60]));
   if(prefab!=null){
    var obj=Instantiate(prefab,t,false);obj.transform.localPosition=Vector3.zero;
    bool referenceDecor=id==60||id==61||id==63||id==64;
    // Preserve the imported FBX axis conversion; the parent supplies placement yaw.
    // All village models, including the fountain, must sit on the terrain.
    {
     float bottom=float.PositiveInfinity;
     foreach(var mf in obj.GetComponentsInChildren<MeshFilter>(true)){
      if(mf.sharedMesh==null)continue;
      var b=mf.sharedMesh.bounds;var matrix=t.worldToLocalMatrix*mf.transform.localToWorldMatrix;
      for(int x=0;x<2;x++)for(int y=0;y<2;y++)for(int z=0;z<2;z++)bottom=Mathf.Min(bottom,matrix.MultiplyPoint3x4(new Vector3(x==0?b.min.x:b.max.x,y==0?b.min.y:b.max.y,z==0?b.min.z:b.max.z)).y);
     }
     if(!float.IsInfinity(bottom)&&!float.IsNaN(bottom))obj.transform.localPosition=Vector3.up*(-bottom);
    }
    foreach(var col in obj.GetComponentsInChildren<Collider>())col.enabled=false;
    foreach(var rr in obj.GetComponentsInChildren<MeshRenderer>()){var ms=rr.sharedMaterials;for(int j=0;j<ms.Length;j++){string n=ms[j]!=null?ms[j].name:"";if(id==62){
      bool water=n.StartsWith("C4daebd")||n.StartsWith("C73cfda");
      ms[j]=CottageMaterial((n.Length>=7?n.Substring(0,7):"Cc9c0ad")+(water?"_ceramic":"_stone"));
     }else ms[j]=referenceDecor?CottageMaterial(n):AvatarMaterial(n.Length>=7&&n[0]=='C'?n.Substring(1,6):"ab8c67");}rr.sharedMaterials=ms;}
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
    // Emergency fallback only; normal builds require the Blender FBX.
    Cylinder(new Vector3(0,.085f,0),new Vector3(1.08f,.085f,1.08f),"c9c0ad");
    Cylinder(new Vector3(0,.28f,0),new Vector3(.42f,.19f,.42f),"e5dcc9");
    Cylinder(new Vector3(0,.59f,0),new Vector3(1.96f,.17f,1.96f),"c9c0ad");
    Cylinder(new Vector3(0,.71f,0),new Vector3(1.71f,.01f,1.71f),"4daebd");
    Cylinder(new Vector3(0,1.02f,0),new Vector3(.40f,.30f,.40f),"e5dcc9");
    Cylinder(new Vector3(0,1.42f,0),new Vector3(1.41f,.135f,1.41f),"c9c0ad");
    Cylinder(new Vector3(0,1.52f,0),new Vector3(1.23f,.01f,1.23f),"4daebd");
    Cylinder(new Vector3(0,1.675f,0),new Vector3(.18f,.145f,.18f),"827c70");
   }else if(id==63){Box(new Vector3(0,.50f,0),new Vector3(.12f,1f,.12f),"79533b");Box(new Vector3(0,.91f,0),new Vector3(.82f,.35f,.12f),"bc8957");}
   else{Cylinder(new Vector3(0,.20f,0),new Vector3(.65f,.20f,.65f),"b97851");for(int j=-1;j<=1;j++){Cylinder(new Vector3(j*.15f,.46f,0),new Vector3(.045f,.16f,.045f),"66934a");GatherPrimitive(PrimitiveType.Sphere,t,new Vector3(j*.15f,.64f,0),Vector3.one*.18f,Quaternion.identity,j==0?"edc96c":"e2959a");}}
  }
  void InitVillageDecorIcons(){
   ItemArt("decor_bench",p=>{p.Box(19,49,8,36,"59645e");p.Box(74,49,8,36,"59645e");p.Box(13,48,74,12,"bc8957");p.Box(13,26,74,18,"bc8957");});
   ItemArt("decor_lamp",p=>{p.Box(46,36,8,49,"4b5854");p.Box(29,17,42,25,"f5cf83");p.Poly("4b5854",23,17,50,5,77,17);p.Box(33,83,34,8,"66746e");});
   ItemArt("decor_fountain",p=>{p.Ell(50,88,24,7,"c9c0ad");p.Box(43,62,14,25,"e5dcc9");p.Ell(50,65,43,14,"c9c0ad");p.Ell(50,56,43,10,"f1e9d8");p.Ell(50,55,37,7,"4daebd");p.Box(44,33,12,23,"e5dcc9");p.Ell(50,34,31,10,"c9c0ad");p.Ell(50,27,31,8,"f1e9d8");p.Ell(50,26,26,5,"4daebd");p.Box(48,13,4,12,"827c70");p.Line(24,30,20,55,5,"73cfda");p.Line(76,30,80,55,5,"73cfda");p.Line(50,13,36,24,4,"73cfda");p.Line(50,13,64,24,4,"73cfda");});
   ItemArt("decor_sign",p=>{p.Box(45,22,10,65,"79533b");p.Box(12,19,76,33,"bc8957");p.Poly("79533b",31,30,61,30,61,24,76,36,61,47,61,40,31,40);});
   ItemArt("decor_pot",p=>{p.Poly("b97851",23,54,77,54,66,88,34,88);for(int i=-1;i<=1;i++){p.Line(50,60,50+i*17,25,4,"66934a");p.Ell(50+i*17,26,10,10,i==0?"edc96c":"e2959a");}});
  }
 }
}
