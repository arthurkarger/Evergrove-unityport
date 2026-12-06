using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int CaveN=80; const float CaveY=600f;
  Transform caveRoom; bool CaveInside=>caveRoom!=null;
  Vector3 caveReturn; Quaternion caveReturnRot;
  bool[,] caveCells; readonly List<UnityEngine.Object> caveOwned=new List<UnityEngine.Object>();
  readonly List<Vector2> caveRooms=new List<Vector2>();
  readonly List<Vector2> caveLamps=new List<Vector2>();
  Light caveLight,caveFill; Color caveSunColor; Quaternion caveSunRotation; LightShadows caveSunShadows; float caveFade; int caveTransition,caveNext;
  Color caveSky,caveEquator,caveGround,caveBackground,caveFogColor; float caveSun,caveFogDensity,caveAmbient;
  bool caveFog; CameraClearFlags caveClear; FogMode caveFogMode; AmbientMode caveAmbientMode;
  float[] caveVolumes;
  Vector2 caveStart=new Vector2(40,6);
  [Serializable] sealed class CaveArtModel {public string name,kind;public float[] vertices;public int[] triangles;}
  [Serializable] sealed class CaveArtKit {public CaveArtModel[] models;}
  CaveArtKit caveArt;
  struct CaveLake {public Vector2 center;public float rx,rz;public CaveLake(Vector2 c,float x,float z){center=c;rx=x;rz=z;}}
  readonly List<CaveLake> caveLakes=new List<CaveLake>();
  void CaveLoadArt(){
   caveArt=null;var asset=Resources.Load<TextAsset>("CaveInteriorArt/cave_interior_kit");
   if(asset!=null)try{caveArt=JsonUtility.FromJson<CaveArtKit>(asset.text);}catch(Exception e){Debug.LogWarning("Cave art: "+e.Message);}
  }
  bool CaveBlender(CaveMeshData d,string kind,Vector3 p,float rx,float rz,float h,System.Random rng){
   if(caveArt==null||caveArt.models==null)return false;
   int count=0;foreach(var a in caveArt.models)if(a!=null&&a.kind==kind)count++;
   if(count==0)return false;int choice=rng.Next(count);CaveArtModel model=null;
   foreach(var a in caveArt.models)if(a!=null&&a.kind==kind&&choice--==0){model=a;break;}
   if(model==null||model.vertices==null||model.triangles==null||model.vertices.Length%3!=0||model.triangles.Length%3!=0||model.vertices.Length>900||model.triangles.Length>540)return false;
   int n=model.vertices.Length/3;
   foreach(int i in model.triangles)if(i<0||i>=n)return false;
   float a0=CaveRand(rng,0,6.283185f),cos=Mathf.Cos(a0),sin=Mathf.Sin(a0);
   var verts=new Vector3[n];for(int i=0;i<n;i++){
    float x=model.vertices[i*3]*rx,z=model.vertices[i*3+2]*rz,y=model.vertices[i*3+1]*h;
    verts[i]=p+new Vector3(x*cos-z*sin,y,x*sin+z*cos);
   }
   for(int i=0;i<model.triangles.Length;i+=3){
    int a=model.triangles[i],b=model.triangles[i+1],c=model.triangles[i+2];
    if(h<0)d.Tri(verts[a],verts[c],verts[b],true);else d.Tri(verts[a],verts[b],verts[c],true);
   }return true;
  }
  float CaveLakeRadius(CaveLake lake,float x,float z){
   float u=(x-lake.center.x)/lake.rx,v=(z-lake.center.y)/lake.rz;return Mathf.Sqrt(u*u+v*v);
  }
  float CaveFloorHeight(float x,float z){
   float h=0;
   foreach(var lake in caveLakes){
    float r=CaveLakeRadius(lake,x,z);if(r<1.28f)h=Mathf.Min(h,-.42f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.64f,1.28f,r))));
   }return h;
  }
  Vector3 CaveFloorVertex(Vector3 p){p.y=CaveFloorHeight(p.x+40,p.z+40);return p;}
  bool CaveWading(Vector3 p){return CaveFloorHeight(p.x+40,p.z+40)<-.10f;}
  Material CaveWaterMaterial(){
   var shader=Resources.Load<Shader>("CavePool");if(shader==null)shader=Shader.Find("Evergrove/CavePool");
   if(shader==null)return CaveMat("397581",null,.65f,"2f626c",.25f);
   var m=new Material(shader);caveOwned.Add(m);var tex=new Texture2D(64,64,TextureFormat.RGBA32,true,true);caveOwned.Add(tex);
   var px=new Color32[64*64];for(int y=0;y<64;y++)for(int x=0;x<64;x++){
    float u=x/64f,v=y/64f,noise=CaveTileNoise(u,v,5f);
    float wave=.5f+.33f*Mathf.Sin((u*3+v*4+noise*.54f)*Mathf.PI*2)+.17f*Mathf.Cos((v*7-u*2)*Mathf.PI*2);
    byte c=(byte)Mathf.RoundToInt(Mathf.Clamp01(wave)*255);px[y*64+x]=new Color32(c,c,c,255);
   }
   tex.SetPixels32(px);tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Bilinear;tex.Apply(true,true);
   m.SetTexture("_RippleTex",tex);m.SetColor("_Shallow",C("508d99"));m.SetColor("_Deep",C("193d58"));return m;
  }
  void CaveMakeWater(CaveLake lake,Material material){
   // A separate surface at a fixed waterline, above the depressed stone bed.
   const int sides=32;var vertices=new Vector3[sides+1];var uv=new Vector2[sides+1];var indices=new int[sides*3];
   vertices[0]=new Vector3(lake.center.x-40,-.075f,lake.center.y-40);uv[0]=new Vector2(.5f,.5f);
   for(int i=0;i<sides;i++){
    float a=i*Mathf.PI*2/sides;float u=Mathf.Cos(a),v=Mathf.Sin(a);
    float ripple=1+.045f*Mathf.Sin(a*3)+.035f*Mathf.Cos(a*5);
    vertices[i+1]=vertices[0]+new Vector3(u*lake.rx*ripple,0,v*lake.rz*ripple);
    uv[i+1]=new Vector2(.5f+u*.5f,.5f+v*.5f);indices[i*3]=0;indices[i*3+1]=(i+1)%sides+1;indices[i*3+2]=i+1;
   }
   var mesh=new Mesh{name="Cave lake water surface"};mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateBounds();mesh.RecalculateNormals();mesh.UploadMeshData(true);caveOwned.Add(mesh);
   var o=Pivot("Underground water",caveRoom,Vector3.zero);o.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=o.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
  }
  int NearbyCave(){
   if(player==null||HomeInside||CaveInside||CanoeActive||buildOpen||inventoryOpen||craftOpen||journalOpen||fishingState!=0||homeTransition!=0||caveTransition!=0)return -1;
   for(int i=0;i<caveMouths.Count;i++)if(GatherDistance(player.position,caveMouths[i])<1.8f)return i;
   return -1;
  }
  Rect CaveButton(){var s=Screen.safeArea;return new Rect(s.xMax/UiScale-250,(Screen.height-s.yMax)/UiScale+165,220,54);}
  bool CavePointer(Vector2 p)=>CaveButton().Contains(GatherGuiPoint(p))&&TryEnterCave();
  bool TryEnterCave(){int i=NearbyCave();if(i<0)return false;caveNext=i;caveTransition=1;caveFade=0;HomeResetInput();return true;}
  Vector3 CavePos(Vector2 p,float y=0)=>new Vector3(p.x-40,CaveY+y,p.y-40);
  void CaveCarve(Vector2 p,float rx,float rz){
   for(int z=Mathf.Max(2,Mathf.FloorToInt(p.y-rz));z<=Mathf.Min(CaveN-3,Mathf.CeilToInt(p.y+rz));z++)
    for(int x=Mathf.Max(2,Mathf.FloorToInt(p.x-rx));x<=Mathf.Min(CaveN-3,Mathf.CeilToInt(p.x+rx));x++){
     float dx=(x+.5f-p.x)/rx,dz=(z+.5f-p.y)/rz;
     if(dx*dx+dz*dz<1+.09f*Mathf.Sin(x*1.7f+z*.8f))caveCells[x,z]=true;
    }
  }
  void CaveTunnel(Vector2 a,Vector2 b,System.Random rng){
   Vector2 normal=new Vector2(-(b-a).y,(b-a).x).normalized;
   float bend=(float)(rng.NextDouble()*8-4);
   int steps=Mathf.CeilToInt(Vector2.Distance(a,b)*2);
   for(int i=0;i<=steps;i++){float t=(float)i/Mathf.Max(1,steps);var p=Vector2.Lerp(a,b,t)+normal*Mathf.Sin(t*Mathf.PI)*bend;CaveCarve(p,2.7f,2.7f);}
  }
  bool CaveCell(int x,int z)=>x>=0&&z>=0&&x<CaveN&&z<CaveN&&caveCells[x,z];
  bool CaveWalk(Vector3 p){
   float x=p.x+40,z=p.z+40,r=PlayerRadius;
   return CaveVisualWalk(x-r,z-r)&&CaveVisualWalk(x+r,z-r)&&CaveVisualWalk(x-r,z+r)&&CaveVisualWalk(x+r,z+r)&&CaveVisualWalk(x,z);
  }
  // Marching squares at cell centers: the same contour drives visible floor and movement.
  // Diagonal-only islands are kept separate, rather than opening a false passage.
  bool CaveVisualWalk(float x,float z){
   int a=Mathf.FloorToInt(x-.5f),b=Mathf.FloorToInt(z-.5f);
   float u=x-.5f-a,v=z-.5f-b;
   int mask=(CaveCell(a,b)?1:0)|(CaveCell(a,b+1)?2:0)|(CaveCell(a+1,b+1)?4:0)|(CaveCell(a+1,b)?8:0);
   switch(mask){
    case 0:return false;case 15:return true;
    case 1:return u+v<=.5f;case 2:return v-u>=.5f;case 4:return u+v>=1.5f;case 8:return u-v>=.5f;
    case 3:return u<=.5f;case 6:return v>=.5f;case 12:return u>=.5f;case 9:return v<=.5f;
    case 5:return u+v<=.5f||u+v>=1.5f;case 10:return Mathf.Abs(u-v)>=.5f;
    case 7:return u-v<=.5f;case 11:return u+v<=1.5f;case 13:return v-u<=.5f;case 14:return u+v>=.5f;
   }return false;
  }
  float CaveNoise(float x,float z)=>Mathf.PerlinNoise(x*.17f+63.3f,z*.17f+19.1f);
  Material CaveMat(string hex,Texture texture,float smooth=0.12f,string glow=null,float power=0){
   var m=new Material(Resources.Load<Material>("LandscapeLit"));caveOwned.Add(m);
   m.SetColor("_BaseColor",C(hex));m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",0);
   m.SetTexture("_BaseMap",texture==null?Texture2D.whiteTexture:texture);
   if(glow!=null){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",C(glow)*power);}
   return m;
  }
  Texture2D CaveStoneTexture(){
   const int n=128;var tex=new Texture2D(n,n,TextureFormat.RGBA32,true);caveOwned.Add(tex);
   var px=new Color32[n*n];
   // Tileable broad stone mottling, fine mineral flecks, no repeating sine stripes.
   for(int y=0;y<n;y++)for(int x=0;x<n;x++){
    float u=x/(float)n,v=y/(float)n;float a=CaveTileNoise(u,v,5),b=CaveTileNoise(u,v,15),c=CaveTileNoise(u,v,42);
    byte tone=(byte)Mathf.Clamp(Mathf.RoundToInt(174+46*a+24*b+12*c),0,255);
    px[y*n+x]=new Color32(tone,tone,tone,255);
   }
   tex.SetPixels32(px);tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Trilinear;tex.Apply(true,true);return tex;
  }
  float CaveTileNoise(float u,float v,float scale){
   float a=Mathf.SmoothStep(0,1,u),b=Mathf.SmoothStep(0,1,v);
   return Mathf.Lerp(Mathf.Lerp(Mathf.PerlinNoise(29+u*scale,13+v*scale),Mathf.PerlinNoise(29+(u-1)*scale,13+v*scale),a),
    Mathf.Lerp(Mathf.PerlinNoise(29+u*scale,13+(v-1)*scale),Mathf.PerlinNoise(29+(u-1)*scale,13+(v-1)*scale),a),b);
  }
  sealed class CaveMeshData {
   public readonly List<Vector3> v=new List<Vector3>();public readonly List<Vector2> uv=new List<Vector2>();public readonly List<int> t=new List<int>();
   public void Vertex(Vector3 p,bool wall=false){v.Add(p);uv.Add(wall?new Vector2((p.x+p.z)*.18f,p.y*.22f):new Vector2(p.x*.17f,p.z*.17f));}
   public void Tri(Vector3 a,Vector3 b,Vector3 c,bool wall=false){int i=v.Count;Vertex(a,wall);Vertex(b,wall);Vertex(c,wall);t.Add(i);t.Add(i+1);t.Add(i+2);}
   public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,bool wall=false){int i=v.Count;Vertex(a,wall);Vertex(b,wall);Vertex(c,wall);Vertex(d,wall);t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i);t.Add(i+2);t.Add(i+3);}
  }
  void CaveMesh(string name,CaveMeshData d,Material m){
   if(d.v.Count==0)return;var mesh=new Mesh{name=name};if(d.v.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
   mesh.SetVertices(d.v);mesh.SetUVs(0,d.uv);mesh.SetTriangles(d.t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);caveOwned.Add(mesh);
   var o=Pivot(name,caveRoom,Vector3.zero);o.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=o.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
  }
  // Vertex IDs 0..3 are corners in upward-facing order; 4..7 are edge midpoints.
  static readonly int[][] CavePolys={
   new int[0],new[]{0,4,7},new[]{1,5,4},new[]{0,1,5,7},
   new[]{2,6,5},new int[0],new[]{4,1,2,6},new[]{0,1,2,6,7},
   new[]{3,7,6},new[]{0,4,6,3},new int[0],new[]{0,1,5,6,3},
   new[]{5,2,3,7},new[]{0,4,5,2,3},new[]{4,1,2,3,7},new[]{0,1,2,3}
  };
  void CavePolygon(CaveMeshData floor,CaveMeshData wall,CaveMeshData ledge,Vector3[] p,int[] ids){
   if(ids.Length<3)return;
   for(int i=1;i<ids.Length-1;i++)floor.Tri(CaveFloorVertex(p[ids[0]]),CaveFloorVertex(p[ids[i]]),CaveFloorVertex(p[ids[i+1]]));
   for(int i=0;i<ids.Length;i++){
    int a=ids[i],b=ids[(i+1)%ids.Length];if(a>=4&&b>=4)CaveWall(wall,ledge,p[a],p[b]);
   }
  }
  void CaveContour(CaveMeshData floor,CaveMeshData wall,CaveMeshData ledge,int x,int z,Vector3[] p){
   int mask=(CaveCell(x,z)?1:0)|(CaveCell(x,z+1)?2:0)|(CaveCell(x+1,z+1)?4:0)|(CaveCell(x+1,z)?8:0);
   if(mask==0)return;float a=x-39.5f,b=z-39.5f;
   p[0]=new Vector3(a,0,b);p[1]=p[0]+Vector3.forward;p[2]=p[1]+Vector3.right;p[3]=p[0]+Vector3.right;
   for(int i=0;i<4;i++)p[4+i]=(p[i]+p[(i+1)%4])*.5f;
   if(mask==5){CavePolygon(floor,wall,ledge,p,CavePolys[1]);CavePolygon(floor,wall,ledge,p,CavePolys[4]);}
   else if(mask==10){CavePolygon(floor,wall,ledge,p,CavePolys[2]);CavePolygon(floor,wall,ledge,p,CavePolys[8]);}
   else CavePolygon(floor,wall,ledge,p,CavePolys[mask]);
  }
  // Sample the contour's empty side at each endpoint. Adjacent segments use the
  // same outward vector, giving welded-looking rock bands and caps at corners.
  Vector3 CaveOutward(Vector3 p){
   Vector3 sum=Vector3.zero;
   for(int i=0;i<8;i++){float a=i*Mathf.PI*.25f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
    if(!CaveVisualWalk(p.x+40+d.x*.35f,p.z+40+d.z*.35f))sum+=d;}
   return sum.sqrMagnitude>.01f?sum.normalized:Vector3.zero;
  }
  float CaveWallHeight(Vector3 p,Vector3 outward){
   float h=2.05f+1.65f*CaveNoise(p.x,p.z)+.32f*Mathf.Sin(p.x*.77f+p.z*.64f);
   // Low front-facing cutaway, full-height sides and high rear cliff.
   return h*Mathf.Lerp(1,.25f,Mathf.Clamp01(-outward.z));
  }
  void CaveWall(CaveMeshData d,CaveMeshData cap,Vector3 a,Vector3 b){
   Vector3 oa=CaveOutward(a),ob=CaveOutward(b);
   float ha=CaveWallHeight(a,oa),hb=CaveWallHeight(b,ob);
   var a1=a+oa*.13f+Vector3.up*ha*.25f;var b1=b+ob*.13f+Vector3.up*hb*.25f;
   var a2=a+oa*.04f+Vector3.up*ha*.65f;var b2=b+ob*.04f+Vector3.up*hb*.65f;
   var a3=a+oa*.23f+Vector3.up*ha;var b3=b+ob*.23f+Vector3.up*hb;
   d.Quad(b,a,a1,b1,true);d.Quad(b1,a1,a2,b2,true);d.Quad(b2,a2,a3,b3,true);
   var ao=a3+oa*.7f;var bo=b3+ob*.7f;ao.y-=.20f;bo.y-=.20f;
   cap.Quad(a3,ao,bo,b3);
   // Dark outer flank, no exposed holes when viewed from the cutaway side.
   cap.Quad(ao,ao-Vector3.up*ha,bo-Vector3.up*hb,bo,true);
  }
  void CaveHangingRock(CaveMeshData d,Vector3 p,float radius,float h,System.Random rng){
   if(CaveBlender(d,"hanging",p,radius,radius,-h,rng))return;
   const int n=5;float phase=CaveRand(rng,0,6.283185f);var tip=p+new Vector3(radius*.15f,-h,0);
   for(int i=0;i<n;i++){float a=phase+i*Mathf.PI*2/n,b=phase+(i+1)*Mathf.PI*2/n;
    var v=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);var w=new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius);
    d.Tri(p+w,tip,p+v,true);
   }
  }
  float CaveRand(System.Random rng,float lo,float hi)=>Mathf.Lerp(lo,hi,(float)rng.NextDouble());
  // Faceted boulders and crystals, generated directly into spatial batches; no per-prop GameObjects.
  void CaveRock(CaveMeshData d,Vector3 p,float rx,float rz,float h,int n,System.Random rng){
   if(h>.18f&&CaveBlender(d,"rock",p,rx,rz,h,rng))return;
   var low=new Vector3[n];var mid=new Vector3[n];var top=new Vector3[n];float phase=CaveRand(rng,0,6.283185f);
   for(int i=0;i<n;i++){
    float a=phase+i*Mathf.PI*2/n,k=CaveRand(rng,.84f,1.12f);var dir=new Vector3(Mathf.Cos(a)*rx,0,Mathf.Sin(a)*rz)*k;
    low[i]=p+dir*.82f;mid[i]=p+dir+Vector3.up*h*.38f;top[i]=p+dir*.53f+Vector3.up*h*CaveRand(rng,.76f,.99f);
   }
   var peak=p+Vector3.up*h;for(int i=0;i<n;i++){int j=(i+1)%n;d.Quad(low[i],mid[i],mid[j],low[j],true);d.Quad(mid[i],top[i],top[j],mid[j],true);d.Tri(top[i],peak,top[j]);}
  }
  void CaveCrystal(CaveMeshData d,Vector3 p,float r,float h,float lean){
   const int n=5;var tip=p+new Vector3(lean,h,0);
   for(int i=0;i<n;i++){
    float a=i*Mathf.PI*2/n,b=(i+1)*Mathf.PI*2/n;
    var v=new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);var w=new Vector3(Mathf.Cos(b)*r,0,Mathf.Sin(b)*r);
    var shift=new Vector3(lean*.7f,h*.72f,0);d.Quad(p+v,p+v+shift,p+w+shift,p+w,true);d.Tri(p+v+shift,tip,p+w+shift,true);
   }
  }
  void CavePatch(CaveMeshData d,Vector3 p,float rx,float rz,int n,float phase){
   for(int i=0;i<n;i++){float a=phase+i*Mathf.PI*2/n,b=phase+(i+1)*Mathf.PI*2/n;
    d.Tri(p,p+new Vector3(Mathf.Cos(b)*rx,0,Mathf.Sin(b)*rz),p+new Vector3(Mathf.Cos(a)*rx,0,Mathf.Sin(a)*rz));}
  }
  void CaveMushroom(CaveMeshData stem,CaveMeshData cap,Vector3 p,float size,System.Random rng){
   CaveRock(stem,p,size*.13f,size*.13f,size*.67f,5,rng);
   CaveRock(cap,p+Vector3.up*size*.48f,size*.47f,size*.45f,size*.32f,7,rng);
  }
  bool CavePatchFits(Vector2 p,float radius){
   for(int i=0;i<12;i++){float a=i*Mathf.PI*2/12;if(!CaveVisualWalk(p.x+Mathf.Cos(a)*radius,p.y+Mathf.Sin(a)*radius))return false;}return CaveVisualWalk(p.x,p.y);
  }
  void CaveBuild(int index){
   var site=activeCaveSites[index];int seed=unchecked(worldMap*7919+Mathf.RoundToInt(site.x*100)*31+Mathf.RoundToInt(site.z*100));var rng=new System.Random(seed);
   CaveLoadArt();caveLakes.Clear();caveCells=new bool[CaveN,CaveN];caveRooms.Clear();caveLamps.Clear();caveRooms.Add(caveStart);CaveCarve(caveStart,4.5f,4.5f);
   Vector2[] anchors={new Vector2(39,21),new Vector2(18,32),new Vector2(61,34),new Vector2(34,48),new Vector2(19,63),new Vector2(59,64)};
   foreach(var a in anchors){var p=a+new Vector2(rng.Next(-3,4),rng.Next(-3,4));caveRooms.Add(p);CaveCarve(p,rng.Next(7,11),rng.Next(6,10));}
   int[,] edges={{0,1},{1,2},{1,3},{2,4},{3,4},{4,5},{4,6},{5,6}};
   for(int i=0;i<edges.GetLength(0);i++)CaveTunnel(caveRooms[edges[i,0]],caveRooms[edges[i,1]],rng);
   var stone=CaveStoneTexture();int variant=CaveVariant(site);
   var floor=CaveMat(variant==1?"8d8992":variant==2?"668487":"7688a0",stone,.19f,"3c627c",.16f);
   var wall=CaveMat(variant==1?"716b85":variant==2?"4d7279":"596b8a",stone,.17f,"354d70",.18f);
   var ledge=CaveMat("424b58",stone,.08f,"333e4f",.15f);
   var rock=CaveMat("7183a2",stone,.19f,"3c5678",.15f);
   var crystal=CaveMat(variant==1?"f3c184":"76d6d5",null,.44f,variant==1?"e8a35a":"55c4ca",.8f);
   var moss=CaveMat("5c8270",null,.08f,"375d50",.2f);
   var fungi=CaveMat("c5dba1",null,.18f,"a3d68b",.48f);
   var water=CaveWaterMaterial();var pts=new Vector3[8];
   for(int i=2;i<caveRooms.Count;i+=2){
    var center=caveRooms[i]+new Vector2(i%4==0?2.3f:-2.3f,1.1f);
    if(!CavePatchFits(center,3.9f))center=caveRooms[i];
    if(CavePatchFits(center,3.9f))caveLakes.Add(new CaveLake(center,2.85f,2.25f));
   }
   const int chunk=16;
   for(int cz=0;cz<CaveN-1;cz+=chunk)for(int cx=0;cx<CaveN-1;cx+=chunk){
    var f=new CaveMeshData();var w=new CaveMeshData();var l=new CaveMeshData();var r=new CaveMeshData();var g=new CaveMeshData();var m=new CaveMeshData();var h=new CaveMeshData();
    var prng=new System.Random(unchecked(seed+cx*9176+cz*6113));
    for(int z=cz;z<Mathf.Min(cz+chunk,CaveN-1);z++)for(int x=cx;x<Mathf.Min(cx+chunk,CaveN-1);x++){
     CaveContour(f,w,l,x,z,pts);
     if(!CaveCell(x,z))continue;
     bool border=!CaveCell(x+1,z)||!CaveCell(x-1,z)||!CaveCell(x,z+1)||!CaveCell(x,z-1);
     var p=new Vector3(x-39.5f,0,z-39.5f);if((new Vector2(x+.5f,z+.5f)-caveStart).sqrMagnitude<10)continue;
     bool inPool=false;foreach(var lake in caveLakes)if(CaveLakeRadius(lake,x+.5f,z+.5f)<1.4f){inPool=true;break;}if(inPool)continue;
     if(border&&prng.NextDouble()<.60){
      // Shift tall details away from the walkable route toward the actual wall.
      Vector3 offset=new Vector3((CaveCell(x+1,z)?0:1)-(CaveCell(x-1,z)?0:1),0,(CaveCell(x,z+1)?0:1)-(CaveCell(x,z-1)?0:1)).normalized*.46f;
      var at=p+offset*1.55f;
      CaveRock(r,at,CaveRand(prng,.36f,.71f),CaveRand(prng,.30f,.60f),CaveRand(prng,.30f,.92f),6,prng);
      // Large stone columns anchor the distant ceiling silhouette, outside the walking region.
      if(!CaveCell(x,z+1)&&prng.NextDouble()<.22){
       var basePos=p+Vector3.forward*1.25f;float height=CaveRand(prng,2.0f,3.3f);
       if(!CaveBlender(r,"column",basePos,.70f,.65f,height,prng))CaveRock(r,basePos,.68f,.62f,height,8,prng);
       CaveHangingRock(r,basePos+Vector3.up*(height+.14f),.32f,CaveRand(prng,.54f,1.1f),prng);
       CaveRock(m,basePos+Vector3.up*(height*.55f),.45f,.43f,.08f,6,prng);
      }
      if(!CaveCell(x,z+1)&&prng.NextDouble()<.32){
       var hang=p+Vector3.forward*.78f+Vector3.up*2.65f;
       CaveHangingRock(r,hang,.30f,CaveRand(prng,.55f,1.25f),prng);
      }
      if(prng.NextDouble()<.24){CaveCrystal(g,at,.17f,CaveRand(prng,.48f,1.03f),.13f);CaveCrystal(g,at+new Vector3(.19f,0,.08f),.11f,.5f,-.12f);}
      else if(prng.NextDouble()<.35){CaveMushroom(r,h,at,.32f,prng);CaveMushroom(r,h,at+new Vector3(.23f,0,.12f),.2f,prng);}
     }else if(prng.NextDouble()<(border?.22:.035)){
      CavePatch(m,p+Vector3.up*.006f,.23f,.34f,7,CaveRand(prng,0,6));
      if(border)CaveRock(r,p,.16f,.13f,.09f,5,prng);
     }
    }
    CaveMesh("Continuous cave floor",f,floor);CaveMesh("Layered rock faces",w,wall);CaveMesh("Dark stone ridge",l,ledge);
    CaveMesh("Batched boulders",r,rock);CaveMesh("Batched crystal formations",g,crystal);CaveMesh("Moss patches",m,moss);CaveMesh("Luminous mushrooms",h,fungi);
   }
   foreach(var lake in caveLakes)CaveMakeWater(lake,water);
   foreach(var p in caveRooms)caveLamps.Add(p);
   var marker=new CaveMeshData();var markerBase=new CaveMeshData();var exit=new Vector3(caveStart.x-40,0,caveStart.y-40);
   for(int i=-1;i<=1;i+=2){var p=exit+new Vector3(i*1.35f,0,-1.1f);CaveRock(markerBase,p,.45f,.45f,.35f,7,rng);CaveCrystal(marker,p+Vector3.up*.28f,.2f,.78f,i*.10f);}
   CaveMesh("Exit stones",markerBase,rock);CaveMesh("Exit beacons",marker,crystal);
   caveLight=Pivot("Player lantern",caveRoom,Vector3.zero).gameObject.AddComponent<Light>();caveLight.type=LightType.Point;caveLight.range=10;caveLight.intensity=2.0f;caveLight.color=C("ffe3ba");caveLight.shadows=LightShadows.None;
   caveFill=Pivot("Nearby chamber glow",caveRoom,Vector3.zero).gameObject.AddComponent<Light>();caveFill.type=LightType.Point;caveFill.range=15;caveFill.intensity=1.1f;caveFill.color=C("9bcbd7");caveFill.shadows=LightShadows.None;
   caveLight.transform.position=CavePos(caveStart,2.3f);caveFill.transform.position=CavePos(caveStart,3);
  }
  void EnterCave(){
   SaveRoots();caveReturn=player.position;caveReturnRot=player.rotation;HomeResetInput();CancelFishing();SelectGatherTool(0);
   caveSky=RenderSettings.ambientSkyColor;caveEquator=RenderSettings.ambientEquatorColor;caveGround=RenderSettings.ambientGroundColor;caveAmbient=RenderSettings.ambientIntensity;caveAmbientMode=RenderSettings.ambientMode;
   caveFog=RenderSettings.fog;caveFogColor=RenderSettings.fogColor;caveFogDensity=RenderSettings.fogDensity;caveFogMode=RenderSettings.fogMode;caveBackground=cam.backgroundColor;caveClear=cam.clearFlags;
   if(RenderSettings.sun!=null){var sun=RenderSettings.sun;caveSun=sun.intensity;caveSunColor=sun.color;caveSunRotation=sun.transform.rotation;caveSunShadows=sun.shadows;sun.intensity=.66f;sun.color=C("9dc6e5");sun.transform.rotation=Quaternion.Euler(52,-38,0);sun.shadows=LightShadows.None;}
   var audio=new[]{windSource,waterSource,rainAudio};caveVolumes=new float[audio.Length];for(int i=0;i<audio.Length;i++)if(audio[i]!=null){caveVolumes[i]=audio[i].volume;audio[i].volume=0;}
   landscape.gameObject.SetActive(false);HomeWeatherEffects(false);
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientIntensity=1;RenderSettings.ambientSkyColor=C("7899bd");RenderSettings.ambientEquatorColor=C("506b91");RenderSettings.ambientGroundColor=C("344768");
   RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.020f;RenderSettings.fogColor=C("263e56");cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C("131923");
   caveRoom=Pivot("Subterranean cave",transform,new Vector3(0,CaveY,0));CaveBuild(caveNext);player.position=CavePos(caveStart,.025f);player.rotation=Quaternion.identity;CameraPose(true);
  }
  void ExitCave(){
   if(!CaveInside)return;caveRoom.gameObject.SetActive(false);Destroy(caveRoom.gameObject);caveRoom=null;foreach(var o in caveOwned)if(o!=null)Destroy(o);caveOwned.Clear();caveArt=null;caveLakes.Clear();caveCells=null;caveRooms.Clear();caveLamps.Clear();
   landscape.gameObject.SetActive(true);player.position=caveReturn;player.rotation=caveReturnRot;HomeWeatherEffects(true);
   RenderSettings.ambientMode=caveAmbientMode;RenderSettings.ambientIntensity=caveAmbient;RenderSettings.ambientSkyColor=caveSky;RenderSettings.ambientEquatorColor=caveEquator;RenderSettings.ambientGroundColor=caveGround;
   RenderSettings.fog=caveFog;RenderSettings.fogMode=caveFogMode;RenderSettings.fogColor=caveFogColor;RenderSettings.fogDensity=caveFogDensity;cam.clearFlags=caveClear;cam.backgroundColor=caveBackground;if(RenderSettings.sun!=null){var sun=RenderSettings.sun;sun.intensity=caveSun;sun.color=caveSunColor;sun.transform.rotation=caveSunRotation;sun.shadows=caveSunShadows;}
   var audio=new[]{windSource,waterSource,rainAudio};for(int i=0;i<audio.Length;i++)if(audio[i]!=null)audio[i].volume=caveVolumes[i];
   HomeResetInput();UpdateWeather(0);CameraPose(true);SaveRoots();
  }
  bool CaveAtExit()=>Vector3.Distance(player.position,CavePos(caveStart,.025f))<2.2f;
  void CaveTick(){
   if(caveTransition!=0){caveFade=Mathf.MoveTowards(caveFade,caveTransition==3?0:1,Time.unscaledDeltaTime*4);if(caveTransition==3){if(caveFade<=0)caveTransition=0;}else if(caveFade>=1){if(caveTransition==1)EnterCave();else ExitCave();caveTransition=3;}return;}
   if(UpdatePauseInput())return;
   if(CaveAtExit()&&(Input.GetKeyDown(KeyCode.E)||(!TouchControls&&Input.GetMouseButtonDown(0)&&CaveButton().Contains(GatherGuiPoint(Input.mousePosition))))){caveTransition=2;return;}
   stick=Vector2.zero;running=false;bool moveSeen=false,runSeen=false;
   for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began){if(CaveAtExit()&&CaveButton().Contains(GatherGuiPoint(t.position))){caveTransition=2;return;}if(runFinger<0&&Vector2.Distance(t.position,RunCenter())<70*UiScale)runFinger=t.fingerId;else if(moveFinger<0&&CanStartMove(t.position)){moveFinger=t.fingerId;dynamicOrigin=t.position;}}
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled)continue;
    if(t.fingerId==moveFinger){moveSeen=true;stick=Vector2.ClampMagnitude((t.position-ActiveMoveCenter())/(62*UiScale),1);}if(t.fingerId==runFinger){runSeen=true;running=true;}}
   if(!moveSeen)moveFinger=-1;if(!runSeen)runFinger=-1;
   running|=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
   var keys=new Vector2((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
   var d=Vector2.ClampMagnitude(keys+stick,1);var dir=new Vector3(d.x,0,d.y);float dt=Mathf.Min(Time.deltaTime,.05f);var p=player.position;var delta=dir*(running?RunSpeed:WalkSpeed)*dt*(CaveWading(p)?.66f:1f);var q=p+Vector3.right*delta.x;if(CaveWalk(q))p=q;q=p+Vector3.forward*delta.z;if(CaveWalk(q))p=q;
   p.y=CaveY+CaveFloorHeight(p.x+40,p.z+40)+.025f;float moved=Vector3.Distance(player.position,p);player.position=p;if(dir.sqrMagnitude>.001f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(dir),dt*12);AnimateLivingPlayer(moved,dt);
   caveLight.transform.position=p+Vector3.up*2.3f;Vector3 nearest=CavePos(caveLamps[0],2);float best=float.MaxValue;foreach(var a in caveLamps){var v=CavePos(a,2);float dist=(v-p).sqrMagnitude;if(dist<best){best=dist;nearest=v;}}caveFill.transform.position=Vector3.Lerp(caveFill.transform.position,nearest,1-Mathf.Exp(-dt*2f));
  }
  void CaveDraw(){
   var s=Screen.safeArea;float k=UiScale;UiBox(new Rect(s.xMin/k+18,(Screen.height-s.yMax)/k+18,230,64),UiPanelColor,14);UiLabel(new Rect(s.xMin/k+24,(Screen.height-s.yMax)/k+24,218,46),"Caverna",uiHeading);
   if(CaveAtExit()){UiTile(CaveButton(),true);UiLabel(CaveButton(),"Sair da caverna",uiDarkCenter);}
   if(TouchControls){DrawPauseEntry();var a=GatherGuiPoint(ActiveMoveCenter());if(!dynamicStick||moveFinger>=0){Circle(a,70,new Color(.1f,.19f,.15f,.28f));Circle(a+new Vector2(stick.x,-stick.y)*47,27,new Color(.95f,.97f,.91f,.78f));}UiControl(GatherGuiPoint(RunCenter()),52,"run",46,running);}
  }
  void DrawCaveFade(){if(caveFade>0)UiBox(new Rect(0,0,Screen.width/UiScale,Screen.height/UiScale),new Color(0,0,0,caveFade),0);}
 }
}
