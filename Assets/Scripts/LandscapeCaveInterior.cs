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
  Light caveLight,caveFill; float caveFade; int caveTransition,caveNext;
  Color caveSky,caveEquator,caveGround,caveBackground,caveFogColor; float caveSun,caveFogDensity,caveAmbient;
  bool caveFog; CameraClearFlags caveClear; FogMode caveFogMode; AmbientMode caveAmbientMode;
  float[] caveVolumes;
  Vector2 caveStart=new Vector2(40,6);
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
   return CaveCell(Mathf.FloorToInt(x-r),Mathf.FloorToInt(z-r))&&CaveCell(Mathf.FloorToInt(x+r),Mathf.FloorToInt(z-r))&&CaveCell(Mathf.FloorToInt(x-r),Mathf.FloorToInt(z+r))&&CaveCell(Mathf.FloorToInt(x+r),Mathf.FloorToInt(z+r));
  }
  Material CaveMat(string hex,bool stone){
   var m=new Material(Resources.Load<Material>("LandscapeLit"));caveOwned.Add(m);m.SetColor("_BaseColor",C(hex));m.SetFloat("_Smoothness",.06f);
   if(stone){var tex=new Texture2D(64,64,TextureFormat.RGBA32,true);caveOwned.Add(tex);var pixels=new Color[4096];
    for(int y=0;y<64;y++)for(int x=0;x<64;x++){float u=x/64f*Mathf.PI*2,v=y/64f*Mathf.PI*2;float n=.79f+.08f*Mathf.Sin(u*3+Mathf.Cos(v*2))+.06f*Mathf.Cos(v*5+Mathf.Sin(u*4))+.04f*Mathf.Sin(u*13+v*9);pixels[y*64+x]=new Color(n,n,n,1);}
    tex.SetPixels(pixels);tex.wrapMode=TextureWrapMode.Repeat;tex.Apply(true,true);m.SetTexture("_BaseMap",tex);}
   return m;
  }
  sealed class CaveMeshData {
   public readonly List<Vector3> v=new List<Vector3>();public readonly List<Vector2> uv=new List<Vector2>();public readonly List<int> t=new List<int>();
   public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int i=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);uv.Add(new Vector2(0,0));uv.Add(new Vector2(0,1));uv.Add(new Vector2(1,1));uv.Add(new Vector2(1,0));t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i);t.Add(i+2);t.Add(i+3);}
  }
  void CaveMesh(string name,CaveMeshData d,Material m){
   if(d.v.Count==0)return;var mesh=new Mesh{name=name};mesh.SetVertices(d.v);mesh.SetUVs(0,d.uv);mesh.SetTriangles(d.t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();caveOwned.Add(mesh);
   var o=Pivot(name,caveRoom,Vector3.zero);o.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var r=o.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.Off;
  }
  void CaveBuild(int index){
   var site=activeCaveSites[index];var rng=new System.Random(unchecked(worldMap*7919+Mathf.RoundToInt(site.x*100)*31+Mathf.RoundToInt(site.z*100)));
   caveCells=new bool[CaveN,CaveN];caveRooms.Clear();caveLamps.Clear();caveRooms.Add(caveStart);CaveCarve(caveStart,4,4);
   Vector2[] anchors={new Vector2(39,21),new Vector2(18,32),new Vector2(61,34),new Vector2(34,48),new Vector2(19,63),new Vector2(59,64)};
   foreach(var a in anchors){var p=a+new Vector2(rng.Next(-3,4),rng.Next(-3,4));caveRooms.Add(p);CaveCarve(p,rng.Next(7,11),rng.Next(6,10));}
   int[,] edges={{0,1},{1,2},{1,3},{2,4},{3,4},{4,5},{4,6},{5,6}};
   for(int i=0;i<edges.GetLength(0);i++)CaveTunnel(caveRooms[edges[i,0]],caveRooms[edges[i,1]],rng);
   var floor=CaveMat("77747b",true);var wall=CaveMat("494851",true);var detail=CaveMat("777580",false);var crystal=CaveMat("70b6bd",false);crystal.EnableKeyword("_EMISSION");crystal.SetColor("_EmissionColor",C("447b83")*.6f);
   for(int cz=0;cz<CaveN;cz+=10)for(int cx=0;cx<CaveN;cx+=10){
    var f=new CaveMeshData();var w=new CaveMeshData();
    for(int z=cz;z<cz+10;z++)for(int x=cx;x<cx+10;x++)if(CaveCell(x,z)){
     float a=x-40,b=z-40;var p=new Vector3(a,0,b);var q=p+Vector3.right;var r=q+Vector3.forward;var s=p+Vector3.forward;
     f.Quad(p,s,r,q);
     // Cutaway walls: lower on the camera-facing side so the player remains visible.
     if(!CaveCell(x,z-1))CaveWall(w,q,p,.8f);
     if(!CaveCell(x,z+1))CaveWall(w,s,r,2.5f);
     if(!CaveCell(x-1,z))CaveWall(w,p,s,1.7f);
     if(!CaveCell(x+1,z))CaveWall(w,r,q,1.7f);
    }
    CaveMesh("Stone floor chunk",f,floor);CaveMesh("Rock wall chunk",w,wall);
   }
   var props=new CaveMeshData();var gems=new CaveMeshData();
   for(int z=3;z<CaveN-3;z++)for(int x=3;x<CaveN-3;x++)if(CaveCell(x,z)&&(!CaveCell(x+1,z)||!CaveCell(x-1,z)||!CaveCell(x,z+1)||!CaveCell(x,z-1))&&rng.NextDouble()<.17){
    var p=new Vector3(x-39.5f,0,z-39.5f);float size=.18f+(float)rng.NextDouble()*.35f;CaveSpire(props,p,size,size*.8f,6);
    if(rng.NextDouble()<.24)CaveSpire(gems,p+new Vector3(.14f,0,.08f),.13f,.6f+(float)rng.NextDouble()*.5f,5);
   }
   CaveMesh("Combined stone details",props,detail);CaveMesh("Combined crystal clusters",gems,crystal);
   foreach(var p in caveRooms)caveLamps.Add(p);
   caveLight=Pivot("Player lantern",caveRoom,Vector3.zero).gameObject.AddComponent<Light>();caveLight.type=LightType.Point;caveLight.range=8;caveLight.intensity=2.2f;caveLight.color=C("ffe0b0");caveLight.shadows=LightShadows.None;
   caveFill=Pivot("Nearby chamber glow",caveRoom,Vector3.zero).gameObject.AddComponent<Light>();caveFill.type=LightType.Point;caveFill.range=11;caveFill.intensity=1.4f;caveFill.color=C("83c4d4");caveFill.shadows=LightShadows.None;
  }
  void CaveWall(CaveMeshData d,Vector3 a,Vector3 b,float h){
   float ha=h*(.85f+.15f*Mathf.Sin(a.x*1.8f+a.z*2.1f)),hb=h*(.85f+.15f*Mathf.Sin(b.x*1.8f+b.z*2.1f));
   Vector3 inward=Vector3.Cross(Vector3.up,b-a).normalized*.18f;
   var aa=a+Vector3.up*ha-inward;var bb=b+Vector3.up*hb-inward;
   d.Quad(b,a,aa,bb);d.Quad(aa,bb,bb-inward*.9f,aa-inward*.9f);
  }
  void CaveSpire(CaveMeshData d,Vector3 p,float radius,float h,int n){
   for(int i=0;i<n;i++){float a=i*Mathf.PI*2/n,b=(i+1)*Mathf.PI*2/n;var v=p+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);var w=p+new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius);var top=p+new Vector3(radius*.2f,h,0);int k=d.v.Count;d.v.Add(v);d.v.Add(top);d.v.Add(w);d.uv.Add(Vector2.zero);d.uv.Add(Vector2.up);d.uv.Add(Vector2.right);d.t.Add(k);d.t.Add(k+1);d.t.Add(k+2);}
  }
  void EnterCave(){
   SaveRoots();caveReturn=player.position;caveReturnRot=player.rotation;HomeResetInput();CancelFishing();SelectGatherTool(0);
   caveSky=RenderSettings.ambientSkyColor;caveEquator=RenderSettings.ambientEquatorColor;caveGround=RenderSettings.ambientGroundColor;caveAmbient=RenderSettings.ambientIntensity;caveAmbientMode=RenderSettings.ambientMode;
   caveFog=RenderSettings.fog;caveFogColor=RenderSettings.fogColor;caveFogDensity=RenderSettings.fogDensity;caveFogMode=RenderSettings.fogMode;caveBackground=cam.backgroundColor;caveClear=cam.clearFlags;
   if(RenderSettings.sun!=null){caveSun=RenderSettings.sun.intensity;RenderSettings.sun.intensity=0;}
   var audio=new[]{windSource,waterSource,rainAudio};caveVolumes=new float[audio.Length];for(int i=0;i<audio.Length;i++)if(audio[i]!=null){caveVolumes[i]=audio[i].volume;audio[i].volume=0;}
   landscape.gameObject.SetActive(false);HomeWeatherEffects(false);
   RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientIntensity=1;RenderSettings.ambientSkyColor=C("42434e");RenderSettings.ambientEquatorColor=C("30313b");RenderSettings.ambientGroundColor=C("24252e");
   RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.045f;RenderSettings.fogColor=C("171820");cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C("171820");
   caveRoom=Pivot("Subterranean cave",transform,new Vector3(0,CaveY,0));CaveBuild(caveNext);player.position=CavePos(caveStart,.025f);player.rotation=Quaternion.identity;CameraPose(true);
  }
  void ExitCave(){
   if(!CaveInside)return;caveRoom.gameObject.SetActive(false);Destroy(caveRoom.gameObject);caveRoom=null;foreach(var o in caveOwned)if(o!=null)Destroy(o);caveOwned.Clear();caveCells=null;caveRooms.Clear();caveLamps.Clear();
   landscape.gameObject.SetActive(true);player.position=caveReturn;player.rotation=caveReturnRot;HomeWeatherEffects(true);
   RenderSettings.ambientMode=caveAmbientMode;RenderSettings.ambientIntensity=caveAmbient;RenderSettings.ambientSkyColor=caveSky;RenderSettings.ambientEquatorColor=caveEquator;RenderSettings.ambientGroundColor=caveGround;
   RenderSettings.fog=caveFog;RenderSettings.fogMode=caveFogMode;RenderSettings.fogColor=caveFogColor;RenderSettings.fogDensity=caveFogDensity;cam.clearFlags=caveClear;cam.backgroundColor=caveBackground;if(RenderSettings.sun!=null)RenderSettings.sun.intensity=caveSun;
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
   var d=Vector2.ClampMagnitude(keys+stick,1);var dir=new Vector3(d.x,0,d.y);float dt=Mathf.Min(Time.deltaTime,.05f);var p=player.position;var delta=dir*(running?RunSpeed:WalkSpeed)*dt;var q=p+Vector3.right*delta.x;if(CaveWalk(q))p=q;q=p+Vector3.forward*delta.z;if(CaveWalk(q))p=q;
   float moved=Vector3.Distance(player.position,p);player.position=p;if(dir.sqrMagnitude>.001f)player.rotation=Quaternion.Slerp(player.rotation,Quaternion.LookRotation(dir),dt*12);AnimateLivingPlayer(moved,dt);
   caveLight.transform.position=p+Vector3.up*2.3f;Vector3 nearest=CavePos(caveLamps[0],2);float best=float.MaxValue;foreach(var a in caveLamps){var v=CavePos(a,2);float dist=(v-p).sqrMagnitude;if(dist<best){best=dist;nearest=v;}}caveFill.transform.position=nearest;
  }
  void CaveDraw(){
   var s=Screen.safeArea;float k=UiScale;UiBox(new Rect(s.xMin/k+18,(Screen.height-s.yMax)/k+18,230,64),UiPanelColor,14);UiLabel(new Rect(s.xMin/k+24,(Screen.height-s.yMax)/k+24,218,46),"Caverna",uiHeading);
   if(CaveAtExit()){UiTile(CaveButton(),true);UiLabel(CaveButton(),"Sair da caverna",uiDarkCenter);}
   if(TouchControls){DrawPauseEntry();var a=GatherGuiPoint(ActiveMoveCenter());if(!dynamicStick||moveFinger>=0){Circle(a,70,new Color(.1f,.19f,.15f,.28f));Circle(a+new Vector2(stick.x,-stick.y)*47,27,new Color(.95f,.97f,.91f,.78f));}UiControl(GatherGuiPoint(RunCenter()),52,"run",46,running);}
  }
  void DrawCaveFade(){if(caveFade>0)UiBox(new Rect(0,0,Screen.width/UiScale,Screen.height/UiScale),new Color(0,0,0,caveFade),0);}
 }
}
