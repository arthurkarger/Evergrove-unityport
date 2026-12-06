using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo : MonoBehaviour {
  static int N=>WebDemo?240:BeyondIsland?560:LargeIsland?520:400;
  static float Extent=>65f*IslandSizeScale;
  const float OceanExtent=256f;const float WaterY=.115f;
  readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
  readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
  readonly OccupiedPositions occupied=new OccupiedPositions();
  Camera cam;Transform landscape,player,avatar,leftLeg,rightLeg,leftArm,rightArm;
  readonly SpatialBlockers blockers=new SpatialBlockers();
  Vector3 focus;float gait, fps;int moveFinger=-1,runFinger=-1;Vector2 stick;bool running;
  UiTextStyle uiLabel,uiRun;
  const float PlayerRadius=.32f, WalkSpeed=3.2f, RunSpeed=5.3f;
  static readonly Dictionary<string,Color> paletteCache=new Dictionary<string,Color>(StringComparer.Ordinal);
  static Color C(string s){if(paletteCache.TryGetValue(s,out var c))return c;ColorUtility.TryParseHtmlString("#"+s,out c);if(paletteCache.Count<2048)paletteCache[s]=c;return c;}
  Material Copy(string asset){var original=Resources.Load<Material>(asset);if(original==null)throw new InvalidOperationException("Missing "+asset);var m=new Material(original);owned.Add(m);return m;}
  static float Smooth(float a,float b,float x){return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));}
  static int worldMap; // 0: legacy, 1–4: uninhabited island templates.
  static float OriginalCoast(float x,float z){if(ProceduralIsland)return Island.Coast(x,z)-9f;if(worldMap>0){float rx=worldMap==2?40:worldMap==3?45:43,rz=worldMap==1?35:worldMap==4?36:33;float a0=Mathf.Atan2(z/rz,x/rx);float d0=(1-Mathf.Sqrt(x*x/(rx*rx)+z*z/(rz*rz)))*rz;return d0+2.3f*Mathf.Sin(3*a0+worldMap*1.7f)+1.3f*Mathf.Cos(5*a0-worldMap*.8f)+.55f*Mathf.Sin(9*a0+worldMap);}float a=Mathf.Atan2(z/34,x/43);float r=Mathf.Sqrt(x*x/(43*43)+z*z/(34*34));return (1-r)*34+1.65f*Mathf.Sin(3*a+.8f)+.9f*Mathf.Cos(7*a)+.38f*Mathf.Sin(11*a+.5f);}
  static bool originalPopulation;
  static float Coast(float x,float z){float d=OriginalCoast(x,z);return originalPopulation&&!ProceduralIsland?d:d+9f;}
  static float LakeX()=>worldMap==1?13:worldMap==2?11:worldMap==3?23:worldMap==4?15:11;
  static float LakeZ()=>worldMap==1?9:worldMap==2?9:worldMap==3?12:worldMap==4?4:5;
  static float LakeRX()=>worldMap==1?5.8f:worldMap==2?10.5f:worldMap==3?4.8f:worldMap==4?6.5f:6.8f;
  static float LakeRZ()=>worldMap==1?5.2f:worldMap==2?9.2f:worldMap==3?4.6f:worldMap==4?5.4f:6.2f;
  static float RiverX(float z)=>ProceduralIsland?Island.RiverX(z):worldMap==0?11+3.4f*Mathf.Sin((z+8)*.14f):LakeX()+(worldMap==2?5.5f:worldMap==3?2.5f:3.8f)*Mathf.Sin((z-LakeZ())*.13f);
  static float NewInland(float x,float z){
   float lx=LakeX(),lz=LakeZ(),rx=LakeRX(),rz=LakeRZ();
   float lake=(Mathf.Sqrt(Mathf.Pow((x-lx)/rx,2)+Mathf.Pow((z-lz)/rz,2))-1)*Mathf.Min(rx,rz);
   float rZ=Mathf.Min(z,lz);float width=worldMap==2?2.4f:worldMap==3?1.35f:1.75f;
   float river=Mathf.Sqrt(Mathf.Pow(x-RiverX(rZ),2)+Mathf.Pow(Mathf.Max(0,z-lz),2))-(width+.2f*Mathf.Sin(z*.25f));
   float k=1.4f,h=Mathf.Max(k-Mathf.Abs(lake-river),0)/k;float water=Mathf.Min(lake,river)-h*h*k*.25f;
   if(worldMap==2){float pond=(Mathf.Sqrt(Mathf.Pow((x+19)/5.5f,2)+Mathf.Pow((z-14)/4.1f,2))-1)*4.1f;water=Mathf.Min(water,pond);}
   return water;
  }
  static float Inland(float x,float z)=>waterways.Count==0?NaturalInland(x,z):Mathf.Min(NaturalInland(x,z),CanalDistance(x,z));
  static float NaturalInland(float x,float z){if(ProceduralIsland)return Island.Inland(x,z);if(worldMap>0)return NewInland(x,z);float lake=(Mathf.Sqrt(Mathf.Pow((x-11)/6.8f,2)+Mathf.Pow((z-5)/6.2f,2))-1)*6;float rz=Mathf.Min(z,5);float river=Mathf.Sqrt(Mathf.Pow(x-RiverX(rz),2)+Mathf.Pow(Mathf.Max(0,z-5),2))-(1.55f+.25f*Mathf.Sin(z*.23f));float k=1.4f,h=Mathf.Max(k-Mathf.Abs(lake-river),0)/k;return Mathf.Min(lake,river)-h*h*k*.25f;}
  static float Bank(float x,float z)=>Mathf.Min(Coast(x,z),Inland(x,z));
  static float Hill(float x,float z){if(ProceduralIsland)return ProceduralRelief(x,z);float g=Mathf.Exp(-((x+22)*(x+22)+(z-10)*(z-10))/160)*3.1f;float h=Mathf.Exp(-((x-22)*(x-22)+(z-18)*(z-18))/130)*2.5f;float meadow=1.05f*Mathf.Exp(-((x+4)*(x+4)+(z+20)*(z+20))/95);
   float north=1.25f*Mathf.Exp(-((x+9)*(x+9)+(z-22)*(z-22))/85);
   float total=g+h+meadow+north;if(worldMap==3)return total*.16f;if(worldMap==4)return total*1.48f;if(worldMap==2)return total*.55f;if(worldMap==1)return total*.85f;return total;}
  static float Ground(float x,float z)=>CanalGround(x,z);
  static float NaturalGround(float x,float z){float d=Mathf.Min(OriginalCoast(x,z)+9f,NaturalInland(x,z));if(d<0){float bed=Mathf.Max(-1.4f,d*.48f);return ProceduralIsland&&Island.fullRiver?Mathf.Lerp(bed,-.035f,Island.FordBlend(x,z)):bed;}float trail=Smooth(.7f,2.9f,PathDistance(x,z));
   float rolls=(Mathf.PerlinNoise(x*.095f+40,z*.095f+70)-.45f)*.70f;
   float detail=.17f*Mathf.PerlinNoise(x*.31f+50,z*.31f+50);
   float hill=Hill(x,z)+OuterHill(x,z);float village=Smooth(7,17,Vector2.Distance(new Vector2(x,z),new Vector2(-6,3)));
   float natural=.10f+Smooth(0,3.2f,d)*(.70f+hill*Mathf.Lerp(.40f,1,village)+(rolls+detail)*trail*Mathf.Lerp(.20f,1,village));return devCityActive?Mathf.Lerp(natural,1.0f,DevCityFlatten(x,z)*Smooth(2,4,d)):natural;}
  static float PathDistance(float x,float z){if(worldMap>0)return 100f;
   float zz=Mathf.Clamp(z,-19,16),xx=Mathf.Clamp(x,-22,7);
   return Mathf.Min(Vector2.Distance(new Vector2(x,z),new Vector2(-3+.75f*Mathf.Sin((zz+1)*.17f),zz)),Vector2.Distance(new Vector2(x,z),new Vector2(xx,2+.65f*Mathf.Sin((xx+3)*.23f))));
  }
  static bool Path(float x,float z)=>PathDistance(x,z)<1.24f;
  // Widen the visual ocean beach without changing coast geometry, river banks,
  // collision, saved coordinates or the deterministic resource distribution.
  static float BeachGrass(float x,float z){
   float variation=Mathf.PerlinNoise(x*.067f+116,z*.067f+83);
   float drySand=Mathf.Lerp(4.3f,5.7f,variation);
   float coast=OriginalCoast(x,z)+9f;
   return Mathf.Min(Smooth(drySand,drySand+1.8f,coast),Smooth(.8f,2.45f,Inland(x,z)));
  }
  static Color TerrainColor(float x,float z){float noise=Mathf.PerlinNoise(x*.18f+100,z*.18f+100);Color sand=Color.Lerp(C("cfb58b"),C("e8d4aa"),noise);Color green=BiomeTerrainColor(x,z,noise);float mix=BeachGrass(x,z);Color c=Color.Lerp(sand,green,mix);c=c.linear;c.a=mix;return c;}
  void Start(){
   relief.Clear();waterways.Clear();int resumeSlot=pendingMapSlot;devCityActive=!WebDemo&&resumeSlot==DeveloperSlot&&pendingDevCity;pendingDevCity=false;worldMap=WebDemo?WebDemoMap:resumeSlot>=0?pendingMapId:0;pendingMapSlot=-1;pendingMapId=0;
   string stage="configuração";
   try{
   Debug.Log("Evergrove: scene startup, requested slot "+resumeSlot+", map "+worldMap+", dev city "+devCityActive);
   Application.targetFrameRate=60;Screen.sleepTimeout=SleepTimeout.NeverSleep;
   if(Application.isMobilePlatform){Screen.autorotateToPortrait=false;Screen.autorotateToPortraitUpsideDown=false;Screen.autorotateToLandscapeLeft=true;Screen.autorotateToLandscapeRight=true;Screen.orientation=ScreenOrientation.LandscapeLeft;}
   landscape=new GameObject("New Beginning landscape").transform;landscape.SetParent(transform,false);
   stage="terreno";Lighting();ResetSeasons();Shader.SetGlobalFloat("_EvergroveNight",0);Shader.SetGlobalVector("_EvergroveMoon",Vector4.zero);Shader.SetGlobalVector("_EvergroveWeather",new Vector4(0,.18f,1,0));shorelineMap=BankMap();InitPaintPathMap();Terrain();Water();
   stage="população";PrepareGoldenRuin(resumeSlot);
   originalPopulation=true;try{Populate();ScatterGatherables();ScatterCopperRocks();}finally{originalPopulation=false;}
   PopulateBiomes();PrepareRenewableResources();Grass();
   stage="personagem";SpawnPlayer();
   cam=new GameObject("Player follow camera").AddComponent<Camera>();cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=6.15f;cam.nearClipPlane=.15f;cam.farClipPlane=120;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C("b0d3dc");cam.gameObject.AddComponent<AudioListener>();
   focus=player.position+Vector3.up*.75f;CameraPose(true);
   stage="áudio e ambiente";InitLivingWorld();
   stage="inventário e ferramentas";InitGathering();
   stage="pesca e personagem";InitWildlife();FitApprovedTools();
   stage="configurações";InitTitle(resumeSlot<0);LoadPauseSettings();InitWebDemoLimit();
   stage="entrada no mundo";if(resumeSlot>=0&&!demoFinished)EnterWorld(resumeSlot);
   Debug.Log("Evergrove: island template "+worldMap);
   }catch(Exception ex){
    rootsReady=false;titleOpen=true;worldEntryInProgress=false;loadingMap=false;
    Debug.LogError("Evergrove startup failed at "+stage+": "+ex);
    titleError="Falha ao iniciar ("+stage+"): "+ex.Message;
    if(resumeSlot>=0){pendingTitleError=titleError;pendingMapSlot=-1;pendingMapId=0;pendingDevCity=false;
     var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
     try{if(scene.buildIndex>=0&&UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene.buildIndex)!=null)loadingMap=true;}catch(Exception reloadError){Debug.LogException(reloadError);}
    }
   }
  }
  void Lighting(){
   RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
   RenderSettings.ambientSkyColor=C("c7dff3");RenderSettings.ambientEquatorColor=C("b2c09b");RenderSettings.ambientGroundColor=C("7a795d");RenderSettings.ambientIntensity=1f;
   var sun=new GameObject("Warm morning sun").AddComponent<Light>();sun.type=LightType.Directional;sun.color=C("fff2de");sun.intensity=1.20f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.78f;sun.shadowBias=.03f;sun.shadowNormalBias=.19f;sun.transform.rotation=Quaternion.Euler(43,-34,0);RenderSettings.sun=sun;
  }
  GameObject MeshObject(string name,Mesh mesh,Material mat){owned.Add(mesh);var o=new GameObject(name);o.transform.SetParent(landscape,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=mat;return o;}
  void Terrain(){int width=N;var verts=new Vector3[(width+1)*(width+1)];var colors=new Color[verts.Length];var indices=new int[width*width*6];
   SampleTerrainGrid(verts,colors,indices,width);
   // Calculate normals on the original grid before partitioning. Copy them
   // verbatim to preserve seamless lighting across chunk borders.
   var source=new Mesh{name="Terrain normal source",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
   source.vertices=verts;source.colors=colors;source.triangles=indices;source.RecalculateNormals();
   var normals=source.normals;Destroy(source);
   var m=Copy("LandscapeTerrain");m.SetFloat("_ShowPath",ProceduralIsland||devCityActive?0:1);m.SetTexture("_BankTex",shorelineMap);m.SetFloat("_MapExtent",Extent);var grass=Resources.Load<Texture2D>("Original/grass");if(grass!=null)m.SetTexture("_GrassTex",grass);
   const int chunk=40;
   for(int z0=0;z0<N;z0+=chunk)for(int x0=0;x0<N;x0+=chunk){
    int w=Mathf.Min(chunk,N-x0),h=Mathf.Min(chunk,N-z0),stride=w+1;
    var cv=new Vector3[stride*(h+1)];var cn=new Vector3[cv.Length];var cc=new Color[cv.Length];var ci=new int[w*h*6];
    for(int z=0;z<=h;z++)for(int x=0;x<=w;x++){
     int src=(z0+z)*(N+1)+x0+x,dst=z*stride+x;cv[dst]=verts[src];cn[dst]=normals[src];cc[dst]=colors[src];
    }
    FillGridIndices(ci,w,h);
    var sector=new Mesh{name="Terrain render sector "+x0+","+z0};sector.vertices=cv;sector.normals=cn;sector.colors=cc;sector.triangles=ci;sector.RecalculateBounds();
    // Unity independently culls sectors in camera and shadow passes.
    reliefTerrain.Add(sector);MeshObject("Island terrain sector",sector,m);
   }
  }
  Texture2D shorelineMap;
  Color32[] waterBuildBankPixels;int waterBuildBankSize;
  Texture2D BankMap(){
   int size=LargeIsland?1024:768;
   var tex=new Texture2D(size,size,TextureFormat.RGBA32,false,true);tex.name="Analytic shoreline distance";tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Bilinear;
   var pixels=new Color32[size*size];for(int z=0;z<size;z++)for(int x=0;x<size;x++){
    float a=((x+.5f)/size*2-1)*Extent,b=((z+.5f)/size*2-1)*Extent;
    float coast=Coast(a,b),inland=Inland(a,b);
    byte v=(byte)Mathf.RoundToInt(Mathf.Clamp01(Mathf.Min(coast,inland)/16+.5f)*255);
    // Green channel separates the ocean from river/lake water, fading at river mouths.
    byte sea=(byte)Mathf.RoundToInt(Smooth(.05f,1.4f,inland-coast)*255);
    pixels[z*size+x]=new Color32(v,sea,v,255);
   }
   waterBuildBankPixels=pixels;waterBuildBankSize=size;
   tex.SetPixels32(pixels);tex.Apply(false,false);owned.Add(tex);return tex;
  }
  void Water(){try{CreateRealWater();}finally{waterBuildBankPixels=null;}}
  readonly Dictionary<string,GameObject> artPrefabCache=new Dictionary<string,GameObject>();
  GameObject ArtPrefab(string id){
   if(artPrefabCache.TryGetValue(id,out var cached))return cached;
   var upgraded=Resources.Load<GameObject>("TreeArt/"+id);if(upgraded==null)upgraded=Resources.Load<GameObject>("BeyondArt/"+id);if(upgraded==null)upgraded=Resources.Load<GameObject>("VisualRocks/"+id);if(upgraded==null)upgraded=Resources.Load<GameObject>("Visual012/"+id);if(upgraded==null)upgraded=Resources.Load<GameObject>("Visual011/"+id);
   var prefab=upgraded!=null?upgraded:Resources.Load<GameObject>("Generated/"+id+"/"+id);if(prefab==null&&id.StartsWith("isle_"))prefab=Resources.Load<GameObject>("BiomeArt/"+id);artPrefabCache[id]=prefab;return prefab;
  }
  static readonly string[] modelSurfaceNames={"LeafLight","LeafDark","Leaf","Needles0","Needles1","Needles2","Roof","Plaster","Glass","StoneCopperLight","StoneCopper","StoneIron","StoneDark","StoneLight","StoneCap","StoneMoss","StoneCrack","Stone","Apple","PetalPink","PetalCream","FlowerCenter","Wood","Support","Neutral"};
  Material ModelMaterial(string id,Material original,int index){string raw=original!=null?original.name:"";if(raw.StartsWith("FLeaf_")||raw.StartsWith("FWood_")||raw.StartsWith("FFruit_")||raw.StartsWith("FVine_"))return TreeSurfaceMaterial(raw);var beyondCanopy=BeyondCanopyMaterial(id,raw);if(beyondCanopy!=null)return beyondCanopy;if(id.StartsWith("isle_")&&raw.Length>=7&&raw[0]=='C')return AvatarMaterial(raw.Substring(1,6));string key="";foreach(var n in modelSurfaceNames)if(raw.IndexOf(n,StringComparison.OrdinalIgnoreCase)>=0){key=n;break;}string cache=id+"/"+key+"/"+raw;if(materials.TryGetValue(cache,out var found))return found;
   bool plant=key.StartsWith("Leaf")||key.StartsWith("Needles");
   var mat=Copy(plant?"LandscapeFoliage":"LandscapeLit");Texture texture=null;bool rockArt=id.StartsWith("rock_");bool art012=rockArt||Resources.Load<GameObject>("Visual012/"+id)!=null;bool newArt=art012||Resources.Load<GameObject>("Visual011/"+id)!=null;
   if(!newArt&&key!="")texture=Resources.Load<Texture2D>("Generated/"+id+"/"+key+"_paint");
   if(!newArt&&texture==null&&original!=null&&original.HasProperty("_MainTex"))texture=original.GetTexture("_MainTex");
   if(texture==Texture2D.whiteTexture)texture=null;
   Color tint=key=="LeafLight"?C("8fb65b"):key=="LeafDark"?C("46773d"):key=="Leaf"?C("679d4a"):key=="Needles0"?C("426e45"):key=="Needles1"?C("608a4e"):key=="Needles2"?C("84a85b"):key=="Wood"||key=="Support"?C("89664d"):key=="Roof"?(id=="house_628693"?C("54889c"):id=="house_b76349"?C("b57560"):C("608564")):key=="Plaster"?C("efe4ce"):key=="Glass"?C("79a7aa"):key=="StoneCap"?C("a3a49b"):key=="StoneMoss"?C("647c43"):key=="StoneCrack"?C("565b56"):key=="StoneCopperLight"?C("efb17a"):key=="StoneCopper"?C("bd754d"):key=="StoneIron"?C("9daab8"):key=="StoneDark"?C("858980"):key=="StoneLight"?C("b4b5ab"):key=="Stone"?C("9a9b92"):key=="Apple"?C("d8754f"):key=="PetalPink"?C("e7a0a4"):key=="PetalCream"?C("f5e9cb"):key=="FlowerCenter"?C("e6b949"):C("9ca77a");
   if(rockArt&&key.StartsWith("Stone")&&!key.StartsWith("StoneCopper"))texture=SurfaceTexture("Stone");
   else if(art012&&!plant&&(key=="Wood"||key=="Roof"||key=="Plaster"||key=="Stone"||key=="Support"))texture=SurfaceTexture(key);
   mat.SetColor("_BaseColor",texture!=null&&!art012?Color.white:tint);if(texture!=null)mat.SetTexture("_BaseMap",texture);
   if(plant){mat.SetFloat("_Wind",(id=="wildflowers"||id=="shrub") ? .035f : .055f);mat.SetFloat("_GrassMode",0);}
   else{mat.SetFloat("_Smoothness",key=="Glass" ? .55f : key=="Apple" ? .35f : key.StartsWith("StoneCopper") ? .44f : key=="StoneIron" ? .40f : .22f);mat.SetFloat("_Metallic",key.StartsWith("StoneCopper")?.48f:key=="StoneIron"?.25f:0);}
   mat.enableInstancing=true;materials[cache]=mat;if(key=="Roof"||key.StartsWith("Stone")) RegisterSeasonSurface(mat,key=="Roof"?.68f:rockArt?(key=="StoneCap"?.92f:key=="StoneMoss"?.56f:.14f):.48f);return mat;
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
  bool Model(string id,Vector2 p,float height,float angle,bool? forcedIron=null){
    if(!rootsReady&&DevCityReserved(p.x,p.y,2f))return false;
    if(id=="river_stones"&&ResourceHash(new Vector3(p.x,0,p.y))%100u<50u)return true;
    string artId=id=="mineable_rock"||id=="copper_rock"?"river_stones":id;bool bakedOre=false;
    if(id=="mineable_rock"||id=="river_stones"||id=="copper_rock"){
     int variant=Mathf.Abs(Mathf.RoundToInt(p.x*37+p.y*61))%3;
     bool iron=false;if(id=="mineable_rock"){int index=0;foreach(var node in gatherNodes)if(!node.tree)index++;iron=forcedIron??(index%2==0);}
     string candidate=id=="river_stones"?"rock_pebbles_"+variant:id=="copper_rock"?"rock_copper_"+variant:iron?"rock_iron_"+variant:"rock_boulder_"+variant;
     if(ArtPrefab(candidate)!=null){artId=candidate;bakedOre=iron||id=="copper_rock";}
     else if(id=="copper_rock"&&ArtPrefab("rock_boulder_"+variant)!=null)artId="rock_boulder_"+variant;
    }
    if(ProceduralIsland&&(id=="tree"||id=="tree_alt"||id=="pine"||id=="fruit_tree")){string variant=TreeArt(p,id);if(ArtPrefab(variant)!=null)artId=variant;}
    var prefab=ArtPrefab(artId);if(prefab==null){Debug.LogError("Missing model "+id);return false;}
   var anchor=new GameObject(id);anchor.transform.SetParent(landscape,false);var content=new GameObject("Scale normalization").transform;content.SetParent(anchor.transform,false);
   var imported=Instantiate(prefab,content,false);var renderers=imported.GetComponentsInChildren<MeshRenderer>(true);
   if(renderers.Length==0){Destroy(anchor);Debug.LogError("No mesh "+id);return false;}
   Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
   if(float.IsNaN(bounds.size.y)||float.IsInfinity(bounds.size.y)||bounds.size.y<.00001f){Destroy(anchor);Debug.LogError("Invalid model bounds "+id);return false;}
   float factor=height/bounds.size.y;Vector3 bottom=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
   content.localScale=Vector3.one*factor;content.localPosition=-bottom*factor;
   anchor.transform.position=new Vector3(p.x,Ground(p.x,p.y),p.y);anchor.transform.rotation=Quaternion.Euler(0,angle,0);
   foreach(var r in renderers){var old=r.sharedMaterials;var replacement=new Material[old.Length];for(int i=0;i<old.Length;i++)replacement[i]=ModelMaterial(artId,old[i],i);r.sharedMaterials=replacement;r.enabled=true;if(id=="fruit_tree")DetailRegisterFruit(r,old);}
   if(id.StartsWith("house_")||id=="bench"){
    Bounds world=renderers[0].bounds;foreach(var rr in renderers)world.Encapsulate(rr.bounds);
    blockers.Add(world);
   }else if(id=="tree"||id=="tree_alt"||id=="pine"||id=="fruit_tree"){
    var obstacle=new Bounds(anchor.transform.position+Vector3.up,new Vector3(.65f,2,.65f));blockers.Add(obstacle);RegisterGatherNode(anchor.transform,obstacle,true,false,id,height,angle);if(id!="fruit_tree")RegisterTreeLod(artId,prefab,renderers,anchor.transform.position);
   }else if(id=="mineable_rock"||id=="copper_rock"){
    var obstacle=new Bounds(anchor.transform.position+Vector3.up*.4f,new Vector3(.90f,.80f,.90f));blockers.Add(obstacle);RegisterGatherNode(anchor.transform,obstacle,false,bakedOre,id,height,angle,forcedIron);
   }else if(id=="river_stones"){
    blockers.Add(new Bounds(anchor.transform.position, new Vector3(.55f,.4f,.55f)));
   }
   return true;
  }
  bool Free(Vector2 p,float radius){if(DevCityReserved(p.x,p.y,radius*.5f))return false;if(GoldenRuinReserved(new Vector3(p.x,0,p.y),radius*.45f))return false;if(Bank(p.x,p.y)<3||Path(p.x,p.y))return false;return !occupied.AnyWithin(p,radius);}
  void Populate(){
   if(ProceduralIsland){PopulateProceduralIsland();return;}
   var rng=new System.Random(731+worldMap*173);
   void Add(string id,float x,float z,float h,float angle){var p=new Vector2(x,z);if(Model(id,p,h,angle))occupied.Add(p);}
   if(worldMap==0){
   Add("house_628693",-9,5,3.7f,180);Add("house_b76349",-13,-2,3.5f,0);Add("house_577453",1,8,3.6f,180);
   Add("bench",-5,4,.75f,180);Add("bench",-1,-4,.75f,90);
   // Accent gardens by the houses, avoiding the walkable path.
   foreach(var p in new[]{new Vector2(-10.9f,3),new Vector2(-7.2f,3.1f),new Vector2(-14.8f,-.5f),new Vector2(2.8f,6.1f)}){
    if(Bank(p.x,p.y)>3&&PathDistance(p.x,p.y)>1.45f&&ArtPrefab("shrub")!=null)Model("shrub",p,.65f,rng.Next(360));
    for(int j=0;j<3;j++){var q=p+new Vector2(j*.26f-.26f,-.55f);if(Bank(q.x,q.y)>3&&PathDistance(q.x,q.y)>1.4f)Model("wildflowers",q,.31f,rng.Next(360));}
   }
   }
   int treeAttempts=WebDemo?120:worldMap==1?550:worldMap==3?200:worldMap==4?300:410;
   float spacing=worldMap==1?2.55f:worldMap==3?4.1f:3.1f;
   for(int i=0;i<treeAttempts;i++){
    float x=(float)(rng.NextDouble()*76-38),z=(float)(rng.NextDouble()*60-30);var p=new Vector2(x,z);
    float density=Mathf.PerlinNoise(x*.065f+12,z*.065f+9);
    if(p.magnitude<(worldMap==3?10f:5.8f)||!Free(p,spacing)||rng.NextDouble()>density+.19f)continue;
    Add(z>12&&x<0?"pine":i%5==0?"fruit_tree":i%3==0&&ArtPrefab("tree_alt")!=null?"tree_alt":"tree",x,z,2.6f+(float)rng.NextDouble()*1.3f,rng.Next(0,360));
   }
   // Small flower groups along the village trails and in clearings, rather than evenly scattered single plants.
   for(int i=0;i<(WebDemo?45:115);i++){
    float x=(float)(rng.NextDouble()*65-32.5),z=(float)(rng.NextDouble()*49-24.5);var p=new Vector2(x,z);
    if(!Free(p,1.2f)||Mathf.PerlinNoise(x*.14f+15,z*.14f+28)<.42f)continue;
    int count=2+rng.Next(3);for(int j=0;j<count;j++){
     var q=p+new Vector2((float)rng.NextDouble()-.5f,(float)rng.NextDouble()-.5f)*1.3f;
     if(Free(q,.9f))Model("wildflowers",q,.24f+(float)rng.NextDouble()*.17f,rng.Next(0,360));
    }
   }
   // Blender-made shrub variants are optional until the art workflow has completed.
   if(ArtPrefab("shrub")!=null)for(int i=0;i<(WebDemo?35:105);i++){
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
   var rng=new System.Random(1801+worldMap*173);
   int zChunks=LargeIsland?10:7,xChunks=LargeIsland?12:8;
   // Mesh.Set* copies data; retain scratch buffers across chunks, not the mesh data.
   var v=new List<Vector3>(800);var u=new List<Vector2>(800);var c=new List<Color>(800);var t=new List<int>(1000);
   for(int cz=-zChunks;cz<zChunks;cz++)for(int cx=-xChunks;cx<xChunks;cx++){
    v.Clear();u.Clear();c.Clear();t.Clear();
    for(int j=0;j<80;j++){
     float x=(cx+(float)rng.NextDouble())*8,z=(cz+(float)rng.NextDouble())*8;
     if(GoldenRuinReserved(new Vector3(x,0,z))||Bank(x,z)<2.7f||BeachGrass(x,z)<.80f||PathDistance(x,z)<1.3f||Mathf.PerlinNoise(x*.29f+80,z*.29f+80)<(ProceduralIsland?GrassThreshold(x,z):.39f))continue;
     var p=new Vector2(x,z);if(occupied.AnyWithinSquared(p,.8f))continue;
     for(int blade=0;blade<3;blade++){
      float a=(float)rng.NextDouble()*Mathf.PI*2,w=.028f+(float)rng.NextDouble()*.025f,h=.11f+(float)rng.NextDouble()*.20f;
      float bx=x+((float)rng.NextDouble()-.5f)*.22f,bz=z+((float)rng.NextDouble()-.5f)*.22f;
      float y=Ground(bx,bz)+.016f;var basePos=new Vector3(bx,y,bz);var right=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*w;var bend=new Vector3(-right.z,0,right.x)*1.4f;
      int k=v.Count;v.Add(basePos-right);v.Add(basePos+right);v.Add(basePos+Vector3.up*h+bend);
      u.Add(Vector2.zero);u.Add(Vector2.right);u.Add(new Vector2(.5f,1));
      var root=(Color.Lerp(BiomeTerrainColor(x,z,.12f),C("879b61"),.18f)*.76f).linear;var tip=Color.Lerp(BiomeTerrainColor(x,z,.65f+(float)rng.NextDouble()*.35f),C("bbc68b"),.22f).linear;c.Add(root);c.Add(root);c.Add(tip);
      t.Add(k);t.Add(k+2);t.Add(k+1);
      // Sparse meadow blooms share the grass chunk, wind and seasonal shading.
      if(blade==0&&j%13==0&&Mathf.PerlinNoise(x*.18f,z*.18f)>.53f){
       var center=v[k+2];var petal=(j%2==0?C("e8bfad"):C("ece1b7")).linear;
       int first=v.Count;
       for(int n=0;n<6;n++){
        float angle=n*Mathf.PI/3;float radius=n%2==0?.060f:.035f;
        v.Add(center+new Vector3(Mathf.Cos(angle)*radius,n%2==0?.018f:0,Mathf.Sin(angle)*radius));
        c.Add(petal);u.Add(Vector2.up);
       }
       for(int n=1;n<5;n++){t.Add(first);t.Add(first+n+1);t.Add(first+n);}
      }
     }
    }
    if(v.Count==0)continue;var mesh=new Mesh{name="Grass chunk"};mesh.SetVertices(v);mesh.SetUVs(0,u);mesh.SetColors(c);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
    var bounds=mesh.bounds;bounds.Expand(.2f);mesh.bounds=bounds;
    reliefGrass.Add(mesh);var o=MeshObject("Meadow detail",mesh,m);o.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    RegisterStreamGrass(o,mesh,m);
   }
  }
  Material AvatarMaterial(string color){
   if(materials.TryGetValue("avatar/"+color,out var existing))return existing;
   var m=Copy("LandscapeLit");m.SetColor("_BaseColor",C(color));m.SetFloat("_Smoothness",.18f);m.enableInstancing=true;materials["avatar/"+color]=m;return m;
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
   if(TryApprovedCharacter()){player.rotation=Quaternion.Euler(0,180,0);return;}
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
   if(!BridgeDeckAt(p,out _)&&Bank(p.x,p.z)<.95f&&!(ProceduralIsland&&Island.fullRiver&&Island.FordBlend(p.x,p.z)>.80f))return false;
   return !blockers.IntersectsCircle(p,PlayerRadius);
  }
  float UiScale=>Mathf.Max(.1f,Screen.height/720f);
  Vector2 MoveCenter(){
   Rect safe=Screen.safeArea;float k=UiScale;
   return TouchCenter(0);
  }
  Vector2 RunCenter(){
   Rect safe=Screen.safeArea;float k=UiScale;
   return TouchCenter(1);
  }
  void ReadTouch(){
   stick=Vector2.zero;running=false;if(!TouchControls){moveFinger=runFinger=-1;return;}bool moveSeen=false,runSeen=false;float k=UiScale;
   for(int ti=0;ti<Input.touchCount;ti++){var t=Input.GetTouch(ti);
    if(BagTouch(t.fingerId,t.position,t.phase))continue;
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){if(t.fingerId==moveFinger)moveFinger=-1;if(t.fingerId==runFinger)runFinger=-1;continue;}
    if(t.phase==TouchPhase.Began){
     if(Vector2.Distance(t.position,SoundCenter())<38*k){ToggleSound();continue;}
     if(BuildEntryPointer(t.position))return;
     if(GatherPointer(t.position)){if(npcDialogue!=null||fishingShopOpen||requestBoardOpen)return;continue;}
     if(runFinger<0&&Vector2.Distance(t.position,RunCenter())<70*k)runFinger=t.fingerId;
     else if(moveFinger<0&&CanStartMove(t.position)){moveFinger=t.fingerId;dynamicOrigin=t.position;}
    }
    if(t.fingerId==moveFinger){moveSeen=true;stick=Vector2.ClampMagnitude((t.position-ActiveMoveCenter())/(62*k),1);}
    if(t.fingerId==runFinger){runSeen=true;running=true;}
   }
   if(!moveSeen)moveFinger=-1;if(!runSeen)runFinger=-1;
   if(stick.magnitude<.12f)stick=Vector2.zero;
  }
  void CameraPose(bool immediate){
   Vector3 target=buildOpen?buildFocus:player.position+Vector3.up*.75f;
   float blend=immediate?1:1-Mathf.Exp(-Time.deltaTime*12);
   focus=Vector3.Lerp(focus,target,blend);
   cam.orthographicSize=Mathf.Lerp(cam.orthographicSize,studioLot!=null?3.65f:buildOpen?9f:6.15f,blend);
   buildTilt=Mathf.Lerp(buildTilt,buildOpen&&studioLot==null?1f:0f,blend);
   cam.transform.position=focus+Vector3.Lerp(new Vector3(0,8.4f,-15.8f),new Vector3(0,17.5f,-2.7f),buildTilt);
   cam.transform.rotation=Quaternion.LookRotation(focus-cam.transform.position,Vector3.up);
  }
  void Update(){
   if(interiorPendingRequests.Count!=0)DrainInteriorPendingRequests();
   if(player==null||cam==null)return;
   if(DeveloperWorld&&Input.GetKeyDown(KeyCode.F8))ToggleDecorInstancing();
   if(DeveloperWorld&&Input.GetKeyDown(KeyCode.F9))ToggleExternalStreaming();
   if(cinematicActive){UpdateCinematic();return;}
   if(WebDemo&&TouchControls&&Screen.height>Screen.width){
    stick=Vector2.zero;running=false;moveFinger=runFinger=-1;actionQueued=false;CancelBagDrag();return;
   }
   if(demoFinished){UpdateDemoEnd();return;}
   UpdateAlphaMetrics();UpdateDevPerformance();
   if(titleOpen){UpdateTitle();return;}
   if(Input.GetKeyDown(KeyCode.H))SetGameHudHidden(!gameHudHidden);
   if(treasureReceiptOpen){UpdateTreasureReceipt();return;}
   if(CanoeActive){if(!UpdatePauseInput())UpdateCanoe();return;}
   if(HomeInside||homeTransition!=0){HomeTick();return;}
   if(requestBoardOpen){UpdateRequestBoard();return;}
   if(SpecialistOpen){UpdateSpecialist();return;}
   if(eventShopOpen){UpdateEventShop();return;}
    if(UpdateSleepInput())return;
    if(UpdatePauseInput())return;
   if(fishingShopOpen){UpdateFishingShop();return;}
   if(npcDialogue!=null){UpdateNpcDialogue();return;}
   TickVillageProgress();
   if(TickRequestIntro(Mathf.Min(Time.unscaledDeltaTime,.05f)))return;
   UpdateAlphaGuide();
   if(buildOpen){UpdateBuildInput();float step=Mathf.Min(Time.deltaTime,.05f);AnimateLivingPlayer(0,step);UpdateWeather(step);UpdateRoots(step);if(demoFinished)return;UpdateEvents(step);UpdateLivingWorld(step);UpdateNpcs(step);return;}
   ReadTouch();
    if(homeTransition!=0)return;
    if(sleepStage!=0)return;
   if(npcDialogue!=null||fishingShopOpen||requestBoardOpen)return;
   if(Input.GetKeyDown(KeyCode.B)&&!inventoryOpen&&!craftOpen&&!journalOpen&&fishingState==0){if(!buildOpen)OpenBuild();return;}
   if(buildOpen)return;
   var keys=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),
    (Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
   Vector2 d=inventoryOpen||craftOpen||journalOpen||fishingState>0?Vector2.zero:Vector2.ClampMagnitude(keys+stick,1);
   running=running||Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
   Vector3 direction=new Vector3(d.x,0,d.y);float dt=Mathf.Min(Time.deltaTime,.05f);
   Vector3 pos=player.position,start=pos,delta=direction*(running?RunSpeed*(carrotBuff>0?1.25f:1f):WalkSpeed)*dt;
   if(delta.x!=0){Vector3 p=pos+new Vector3(delta.x,0,0);if(Walkable(p)&&!NpcBlocksPlayer(p,pos))pos=p;}
   if(delta.z!=0){Vector3 p=pos+new Vector3(0,0,delta.z);if(Walkable(p)&&!NpcBlocksPlayer(p,pos))pos=p;}
   if(pos.x!=start.x||pos.z!=start.z){pos.y=WalkingGround(pos)+.025f;player.position=pos;}
   if(direction.sqrMagnitude>.001f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(direction),1-Mathf.Exp(-dt*18));
   float moved=new Vector2(pos.x-start.x,pos.z-start.z).magnitude;
   if(Input.GetKeyDown(KeyCode.M))ToggleSound();
   AnimateLivingPlayer(moved,dt);
   using(perfGatheringMarker.Auto())UpdateGathering(dt);
   if(CanoeActive||sleepStage!=0||homeTransition!=0||requestBoardOpen)return;
   using(perfWeatherMarker.Auto())UpdateWeather(dt);
   using(perfRootsMarker.Auto())UpdateRoots(dt);if(demoFinished)return;
   using(perfEventsMarker.Auto())UpdateEvents(dt);
   using(perfWildlifeMarker.Auto())UpdateWildlife(dt);
   using(perfNpcsMarker.Auto())UpdateNpcs(dt);
   using(perfLivingMarker.Auto())UpdateLivingWorld(dt);

  }
  void LateUpdate(){if(player!=null&&cam!=null){if(!CanoeActive)TickTreasure();if(demoFinished){RenderToolkit();return;}if(HomeInside){HomeCamera(false);UpdateWaterCameraCopy();}else {if(!cinematicActive&&!titleOpen&&pausePage==0)CameraPose(false);using(perfStreamingMarker.Auto())UpdateExternalStreaming();using(perfTreeMarker.Auto())UpdateTreeLods();using(perfWaterMarker.Auto())UpdateRealWater();}using(perfResidentMarker.Auto())UpdateResidentMeshDetail();using(perfInstancingMarker.Auto())RenderDecorInstancing();using(perfUiMarker.Auto())RenderToolkit();}}
  void OnApplicationFocus(bool hasFocus){if(!hasFocus){ResetCinemaTouch();buildFinger=-999;CancelBagDrag();moveFinger=runFinger=-1;stick=Vector2.zero;running=false;if(!titleOpen)SaveRoots();}}
  void DrawGameUI(){
   if(cinematicActive){DrawCinemaUI();return;}
   float k=UiScale;
   if(demoFinished){DrawDemoEnd();return;}
   if(titleOpen){DrawTitle();return;}
   if(treasureReceiptOpen){DrawTreasureReceipt();return;}
    if(pausePage!=0){DrawPauseUI();return;}
    if(CanoeActive){DrawCanoeHUD();return;}
    if(sleepStage!=0){DrawSleepUI();return;}
   if(requestBoardOpen){DrawRequestBoard();return;}
   if(SpecialistOpen){DrawSpecialist();return;}
   if(HomeInside){if(npcDialogue!=null)DrawNpcDialogue();else if(fishingShopOpen)DrawFishingShop();else HomeDraw();return;}
   if(buildOpen){DrawBuildHUD();return;}
   if(fishingShopOpen){DrawFishingShop();return;}
    if(eventShopOpen){DrawEventShop();return;}
   if(npcDialogue!=null){DrawNpcDialogue();return;}
   if(requestBoardIntroPhase!=0){DrawRequestIntro();return;}
   // Hide only passive HUD rendering; input uses the original hit areas.
   // Keep opened panels readable.
   if(gameHudHidden){
    if(inventoryOpen)BagHUD();
    else if(craftOpen)RootsHUD();
    else if(journalOpen)WildHUD();
    return;
   }
   Rect safe=Screen.safeArea;float x=safe.xMin/k+18,y=(Screen.height-safe.yMax)/k+12;
   var status=new Rect(x,y,204,76);
   UiBox(status,new Color(.13f,.23f,.19f,.88f),14);
   UiLabel(new Rect(x+14,y+2,176,27),(DeveloperWorld?"TESTE • Dia ":"Dia ")+day,uiHeading);
   UiLabel(new Rect(x+14,y+29,176,19),alphaMetrics,uiSecondary);
   DrawVillageWallet(x,y);DrawFarmBuffs(x,y);DrawTreasureHUD();
   if(TouchControls){
    Vector2 sound=GatherGuiPoint(SoundCenter());
    UiControl(sound,32,"sound",33,!soundMuted);
    if(soundMuted)UiLabel(new Rect(sound.x-35,sound.y+15,70,19),"Mudo",uiSmall);
    Vector2 a=GatherGuiPoint(ActiveMoveCenter()),b=GatherGuiPoint(RunCenter());
    if(!dynamicStick||moveFinger>=0){Circle(a,74,new Color(.10f,.19f,.15f,.25f));
    Circle(a,70,new Color(.92f,.94f,.86f,.09f));
    Circle(a+new Vector2(stick.x,-stick.y)*47,27,new Color(.95f,.97f,.91f,.78f));
    }UiControl(b,52,"run",46,running);
   }else if(!inventoryOpen&&!craftOpen&&!journalOpen){
    float w=Mathf.Min(750,safe.width/k-32),cx=safe.center.x/k;
    UiLabel(new Rect(cx-w/2,(Screen.height-safe.yMin)/k-115,w,22),"WASD • Shift correr • E interagir • Espaço usar • 1–6 equipar",uiSmall);
    UiLabel(new Rect(cx-w/2,(Screen.height-safe.yMin)/k-95,w,22),"I mochila • C criar • J diário • B construir • Esc pausa • M som • H HUD",uiSmall);
   }
   WeatherHUD();DrawBiomeHUD();GatherHUD();if(TouchControls)DrawPauseEntry();DrawEventHUD();
   if(!inventoryOpen&&!craftOpen&&!journalOpen&&fishingState==0){if(TouchControls)DrawBuildEntry();if(!DrawVillageProgress())DrawAlphaGuide();DrawResidentSocial();DrawRequestPrompt();DrawGoldenRuinPrompt();DrawNpcPrompt();DrawSleepPrompt();HomeDoorHUD();}
  }

  // Construction blueprint — Figma 4:2. Screen layout uses the shared dark-green UI tokens.
  bool buildOpen;
  float buildTilt,buildScroll;
  int buildCategory,buildSelected=-1,buildRotation,buildFinger=-999,buildGesture;
  Vector2 buildStart,buildLast;
  bool buildDragged;
  Vector3 buildFocus;
  Vector2Int buildCell,buildGridCenter=new Vector2Int(int.MinValue,int.MinValue);
  GameObject buildGrid,buildPreview,buildGhost;
  int buildGhostId=-1;
  Mesh buildGridMesh,buildPreviewMesh;
  Material buildGridMaterial,buildValidMaterial,buildInvalidMaterial;
  readonly string[] buildCategories={"Todos","Móveis","Decoração","Construção","Utilidades","Caminhos"};
  readonly string[] buildCategoryIcons={"craft","stool","planter","fence","bench","path_flower_dirt"};
  readonly int[] buildItemIds={34,35,36,11,HouseLotId,SleepingBagId,60,61,62,63,64,BridgeId,HomeLotId,ApiaryId,PierId,PirateFlagId,FakeChestId,RequestBoardId,CottageFirst+0,CottageFirst+1,CottageFirst+2,CottageFirst+3,CottageFirst+4,CottageFirst+5,CottageFirst+6,CottageFirst+7,CottageFirst+8,CottageFirst+9,CottageFirst+10,CottageFirst+11,CottageFirst+12,CottageFirst+13,CottageFirst+14,CottageFirst+15,CottageFirst+16,CottageFirst+17,CottageFirst+18,CottageFirst+19,CottageFirst+20,CottageFirst+21,CottageFirst+22,CottageFirst+23,CottageFirst+24,CottageFirst+25,CottageFirst+26,CottageFirst+27,CottageFirst+28,CottageFirst+29,CottageFirst+30,CottageFirst+31,CottageFirst+32,CottageFirst+33,CottageFirst+34,CottageFirst+35,CottageFirst+36,CottageFirst+37,CottageFirst+38,CottageFirst+39,CottageFirst+40,CottageFirst+41,CottageFirst+42,CottageFirst+43,CottageFirst+44,CottageFirst+45,CottageFirst+46,CottageFirst+47,CottageFirst+48,CottageFirst+49,CottageFirst+50,PaintPathFirst,PaintPathFirst+1,PaintPathLast,CreativeFirst+0,CreativeFirst+1,CreativeFirst+2,CreativeFirst+3,CreativeFirst+4,CreativeFirst+5,CreativeFirst+6,CreativeFirst+7,CreativeFirst+8,CreativeFirst+9,CreativeFirst+10,CreativeFirst+11,CreativeFirst+12,CreativeFirst+13,CreativeFirst+14,CreativeFirst+15,CreativeFirst+16,CreativeFirst+17,CreativeFirst+18,CreativeFirst+19,CreativeFirst+20,CreativeFirst+21,CreativeFirst+22,CreativeFirst+23,CreativeFirst+24,CreativeFirst+25,CreativeFirst+26,CreativeFirst+27,CreativeFirst+28};
  bool BuildItem(int id)=>PaintPathItem(id)||id==11||id>=34&&id<=36||id==HouseLotId||id==HomeLotId||id==SleepingBagId||DeckItem(id)||id==ApiaryId||VillageDecor(id);
  int BuildItemCategory(int id)=>PaintPathItem(id)?5:id==34||id==SleepingBagId||id==60?1:id==35||id==ApiaryId||VillageDecor(id)?2:id==36||id==HouseLotId||id==HomeLotId||DeckItem(id)?3:4;
  Vector2 BuildEntryCenter()=>TouchCenter(6);
  bool BuildEntryPointer(Vector2 p){
   if(!TouchControls)return false;
   if(inventoryOpen||craftOpen||journalOpen||fishingState>0)return false;
   if(Vector2.Distance(p,BuildEntryCenter())>40*UiScale)return false;
   OpenBuild();return true;
  }
  void DrawBuildEntry(){
   var p=GatherGuiPoint(BuildEntryCenter());UiControl(p,38,"buildmode",34);
   UiLabel(new Rect(p.x-65,p.y+40,130,22),"Construir",uiSmall);
  }
  void OpenBuild(int item=-1){
   if(fairRoot!=null)CloseFair();
   if(buildOpen)return;
   CancelFishing();CancelBagDrag();inventoryOpen=craftOpen=journalOpen=false;
   moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;pendingBench=false;pendingCraft=-1;
   landscapeTool=0;buildOpen=true;buildCategory=PaintPathItem(item)?5:0;buildScroll=0;buildRotation=0;buildSelected=BuildItem(item)&&ItemCount(item)>0?item:-1;
   buildFocus=player.position;buildCell=TargetCell();
   if(buildSelected<0)foreach(int id in buildItemIds)if(ItemCount(id)>0){buildSelected=id;break;}
   InitBuildVisuals();RefreshBuildVisuals();
  }
  void CloseBuild(){editingSign=null;EndStudio(false);ClearPaintPathPreview();HideBridgeGhost();buildOpen=false;buildFinger=-999;buildGesture=0;buildGrid.SetActive(false);buildPreview.SetActive(false);if(buildGhost!=null)buildGhost.SetActive(false);SaveRoots();}
  Material BuildMaterial(string hex){
   var m=Copy("LandscapeLit");m.name="Blueprint "+hex;var color=C(hex);
   if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);if(m.HasProperty("_Color"))m.SetColor("_Color",color);
   return m;
  }
  void InitBuildVisuals(){
   if(buildGrid==null){
    buildGridMaterial=BuildMaterial("7caab2");buildValidMaterial=BuildMaterial("9acf91");buildInvalidMaterial=BuildMaterial("d66a63");
    buildGridMesh=new Mesh{name="Blueprint terrain grid"};buildGrid=MeshObject("Construction grid",buildGridMesh,buildGridMaterial);
    buildPreviewMesh=new Mesh{name="Blueprint footprint"};buildPreview=MeshObject("Construction selection",buildPreviewMesh,buildValidMaterial);
    foreach(var o in new[]{buildGrid,buildPreview}){var r=o.GetComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;}
   }
   buildGrid.SetActive(true);buildGridCenter=new Vector2Int(int.MinValue,int.MinValue);
  }
  Vector3 GridPoint(float x,float z,float lift=.045f)=>new Vector3(x,Ground(x,z)+lift,z);
  void RefreshBuildVisuals(){
   var center=new Vector2Int(Mathf.RoundToInt(buildFocus.x),Mathf.RoundToInt(buildFocus.z));
   if(center!=buildGridCenter){
    buildGridCenter=center;var verts=new List<Vector3>();var indices=new List<int>();const int range=19;
    for(int z=center.y-range;z<=center.y+range;z++)for(int x=center.x-range;x<=center.x+range;x++){
     if(Bank(x,z)<1.1f)continue;
     if(Bank(x+1,z)>1.1f){indices.Add(verts.Count);verts.Add(GridPoint(x-.5f,z-.5f));indices.Add(verts.Count);verts.Add(GridPoint(x+.5f,z-.5f));}
     if(Bank(x,z+1)>1.1f){indices.Add(verts.Count);verts.Add(GridPoint(x-.5f,z-.5f));indices.Add(verts.Count);verts.Add(GridPoint(x-.5f,z+.5f));}
    }
    buildGridMesh.Clear();buildGridMesh.SetVertices(verts);var normals=new Vector3[verts.Count];for(int i=0;i<normals.Length;i++)normals[i]=Vector3.up;buildGridMesh.normals=normals;buildGridMesh.SetIndices(indices,MeshTopology.Lines,0);buildGridMesh.RecalculateBounds();
   }
   ClearPaintPathPreview();
   if(landscapeTool!=0){
    HideBridgeGhost();if(buildGhost!=null)buildGhost.SetActive(false);buildPreview.SetActive(true);
    var n=new Vector2Int(Mathf.RoundToInt(buildCell.x*.5f),Mathf.RoundToInt(buildCell.y*.5f));int cx0=n.x*2,cz0=n.y*2;
    buildPreviewMesh.Clear();buildPreviewMesh.vertices=new[]{GridPoint(cx0-1,cz0-1,.07f),GridPoint(cx0-1,cz0+1,.07f),GridPoint(cx0+1,cz0+1,.07f),GridPoint(cx0+1,cz0-1,.07f)};
    buildPreviewMesh.SetIndices(new[]{0,1,1,2,2,3,3,0},MeshTopology.Lines,0);buildPreviewMesh.RecalculateBounds();
    buildPreview.GetComponent<MeshRenderer>().sharedMaterial=ReliefAllowed(n)?buildValidMaterial:buildInvalidMaterial;return;
   }
   bool painting=PaintPathItem(buildSelected);
   buildPreview.SetActive(buildSelected>=0&&(painting||ItemCount(buildSelected)>0));
   if(buildSelected<0||!painting&&ItemCount(buildSelected)<=0){HideBridgeGhost();if(buildGhost!=null)buildGhost.SetActive(false);return;}
   if(DeckItem(buildSelected)){RefreshBridgeGhost();return;}
   HideBridgeGhost();if(painting){if(buildGhost!=null)buildGhost.SetActive(false);ShowPaintPathPreview();}else RefreshBuildGhost();
   float hx=buildSelected==11&&buildRotation%2==0 ? .55f : .5f,hz=buildSelected==11&&buildRotation%2!=0 ? .55f : .5f;
   if(buildSelected==HouseLotId||buildSelected==HomeLotId){hx=2f;hz=2f;}
    if(buildSelected==SleepingBagId){hx=buildRotation%2==0?.5f:1f;hz=buildRotation%2==0?1f:.5f;}
   if(VillageDecor(buildSelected)){var half=DecorHalf(buildSelected,buildRotation);hx=half.x;hz=half.y;}
   float x0=buildCell.x-hx,z0=buildCell.y-hz,x1=buildCell.x+hx,z1=buildCell.y+hz;
   var v=new List<Vector3>();var tri=new List<int>();
   // Outline and translucent-looking footprint without a costly transparent material.
   Action<float,float,float,float> strip=(a,b,c,d)=>{int i=v.Count;v.Add(GridPoint(a,b,.075f));v.Add(GridPoint(a,d,.075f));v.Add(GridPoint(c,b,.075f));v.Add(GridPoint(c,d,.075f));tri.AddRange(new[]{i,i+1,i+2,i+2,i+1,i+3});};
   strip(x0,z0,x1,z0+.065f);strip(x0,z1-.065f,x1,z1);strip(x0,z0,x0+.065f,z1);strip(x1-.065f,z0,x1,z1);
   float cx=buildCell.x,cz=buildCell.y;strip(cx-.12f,cz-.12f,cx+.12f,cz+.12f);
   if(buildRotation%2==0)strip(cx-.025f,cz+.1f,cx+.025f,cz+.41f);else strip(cx+.1f,cz-.025f,cx+.41f,cz+.025f);
   buildPreviewMesh.Clear();buildPreviewMesh.SetVertices(v);buildPreviewMesh.SetTriangles(tri,0);buildPreviewMesh.RecalculateNormals();buildPreviewMesh.RecalculateBounds();buildPreview.GetComponent<MeshRenderer>().sharedMaterial=BuildCanPlace()?buildValidMaterial:buildInvalidMaterial;
  }
  void RefreshBuildGhost(){
   if(buildGhost==null||buildGhostId!=buildSelected){
    if(buildGhost!=null)Destroy(buildGhost);
    buildGhost=new GameObject("Construction object preview");buildGhost.transform.SetParent(landscape,false);buildGhostId=buildSelected;
    Action<Vector3,Vector3> piece=(pos,size)=>{
     var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.transform.SetParent(buildGhost.transform,false);o.transform.localPosition=pos;o.transform.localScale=size;
     var col=o.GetComponent<Collider>();if(col!=null)col.enabled=false;var r=o.GetComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
    };
    if(buildSelected==ApiaryId){if(!LoadHouseMesh(buildGhost.transform,"apiary"))piece(new Vector3(0,.55f,0),new Vector3(1,1.1f,.8f));}
    else if(VillageDecor(buildSelected)){RenderVillageDecor(buildSelected,buildGhost.transform);}
    else if(buildSelected==HouseLotId||buildSelected==HomeLotId){piece(new Vector3(0,.12f,0),new Vector3(3.9f,.24f,3.9f));piece(new Vector3(0,1.25f,0),new Vector3(2.9f,2.1f,2.7f));}
    else if(buildSelected==SleepingBagId){piece(new Vector3(0,.10f,0),new Vector3(.75f,.20f,1.55f));piece(new Vector3(0,.22f,.52f),new Vector3(.60f,.16f,.40f));}
     else if(buildSelected==11||buildSelected==34){
     bool bench=buildSelected==11;float h=bench ? .7f : .48f,w=bench ? 1.05f : .7f;
     piece(new Vector3(0,h,0),new Vector3(w,.13f,.6f));
     for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)piece(new Vector3(x*w*.37f,h*.45f,z*.21f),new Vector3(.11f,h*.9f,.11f));
    }else if(buildSelected==35){
     piece(new Vector3(0,.17f,0),new Vector3(.72f,.34f,.54f));
     for(int i=-1;i<=1;i++)piece(new Vector3(i*.19f,.42f,0),new Vector3(.12f,.24f,.12f));
    }else if(buildSelected==36){
     for(int i=-1;i<=1;i+=2)piece(new Vector3(i*.38f,.43f,0),new Vector3(.13f,.86f,.15f));
     for(int i=0;i<2;i++)piece(new Vector3(0,.28f+i*.34f,0),new Vector3(.9f,.12f,.11f));
    }
   }
   buildGhost.SetActive(ItemCount(buildSelected)>0);
   buildGhost.transform.position=CellPoint(buildCell);buildGhost.transform.localRotation=Quaternion.Euler(0,90*buildRotation,0);
   var mat=BuildCanPlace()?buildValidMaterial:buildInvalidMaterial;
   foreach(var r in buildGhost.GetComponentsInChildren<MeshRenderer>())r.sharedMaterial=mat;
  }
  bool BuildCanPlace(){
   if(PaintPathItem(buildSelected))return BrushCost(buildSelected,buildCell)>0;
   if(DeckItem(buildSelected))return BridgeCanPlace();
   if(!BuildItem(buildSelected)||ItemCount(buildSelected)<=0||farm.ContainsKey(buildCell)||!SoilValid(buildCell))return false;
   Vector3 p=CellPoint(buildCell);
   if(buildSelected==HomeLotId)return !houseLots.Exists(lot=>lot.resident==HomeOwner)&&HouseLotValid(p,buildRotation);
   if(buildSelected==HouseLotId)return HouseLotValid(p,buildRotation);
   if(buildSelected==ApiaryId){for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){var q=p+new Vector3(x*.55f,0,z*.55f);if(!Walkable(q)||Bank(q.x,q.z)<1.5f||Mathf.Abs(Ground(q.x,q.z)-p.y)>.3f)return false;} }
    if(buildSelected==SleepingBagId)return SleepingBagValid(p,buildRotation);
   if(VillageDecor(buildSelected))return VillageDecorValid(buildSelected,p,buildRotation);
   if(GatherDistance(p,player.position)<1.05f||NpcNearPoint(p,1.05f))return false;
   if(gatherDrops.AnyWithin(p,.8f))return false;
   return true;
  }
  void ConfirmBuild(){
   if(!BuildCanPlace()){NotifyGather("Local indisponível");return;}
   if(PaintPathItem(buildSelected)){CommitPaintPath(buildSelected,buildCell);RefreshBuildVisuals();return;}
   int id=buildSelected;var p=CellPoint(buildCell);
   if(DeckItem(id)){if(!FindSelectedDeck(out var bridge)){NotifyGather(id==PierId?"Escolha a praia e gire o píer para o mar":"Escolha um trecho de rio entre duas margens");return;}PlaceWoodenBridge(bridge);SetCount(id,ItemCount(id)-1);HideBridgeGhost();}
   else {SetCount(id,ItemCount(id)-1);
   if(id==11)PlaceBench(p,buildRotation);else if(id==HouseLotId||id==HomeLotId)PlaceHouseLot(p,buildRotation,id==HomeLotId);else PlaceCraft(id,p,buildRotation);}
   SyncBag();SaveRoots();PlayGather(pickupClip);
   if(ItemCount(id)==0){buildSelected=-1;foreach(int other in BuildList())if(ItemCount(other)>0){buildSelected=other;break;}}
   RefreshBuildVisuals();
  }
  Rect BuildDock(){
   var safe=Screen.safeArea;float k=UiScale,w=Mathf.Min(720,safe.width/k-288);w=Mathf.Max(260,w);
   return new Rect(safe.center.x/k-w/2,(Screen.height-safe.yMin)/k-180,w,156);
  }
  Rect BuildTab(Rect p,int i){float w=(p.width-20)/buildCategories.Length;return new Rect(p.x+10+i*w,p.y+8,w-4,42);}
  Rect BuildStrip(Rect p)=>new Rect(p.x+12,p.y+60,p.width-24,68);
  Rect BuildSlot(Rect p,int i){var r=BuildStrip(p);return new Rect(r.x+i*86-buildScroll,r.y,78,66);}
  Rect BuildExit(){var s=Screen.safeArea;return new Rect(s.xMax/UiScale-148,(Screen.height-s.yMax)/UiScale+24,124,48);}
  Rect BuildRotate(Rect p)=>new Rect(p.xMax+22,p.y+28,112,48);
  Rect BuildConfirm(Rect p)=>new Rect(p.xMax+22,p.y+86,112,60);
  readonly List<int> buildListScratch=new List<int>(128);
  List<int> BuildList(){var list=buildListScratch;list.Clear();foreach(int id in buildItemIds)if((ItemCount(id)>0||buildCategory==5&&PaintPathItem(id))&&(buildCategory==0||BuildItemCategory(id)==buildCategory))list.Add(id);return list;}
  void ClampBuildScroll(){ClampBuildScroll(BuildList().Count);}
  void ClampBuildScroll(int count){buildScroll=Mathf.Clamp(buildScroll,0,Mathf.Max(0,count*86-BuildStrip(BuildDock()).width));}
  void BuildTouch(int finger,Vector2 screen,TouchPhase phase){
   var point=GatherGuiPoint(screen);var p=BuildDock();var strip=BuildStrip(p);
   if(phase==TouchPhase.Began){
    if(ReliefButton(3).Contains(point)&&studioLot==null){var sign=SelectedSign();if(sign!=null){editingSign=sign;signDraft=sign.sign;return;}}
    if(studioLot!=null){StudioTouch(point);return;}
    if(StudioLaunch().Contains(point)&&ReadyHouse(HomeOwner)!=null){BeginStudio();return;}
    if(buildFinger!=-999)return;
    if(landscapeTool==0&&PaintPathItem(buildSelected)&&ReliefButton(2).Contains(point)){pathRadius=(pathRadius+1)%3;RefreshBuildVisuals();return;}
    if(ReliefButton(0).Contains(point)){landscapeTool=(landscapeTool+1)%reliefLabels.Length;RefreshBuildVisuals();return;}

    if(BuildExit().Contains(point)){CloseBuild();return;}
    if(BuildRotate(p).Contains(point)){if(landscapeTool==0&&PaintPathItem(buildSelected))ErasePaintPath(buildCell);else buildRotation=(buildRotation+1)%4;RefreshBuildVisuals();return;}
    if(BuildConfirm(p).Contains(point)){if(landscapeTool!=0)Sculpt();else ConfirmBuild();return;}
    for(int i=0;i<buildCategories.Length;i++)if(BuildTab(p,i).Contains(point)){landscapeTool=0;buildCategory=i;buildScroll=0;var list=BuildList();if(!list.Contains(buildSelected))buildSelected=list.Count>0?list[0]:-1;RefreshBuildVisuals();return;}
    buildFinger=finger;buildStart=buildLast=point;buildDragged=false;buildGesture=strip.Contains(point)?1:p.Contains(point)?0:2;return;
   }
   if(finger!=buildFinger)return;
   if(phase==TouchPhase.Canceled){buildFinger=-999;return;}
   if(Vector2.Distance(point,buildStart)>7)buildDragged=true;
   Vector2 delta=point-buildLast;buildLast=point;
   if(phase==TouchPhase.Moved&&buildDragged){
    if(buildGesture==1){buildScroll-=delta.x;ClampBuildScroll();}
    else if(buildGesture==2){float scale=2*cam.orthographicSize/Mathf.Max(1,Screen.height/UiScale);buildFocus.x=Mathf.Clamp(buildFocus.x-delta.x*scale,LargeIsland?-Extent+2:-39,LargeIsland?Extent-2:39);buildFocus.z=Mathf.Clamp(buildFocus.z+delta.y*scale,LargeIsland?-Extent+2:-30,LargeIsland?Extent-2:30);buildFocus.y=Ground(buildFocus.x,buildFocus.z);}
    RefreshBuildVisuals();
   }
   if(phase==TouchPhase.Ended){
    if(!buildDragged&&buildGesture==1){var list=BuildList();for(int i=0;i<list.Count;i++){var slot=BuildSlot(p,i);if(slot.x>=strip.x-.1f&&slot.xMax<=strip.xMax+.1f&&slot.Contains(point)&&strip.Contains(point)){buildSelected=list[i];buildRotation=0;break;}}}
    if(!buildDragged&&buildGesture==2){
     Ray ray=cam.ScreenPointToRay(screen);float lo=0,hi=80;
     for(int i=0;i<18;i++){float mid=(lo+hi)*.5f;var q=ray.GetPoint(mid);float surface=Ground(q.x,q.z);if(buildSelected==BridgeId&&Inland(q.x,q.z)<0&&Coast(q.x,q.z)>1.5f)surface=Mathf.Max(surface,WaterY);if(q.y>surface)lo=mid;else hi=mid;}
     var hit=ray.GetPoint((lo+hi)*.5f);buildCell=new Vector2Int(Mathf.RoundToInt(hit.x),Mathf.RoundToInt(hit.z));
    }
    buildFinger=-999;RefreshBuildVisuals();
   }
  }
  void UpdateBuildInput(){
   if(editingSign!=null)return;
   if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.B)){CloseBuild();return;}
   if(studioLot==null&&Input.GetKeyDown(KeyCode.R)){if(landscapeTool==0&&PaintPathItem(buildSelected))ErasePaintPath(buildCell);else buildRotation=(buildRotation+1)%4;RefreshBuildVisuals();}
   if(studioLot==null&&Input.GetKeyDown(KeyCode.Return)){if(landscapeTool!=0)Sculpt();else ConfirmBuild();}
   for(int i=0;i<Input.touchCount&&buildOpen;i++){var t=Input.GetTouch(i);BuildTouch(t.fingerId,t.position,t.phase);}
   if(!TouchControls&&buildOpen){
    if(Input.GetMouseButtonDown(0))BuildTouch(-10,Input.mousePosition,TouchPhase.Began);
    else if(Input.GetMouseButtonUp(0))BuildTouch(-10,Input.mousePosition,TouchPhase.Ended);
    else if(Input.GetMouseButton(0))BuildTouch(-10,Input.mousePosition,TouchPhase.Moved);
    if(Input.mouseScrollDelta.y!=0){buildScroll-=Input.mouseScrollDelta.y*86;ClampBuildScroll();}
   }
  }
  void DrawBuildHUD(){
   if(studioLot!=null){DrawStudio();return;}
   if(ReadyHouse(HomeOwner)!=null){var studio=StudioLaunch();UiTile(studio);UiLabel(studio,"Fachada",uiSmall); }
   var safe=Screen.safeArea;float k=UiScale,x=safe.xMin/k+24,y=(Screen.height-safe.yMax)/k+24;
   UiBox(new Rect(x,y,300,68),UiPanelColor,16);
   UiLabel(new Rect(x+18,y+5,264,30),"Modo construção",uiHeading);
   UiLabel(new Rect(x+18,y+37,264,24),PaintPathItem(buildSelected)?"Toque no solo • pinte ou apague":buildSelected==PierId?"Toque na praia • gire para o mar":buildSelected==BridgeId?"Toque no rio • gire a ponte":"Toque no terreno • arraste a câmera",uiSecondary);
   if(SelectedSign()!=null){var button=ReliefButton(3);UiTile(button);UiLabel(button,"Texto da placa",uiSmall);}
   if(landscapeTool==0&&PaintPathItem(buildSelected)){var width=ReliefButton(2);UiTile(width);UiLabel(width,"Largura ×"+(pathRadius*2+1),uiSmall);}
   var tool=ReliefButton(0);UiTile(tool);UiLabel(tool,reliefLabels[landscapeTool],uiSmall);

   var exit=BuildExit();UiTile(exit);UiLabel(exit,"Sair  ×",uiRun);
   var p=BuildDock();UiPanel(p);
   for(int i=0;i<buildCategories.Length;i++){var t=BuildTab(p,i);bool selected=buildCategory==i;UiTile(t,selected);GatherIcon(buildCategoryIcons[i],new Vector2(t.x+18,t.center.y),24);UiLabel(new Rect(t.x+34,t.y,t.width-38,t.height),buildCategories[i],selected?uiDarkCenter:uiSmall);}
   var strip=BuildStrip(p);UiBox(new Rect(strip.x,strip.y-5,strip.width,2),UiAccentColor,0);
   var list=BuildList();ClampBuildScroll(list.Count);
   if(list.Count==0)UiLabel(strip,"Fabrique itens para construir",uiSecondary);
   for(int i=0;i<list.Count;i++){var r=BuildSlot(p,i);if(r.x<strip.x-.1f||r.xMax>strip.xMax+.1f)continue;int id=list[i];UiTile(r,id==buildSelected);GatherIcon(StackIcon(id),new Vector2(r.center.x,r.center.y-3),45);UiLabel(new Rect(r.xMax-30,r.yMax-21,28,18),UiStackNumber(ItemCount(id)),id==buildSelected?uiDarkCenter:uiSmall);}
   // Snap paging is not required: full slots appear as the horizontal finger scroll advances.
   UiLabel(new Rect(p.x+14,p.yMax-25,p.width*.48f,21),buildSelected>=0?StackName(buildSelected):"Nenhum item selecionado",uiSecondary);
   UiLabel(new Rect(p.center.x,p.yMax-25,p.width*.48f,21),"← Arraste para ver mais →",uiSmall);
   var rot=BuildRotate(p);UiTile(rot,landscapeTool!=0||!PaintPathItem(buildSelected)||PaintedPathAt(buildCell)!=0);UiLabel(rot,landscapeTool==0&&PaintPathItem(buildSelected)?"Apagar":"Girar",uiRun);
   var ok=BuildConfirm(p);bool valid=landscapeTool!=0?ReliefAllowed(new Vector2Int(Mathf.RoundToInt(buildCell.x*.5f),Mathf.RoundToInt(buildCell.y*.5f))):BuildCanPlace();UiTile(ok,valid);UiLabel(ok,landscapeTool!=0?"Aplicar":PaintPathItem(buildSelected)?"Pintar":"Colocar",valid?uiDarkCenter:uiSmall);
   if(buildSelected>=0){var pt=cam.WorldToScreenPoint(CellPoint(buildCell)+Vector3.up*.9f);if(pt.z>0){var gp=GatherGuiPoint(pt);var rr=new Rect(gp.x-64,gp.y-35,128,25);UiBox(rr,UiPanelColor,8);UiLabel(rr,valid?"Local disponível":PaintPathItem(buildSelected)?"Sem material / bloqueado":"Local ocupado",uiSmall);}}
  }
  void OnApplicationPause(bool paused){if(paused&&player!=null){buildFinger=-999;CancelBagDrag();moveFinger=runFinger=-1;stick=Vector2.zero;running=false;if(!titleOpen)SaveRoots();}}
  void OnApplicationQuit(){if(player!=null)SaveRoots();}
  void OnDestroy(){if(cinematicActive){cinematicActive=false;EndCinemaGraphics();}ClearInteriorPrefetch();ReleaseInteriorAssets();RestoreDecorRenderers();DisposePerformance();RestorePauseClock();DisposeToolkit();StopWeather();StopLivingAudio();foreach(var a in owned)if(a!=null)Destroy(a);}
 }
}
