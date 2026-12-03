using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int HighlandSeedOffset=4500000;
  static bool Highlands=>worldMap>=HighlandSeedOffset+10000;
  sealed partial class IslandShape {
   public float shelfZ,lipX,outletX,gateX,shelfHeight;
   public void InitHighlands(){
    shelfZ=21+3*Mathf.Sin(phase);
    outletX=RiverX(shelfZ);
    // Locate the original western bank, including the lake and meanders.
    float x=outletX;
    while(x>-45&&sizeScale*InlandLocal(x/sizeScale,shelfZ/sizeScale)<.5f)x-=.5f;
    lipX=x-2.5f;
    gateX=Mathf.Min(-5,lipX-8);
    shelfHeight=3.6f+relief*.6f;
   }
   public float StreamZ(float x){
    float bend=1.5f*(Mathf.Sin((x-lipX)*.115f+phase)-Mathf.Sin(phase));
    return shelfZ+bend*(1-Smooth(lipX,outletX,x));
   }
   public float StreamEdge(float x,float z){
    float cx=Mathf.Clamp(x,gateX-7,outletX);
    float dz=z-StreamZ(cx),dx=x-cx;
    return Mathf.Sqrt(dx*dx+dz*dz)-1.65f;
   }
   public float ShelfDepth(float x,float z){
    float ox=x-gateX;
    float west=x-(gateX-19)+1.2f*Mathf.Sin(z*.27f+phase);
    float east=lipX-x+.85f*Mathf.Sin((z-shelfZ)*.28f);
    float side=11.5f+1.2f*Mathf.Sin(.16f*ox+phase2)-Mathf.Abs(z-shelfZ);
    return Mathf.Min(west,Mathf.Min(east,side));
   }
   public float ShelfBlend(float x,float z){
    if(x<gateX-26||x>lipX+4||Mathf.Abs(z-shelfZ)>19)return 0;
    float access=1-Smooth(1.5f,3.8f,Mathf.Abs(x-gateX));
    float half=Mathf.Lerp(.75f,4.5f,access);
    return Smooth(-half,half,ShelfDepth(x,z));
   }
   public float StairEdge=>shelfZ-11.5f-1.2f*Mathf.Sin(phase2);
   public bool StairSurface(Vector3 p,out float height){
    height=0;if(Mathf.Abs(p.x-gateX)>1.18f)return false;
    int i=Mathf.FloorToInt((p.z-StairEdge)/.55f+8);
    if(i<0||i>=16)return false;
    height=Ground(gateX,StairEdge+(i-7.5f)*.55f+.27f)+.04f;
    return true;
   }
   public bool Passage(float x,float z,float margin)=>Mathf.Abs(x-gateX)<3.8f+margin&&Mathf.Abs(ShelfDepth(x,z))<5+margin;
   public bool Cliff(float x,float z){
    if(Mathf.Abs(x-gateX)<2.4f||x<gateX-22||x>lipX+2||Mathf.Abs(z-shelfZ)>15)return false;
    return Mathf.Abs(ShelfDepth(x,z))<1.15f;
   }
  }
  static float WaterDatum(float x,float z)=>WaterY+(Highlands?Island.shelfHeight*Island.ShelfBlend(x,z):0);
  static bool HighlandAccess(float x,float z,float margin)=>Highlands&&Island.Passage(x,z,margin);
  static bool HighlandFace(float x,float z)=>Highlands&&Island.Cliff(x,z);
  void CreateHighlandFeatures(){
   if(!Highlands)return;
   var s=Island;
   float edge=s.StairEdge;
   // One shared Blender tread on each landing. The navigation surface is continuous.
   for(int i=0;i<16;i++){
    float z=edge+(i-7.5f)*.55f;
    var tread=Pivot("Highland stone tread",landscape,new Vector3(s.gateX,Ground(s.gateX,z+.27f)+.04f,z));
    LoadHouseMesh(tread,"highland_tread","CreativeArt/");
   }
   var foot=new Vector3(s.lipX+1.15f,WaterY+.05f,s.StreamZ(s.lipX+1.15f));
   var spray=Pivot("Whitewater at the falls",landscape,foot);
   var ps=spray.gameObject.AddComponent<ParticleSystem>();
   ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.loop=true;main.startLifetime=.65f;main.startSpeed=.85f;main.gravityModifier=.35f;
   main.startSize=new ParticleSystem.MinMaxCurve(.09f,.23f);main.startColor=new Color(.83f,.97f,.95f,.73f);main.maxParticles=32;
   main.cullingMode=ParticleSystemCullingMode.Pause;
   var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(.35f,.12f,2.45f);
   var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.y=1.35f;
   var emission=ps.emission;emission.rateOverTime=24;
   var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=VillageWaterFxMaterial();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   ps.Play();
   for(int j=-2;j<=2;j++){
    var line=FountainLine(spray,"Cascade foam",13,.08f,false);line.startColor=new Color(.76f,.94f,.94f,.28f);line.endColor=new Color(.89f,1,1,.77f);
    for(int i=0;i<13;i++){
     float x=s.lipX-1.25f+i*.22f,z=s.StreamZ(x)+j*.47f;
     line.SetPosition(i,new Vector3(x,WaterDatum(x,z)+.055f,z)-foot);
    }
   }
  }
 }
}
