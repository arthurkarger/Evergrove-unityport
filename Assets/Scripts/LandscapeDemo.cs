using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo : MonoBehaviour {
  const int N=320;const float Extent=49f;const float WaterY=.115f;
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
  static float Coast(float x,float z){float a=Mathf.Atan2(z/34,x/43);float r=Mathf.Sqrt(x*x/(43*43)+z*z/(34*34));return (1-r)*34+1.65f*Mathf.Sin(3*a+.8f)+.9f*Mathf.Cos(7*a)+.38f*Mathf.Sin(11*a+.5f);}
  static float RiverX(float z)=>11+3.4f*Mathf.Sin((z+8)*.14f);
  static float Inland(float x,float z){float lake=(Mathf.Sqrt(Mathf.Pow((x-11)/6.8f,2)+Mathf.Pow((z-5)/6.2f,2))-1)*6;float rz=Mathf.Min(z,5);float river=Mathf.Sqrt(Mathf.Pow(x-RiverX(rz),2)+Mathf.Pow(Mathf.Max(0,z-5),2))-(1.55f+.25f*Mathf.Sin(z*.23f));float k=1.4f,h=Mathf.Max(k-Mathf.Abs(lake-river),0)/k;return Mathf.Min(lake,river)-h*h*k*.25f;}
  static float Bank(float x,float z)=>Mathf.Min(Coast(x,z),Inland(x,z));
  static float Hill(float x,float z){float g=Mathf.Exp(-((x+22)*(x+22)+(z-10)*(z-10))/160)*3.1f;float h=Mathf.Exp(-((x-22)*(x-22)+(z-18)*(z-18))/130)*2.5f;float meadow=1.05f*Mathf.Exp(-((x+4)*(x+4)+(z+20)*(z+20))/95);
   float north=1.25f*Mathf.Exp(-((x+9)*(x+9)+(z-22)*(z-22))/85);
   return g+h+meadow+north;}
  static float Ground(float x,float z){float d=Bank(x,z);if(d<0)return Mathf.Max(-1.4f,d*.48f);float trail=Smooth(.7f,2.9f,PathDistance(x,z));
   float rolls=(Mathf.PerlinNoise(x*.095f+40,z*.095f+70)-.45f)*.70f;
   float detail=.17f*Mathf.PerlinNoise(x*.31f+50,z*.31f+50);
   float hill=Hill(x,z);float village=Smooth(7,17,Vector2.Distance(new Vector2(x,z),new Vector2(-6,3)));
   return .10f+Smooth(0,3.2f,d)*(.70f+hill*Mathf.Lerp(.40f,1,village)+(rolls+detail)*trail*Mathf.Lerp(.20f,1,village));}
  static float PathDistance(float x,float z){
   float zz=Mathf.Clamp(z,-19,16),xx=Mathf.Clamp(x,-22,7);
   return Mathf.Min(Vector2.Distance(new Vector2(x,z),new Vector2(-3+.75f*Mathf.Sin((zz+1)*.17f),zz)),Vector2.Distance(new Vector2(x,z),new Vector2(xx,2+.65f*Mathf.Sin((xx+3)*.23f))));
  }
  static bool Path(float x,float z)=>PathDistance(x,z)<1.24f;
  static Color TerrainColor(float x,float z){float d=Bank(x,z);float noise=Mathf.PerlinNoise(x*.18f+100,z*.18f+100);Color sand=Color.Lerp(C("cfb58b"),C("e8d4aa"),noise);Color green=Color.Lerp(C("5d9143"),C("96bb62"),noise);float mix=Smooth(.8f,2.45f,d);Color c=Color.Lerp(sand,green,mix);c=c.linear;c.a=mix;return c;}
  void Start(){
   Application.targetFrameRate=60;Screen.sleepTimeout=SleepTimeout.NeverSleep;
   landscape=new GameObject("New Beginning landscape").transform;landscape.SetParent(transform,false);
   Lighting();Terrain();Water();Populate();ScatterGatherables();Grass();
   SpawnPlayer();
   cam=new GameObject("Player follow camera").AddComponent<Camera>();cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=6.15f;cam.nearClipPlane=.15f;cam.farClipPlane=120;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C("b0d3dc");cam.gameObject.AddComponent<AudioListener>();
   focus=player.position+Vector3.up*.75f;CameraPose(true);
   InitLivingWorld();InitGathering();InitWildlife();InitTitle();
   Debug.Log("Evergrove 0.5.2: classic title ready");
  }
  void Lighting(){
   RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
   RenderSettings.ambientSkyColor=C("c7dff3");RenderSettings.ambientEquatorColor=C("b2c09b");RenderSettings.ambientGroundColor=C("7a795d");RenderSettings.ambientIntensity=1f;
   var sun=new GameObject("Warm morning sun").AddComponent<Light>();sun.type=LightType.Directional;sun.color=C("fff2de");sun.intensity=1.20f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.78f;sun.shadowBias=.045f;sun.shadowNormalBias=.28f;sun.transform.rotation=Quaternion.Euler(43,-34,0);RenderSettings.sun=sun;
  }
  GameObject MeshObject(string name,Mesh mesh,Material mat){owned.Add(mesh);var o=new GameObject(name);o.transform.SetParent(landscape,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=mat;return o;}
  void Terrain(){var verts=new Vector3[(N+1)*(N+1)];var colors=new Color[verts.Length];var indices=new int[N*N*6];int k=0;
   for(int z=0;z<=N;z++)for(int x=0;x<=N;x++){float a=-Extent+2*Extent*x/N,b=-Extent+2*Extent*z/N;int i=z*(N+1)+x;verts[i]=new Vector3(a,Ground(a,b),b);colors[i]=TerrainColor(a,b);}
   for(int z=0;z<N;z++)for(int x=0;x<N;x++){int i=z*(N+1)+x,j=i+N+1;indices[k++]=i;indices[k++]=j;indices[k++]=i+1;indices[k++]=i+1;indices[k++]=j;indices[k++]=j+1;}
   var mesh=new Mesh{name="Island height field",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.vertices=verts;mesh.colors=colors;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateBounds();var m=Copy("LandscapeTerrain");var grass=Resources.Load<Texture2D>("Original/grass");if(grass!=null)m.SetTexture("_GrassTex",grass);MeshObject("Island terrain",mesh,m);
  }
  Texture2D BankMap(){
   const int size=768;
   var tex=new Texture2D(size,size,TextureFormat.RGBA32,false,true);tex.name="Analytic shoreline distance";tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
   var pixels=new Color32[size*size];for(int z=0;z<size;z++)for(int x=0;x<size;x++){
    float a=((x+.5f)/size*2-1)*Extent,b=((z+.5f)/size*2-1)*Extent;
    byte v=(byte)Mathf.RoundToInt(Mathf.Clamp01(Bank(a,b)/16+.5f)*255);pixels[z*size+x]=new Color32(v,v,v,255);
   }
   tex.SetPixels32(pixels);tex.Apply(false,true);owned.Add(tex);return tex;
  }
  void Water(){
   var mesh=new Mesh{name="Connected water surface"};float s=Extent;
   mesh.vertices=new[]{new Vector3(-s,WaterY,-s),new Vector3(-s,WaterY,s),new Vector3(s,WaterY,-s),new Vector3(s,WaterY,s)};mesh.triangles=new[]{0,1,2,2,1,3};mesh.RecalculateNormals();mesh.RecalculateBounds();
   var m=Copy("LandscapeWater");m.SetColor("_Deep",C("216d94"));m.SetColor("_Shallow",C("77d2bf"));m.SetTexture("_BankTex",BankMap());m.SetFloat("_MapExtent",Extent);
   var o=MeshObject("Ocean, river and lake",mesh,m);o.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
  GameObject ArtPrefab(string id){
   var upgraded=Resources.Load<GameObject>("Visual012/"+id);if(upgraded==null)upgraded=Resources.Load<GameObject>("Visual011/"+id);
   return upgraded!=null?upgraded:Resources.Load<GameObject>("Generated/"+id+"/"+id);
  }
  Material ModelMaterial(string id,Material original,int index){string raw=original!=null?original.name:"";string[] names={"LeafLight","LeafDark","Leaf","Needles0","Needles1","Needles2","Roof","Plaster","Glass","Stone","Apple","PetalPink","PetalCream","FlowerCenter","Wood","Support","Neutral"};string key="";foreach(var n in names)if(raw.IndexOf(n,StringComparison.OrdinalIgnoreCase)>=0){key=n;break;}string cache=id+"/"+key+"/"+raw;if(materials.TryGetValue(cache,out var found))return found;
   bool plant=key.StartsWith("Leaf")||key.StartsWith("Needles");
   var mat=Copy(plant?"LandscapeFoliage":"LandscapeLit");Texture texture=null;bool art012=Resources.Load<GameObject>("Visual012/"+id)!=null;bool newArt=art012||Resources.Load<GameObject>("Visual011/"+id)!=null;
   if(!newArt&&key!="")texture=Resources.Load<Texture2D>("Generated/"+id+"/"+key+"_paint");
   if(!newArt&&texture==null&&original!=null&&original.HasProperty("_MainTex"))texture=original.GetTexture("_MainTex");
   if(texture==Texture2D.whiteTexture)texture=null;
   Color tint=key=="LeafLight"?C("8fb65b"):key=="LeafDark"?C("46773d"):key=="Leaf"?C("679d4a"):key=="Needles0"?C("426e45"):key=="Needles1"?C("608a4e"):key=="Needles2"?C("84a85b"):key=="Wood"||key=="Support"?C("8e6846"):key=="Roof"?(id=="house_628693"?C("54889c"):id=="house_b76349"?C("a46449"):C("608564")):key=="Plaster"?C("e1c499"):key=="Glass"?C("79a7aa"):key=="Stone"?C("9a9b92"):key=="Apple"?C("d8754f"):key=="PetalPink"?C("e7a0a4"):key=="PetalCream"?C("f5e9cb"):key=="FlowerCenter"?C("e6b949"):C("9ca77a");
   if(art012&&!plant&&(key=="Wood"||key=="Roof"||key=="Plaster"||key=="Stone"||key=="Support"))texture=SurfaceTexture(key);
   mat.SetColor("_BaseColor",texture!=null&&!art012?Color.white:tint);if(texture!=null)mat.SetTexture("_BaseMap",texture);
   if(plant){mat.SetFloat("_Wind",(id=="wildflowers"||id=="shrub") ? .035f : .055f);mat.SetFloat("_GrassMode",0);}
   else{mat.SetFloat("_Smoothness",key=="Glass" ? .55f : key=="Apple" ? .35f : .22f);mat.SetFloat("_Metallic",0);}
   mat.enableInstancing=true;materials[cache]=mat;return mat;
  }
  readonly Dictionary<string,Texture2D> surfaceTextures=new Dictionary<string,Texture2D>();
  Texture2D SurfaceTexture(string key){
   if(surfaceTextures.TryGetValue(key,out var found))return found;
   const int n=128;var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,false);tex.name="Painted "+key;tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Trilinear;
   var px=new Color32[n*n];for(int y=0;y<n;y++)for(int x=0;x<n;x++){
    float u=(float)x/n,v=(float)y/n;
    float coarse=Mathf.PerlinNoise(u*6+13,v*6+28),fine=Mathf.PerlinNoise(u*39+10,v*39+70);
    float tone=.88f+.08f*coarse+.04f*fine;
    if(key=="Wood"||key=="Support"){
     float grain=Mathf.PerlinNoise(u*29+15,v*2.2f+7);tone=.75f+.22f*grain+.05f*fine;
    }else if(key=="Roof"){
     float row=Mathf.Repeat(v*8,1);float col=Mathf.Repeat(u*6+Mathf.Floor(v*8)*.5f,1);
     tone*=Mathf.Lerp(.78f,1,Smooth(0,.12f,row))*Mathf.Lerp(.84f,1,Smooth(0,.09f,Mathf.Min(col,1-col)));
    }else if(key=="Stone")tone=.72f+.23f*coarse+.05f*fine;
    byte b=(byte)Mathf.RoundToInt(Mathf.Clamp01(tone)*255);px[y*n+x]=new Color32(b,b,b,255);
   }
   tex.SetPixels32(px);tex.Apply(true,true);surfaceTextures[key]=tex;owned.Add(tex);return tex;
  }
  bool Model(string id,Vector2 p,float height,float angle){var prefab=ArtPrefab(id=="mineable_rock"?"river_stones":id);if(prefab==null){Debug.LogError("Missing model "+id);return false;}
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
   }else if(id=="tree"||id=="tree_alt"||id=="pine"||id=="fruit_tree"){
    var obstacle=new Bounds(anchor.transform.position+Vector3.up,new Vector3(.65f,2,.65f));blockers.Add(obstacle);RegisterGatherNode(anchor.transform,obstacle,true);
   }else if(id=="mineable_rock"){
    var obstacle=new Bounds(anchor.transform.position+Vector3.up*.4f,new Vector3(.90f,.80f,.90f));blockers.Add(obstacle);RegisterGatherNode(anchor.transform,obstacle,false);
   }else if(id=="river_stones"){
    blockers.Add(new Bounds(anchor.transform.position, new Vector3(.55f,.4f,.55f)));
   }
   return true;
  }
  bool Free(Vector2 p,float radius){if(Bank(p.x,p.y)<3||Path(p.x,p.y))return false;foreach(var o in occupied)if(Vector2.Distance(o,p)<radius)return false;return true;}
  void Populate(){
   var rng=new System.Random(731);
   void Add(string id,float x,float z,float h,float angle){var p=new Vector2(x,z);if(Model(id,p,h,angle))occupied.Add(p);}
   Add("house_628693",-9,5,3.7f,180);Add("house_b76349",-13,-2,3.5f,0);Add("house_577453",1,8,3.6f,180);
   Add("bench",-5,4,.75f,180);Add("bench",-1,-4,.75f,90);
   // Accent gardens by the houses, avoiding the walkable path.
   foreach(var p in new[]{new Vector2(-10.9f,3),new Vector2(-7.2f,3.1f),new Vector2(-14.8f,-.5f),new Vector2(2.8f,6.1f)}){
    if(Bank(p.x,p.y)>3&&PathDistance(p.x,p.y)>1.45f&&ArtPrefab("shrub")!=null)Model("shrub",p,.65f,rng.Next(360));
    for(int j=0;j<3;j++){var q=p+new Vector2(j*.26f-.26f,-.55f);if(Bank(q.x,q.y)>3&&PathDistance(q.x,q.y)>1.4f)Model("wildflowers",q,.31f,rng.Next(360));}
   }
   for(int i=0;i<410;i++){
    float x=(float)(rng.NextDouble()*76-38),z=(float)(rng.NextDouble()*60-30);var p=new Vector2(x,z);
    float density=Mathf.PerlinNoise(x*.065f+12,z*.065f+9);
    if(p.magnitude<5.8f||!Free(p,3.1f)||rng.NextDouble()>density+.19f)continue;
    Add(z>12&&x<0?"pine":i%5==0?"fruit_tree":i%3==0&&ArtPrefab("tree_alt")!=null?"tree_alt":"tree",x,z,2.6f+(float)rng.NextDouble()*1.3f,rng.Next(0,360));
   }
   // Small flower groups along the village trails and in clearings, rather than evenly scattered single plants.
   for(int i=0;i<115;i++){
    float x=(float)(rng.NextDouble()*65-32.5),z=(float)(rng.NextDouble()*49-24.5);var p=new Vector2(x,z);
    if(!Free(p,1.2f)||Mathf.PerlinNoise(x*.14f+15,z*.14f+28)<.42f)continue;
    int count=2+rng.Next(3);for(int j=0;j<count;j++){
     var q=p+new Vector2((float)rng.NextDouble()-.5f,(float)rng.NextDouble()-.5f)*1.3f;
     if(Free(q,.9f))Model("wildflowers",q,.24f+(float)rng.NextDouble()*.17f,rng.Next(0,360));
    }
   }
   // Blender-made shrub variants are optional until the art workflow has completed.
   if(ArtPrefab("shrub")!=null)for(int i=0;i<105;i++){
    float x=(float)(rng.NextDouble()*65-32.5),z=(float)(rng.NextDouble()*49-24.5);
    if(Free(new Vector2(x,z),1.8f)&&Mathf.PerlinNoise(x*.18f+50,z*.18f+24)>.58f)Add("shrub",x,z,.65f+(float)rng.NextDouble()*.35f,rng.Next(0,360));
   }
   for(int i=0;i<56;i++){
    float z=-30+i*.81f;float x=RiverX(z)+(i%2==0?2.3f:-2.3f)+((float)rng.NextDouble()-.5f)*.6f;
    if(Coast(x,z)>2&&Inland(x,z)>.32f&&rng.NextDouble()>.27)Model("river_stones",new Vector2(x,z),.18f+(float)rng.NextDouble()*.25f,rng.Next(0,360));
   }
  }
  void Grass(){
   // Chunked single-material geometry: no per-blade game objects, no per-frame CPU wind.
   var m=Copy("LandscapeFoliage");m.SetColor("_BaseColor",Color.white);m.SetFloat("_GrassMode",1);m.SetFloat("_Wind",.065f);
   var rng=new System.Random(1801);
   for(int cz=-4;cz<4;cz++)for(int cx=-5;cx<5;cx++){
    var v=new List<Vector3>();var u=new List<Vector2>();var c=new List<Color>();var t=new List<int>();
    for(int j=0;j<112;j++){
     float x=(cx+(float)rng.NextDouble())*8,z=(cz+(float)rng.NextDouble())*8;
     if(Bank(x,z)<2.7f||PathDistance(x,z)<1.3f||Mathf.PerlinNoise(x*.29f+80,z*.29f+80)<.39f)continue;
     var p=new Vector2(x,z);bool near=false;foreach(var q in occupied){if((q-p).sqrMagnitude<.8f){near=true;break;}}if(near)continue;
     for(int blade=0;blade<3;blade++){
      float a=(float)rng.NextDouble()*Mathf.PI*2,w=.028f+(float)rng.NextDouble()*.025f,h=.11f+(float)rng.NextDouble()*.20f;
      float bx=x+((float)rng.NextDouble()-.5f)*.22f,bz=z+((float)rng.NextDouble()-.5f)*.22f;
      float y=Ground(bx,bz)+.016f;var basePos=new Vector3(bx,y,bz);var right=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*w;var bend=new Vector3(-right.z,0,right.x)*1.4f;
      int k=v.Count;v.Add(basePos-right);v.Add(basePos+right);v.Add(basePos+Vector3.up*h+bend);
      u.Add(Vector2.zero);u.Add(Vector2.right);u.Add(new Vector2(.5f,1));
      var root=C("55783c").linear;var tip=Color.Lerp(C("82a74c"),C("b1c46b"),(float)rng.NextDouble()).linear;c.Add(root);c.Add(root);c.Add(tip);
      t.Add(k);t.Add(k+2);t.Add(k+1);
     }
    }
    if(v.Count==0)continue;var mesh=new Mesh{name="Grass chunk"};mesh.SetVertices(v);mesh.SetUVs(0,u);mesh.SetColors(c);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
    var bounds=mesh.bounds;bounds.Expand(.2f);mesh.bounds=bounds;
    var o=MeshObject("Meadow detail",mesh,m);o.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
  }
  Material AvatarMaterial(string color){
   if(materials.TryGetValue("avatar/"+color,out var existing))return existing;
   var m=Copy("LandscapeLit");m.SetColor("_BaseColor",C(color));m.SetFloat("_Smoothness",.18f);materials["avatar/"+color]=m;return m;
  }
  Transform Pivot(string name,Transform parent,Vector3 pos){
   var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;return t;
  }
  // Fit each existing Blender part to a known local size and center, independently of its imported units.
  Transform Part(string id,Transform parent,Vector3 center,Vector3 size,string color){
   var anchor=Pivot(id,parent,center);var fit=Pivot("Fit",anchor,Vector3.zero);
   var prefab=ArtPrefab(id);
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
     return anchor;
    }
   }
   if(instance!=null){instance.SetActive(false);Destroy(instance);}
   var fallback=GameObject.CreatePrimitive(PrimitiveType.Sphere);fallback.transform.SetParent(anchor,false);fallback.transform.localScale=size;
   fallback.GetComponent<Renderer>().sharedMaterial=AvatarMaterial(color);fallback.GetComponent<Collider>().enabled=false;
   return anchor;
  }
  Transform Eye(float x){
   return Part("eye",avatar,new Vector3(x,1.31f,.355f),new Vector3(.093f,.117f,.046f),"302c28");
  }
  void SpawnPlayer(){
   player=Pivot("Player",transform,Vector3.zero);player.position=new Vector3(-3,Ground(-3,-1)+.025f,-1);
   avatar=Pivot("Character visual",player,Vector3.zero);
   Part("character_head",avatar,new Vector3(0,1.30f,0),new Vector3(.76f,.72f,.72f),"e9b58c");
   Part("character_hair",avatar,new Vector3(0,1.57f,-.045f),new Vector3(.82f,.45f,.76f),"624332");
   eyeLeft=Eye(-.15f);eyeRight=Eye(.15f);
   eyeGlintLeft=Part("eye_highlight",avatar,new Vector3(-.162f,1.333f,.376f),new Vector3(.023f,.023f,.018f),"ffffff");
   eyeGlintRight=Part("eye_highlight",avatar,new Vector3(.138f,1.333f,.376f),new Vector3(.023f,.023f,.018f),"ffffff");
   Part("cheek",avatar,new Vector3(-.232f,1.23f,.303f),new Vector3(.08f,.045f,.025f),"d6957e");
   Part("cheek",avatar,new Vector3(.232f,1.23f,.303f),new Vector3(.08f,.045f,.025f),"d6957e");
   Part("nose",avatar,new Vector3(0,1.19f,.36f),new Vector3(.09f,.075f,.075f),"d99c79");
   Part("mouth",avatar,new Vector3(0,1.12f,.337f),new Vector3(.074f,.021f,.019f),"9e6250");
   headRig=Pivot("Head animation",avatar,new Vector3(0,1.30f,0));
   for(int i=avatar.childCount-2;i>=0;i--)avatar.GetChild(i).SetParent(headRig,true);
   Part("character_garment_shirt",avatar,new Vector3(0,.72f,0),new Vector3(.50f,.53f,.34f),"438b81");
   Part("shirt_badge",avatar,new Vector3(.115f,.79f,.166f),new Vector3(.066f,.092f,.022f),"e8d8a7");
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
    if(BagTouch(t.fingerId,t.position,t.phase))continue;
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){if(t.fingerId==moveFinger)moveFinger=-1;if(t.fingerId==runFinger)runFinger=-1;continue;}
    if(t.phase==TouchPhase.Began){
     if(Vector2.Distance(t.position,SoundCenter())<38*k){ToggleSound();continue;}
     if(GatherPointer(t.position))continue;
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
   cam.transform.position=focus+new Vector3(0,8.4f,-15.8f);
   cam.transform.rotation=Quaternion.LookRotation(focus-cam.transform.position,Vector3.up);
  }
  void Update(){
   if(player==null||cam==null)return;
   if(titleOpen){UpdateTitle();return;}
   ReadTouch();
   var keys=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),
    (Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
   Vector2 d=inventoryOpen||craftOpen||journalOpen||fishingState>0?Vector2.zero:Vector2.ClampMagnitude(keys+stick,1);
   running=running||Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
   Vector3 direction=new Vector3(d.x,0,d.y);float dt=Mathf.Min(Time.deltaTime,.05f);
   Vector3 pos=player.position,start=pos,delta=direction*(running?RunSpeed:WalkSpeed)*dt;
   Vector3 p=pos+new Vector3(delta.x,0,0);if(Walkable(p))pos=p;
   p=pos+new Vector3(0,0,delta.z);if(Walkable(p))pos=p;
   pos.y=Ground(pos.x,pos.z)+.025f;player.position=pos;
   if(direction.sqrMagnitude>.001f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-dt*18));
   float moved=new Vector2(pos.x-start.x,pos.z-start.z).magnitude;
   if(Input.GetKeyDown(KeyCode.M)||(!Application.isMobilePlatform&&Input.GetMouseButtonDown(0)&&Vector2.Distance((Vector2)Input.mousePosition,SoundCenter())<38*UiScale))ToggleSound();
   AnimateLivingPlayer(moved,dt);
   UpdateGathering(dt);UpdateWeather(dt);UpdateRoots(dt);UpdateWildlife(dt);
   UpdateLivingWorld(dt);
   fps=Mathf.Lerp(fps,1/Mathf.Max(.001f,Time.unscaledDeltaTime),.05f);
  }
  void LateUpdate(){if(player!=null&&cam!=null&&!titleOpen)CameraPose(false);}
  void OnApplicationFocus(bool hasFocus){if(!hasFocus){CancelBagDrag();moveFinger=runFinger=-1;stick=Vector2.zero;running=false;}}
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
   if(titleOpen){DrawTitle();GUI.matrix=old;return;}
   Rect safe=Screen.safeArea;float x=safe.xMin/k+18,y=(Screen.height-safe.yMax)/k+12;
   GUI.Label(new Rect(x,y,230,30),"EVERGROVE  0.5.2",uiLabel);
   GUI.Label(new Rect(x,y+30,190,25),Mathf.RoundToInt(fps)+" FPS",uiLabel);
   Vector2 sound=SoundCenter();sound=new Vector2(sound.x,Screen.height-sound.y)/k;
   Circle(sound,32,new Color(.10f,.19f,.15f,.42f));
   GatherIcon("sound",sound,36);if(soundMuted)GUI.Label(new Rect(sound.x-35,sound.y+12,70,22),"MUDO",uiRun);
   if(Application.isMobilePlatform){
    Vector2 a=MoveCenter(),b=RunCenter();a=new Vector2(a.x,Screen.height-a.y)/k;b=new Vector2(b.x,Screen.height-b.y)/k;
    Circle(a,74,new Color(.10f,.19f,.15f,.34f));Circle(a,70,new Color(.92f,.94f,.86f,.10f));
    Circle(a+new Vector2(stick.x,-stick.y)*47,27,new Color(.95f,.97f,.91f,.83f));
    Circle(b,52,new Color(.10f,.19f,.15f,.40f));Circle(b,48,running?new Color(.45f,.68f,.48f,.94f):new Color(.90f,.94f,.87f,.24f));
    GatherIcon("run",b,52);
   }else GUI.Label(new Rect(x,y+57,430,26),"WASD / Shift | 1-6: atalhos | E: pegar/usar | I: mochila | C: crafting | J: livro",uiLabel);
   GatherHUD();WeatherHUD();GUI.matrix=old;
  }
  void OnApplicationPause(bool paused){if(paused&&player!=null)SaveRoots();}
  void OnApplicationQuit(){if(player!=null)SaveRoots();}
  void OnDestroy(){StopWeather();StopLivingAudio();foreach(var a in owned)if(a!=null)Destroy(a);}
 }
}
