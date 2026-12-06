using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Soil is a terrain material layer, not a raised object. Rebuilt from existing FarmPlot saves.
  Texture2D farmSurfaceMap,farmSoilArt;
  bool farmSurfaceDirty;
  readonly Dictionary<Vector2Int,int> farmSurfaceStates=new Dictionary<Vector2Int,int>();
  readonly Mesh[,] cropMeshes=new Mesh[7,4];
  Material cropMaterial;
  void InitFarmSurface(){
   farmSurfaceMap=new Texture2D(paintedPathSize,paintedPathSize,TextureFormat.RGBA32,false,true){
    name="Farm soil state",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
   farmSurfaceMap.SetPixels32(new Color32[paintedPathSize*paintedPathSize]);
   farmSurfaceMap.Apply(false,false);owned.Add(farmSurfaceMap);
   Shader.SetGlobalTexture("_EvergroveFarmMap",farmSurfaceMap);
   Shader.SetGlobalVector("_EvergroveFarmParams",new Vector4(paintedPathOffset,1f/paintedPathSize,0,0));
  }
  void EnsureFarmSoilArt(){
   if(farmSoilArt!=null)return;
   const int size=64;var pixels=new Color32[size*size];
   var brown=new Color32(107,66,40,255);var gold=new Color32(178,123,76,255);
   for(int y=0;y<size;y++)for(int x=0;x<size;x++){
    float u=(x+.5f)/size,v=(y+.5f)/size;
    // Three continuous furrows; tileable pixel clusters instead of photorealistic noise.
    float warp=.025f*Mathf.Sin(v*Mathf.PI*4)+.012f*Mathf.Sin(v*Mathf.PI*10);
    float phase=Mathf.Repeat((u+warp)*3,1);
    float ridge=Mathf.SmoothStep(0,1,Mathf.Clamp01((phase-.12f)/.48f))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((phase-.70f)/.23f)));
    float grain=PaintRand(x/3,y/3,742);
    float clod=PaintRand(x/5,y/4,923);
    float shade=Mathf.Clamp01(.12f+ridge*.62f+grain*.14f+clod*.15f);
    // Distinct little clods on the ridges and darker cracks in the troughs.
    if(grain>.89f&&ridge>.45f)shade=Mathf.Min(1,shade+.13f);
    if(clod<.09f&&ridge<.45f)shade*=.62f;
    pixels[y*size+x]=Color32.Lerp(brown,gold,shade);
   }
   farmSoilArt=new Texture2D(size,size,TextureFormat.RGBA32,true,false){
    name="Cartoon tilled soil",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear,anisoLevel=2};
   farmSoilArt.SetPixels32(pixels);farmSoilArt.Apply(true,true);owned.Add(farmSoilArt);
   Shader.SetGlobalTexture("_EvergroveFarmSoil",farmSoilArt);
  }
  void SetFarmSurface(Vector2Int cell,FarmPlot plot){
   if(farmSurfaceMap==null||!PaintCellInBounds(cell))return;
   int state=plot==null?0:(plot.wet?2:1)+(plot.fertilized?4:0);
   farmSurfaceStates.TryGetValue(cell,out int previous);
   if(previous==state)return;
   if(state==0)farmSurfaceStates.Remove(cell);
   else {farmSurfaceStates[cell]=state;EnsureFarmSoilArt();}
   farmSurfaceMap.SetPixel(cell.x+paintedPathOffset,cell.y+paintedPathOffset,
    new Color32((byte)(plot==null?0:plot.wet?170:85),(byte)(plot!=null&&plot.fertilized?255:0),0,255));
   farmSurfaceDirty=true;
  }
  void FlushFarmSurface(){
   if(!farmSurfaceDirty||farmSurfaceMap==null)return;
   farmSurfaceMap.Apply(false,false);farmSurfaceDirty=false;
   Shader.SetGlobalVector("_EvergroveFarmParams",new Vector4(paintedPathOffset,1f/paintedPathSize,farmSurfaceStates.Count>0?1:0,0));
  }

  // All crops use one shared material and 28 reusable meshes (7 species x 4 stages).
  // Folded leaves and low-sided profiles give readable silhouettes without individual
  // GameObjects, colliders or expensive UV spheres.
  sealed class CropMeshBuilder {
   readonly List<Vector3> v=new List<Vector3>();
   readonly List<Color32> colors=new List<Color32>();
   readonly List<int> tris=new List<int>();
   int Add(Vector3 p,Color32 c){int i=v.Count;v.Add(p);colors.Add(c);return i;}
   void Tri(int a,int b,int c){tris.Add(a);tris.Add(b);tris.Add(c);}
   static Color32 Tint(Color32 c,float s)=>new Color32((byte)Mathf.Clamp(c.r*s,0,255),(byte)Mathf.Clamp(c.g*s,0,255),(byte)Mathf.Clamp(c.b*s,0,255),255);
   public void Profile(Vector3 origin,float height,float radius,float depth,float[] levels,float[] widths,int sides,Color32 color){
    int first=v.Count;
    for(int j=0;j<levels.Length;j++)for(int k=0;k<sides;k++){
     float a=k*Mathf.PI*2/sides;
     Add(origin+new Vector3(Mathf.Cos(a)*radius*widths[j],levels[j]*height,Mathf.Sin(a)*depth*widths[j]),Tint(color,.86f+.14f*levels[j]+.045f*Mathf.Cos(a)));
    }
    for(int j=0;j<levels.Length-1;j++)for(int k=0;k<sides;k++){
     int a=first+j*sides+k,b=first+(j+1)*sides+k,c=first+(j+1)*sides+(k+1)%sides,d=first+j*sides+(k+1)%sides;
     Tri(a,b,c);Tri(a,c,d);
    }
    int bot=Add(origin+Vector3.up*(levels[0]*height),Tint(color,.85f));
    int top=Add(origin+Vector3.up*(levels[levels.Length-1]*height),color);
    for(int k=0;k<sides;k++){
     Tri(bot,first+k,first+(k+1)%sides);
     int last=first+(levels.Length-1)*sides;Tri(top,last+(k+1)%sides,last+k);
    }
   }
   public void Stem(Vector3 a,Vector3 b,float r,Color32 c){
    // A tapered six-sided stem, transformed as a single mesh section.
    Vector3 dir=b-a;float len=dir.magnitude;if(len<.001f)return;
    Quaternion q=Quaternion.FromToRotation(Vector3.up,dir/len);
    int first=v.Count;Profile(Vector3.zero,len,r,r,new[]{0f,1f},new[]{1f,.62f},5,c);
    for(int j=first;j<v.Count;j++)v[j]=a+q*v[j];
   }
   public void Leaf(Vector3 root,float angle,float length,float width,float lift,Color32 color){
    Vector3 d=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
    Vector3 side=new Vector3(-d.z,0,d.x);
    int a=Add(root,Tint(color,.82f));
    int b=Add(root+d*(length*.44f)+side*width+Vector3.up*(lift*.55f),Tint(color,.88f));
    int c=Add(root+d*(length*.50f)+Vector3.up*(lift*.7f+width*.38f),Tint(color,1.12f));
    int e=Add(root+d*(length*.44f)-side*width+Vector3.up*(lift*.55f),color);
    int tip=Add(root+d*length+Vector3.up*lift,Tint(color,1.03f));
    Tri(a,b,c);Tri(b,tip,c);Tri(a,c,e);Tri(c,tip,e);
   }
   public Mesh Finish(string name){
    var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetColors(colors);mesh.SetTriangles(tris,0);
    mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);return mesh;
   }
  }
  static Color32 CropColor(string hex){
   ColorUtility.TryParseHtmlString("#"+hex,out Color c);
   // Match color-space conversion of the game's other material colors.
   return QualitySettings.activeColorSpace==ColorSpace.Linear?(Color32)c.linear:(Color32)c;
  }
  Mesh MakeCropMesh(int crop,int stage){
   var b=new CropMeshBuilder();
   Color32 green=CropColor("659b46"),light=CropColor("8ebf55"),dark=CropColor("3e703b"),stem=CropColor("769442");
   float s=new[]{.34f,.59f,.82f,1f}[stage];float h=new[]{.31f,.68f,.34f,.57f,.76f,.28f,.44f}[crop]*s;
   Vector3 P(float x,float z,float y=0)=>new Vector3(x,y,z);
   void Leaf(Vector3 p,float a,float len,float w,float lift,Color32 col)=>b.Leaf(p,a,len*s,w*s,lift*s,col);
   void Fruit(Vector3 p,float r,float height,Color32 col,bool berry=false){
    b.Profile(p,height,r,r,new[]{0f,.20f,.63f,1f},berry?new[]{.08f,.60f,1f,.42f}:new[]{.32f,.88f,1f,.32f},7,col);
   }
   int plants=stage==0?2:crop==1?5:crop==4?2:3;
   for(int j=0;j<plants;j++){
    float a=j*Mathf.PI*2/plants+.4f;Vector3 root=P(Mathf.Cos(a)*.15f,Mathf.Sin(a)*.15f);
    if(crop==0){ // carrots: fern-like upright foliage, orange crown at maturity
     for(int k=0;k<4;k++){
      float ang=a+k*1.57f;Leaf(root,ang,.17f,.034f,.30f,k%2==0?green:light);
      if(stage>=2)Leaf(root+Vector3.up*(h*.45f),ang+.3f,.12f,.025f,.12f,dark);
     }
     if(stage==3)b.Profile(root-Vector3.up*.025f,.11f,.065f,.065f,new[]{0f,.36f,1f},new[]{.35f,.84f,1f},7,CropColor("e89438"));
    }else if(crop==1){ // wheat: slender stalks and chunky gold ears
     b.Stem(root,root+Vector3.up*h,.012f*s,stage==3?CropColor("baa45d"):stem);
     Leaf(root+Vector3.up*(h*.24f),a,.15f,.025f,.17f,green);
     Leaf(root+Vector3.up*(h*.42f),a+2.7f,.13f,.022f,.13f,light);
     if(stage>=2){
      var gold=CropColor(stage==3?"e6bd62":"9eaf58");
      b.Profile(root+Vector3.up*(h*.73f),.23f*s,.045f*s,.038f*s,new[]{0f,.22f,.72f,1f},new[]{.28f,1f,.84f,.10f},6,gold);
      for(int k=0;k<3;k++)Leaf(root+Vector3.up*(h*.76f+k*.045f*s),a+k*Mathf.PI,.054f,.018f,.056f,gold);
     }
    }else if(crop==2){ // potatoes: rounded leafy mounds, roots stay below ground
     b.Stem(root,root+Vector3.up*(h*.68f),.018f*s,stem);
     for(int k=0;k<5;k++)Leaf(root+Vector3.up*(h*(.18f+k*.10f)),a+k*2.4f,.23f,.071f,.075f,k%2==0?green:light);
     if(stage==3){Leaf(root+Vector3.up*h,a,.065f,.026f,.005f,CropColor("e3d3ee"));Leaf(root+Vector3.up*h,a+Mathf.PI,.065f,.026f,.005f,CropColor("e3d3ee"));}
    }else if(crop==3){ // tomato clusters with star-shaped green calyx
     b.Stem(root,root+Vector3.up*h,.018f*s,stem);
     for(int k=0;k<5;k++)Leaf(root+Vector3.up*(h*(.15f+k*.15f)),a+k*2.4f,.21f,.052f,.05f,k%2==0?green:dark);
     if(stage>=2)for(int k=0;k<2;k++){
      float ang=a+k*2.8f;Vector3 p=root+P(Mathf.Cos(ang)*.095f,Mathf.Sin(ang)*.095f,h*(.36f+k*.24f));
      Fruit(p,.073f*s,.13f*s,CropColor(stage==3?"df5242":"83a447"));
      for(int n=0;n<3;n++)Leaf(p+Vector3.up*(.12f*s),n*2.1f,.055f,.014f,.008f,dark);
     }
    }else if(crop==4){ // corn: long bent leaves, distinct yellow ears and husks
     b.Stem(root,root+Vector3.up*h,.024f*s,stem);
     for(int k=0;k<4;k++)Leaf(root+Vector3.up*(h*(.18f+k*.16f)),a+k*Mathf.PI,.27f,.058f,.10f,k%2==0?green:light);
     if(stage>=2){
      Vector3 p=root+P(.05f,.01f,h*.38f);
      b.Profile(p,.27f*s,.057f*s,.052f*s,new[]{0f,.16f,.76f,1f},new[]{.25f,.94f,1f,.12f},7,CropColor(stage==3?"efc45b":"99b35a"));
      Leaf(p,a,.12f,.045f,.24f,green);Leaf(p,a+Mathf.PI,.11f,.042f,.22f,dark);
     }
     if(stage==3)for(int k=0;k<3;k++)Leaf(root+Vector3.up*h,k*2.1f,.07f,.014f,.09f,CropColor("c2a464"));
    }else if(crop==5){ // strawberry: trifoliate leaves and tapered red fruit
     for(int k=0;k<3;k++)Leaf(root+Vector3.up*(h*.22f),a+k*2.1f,.20f,.068f,.13f,k==0?light:green);
     if(stage>=2){
      Vector3 p=root+P(.06f*Mathf.Cos(a),.06f*Mathf.Sin(a),.04f);
      Fruit(p,.071f*s,.13f*s,CropColor(stage==3?"dc4854":"acc66d"),true);
      for(int k=0;k<3;k++)Leaf(p+Vector3.up*(.12f*s),a+k*2.1f,.051f,.016f,.012f,dark);
      if(stage==3)for(int k=0;k<3;k++){
       float ang=a+k*2.1f;Vector3 dot=p+P(Mathf.Cos(ang)*.057f,Mathf.Sin(ang)*.057f,.073f);
       b.Profile(dot,.013f,.007f,.007f,new[]{0f,1f},new[]{.8f,.35f},4,CropColor("f5d394"));
      }
     }
    }else{ // flowers: rounded five-petal heads rather than generic leafy stems
     b.Stem(root,root+Vector3.up*h,.013f*s,stem);
     Leaf(root+Vector3.up*(h*.3f),a,.15f,.039f,.07f,green);
     Leaf(root+Vector3.up*(h*.48f),a+2.5f,.13f,.035f,.055f,light);
     if(stage>=2){
      Vector3 p=root+Vector3.up*h;Color32 petal=CropColor(stage==3?"f6e7c7":"c5d58e");
      for(int k=0;k<5;k++)Leaf(p,k*Mathf.PI*2/5+a,.105f,.047f,.018f,petal);
      b.Profile(p,.032f*s,.043f*s,.043f*s,new[]{0f,.65f,1f},new[]{.8f,1f,.60f},7,CropColor("e5b64e"));
     }
    }
   }
   return b.Finish("Crop "+crop+" stage "+stage);
  }
  bool RenderDetailedCrop(FarmPlot f,int stage){
   if(f.crop<0||f.crop>=7)return false;
   if(cropMaterial==null){
    var shader=Shader.Find("Evergrove/Foliage");if(shader==null)return false;
    cropMaterial=new Material(shader){name="Shared crop material",enableInstancing=true};
    cropMaterial.SetFloat("_CropMode",1);cropMaterial.SetFloat("_GrassMode",0);
    cropMaterial.SetFloat("_WhiteBaseMap",1);cropMaterial.SetFloat("_Wind",.018f);
    cropMaterial.SetColor("_BaseColor",Color.white);owned.Add(cropMaterial);
   }
   var mesh=cropMeshes[f.crop,stage];
   if(mesh==null){mesh=MakeCropMesh(f.crop,stage);cropMeshes[f.crop,stage]=mesh;owned.Add(mesh);}
   var mf=f.visual.gameObject.AddComponent<MeshFilter>();mf.sharedMesh=mesh;
   var mr=f.visual.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=cropMaterial;
   mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=true;
   unchecked{f.visual.localRotation=Quaternion.Euler(0,((uint)(f.x*73856093^f.z*19349663)%4)*90,0);}
   return true;
  }
 }
}
