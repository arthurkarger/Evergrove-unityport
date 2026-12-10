using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int WhiteChunk=8;
  struct WhiteChunkView {public int quality;public GameObject go;public Mesh mesh;}
  readonly Dictionary<Vector2Int,WhiteChunkView> whiteChunks=new Dictionary<Vector2Int,WhiteChunkView>();
  readonly List<Vector2Int> whiteRemove=new List<Vector2Int>();
  Material whiteMaterial;
  float whiteNext;
  readonly List<Vector3> whiteVertices=new List<Vector3>();
  readonly List<Vector2> whiteUV=new List<Vector2>();
  readonly List<Color32> whiteColors=new List<Color32>();
  readonly List<int> whiteIndices=new List<int>();
  bool whiteWasBuilding;
  int whiteFarmCount=-1,whitePlacedCount=-1;
  static readonly int WhitePlayer=Shader.PropertyToID("_EvergroveWhitePlayer");
  [System.Serializable] sealed class WhiteArt {public WhiteShape[] models;}
  [System.Serializable] sealed class WhiteShape {public float[] vertices;public int[] triangles;public float[] weights;public int[] colors;}
  WhiteArt whiteArt;
  bool whiteArtChecked;
  void WhiteLoadArt(){
   if(whiteArtChecked)return;whiteArtChecked=true;
   var asset=Resources.Load<TextAsset>("WhiteFieldsArt/tufts_v2");
   if(asset!=null)try{
    whiteArt=JsonUtility.FromJson<WhiteArt>(asset.text);
    if(whiteArt?.models!=null)for(int i=0;i<whiteArt.models.Length;i++)if(!ValidWhiteShape(whiteArt.models[i]))whiteArt.models[i]=null;
   }catch(System.Exception e){Debug.LogWarning("White fields art: "+e.Message);}
  }
  static float WhiteRandom(System.Random rng,float min,float max)=>Mathf.Lerp(min,max,(float)rng.NextDouble());
  static readonly Color32 WhiteStem=new Color32(67,99,49,255),WhiteLeaf=new Color32(132,161,78,255),WhiteBloom=new Color32(232,225,200,255),WhiteShade=new Color32(169,176,137,255);
  void WhiteTri(List<Vector3> v,List<Vector2> u,List<Color32> c,List<int> t,Vector3 a,Vector3 b,Vector3 d,float wa,float wb,float wd,Color32 ca,Color32 cb,Color32 cd){
   int k=v.Count;v.Add(a);v.Add(b);v.Add(d);u.Add(new Vector2(0,wa));u.Add(new Vector2(0,wb));u.Add(new Vector2(0,wd));c.Add(ca);c.Add(cb);c.Add(cd);t.Add(k);t.Add(k+1);t.Add(k+2);
  }
  static bool ValidWhiteShape(WhiteShape a){
   if(a==null||a.vertices==null||a.triangles==null||a.weights==null||a.colors==null||a.vertices.Length%3!=0)return false;
   int n=a.vertices.Length/3;if(n>180||a.weights.Length!=n||a.colors.Length!=n||a.triangles.Length>180||a.triangles.Length%3!=0)return false;
   foreach(int i in a.triangles)if(i<0||i>=n)return false;
   return true;
  }
  bool WhiteBlender(List<Vector3> v,List<Vector2> u,List<Color32> c,List<int> t,Vector3 p,float h,float width,float angle,System.Random rng){
   if(whiteArt==null||whiteArt.models==null||whiteArt.models.Length==0)return false;
   var a=whiteArt.models[rng.Next(whiteArt.models.Length)];
   if(a==null)return false;
   int n=a.vertices.Length/3;
   float cos=Mathf.Cos(angle),sin=Mathf.Sin(angle);int first=v.Count;
   for(int i=0;i<n;i++){
    float x=a.vertices[i*3]*width,y=a.vertices[i*3+1]*h,z=a.vertices[i*3+2]*width;
    v.Add(p+new Vector3(x*cos-z*sin,y,x*sin+z*cos));u.Add(new Vector2(0,a.weights[i]));
    c.Add(a.colors[i]==0?WhiteStem:a.colors[i]==1?WhiteLeaf:a.colors[i]==2?WhiteBloom:WhiteShade);
   }
   foreach(int i in a.triangles)t.Add(first+i);return true;
  }
  // Curved leaf ribbons with a tapered point, and slender, bent seed heads.
  // Each strip has three segments; no alpha cards or disconnected white diamonds.
  void WhiteRibbon(List<Vector3> v,List<Vector2> u,List<Color32> c,List<int> t,Vector3 a,Vector3 b,Vector3 d,Vector3 e,Vector3 side,float w0,float w1,float w2,float y0,float y1,float y2,float y3,Color32 root,Color32 middle,Color32 tip){
   WhiteTri(v,u,c,t,a-side*w0,a+side*w0,b+side*w1,y0,y0,y1,root,root,middle);
   WhiteTri(v,u,c,t,a-side*w0,b+side*w1,b-side*w1,y0,y1,y1,root,middle,middle);
   WhiteTri(v,u,c,t,b-side*w1,b+side*w1,d+side*w2,y1,y1,y2,middle,middle,tip);
   WhiteTri(v,u,c,t,b-side*w1,d+side*w2,d-side*w2,y1,y2,y2,middle,tip,middle);
   WhiteTri(v,u,c,t,d-side*w2,d+side*w2,e,y2,y2,y3,middle,tip,tip);
  }
  void WhiteTuft(List<Vector3> v,List<Vector2> u,List<Color32> c,List<int> t,Vector3 p,float h,float width,float angle,System.Random rng){
   if(WhiteBlender(v,u,c,t,p,h,width,angle,rng))return;
   for(int i=0;i<4;i++){
    float a=angle+i*1.57f+WhiteRandom(rng,-.3f,.3f);var side=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var lean=new Vector3(-side.z,0,side.x);
    float l=WhiteRandom(rng,.70f,1.05f);
    WhiteRibbon(v,u,c,t,p,p+Vector3.up*h*.24f+lean*width*.15f*l,p+Vector3.up*h*.40f+lean*width*.42f*l,p+Vector3.up*h*.32f+lean*width*.80f*l,side,width*.025f,width*.067f,width*.043f,0,.24f,.4f,.38f,WhiteStem,WhiteLeaf,WhiteLeaf);
   }
   for(int i=0;i<2;i++){
    float a=angle+i*2.4f;var side=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var lean=new Vector3(-side.z,0,side.x);
    var foot=p+lean*(i-.5f)*width*.18f;float tall=WhiteRandom(rng,.76f,1.03f);
    var baseBloom=foot+Vector3.up*h*tall*.65f+lean*width*.12f;
    var mid=foot+Vector3.up*h*tall*.81f+lean*width*.25f;
    var upper=foot+Vector3.up*h*tall*.94f+lean*width*.40f;
    var tip=foot+Vector3.up*h*tall+lean*width*.57f;
    WhiteTri(v,u,c,t,foot-side*.012f,foot+side*.012f,baseBloom,0,0,.65f,WhiteStem,WhiteStem,WhiteLeaf);
    for(int cross=0;cross<2;cross++){
     var axis=cross==0?side:lean;
     WhiteRibbon(v,u,c,t,baseBloom,mid,upper,tip,axis,width*.025f,width*.082f,width*.055f,.65f,.81f,.94f,1,WhiteShade,WhiteBloom,WhiteBloom);
    }
   }
  }
  WhiteChunkView WhiteBuildChunk(Vector2Int key,int quality){
   float cx=(key.x+.5f)*WhiteChunk,cz=(key.y+.5f)*WhiteChunk;
   if(WhiteFieldsWeight(cx,cz)<.04f&&WhiteFieldsWeight(cx-4,cz-4)<.04f&&WhiteFieldsWeight(cx+4,cz-4)<.04f&&WhiteFieldsWeight(cx-4,cz+4)<.04f&&WhiteFieldsWeight(cx+4,cz+4)<.04f)return new WhiteChunkView();
   var rng=new System.Random(unchecked(worldMap*31+key.x*73856093+key.y*19349663));
   var v=whiteVertices;var u=whiteUV;var c=whiteColors;var t=whiteIndices;
   v.Clear();u.Clear();c.Clear();t.Clear();
   int grid=quality<=0?8:quality==1?10:quality==2?12:13;
   float step=WhiteChunk/(float)grid;
   for(int iz=0;iz<grid;iz++)for(int ix=0;ix<grid;ix++){
    float x=key.x*WhiteChunk+(ix+WhiteRandom(rng,.12f,.88f))*step,z=key.y*WhiteChunk+(iz+WhiteRandom(rng,.12f,.88f))*step;
    float weight=WhiteFieldsWeight(x,z);
    float patch=Mathf.PerlinNoise(x*.15f+70,z*.15f+91);
    float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.83f,weight));
    if(weight<.12f||BiomeAt(x,z)==Biome.Swamp||Bank(x,z)<3.0f||Path(x,z)||rng.NextDouble()>edge*Mathf.Lerp(.48f,1f,Mathf.SmoothStep(0,1,patch)))continue;
    var p=new Vector3(x,Ground(x,z)+.012f,z);
    var cell=new Vector2Int(Mathf.RoundToInt(x),Mathf.RoundToInt(z));
    if(p.y<WaterY+.10f||blockers.IntersectsCircle(p,.24f)||farm.ContainsKey(cell)||PaintedPathAt(cell)!=0||CaveReserved(p,.3f)||GoldenRuinReserved(p,.3f)||LighthouseReserved(p,.3f)||BridgeReserved(p,.3f))continue;
    WhiteTuft(v,u,c,t,p,WhiteRandom(rng,.48f,.86f)*Mathf.Lerp(.82f,1.12f,patch),WhiteRandom(rng,.62f,.96f),WhiteRandom(rng,0,6.28318f),rng);
   }
   if(v.Count==0)return new WhiteChunkView();
   var mesh=new Mesh{name="White Fields "+key};mesh.SetVertices(v);mesh.SetUVs(0,u);mesh.SetColors(c);mesh.SetTriangles(t,0);
   var bounds=mesh.bounds;bounds.Expand(new Vector3(1,1,1));mesh.bounds=bounds;mesh.UploadMeshData(true);
   var o=new GameObject("White field sector");o.transform.SetParent(landscape,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=whiteMaterial;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
   return new WhiteChunkView{go=o,mesh=mesh};
  }
  static void WhiteRelease(WhiteChunkView chunk){
   if(chunk.go!=null){chunk.go.SetActive(false);Destroy(chunk.go);}
   if(chunk.mesh!=null)Destroy(chunk.mesh);
  }
  void WhiteClear(){
   foreach(var chunk in whiteChunks.Values)WhiteRelease(chunk);
   whiteChunks.Clear();whiteNext=0;
  }
  void WhiteFieldsTick(){
   if(!WhiteFieldsIsland||titleOpen||!rootsReady||HomeInside||CaveInside||player==null||cam==null)return;
   if(whiteMaterial==null){var shader=Resources.Load<Shader>("WhiteFields");if(shader==null)return;whiteMaterial=new Material(shader);owned.Add(whiteMaterial);WhiteLoadArt();}
   Shader.SetGlobalVector(WhitePlayer,new Vector4(player.position.x,player.position.y,player.position.z,1));
   if(Time.unscaledTime<whiteNext)return;
   whiteNext=Time.unscaledTime+.07f;
   int quality=Mathf.Clamp(titleQuality,0,3);
   if(whiteWasBuilding&&!buildOpen||whiteFarmCount!=farm.Count||whitePlacedCount!=placedCrafts.Count){WhiteClear();whiteFarmCount=farm.Count;whitePlacedCount=placedCrafts.Count;}
   whiteWasBuilding=buildOpen;
   if(buildOpen)return;
   var center=cinematicActive?cam.transform.position:player.position;
   int radius=cinematicActive?(LightweightRendering?4:5):quality<=0?2:3;
   var key=new Vector2Int(Mathf.FloorToInt(center.x/WhiteChunk),Mathf.FloorToInt(center.z/WhiteChunk));
   whiteRemove.Clear();
   foreach(var pair in whiteChunks){
    int keep=pair.Value.quality==quality?radius+1:radius;
    if(Mathf.Abs(pair.Key.x-key.x)>keep||Mathf.Abs(pair.Key.y-key.y)>keep)whiteRemove.Add(pair.Key);
   }
   foreach(var k in whiteRemove){WhiteRelease(whiteChunks[k]);whiteChunks.Remove(k);}
   // Prioritize camera-facing sectors, preserving density and seeded placement.
   RefreshViewPlanes();
   bool limit=WorldLimitOffscreenVegetation;
   int budget=2;
   for(int pass=0;pass<(limit?1:2)&&budget>0;pass++)
   for(int ring=0;ring<=radius&&budget>0;ring++)for(int z=-ring;z<=ring&&budget>0;z++)for(int x=-ring;x<=ring&&budget>0;x+=Mathf.Abs(z)==ring?1:2*ring){
    var k=key+new Vector2Int(x,z);
    bool existing=whiteChunks.TryGetValue(k,out var previous);
    if(existing&&previous.quality==quality)continue;
    bool nearView=ring<=1||WorldVegetationNearView(k.x,k.y,WhiteChunk,center.y,worldViewPlanes);
    if(limit&&!nearView&&existing){
     // This sector was retained from a more expensive preset.
     WhiteRelease(previous);whiteChunks.Remove(k);continue;
    }
    if(nearView!=(pass==0))continue;
    var a=WhiteBuildChunk(k,quality);a.quality=quality;
    if(existing)WhiteRelease(previous);
    whiteChunks[k]=a;if(a.go!=null||previous.go!=null)budget--;
   }
  }
 }
}
