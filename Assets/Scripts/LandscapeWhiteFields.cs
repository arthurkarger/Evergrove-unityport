using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int WhiteChunk=8;
  sealed class WhiteChunkView {public GameObject go;public Mesh mesh;}
  readonly Dictionary<Vector2Int,WhiteChunkView> whiteChunks=new Dictionary<Vector2Int,WhiteChunkView>();
  readonly List<Vector2Int> whiteRemove=new List<Vector2Int>();
  Material whiteMaterial;
  float whiteNext;
  int whiteQuality=-1;
  bool whiteWasBuilding;
  int whiteFarmCount=-1,whitePlacedCount=-1;
  static readonly int WhitePlayer=Shader.PropertyToID("_EvergroveWhitePlayer");
  [System.Serializable] sealed class WhiteArt {public WhiteShape[] models;}
  [System.Serializable] sealed class WhiteShape {public float[] vertices;public int[] triangles;public float[] weights;public int[] colors;}
  WhiteArt whiteArt;
  bool whiteArtChecked;
  void WhiteLoadArt(){
   if(whiteArtChecked)return;whiteArtChecked=true;
   var asset=Resources.Load<TextAsset>("WhiteFieldsArt/tufts");
   if(asset!=null)try{whiteArt=JsonUtility.FromJson<WhiteArt>(asset.text);}catch(System.Exception e){Debug.LogWarning("White fields art: "+e.Message);}
  }
  static float WhiteRandom(System.Random rng,float min,float max)=>Mathf.Lerp(min,max,(float)rng.NextDouble());
  static readonly Color32 WhiteStem=new Color32(104,143,79,255),WhiteLeaf=new Color32(152,180,112,255),WhiteBloom=new Color32(245,242,222,255),WhiteShade=new Color32(210,217,190,255);
  void WhiteTri(List<Vector3> v,List<Vector2> u,List<Color32> c,List<int> t,Vector3 a,Vector3 b,Vector3 d,float wa,float wb,float wd,Color32 ca,Color32 cb,Color32 cd){
   int k=v.Count;v.Add(a);v.Add(b);v.Add(d);u.Add(new Vector2(0,wa));u.Add(new Vector2(0,wb));u.Add(new Vector2(0,wd));c.Add(ca);c.Add(cb);c.Add(cd);t.Add(k);t.Add(k+1);t.Add(k+2);
  }
  bool WhiteBlender(List<Vector3> v,List<Vector2> u,List<Color32> c,List<int> t,Vector3 p,float h,float width,float angle,System.Random rng){
   if(whiteArt==null||whiteArt.models==null||whiteArt.models.Length==0)return false;
   var a=whiteArt.models[rng.Next(whiteArt.models.Length)];
   if(a==null||a.vertices==null||a.triangles==null||a.weights==null||a.colors==null||a.vertices.Length%3!=0)return false;
   int n=a.vertices.Length/3;if(n>150||a.weights.Length!=n||a.colors.Length!=n||a.triangles.Length>120||a.triangles.Length%3!=0)return false;
   foreach(int i in a.triangles)if(i<0||i>=n)return false;
   float cos=Mathf.Cos(angle),sin=Mathf.Sin(angle);int first=v.Count;
   for(int i=0;i<n;i++){
    float x=a.vertices[i*3]*width,y=a.vertices[i*3+1]*h,z=a.vertices[i*3+2]*width;
    v.Add(p+new Vector3(x*cos-z*sin,y,x*sin+z*cos));u.Add(new Vector2(0,a.weights[i]));
    c.Add(a.colors[i]==0?WhiteStem:a.colors[i]==1?WhiteLeaf:a.colors[i]==2?WhiteBloom:WhiteShade);
   }
   foreach(int i in a.triangles)t.Add(first+i);return true;
  }
  void WhiteTuft(List<Vector3> v,List<Vector2> u,List<Color32> c,List<int> t,Vector3 p,float h,float width,float angle,System.Random rng){
   if(WhiteBlender(v,u,c,t,p,h,width,angle,rng))return;
   // Fallback retains the same budget and silhouette until the Blender kit is imported.
   for(int i=0;i<3;i++){
    float a=angle+i*2.0944f;var side=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var lean=new Vector3(-side.z,0,side.x);
    var foot=p+lean*(i-1)*width*.10f;var top=foot+Vector3.up*h*(.76f+i*.10f)+lean*width*.24f;
    WhiteTri(v,u,c,t,foot-side*.019f,foot+side*.019f,top,0,0,.8f,WhiteStem,WhiteStem,WhiteLeaf);
    var leaf=foot+Vector3.up*h*.34f;WhiteTri(v,u,c,t,leaf-side*width*.055f,leaf+side*width*.055f,leaf+lean*width*.56f+Vector3.up*h*.22f,.34f,.34f,.6f,WhiteStem,WhiteLeaf,WhiteLeaf);
    var baseBloom=top-Vector3.up*h*.10f;var tip=top+Vector3.up*h*.25f+lean*width*.10f;
    for(int cross=0;cross<2;cross++){
     var d=(cross==0?side:lean)*width*.20f;var mid=top+Vector3.up*h*.06f;
     WhiteTri(v,u,c,t,baseBloom,mid-d,tip,.74f,.91f,1,WhiteShade,WhiteBloom,WhiteBloom);
     WhiteTri(v,u,c,t,baseBloom,tip,mid+d,.74f,1,.91f,WhiteShade,WhiteBloom,WhiteShade);
    }
   }
  }
  WhiteChunkView WhiteBuildChunk(Vector2Int key,int quality){
   float cx=(key.x+.5f)*WhiteChunk,cz=(key.y+.5f)*WhiteChunk;
   if(WhiteFieldsWeight(cx,cz)<.04f&&WhiteFieldsWeight(cx-4,cz-4)<.04f&&WhiteFieldsWeight(cx+4,cz-4)<.04f&&WhiteFieldsWeight(cx-4,cz+4)<.04f&&WhiteFieldsWeight(cx+4,cz+4)<.04f)return new WhiteChunkView();
   var rng=new System.Random(unchecked(worldMap*31+key.x*73856093+key.y*19349663));
   var v=new List<Vector3>();var u=new List<Vector2>();var c=new List<Color32>();var t=new List<int>();
   int grid=quality<=0?10:quality==1?13:quality==2?15:17;
   float step=WhiteChunk/(float)grid;
   for(int iz=0;iz<grid;iz++)for(int ix=0;ix<grid;ix++){
    float x=key.x*WhiteChunk+(ix+WhiteRandom(rng,.12f,.88f))*step,z=key.y*WhiteChunk+(iz+WhiteRandom(rng,.12f,.88f))*step;
    float weight=WhiteFieldsWeight(x,z);
    if(weight<.25f||BiomeAt(x,z)==Biome.Swamp||Bank(x,z)<3.0f||Path(x,z)||rng.NextDouble()>weight*Mathf.Lerp(.60f,1f,Mathf.PerlinNoise(x*.20f+70,z*.20f+91)))continue;
    var p=new Vector3(x,Ground(x,z)+.012f,z);
    var cell=new Vector2Int(Mathf.RoundToInt(x),Mathf.RoundToInt(z));
    if(p.y<WaterY+.10f||blockers.IntersectsCircle(p,.24f)||farm.ContainsKey(cell)||PaintedPathAt(cell)!=0||CaveReserved(p,.3f)||GoldenRuinReserved(p,.3f)||LighthouseReserved(p,.3f)||BridgeReserved(p,.3f))continue;
    WhiteTuft(v,u,c,t,p,WhiteRandom(rng,.56f,1.05f),WhiteRandom(rng,quality<=0?.62f:.48f,quality<=0?.85f:.72f),WhiteRandom(rng,0,6.28318f),rng);
   }
   if(v.Count==0)return new WhiteChunkView();
   var mesh=new Mesh{name="White Fields "+key};mesh.SetVertices(v);mesh.SetUVs(0,u);mesh.SetColors(c);mesh.SetTriangles(t,0);mesh.RecalculateBounds();
   var bounds=mesh.bounds;bounds.Expand(new Vector3(1,1,1));mesh.bounds=bounds;mesh.UploadMeshData(true);
   var o=new GameObject("White field sector");o.transform.SetParent(landscape,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=whiteMaterial;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
   return new WhiteChunkView{go=o,mesh=mesh};
  }
  void WhiteClear(){
   foreach(var p in whiteChunks){if(p.Value.go!=null){p.Value.go.SetActive(false);Destroy(p.Value.go);}if(p.Value.mesh!=null)Destroy(p.Value.mesh);}
   whiteChunks.Clear();whiteNext=0;
  }
  void WhiteFieldsTick(){
   if(!WhiteFieldsIsland||titleOpen||!rootsReady||HomeInside||CaveInside||player==null||cam==null)return;
   if(whiteMaterial==null){var shader=Resources.Load<Shader>("WhiteFields");if(shader==null)return;whiteMaterial=new Material(shader);owned.Add(whiteMaterial);WhiteLoadArt();}
   Shader.SetGlobalVector(WhitePlayer,new Vector4(player.position.x,player.position.y,player.position.z,1));
   if(Time.unscaledTime<whiteNext)return;
   whiteNext=Time.unscaledTime+.07f;
   int quality=Mathf.Clamp(titleQuality,0,3);
   if(quality!=whiteQuality||whiteWasBuilding&&!buildOpen||whiteFarmCount!=farm.Count||whitePlacedCount!=placedCrafts.Count){WhiteClear();whiteQuality=quality;whiteFarmCount=farm.Count;whitePlacedCount=placedCrafts.Count;}
   whiteWasBuilding=buildOpen;
   if(buildOpen)return;
   var center=cinematicActive?cam.transform.position:player.position;
   int radius=cinematicActive?(LightweightRendering?4:5):quality<=0?2:3;
   var key=new Vector2Int(Mathf.FloorToInt(center.x/WhiteChunk),Mathf.FloorToInt(center.z/WhiteChunk));
   whiteRemove.Clear();foreach(var p in whiteChunks)if(Mathf.Abs(p.Key.x-key.x)>radius+1||Mathf.Abs(p.Key.y-key.y)>radius+1)whiteRemove.Add(p.Key);
   foreach(var k in whiteRemove){var a=whiteChunks[k];if(a.go!=null){a.go.SetActive(false);Destroy(a.go);}if(a.mesh!=null)Destroy(a.mesh);whiteChunks.Remove(k);}
   // Bounded sector creation, closest-first; no objects per individual plant.
   int budget=2;
   for(int ring=0;ring<=radius&&budget>0;ring++)for(int z=-ring;z<=ring&&budget>0;z++)for(int x=-ring;x<=ring&&budget>0;x++){
    if(Mathf.Max(Mathf.Abs(x),Mathf.Abs(z))!=ring)continue;var k=key+new Vector2Int(x,z);
    if(whiteChunks.ContainsKey(k))continue;
    var a=WhiteBuildChunk(k,quality);whiteChunks.Add(k,a);if(a.go!=null)budget--;
   }
  }
 }
}
