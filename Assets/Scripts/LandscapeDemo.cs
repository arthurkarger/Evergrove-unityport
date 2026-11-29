using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed class LandscapeDemo : MonoBehaviour {
  const int N=192;const float Extent=49f;const float WaterY=.10f;
  readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
  readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
  readonly List<Vector2> occupied=new List<Vector2>();
  Camera cam;Transform landscape,player,avatar,leftLeg,rightLeg,leftArm,rightArm;
  readonly List<Bounds> blockers=new List<Bounds>();
  Vector3 focus;float gait, fps;int moveFinger=-1,runFinger=-1;Vector2 stick;bool running;
  Texture2D disc;GUIStyle uiLabel,uiRun;
  const float PlayerRadius=.32f, WalkSpeed=3.2f, RunSpeed=5.3f;
  static Color C(string s){ColorUtility.TryParseHtmlString("#"+s,out var c);return c;}
  Material Copy(string asset){var original=Resources.Load<Material>(asset);if(original==null)throw new InvalidOperationException("Missing "+asset);var m=new Material(original);owned.Add(m);return m;}
  static float Smooth(float a,float b,float x){return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));}
  static float Coast(float x,float z){float a=Mathf.Atan2(z/34,x/43);float r=Mathf.Sqrt(x*x/(43*43)+z*z/(34*34));return (1-r)*34+1.15f*Mathf.Sin(3*a+.8f)+.6f*Mathf.Cos(7*a);}
  static float RiverX(float z)=>11+3.4f*Mathf.Sin((z+8)*.14f);
  static float Inland(float x,float z){float lake=(Mathf.Sqrt(Mathf.Pow((x-11)/6.8f,2)+Mathf.Pow((z-5)/6.2f,2))-1)*6;float rz=Mathf.Min(z,5);float river=Mathf.Sqrt(Mathf.Pow(x-RiverX(rz),2)+Mathf.Pow(Mathf.Max(0,z-5),2))-(1.55f+.25f*Mathf.Sin(z*.23f));float k=1.4f,h=Mathf.Max(k-Mathf.Abs(lake-river),0)/k;return Mathf.Min(lake,river)-h*h*k*.25f;}
  static float Bank(float x,float z)=>Mathf.Min(Coast(x,z),Inland(x,z));
  static float Hill(float x,float z){float g=Mathf.Exp(-((x+22)*(x+22)+(z-10)*(z-10))/160)*3.1f;float h=Mathf.Exp(-((x-22)*(x-22)+(z-18)*(z-18))/130)*2.5f;return g+h;}
  static float Ground(float x,float z){float d=Bank(x,z);if(d<0)return Mathf.Max(-1.4f,d*.48f);return .10f+Smooth(0,3,d)*(.69f+Hill(x,z)+.22f*Mathf.PerlinNoise(x*.15f+50,z*.15f+50));}
  static bool Path(float x,float z)=>Mathf.Abs(x+3)<.95f&&z>-19&&z<16 || Mathf.Abs(z-2)<.9f&&x>-22&&x<7;
  static Color TerrainColor(float x,float z){float d=Bank(x,z);float noise=Mathf.PerlinNoise(x*.18f+100,z*.18f+100);Color sand=Color.Lerp(C("cdb88a"),C("e1cda1"),noise);Color green=Color.Lerp(C("648b4c"),C("87a75e"),noise);float mix=Smooth(1.1f,2.9f,d);Color c=Color.Lerp(sand,green,mix);if(Path(x,z)&&d>2.9f){c=Color.Lerp(c,C("c9b58d"),.82f);mix=0;}c=c.linear;c.a=mix;return c;}
  void Start(){
   Application.targetFrameRate=60;Screen.sleepTimeout=SleepTimeout.NeverSleep;
   landscape=new GameObject("New Beginning landscape").transform;landscape.SetParent(transform,false);
   Lighting();Terrain();Water();Populate();
   SpawnPlayer();
   cam=new GameObject("Player follow camera").AddComponent<Camera>();cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=4.65f;cam.nearClipPlane=.15f;cam.farClipPlane=120;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C("9dc3c8");cam.gameObject.AddComponent<AudioListener>();
   focus=player.position+Vector3.up*.75f;CameraPose(true);
   Debug.Log("Evergrove 0.1.0: playable scene initialized");
  }
  void Lighting(){RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=C("aab6a3");RenderSettings.ambientEquatorColor=C("839581");RenderSettings.ambientGroundColor=C("596b52");var sun=new GameObject("Soft afternoon sun").AddComponent<Light>();sun.type=LightType.Directional;sun.color=C("fff0d7");sun.intensity=1.05f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.68f;sun.transform.rotation=Quaternion.Euler(48,-32,0);RenderSettings.sun=sun;}
  GameObject MeshObject(string name,Mesh mesh,Material mat){owned.Add(mesh);var o=new GameObject(name);o.transform.SetParent(landscape,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=mat;return o;}
  void Terrain(){var verts=new Vector3[(N+1)*(N+1)];var colors=new Color[verts.Length];var indices=new int[N*N*6];int k=0;
   for(int z=0;z<=N;z++)for(int x=0;x<=N;x++){float a=-Extent+2*Extent*x/N,b=-Extent+2*Extent*z/N;int i=z*(N+1)+x;verts[i]=new Vector3(a,Ground(a,b),b);colors[i]=TerrainColor(a,b);}
   for(int z=0;z<N;z++)for(int x=0;x<N;x++){int i=z*(N+1)+x,j=i+N+1;indices[k++]=i;indices[k++]=j;indices[k++]=i+1;indices[k++]=i+1;indices[k++]=j;indices[k++]=j+1;}
   var mesh=new Mesh{name="Island height field"};mesh.vertices=verts;mesh.colors=colors;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateBounds();var m=Copy("LandscapeTerrain");var grass=Resources.Load<Texture2D>("Original/grass");if(grass!=null)m.SetTexture("_GrassTex",grass);MeshObject("Island terrain",mesh,m);
  }
  void Water(){var mesh=new Mesh{name="Connected water surface"};float s=Extent;mesh.vertices=new[]{new Vector3(-s,WaterY,-s),new Vector3(-s,WaterY,s),new Vector3(s,WaterY,-s),new Vector3(s,WaterY,s)};mesh.triangles=new[]{0,1,2,2,1,3};mesh.RecalculateNormals();mesh.RecalculateBounds();var m=Copy("LandscapeWater");m.SetColor("_Deep",C("32788e"));m.SetColor("_Shallow",C("62a9b3"));var o=MeshObject("Ocean, river and lake",mesh,m);o.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
  Material ModelMaterial(string id,Material original,int index){string raw=original!=null?original.name:"";string[] names={"LeafLight","Leaf","Needles0","Needles1","Needles2","Wood","Roof","Plaster","Glass","Stone","Apple","Support","Neutral"};string key="";foreach(var n in names)if(raw.IndexOf(n,StringComparison.OrdinalIgnoreCase)>=0){key=n;break;}string cache=id+"/"+key+"/"+raw;if(materials.TryGetValue(cache,out var found))return found;
   var mat=Copy("LandscapeLit");Texture texture=null;if(key!="")texture=Resources.Load<Texture2D>("Generated/"+id+"/"+key+"_paint");if(texture==null&&original!=null&&original.HasProperty("_MainTex"))texture=original.GetTexture("_MainTex");
   Color tint=key=="LeafLight"?C("9bbb62"):key=="Leaf"?C("6f994c"):key.StartsWith("Needles")?C("688f59"):key=="Wood"||key=="Support"?C("8e6846"):key=="Roof"?C("648b96"):key=="Plaster"?C("e1c499"):key=="Glass"?C("79a7aa"):key=="Stone"?C("9a9b92"):key=="Apple"?C("ca7650"):C("9ca77a");
   mat.SetColor("_BaseColor",texture!=null?Color.white:tint);if(texture!=null)mat.SetTexture("_BaseMap",texture);mat.SetFloat("_Smoothness",.13f);mat.SetFloat("_Metallic",0);mat.enableInstancing=true;materials[cache]=mat;return mat;
  }
  bool Model(string id,Vector2 p,float height,float angle){var prefab=Resources.Load<GameObject>("Generated/"+id+"/"+id);if(prefab==null){Debug.LogError("Missing model "+id);return false;}
   var anchor=new GameObject(id);anchor.transform.SetParent(landscape,false);var content=new GameObject("Scale normalization").transform;content.SetParent(anchor.transform,false);
   var imported=Instantiate(prefab,content,false);var renderers=imported.GetComponentsInChildren<MeshRenderer>(true);
   if(renderers.Length==0){Destroy(anchor);Debug.LogError("No mesh "+id);return false;}
   Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
   if(float.IsNaN(bounds.size.y)||float.IsInfinity(bounds.size.y)||bounds.size.y<.00001f){Destroy(anchor);Debug.LogError("Invalid model bounds "+id);return false;}
   float factor=height/bounds.size.y;Vector3 bottom=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
   content.localScale=Vector3.one*factor;content.localPosition=-bottom*factor;
   anchor.transform.position=new Vector3(p.x,Ground(p.x,p.y),p.y);anchor.transform.rotation=Quaternion.Euler(0,angle,0);
   foreach(var r in renderers){var old=r.sharedMaterials;var replacement=new Material[old.Length];for(int i=0;i<old.Length;i++)replacement[i]=ModelMaterial(id,old[i],i);r.sharedMaterials=replacement;r.enabled=true;}
   if(id.StartsWith("house_")||id=="bench"){
    Bounds world=renderers[0].bounds;foreach(var rr in renderers)world.Encapsulate(rr.bounds);
    blockers.Add(world);
   }else if(id=="tree"||id=="pine"||id=="fruit_tree"){
    blockers.Add(new Bounds(anchor.transform.position+Vector3.up, new Vector3(.65f,2,.65f)));
   }else if(id=="river_stones"){
    blockers.Add(new Bounds(anchor.transform.position, new Vector3(.55f,.4f,.55f)));
   }
   return true;
  }
  bool Free(Vector2 p,float radius){if(Bank(p.x,p.y)<3||Path(p.x,p.y))return false;foreach(var o in occupied)if(Vector2.Distance(o,p)<radius)return false;return true;}
  void Populate(){var rng=new System.Random(731);void Add(string id,float x,float z,float h){var p=new Vector2(x,z);if(Model(id,p,h,rng.Next(0,360)))occupied.Add(p);}
   Add("house_628693",-9,5,3.7f);Add("house_b76349",-13,-2,3.5f);Add("house_577453",1,8,3.6f);Add("bench",-5,4,.75f);Add("bench",-1,-4,.75f);
   for(int i=0;i<260;i++){float x=(float)(rng.NextDouble()*76-38),z=(float)(rng.NextDouble()*60-30);var p=new Vector2(x,z);if(p.magnitude<7||!Free(p,3.4f))continue;Add(z>12&&x<0?"pine":i%5==0?"fruit_tree":"tree",x,z,2.7f+(float)rng.NextDouble()*.9f);}
   for(int i=0;i<150;i++){float x=(float)(rng.NextDouble()*65-32.5),z=(float)(rng.NextDouble()*49-24.5);var p=new Vector2(x,z);if(!Free(p,1.1f))continue;Model("wildflowers",p,.26f+(float)rng.NextDouble()*.14f,rng.Next(0,360));}
   for(int i=0;i<40;i++){float z=-30+i*1.2f;float x=RiverX(z)+(i%2==0?2.35f:-2.35f);if(Coast(x,z)>2&&Inland(x,z)>.1f)Model("river_stones",new Vector2(x,z),.27f,rng.Next(0,360));}
  }
  Material AvatarMaterial(string color){
   if(materials.TryGetValue("avatar/"+color,out var existing))return existing;
   var m=Copy("LandscapeLit");m.SetColor("_BaseColor",C(color));m.SetFloat("_Smoothness",.18f);materials["avatar/"+color]=m;return m;
  }
  Transform Pivot(string name,Transform parent,Vector3 pos){
   var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;return t;
  }
  // Fit each existing Blender part to a known local size and center, independently of its imported units.
  void Part(string id,Transform parent,Vector3 center,Vector3 size,string color){
   var anchor=Pivot(id,parent,center);var fit=Pivot("Fit",anchor,Vector3.zero);
   var prefab=Resources.Load<GameObject>("Generated/"+id+"/"+id);
   GameObject instance=null;
   if(prefab!=null)instance=Instantiate(prefab,fit,false);
   var rs=instance!=null?instance.GetComponentsInChildren<Renderer>(true):new Renderer[0];
   if(rs.Length>0){
    // Calculate bounds in fit-local coordinates (not world axes).
    Bounds b=new Bounds();bool first=true;
    foreach(var rr in rs){
     var local=rr.localBounds;
     for(int x=0;x<2;x++)for(int y=0;y<2;y++)for(int z=0;z<2;z++){
      var q=new Vector3(x==0?local.min.x:local.max.x,y==0?local.min.y:local.max.y,z==0?local.min.z:local.max.z);
      q=fit.InverseTransformPoint(rr.transform.TransformPoint(q));
      if(first){b=new Bounds(q,Vector3.zero);first=false;}else b.Encapsulate(q);
     }
    }
    if(b.size.x>.00001f&&b.size.y>.00001f&&b.size.z>.00001f&&!float.IsNaN(b.size.sqrMagnitude)&&!float.IsInfinity(b.size.sqrMagnitude)){
     Vector3 scale=new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);
     fit.localScale=scale;fit.localPosition=-Vector3.Scale(b.center,scale);
     foreach(var rr in rs){var ms=rr.sharedMaterials;for(int n=0;n<ms.Length;n++)ms[n]=AvatarMaterial(color);rr.sharedMaterials=ms;rr.enabled=true;}
     foreach(var col in instance.GetComponentsInChildren<Collider>(true))col.enabled=false;
     foreach(var animator in instance.GetComponentsInChildren<Animator>(true))animator.enabled=false;
     return;
    }
   }
   if(instance!=null){instance.SetActive(false);Destroy(instance);}
   var fallback=GameObject.CreatePrimitive(PrimitiveType.Sphere);fallback.transform.SetParent(anchor,false);fallback.transform.localScale=size;
   fallback.GetComponent<Renderer>().sharedMaterial=AvatarMaterial(color);fallback.GetComponent<Collider>().enabled=false;
  }
  void Eye(float x){
   Part("eye",avatar,new Vector3(x,1.29f,.355f),new Vector3(.065f,.092f,.038f),"302c28");
  }
  void SpawnPlayer(){
   player=Pivot("Player",transform,Vector3.zero);player.position=new Vector3(-3,Ground(-3,-1)+.025f,-1);
   avatar=Pivot("Character visual",player,Vector3.zero);
   Part("character_head",avatar,new Vector3(0,1.30f,0),new Vector3(.76f,.72f,.72f),"e9b58c");
   Part("character_hair",avatar,new Vector3(0,1.59f,-.055f),new Vector3(.79f,.36f,.73f),"624332");
   Eye(-.15f);Eye(.15f);
   Part("nose",avatar,new Vector3(0,1.19f,.36f),new Vector3(.09f,.075f,.075f),"d99c79");
   Part("character_garment_shirt",avatar,new Vector3(0,.72f,0),new Vector3(.50f,.53f,.34f),"438b81");
   Part("character_garment_shorts",avatar,new Vector3(0,.43f,0),new Vector3(.43f,.27f,.30f),"415b6c");
   leftArm=Pivot("Left arm",avatar,new Vector3(-.30f,.91f,0));
   rightArm=Pivot("Right arm",avatar,new Vector3(.30f,.91f,0));
   foreach(var arm in new[]{leftArm,rightArm}){
    Part("character_garment_sleeve",arm,new Vector3(0,-.10f,0),new Vector3(.20f,.24f,.20f),"438b81");
    Part("character_limb",arm,new Vector3(0,-.27f,0),new Vector3(.15f,.26f,.15f),"e9b58c");
   }
   leftLeg=Pivot("Left leg",avatar,new Vector3(-.115f,.39f,0));
   rightLeg=Pivot("Right leg",avatar,new Vector3(.115f,.39f,0));
   foreach(var leg in new[]{leftLeg,rightLeg}){
    Part("character_limb",leg,new Vector3(0,-.13f,0),new Vector3(.17f,.26f,.17f),"e9b58c");
    Part("character_shoe",leg,new Vector3(0,-.31f,.045f),new Vector3(.23f,.16f,.33f),"594438");
   }
   player.rotation=Quaternion.Euler(0,180,0);
  }
  bool Walkable(Vector3 p){
   if(Bank(p.x,p.z)<.95f)return false;
   foreach(var b in blockers){
    float x=Mathf.Clamp(p.x,b.min.x,b.max.x),z=Mathf.Clamp(p.z,b.min.z,b.max.z);
    float dx=p.x-x,dz=p.z-z;if(dx*dx+dz*dz<PlayerRadius*PlayerRadius)return false;
   }
   return true;
  }
  float UiScale=>Mathf.Max(.1f,Screen.height/720f);
  Vector2 MoveCenter(){
   Rect safe=Screen.safeArea;float k=UiScale;
   return new Vector2(safe.xMin+112*k,safe.yMin+112*k);
  }
  Vector2 RunCenter(){
   Rect safe=Screen.safeArea;float k=UiScale;
   return new Vector2(safe.xMax-95*k,safe.yMin+106*k);
  }
  void ReadTouch(){
   stick=Vector2.zero;running=false;bool moveSeen=false,runSeen=false;float k=UiScale;
   for(int ti=0;ti<Input.touchCount;ti++){var t=Input.GetTouch(ti);
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){if(t.fingerId==moveFinger)moveFinger=-1;if(t.fingerId==runFinger)runFinger=-1;continue;}
    if(t.phase==TouchPhase.Began){
     if(moveFinger<0&&Vector2.Distance(t.position,MoveCenter())<105*k)moveFinger=t.fingerId;
     else if(runFinger<0&&Vector2.Distance(t.position,RunCenter())<70*k)runFinger=t.fingerId;
    }
    if(t.fingerId==moveFinger){moveSeen=true;stick=Vector2.ClampMagnitude((t.position-MoveCenter())/(62*k),1);}
    if(t.fingerId==runFinger){runSeen=true;running=true;}
   }
   if(!moveSeen)moveFinger=-1;if(!runSeen)runFinger=-1;
   if(stick.magnitude<.12f)stick=Vector2.zero;
  }
  void CameraPose(bool immediate){
   Vector3 target=player.position+Vector3.up*.75f;
   float blend=immediate?1:1-Mathf.Exp(-Time.deltaTime*12);
   focus=Vector3.Lerp(focus,target,blend);
   cam.transform.position=focus+new Vector3(0,7.6f,-10.4f);
   cam.transform.rotation=Quaternion.LookRotation(focus-cam.transform.position,Vector3.up);
  }
  void Update(){
   if(player==null||cam==null)return;
   ReadTouch();
   var keys=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),
    (Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
   Vector2 d=Vector2.ClampMagnitude(keys+stick,1);
   running=running||Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
   Vector3 direction=new Vector3(d.x,0,d.y);float dt=Mathf.Min(Time.deltaTime,.05f);
   Vector3 pos=player.position,start=pos,delta=direction*(running?RunSpeed:WalkSpeed)*dt;
   Vector3 p=pos+new Vector3(delta.x,0,0);if(Walkable(p))pos=p;
   p=pos+new Vector3(0,0,delta.z);if(Walkable(p))pos=p;
   pos.y=Ground(pos.x,pos.z)+.025f;player.position=pos;
   if(direction.sqrMagnitude>.001f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-dt*18));
   float moved=new Vector2(pos.x-start.x,pos.z-start.z).magnitude;
   float weight=Mathf.Clamp01(moved/Mathf.Max(.0001f,WalkSpeed*dt));
   gait+=moved*4.7f;float swing=Mathf.Sin(gait)*(running?39:27)*weight;
   leftLeg.localRotation=Quaternion.Euler(swing,0,0);rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
   leftArm.localRotation=Quaternion.Euler(-swing*.65f,0,0);rightArm.localRotation=Quaternion.Euler(swing*.65f,0,0);
   avatar.localPosition=new Vector3(0,Mathf.Abs(Mathf.Sin(gait))*.045f*weight,0);
   fps=Mathf.Lerp(fps,1/Mathf.Max(.001f,Time.unscaledDeltaTime),.05f);
  }
  void LateUpdate(){if(player!=null&&cam!=null)CameraPose(false);}
  void OnApplicationFocus(bool hasFocus){if(!hasFocus){moveFinger=runFinger=-1;stick=Vector2.zero;running=false;}}
  void InitUI(){
   if(disc!=null)return;
   disc=new Texture2D(128,128,TextureFormat.RGBA32,false);disc.wrapMode=TextureWrapMode.Clamp;
   var pixels=new Color[128*128];for(int y=0;y<128;y++)for(int x=0;x<128;x++){
    float d=Vector2.Distance(new Vector2(x,y),new Vector2(63.5f,63.5f));pixels[y*128+x]=new Color(1,1,1,Mathf.Clamp01((63-d)*.75f));
   }disc.SetPixels(pixels);disc.Apply(false,true);owned.Add(disc);
   uiLabel=new GUIStyle(GUI.skin.label){fontSize=18,alignment=TextAnchor.MiddleLeft,fontStyle=FontStyle.Bold};uiLabel.normal.textColor=Color.white;
   uiRun=new GUIStyle(uiLabel){fontSize=18,alignment=TextAnchor.MiddleCenter};
  }
  void Circle(Vector2 c,float r,Color tint){
   Color before=GUI.color;GUI.color=tint;GUI.DrawTexture(new Rect(c.x-r,c.y-r,r*2,r*2),disc);GUI.color=before;
  }
  void OnGUI(){
   if(player==null||Event.current.type!=EventType.Repaint)return;InitUI();
   var old=GUI.matrix;float k=UiScale;GUI.matrix=Matrix4x4.Scale(new Vector3(k,k,1));
   Rect safe=Screen.safeArea;float x=safe.xMin/k+18,y=(Screen.height-safe.yMax)/k+12;
   GUI.Label(new Rect(x,y,230,30),"EVERGROVE  0.1.0",uiLabel);
   GUI.Label(new Rect(x,y+30,190,25),Mathf.RoundToInt(fps)+" FPS",uiLabel);
   if(Application.isMobilePlatform){
    Vector2 a=MoveCenter(),b=RunCenter();a=new Vector2(a.x,Screen.height-a.y)/k;b=new Vector2(b.x,Screen.height-b.y)/k;
    Circle(a,82,new Color(.10f,.19f,.15f,.48f));Circle(a,77,new Color(.92f,.94f,.86f,.12f));
    Circle(a+new Vector2(stick.x,-stick.y)*51,32,new Color(.95f,.97f,.91f,.80f));
    Circle(b,57,new Color(.10f,.19f,.15f,.55f));Circle(b,51,running?new Color(.45f,.68f,.48f,.94f):new Color(.90f,.94f,.87f,.24f));
    GUI.Label(new Rect(b.x-54,b.y-18,108,36),"CORRER",uiRun);
   }else GUI.Label(new Rect(x,y+57,430,26),"WASD / setas   |   Shift: correr",uiLabel);
   GUI.matrix=old;
  }
  void OnDestroy(){foreach(var a in owned)if(a!=null)Destroy(a);}
 }
}
