using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed class LandscapeDemo : MonoBehaviour {
  const int N=192;const float Extent=49f;const float WaterY=.10f;
  readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
  readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
  readonly List<Vector2> occupied=new List<Vector2>();
  Camera cam;Transform landscape;Vector3 focus=new Vector3(-3,0,-1);float zoom=10.2f;int touch=-1;Vector2 lastTouch;Vector3 lastMouse;float lastPinch;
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
   focus.y=Ground(focus.x,focus.z);cam=new GameObject("Landscape camera").AddComponent<Camera>();cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=zoom;cam.nearClipPlane=.2f;cam.farClipPlane=150;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C("9dc3c8");cam.gameObject.AddComponent<AudioListener>();CameraPose(true);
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
   return true;
  }
  bool Free(Vector2 p,float radius){if(Bank(p.x,p.y)<3||Path(p.x,p.y))return false;foreach(var o in occupied)if(Vector2.Distance(o,p)<radius)return false;return true;}
  void Populate(){var rng=new System.Random(731);void Add(string id,float x,float z,float h){var p=new Vector2(x,z);if(Model(id,p,h,rng.Next(0,360)))occupied.Add(p);}
   Add("house_628693",-9,5,3.7f);Add("house_b76349",-13,-2,3.5f);Add("house_577453",1,8,3.6f);Add("bench",-5,4,.75f);Add("bench",-1,-4,.75f);
   for(int i=0;i<260;i++){float x=(float)(rng.NextDouble()*76-38),z=(float)(rng.NextDouble()*60-30);var p=new Vector2(x,z);if(p.magnitude<7||!Free(p,3.4f))continue;Add(z>12&&x<0?"pine":i%5==0?"fruit_tree":"tree",x,z,2.7f+(float)rng.NextDouble()*.9f);}
   for(int i=0;i<150;i++){float x=(float)(rng.NextDouble()*65-32.5),z=(float)(rng.NextDouble()*49-24.5);var p=new Vector2(x,z);if(!Free(p,1.1f))continue;Model("wildflowers",p,.26f+(float)rng.NextDouble()*.14f,rng.Next(0,360));}
   for(int i=0;i<40;i++){float z=-30+i*1.2f;float x=RiverX(z)+(i%2==0?2.35f:-2.35f);if(Coast(x,z)>2&&Inland(x,z)>.1f)Model("river_stones",new Vector2(x,z),.27f,rng.Next(0,360));}
  }
  void CameraPose(bool immediate){var target=focus+new Vector3(0,19,-22);cam.transform.position=immediate?target:Vector3.Lerp(cam.transform.position,target,1-Mathf.Exp(-Time.unscaledDeltaTime*10));cam.transform.LookAt(focus+Vector3.up*.5f);cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,zoom,1-Mathf.Exp(-Time.unscaledDeltaTime*10));}
  void Update(){if(cam==null)return;var d=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));focus+=new Vector3(d.x,0,d.y)*8*Time.unscaledDeltaTime;
   if(Input.touchCount>=2){float pinch=Vector2.Distance(Input.GetTouch(0).position,Input.GetTouch(1).position);if(lastPinch>0)zoom=Mathf.Clamp(zoom-(pinch-lastPinch)*.014f,5,18);lastPinch=pinch;touch=-1;}
   else{lastPinch=0;if(Input.touchCount==1){var t=Input.GetTouch(0);if(t.fingerId!=touch||t.phase==TouchPhase.Began){touch=t.fingerId;lastTouch=t.position;}else if(t.phase==TouchPhase.Moved){var delta=t.position-lastTouch;focus-=new Vector3(delta.x,0,delta.y*1.3f)*(zoom*2/Screen.height);lastTouch=t.position;}}else touch=-1;}
   if(Input.GetMouseButton(1)&&!Input.GetMouseButtonDown(1)){var md=Input.mousePosition-lastMouse;focus-=new Vector3(md.x,0,md.y*1.3f)*(zoom*2/Screen.height);}lastMouse=Input.mousePosition;zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y,5,18);
   focus.x=Mathf.Clamp(focus.x,-37,37);focus.z=Mathf.Clamp(focus.z,-28,28);focus.y=Ground(focus.x,focus.z);CameraPose(false);
  }
  void OnDestroy(){foreach(var a in owned)if(a!=null)Destroy(a);}
 }
}
