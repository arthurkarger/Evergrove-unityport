using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // All quality levels share the same physical spectrum; expensive pixel effects are optional.
  [SerializeField,Range(0,2)] float waterAmplitude=1f;
  [SerializeField,Range(.2f,2)] float waterSpeed=1f;
  [SerializeField,Range(0,.65f)] float waterSteepness=.32f;
  [SerializeField,Range(-180,180)] float waterWindDirection=0f;
  readonly Vector4[] waterSpectrum=new Vector4[3];
  // Water grids are static in world space; avoid reading every renderer's native
  // bounds and GameObject state on every camera update.
  struct WaterRenderSector {public Renderer renderer;public Bounds bounds;}
  readonly List<WaterRenderSector> waterSectors=new List<WaterRenderSector>();
  sealed class WaterVisibilityRegion {
   public Bounds bounds;
   public readonly List<int> sectors=new List<int>();
  }
  readonly Dictionary<Vector2Int,WaterVisibilityRegion> waterRegionIndex=new Dictionary<Vector2Int,WaterVisibilityRegion>();
  readonly List<WaterVisibilityRegion> waterRegions=new List<WaterVisibilityRegion>();
  void RegisterWaterSector(Renderer renderer){
   var bounds=renderer.bounds;var p=bounds.center;
   var key=new Vector2Int(Mathf.FloorToInt(p.x/32f),Mathf.FloorToInt(p.z/32f));
   if(!waterRegionIndex.TryGetValue(key,out var region)){
    region=new WaterVisibilityRegion{bounds=bounds};waterRegionIndex.Add(key,region);waterRegions.Add(region);
   }else region.bounds.Encapsulate(bounds);
   region.sectors.Add(waterSectors.Count);
   waterSectors.Add(new WaterRenderSector{renderer=renderer,bounds=bounds});
  }

  UniversalAdditionalCameraData waterCameraData;
  ReflectionProbe waterProbe;
  int waterProbeJob=-1;
  float nextWaterProbe;
  Vector4 waterImpact;
  float waterImpactStart=-100f;
  static float WaterGeometryFade(float x,float z){
   return 1-Smooth(LargeIsland?96:68,LargeIsland?112:80,Mathf.Max(Mathf.Abs(x),Mathf.Abs(z)));
  }
  float cachedWaterDirection=float.NaN,cachedWaterAmplitude=float.NaN,cachedWaterSpeed=float.NaN,cachedWaterSteepness=float.NaN;
  readonly Vector4[] shaderWaveRates=new Vector4[3];
  readonly float[] waveNumber=new float[3],waveFrequency=new float[3];
  void ConfigureWaterSpectrum(){
   if(cachedWaterDirection!=waterWindDirection){
   cachedWaterDirection=waterWindDirection;
   float turn=waterWindDirection*Mathf.Deg2Rad;
   for(int i=0;i<3;i++){
    float angle=turn+(i==0?1.0f:i==1?2.42f:-.18f);
    waterSpectrum[i]=new Vector4(Mathf.Cos(angle),Mathf.Sin(angle),i==0?.083f:i==1?.039f:.015f,i==0?5.6f:i==1?2.9f:1.65f);
   }
   for(int i=0;i<3;i++){waveNumber[i]=2*Mathf.PI/waterSpectrum[i].w;waveFrequency[i]=Mathf.Sqrt(9.81f*waveNumber[i]);shaderWaveRates[i]=new Vector4(waveNumber[i],waveFrequency[i],0,0);}
   Shader.SetGlobalVectorArray("_EverWaveRates",shaderWaveRates);
   Shader.SetGlobalVectorArray("_EverWaterSpectrum",waterSpectrum);
   }
   if(cachedWaterAmplitude!=waterAmplitude||cachedWaterSpeed!=waterSpeed||cachedWaterSteepness!=waterSteepness){
    cachedWaterAmplitude=waterAmplitude;cachedWaterSpeed=waterSpeed;cachedWaterSteepness=waterSteepness;
    Shader.SetGlobalVector("_EverWaterShape",new Vector4(waterAmplitude,waterSpeed,waterSteepness,0));
   }
  }
  void CreateRealWater(){
   ConfigureWaterSpectrum();
   Shader.SetGlobalFloat("_EverWaterClock",Time.time);
   Shader.SetGlobalVector("_EverWaterImpact",Vector4.zero);
   ClearCanoeWake();
   var mat=Copy("LandscapeWater");villageWaterMaterial=mat;
   mat.SetColor("_Deep",C("125671"));mat.SetColor("_Shallow",C("53b6b0"));
   mat.SetTexture("_BankTex",shorelineMap);mat.SetFloat("_MapExtent",Extent);
   // Fine, shared-edge grids near the playable island. Distant strips are flat and meet
   // the inner grid where displacement fades to zero. No per-frame mesh allocations.
   float tile=LightweightRendering?8f:16f;int tiles=(LargeIsland?14:10)*(LightweightRendering?2:1);float half=tiles*tile*.5f;
   for(int z=0;z<tiles;z++)for(int x=0;x<tiles;x++){
    float x0=-half+x*tile,z0=-half+z*tile;
    int resolution=LightweightRendering?12:32;
    WaterTile(mat,x0,z0,x0+tile,z0+tile,resolution,resolution,true);
   }
   float s=OceanExtent;
   WaterTile(mat,-s,-s,s,-half,1,1,false);
   WaterTile(mat,-s,half,s,s,1,1,false);
   WaterTile(mat,-s,-half,-half,half,1,1,false);
   WaterTile(mat,half,-half,s,half,1,1,false);
  }
  // Reject only fully dry sectors using every texel in the shader's bilinear
  // sampling footprint, plus a generous margin for Gerstner displacement.
  bool WaterSectorDry(float x0,float z0,float x1,float z1){
   if(waterBuildBankPixels==null)return false;
   const float margin=2f;
   if(x0-margin<=-Extent||z0-margin<=-Extent||x1+margin>=Extent||z1+margin>=Extent)return false;
   int size=waterBuildBankSize;
   int loX=Mathf.Max(0,Mathf.FloorToInt(((x0-margin)/(2*Extent)+.5f)*size-.5f));
   int hiX=Mathf.Min(size-1,Mathf.CeilToInt(((x1+margin)/(2*Extent)+.5f)*size-.5f));
   int loZ=Mathf.Max(0,Mathf.FloorToInt(((z0-margin)/(2*Extent)+.5f)*size-.5f));
   int hiZ=Mathf.Min(size-1,Mathf.CeilToInt(((z1+margin)/(2*Extent)+.5f)*size-.5f));
   for(int z=loZ;z<=hiZ;z++)for(int x=loX;x<=hiX;x++)
    if(waterBuildBankPixels[z*size+x].r<132)return false;
   return true;
  }
  void WaterTile(Material mat,float x0,float z0,float x1,float z1,int nx,int nz,bool displaced){
   if(displaced&&WaterSectorDry(x0,z0,x1,z1))return;
   if(displaced)waterTileOrigins.Add(new Vector2Int(Mathf.RoundToInt(x0),Mathf.RoundToInt(z0)));
   int stride=nx+1;var v=new Vector3[stride*(nz+1)];var c=new Color[v.Length];var indices=new int[nx*nz*6];
   for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++){
    float px=Mathf.Lerp(x0,x1,(float)x/nx),pz=Mathf.Lerp(z0,z1,(float)z/nz);
    int j=z*stride+x;v[j]=new Vector3(px,WaterY,pz);
    if(displaced){
     float coast=Coast(px,pz),inland=Inland(px,pz),sea=Smooth(.05f,1.4f,inland-coast);
     float amplitude=Smooth(.10f,1.35f,-Mathf.Min(coast,inland))*Mathf.Lerp(.28f,1f,sea)*WaterGeometryFade(px,pz);
     c[j]=new Color(amplitude,1-sea,0,1);
    }else c[j]=new Color(0,0,0,1);
   }
   int k=0;for(int z=0;z<nz;z++)for(int x=0;x<nx;x++){
    int a=z*stride+x,b=a+stride;
    indices[k++]=a;indices[k++]=b;indices[k++]=a+1;indices[k++]=a+1;indices[k++]=b;indices[k++]=b+1;
   }
   var mesh=new Mesh{name="Water grid"};mesh.vertices=v;mesh.colors=c;mesh.triangles=indices;mesh.RecalculateBounds();
   var bounds=mesh.bounds;bounds.Expand(new Vector3(2,2,2));mesh.bounds=bounds;mesh.UploadMeshData(true);
   var go=MeshObject("Water render sector",mesh,mat);go.layer=4;
   var renderer=go.GetComponent<MeshRenderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;
   renderer.receiveShadows=false;renderer.reflectionProbeUsage=ReflectionProbeUsage.Simple;RegisterWaterSector(renderer);
  }
  // A desktop Ultra probe captures nearby scenery infrequently. Mobile never renders six extra faces.
  int lastVisibleWaterSector=-1;
  bool VisibleWaterSector(int i,float margin){
   if(i<0||i>=waterSectors.Count)return false;
   var sector=waterSectors[i];if(sector.renderer==null||!sector.renderer.gameObject.activeInHierarchy)return false;
   var b=sector.bounds;if(margin>0)b.Expand(margin*2);
   return GeometryUtility.TestPlanesAABB(worldViewPlanes,b);
  }
  bool CameraSeesWater(float margin=0){
   RefreshViewPlanes();
   if(VisibleWaterSector(lastVisibleWaterSector,margin))return true;
   // The union bounds are conservative: a region rejected by the frustum
   // cannot contain any intersecting child sector. Keep the individual test.
   foreach(var region in waterRegions){
    var bounds=region.bounds;if(margin>0)bounds.Expand(margin*2);
    if(!GeometryUtility.TestPlanesAABB(worldViewPlanes,bounds))continue;
    foreach(int i in region.sectors)if(i!=lastVisibleWaterSector&&VisibleWaterSector(i,margin)){lastVisibleWaterSector=i;return true;}
   }
   lastVisibleWaterSector=-1;return false;
  }
  void UpdateWaterCameraCopy(){
   if(cam==null||!LightweightRendering)return;
   if(waterCameraData==null)waterCameraData=cam.GetUniversalAdditionalCameraData();
   bool needsColor=false;
   if(titleQuality>=2&&!HomeInside){
    needsColor=CameraSeesWater();
   }
   var option=needsColor?CameraOverrideOption.On:CameraOverrideOption.Off;
   if(waterCameraData.requiresColorOption!=option)waterCameraData.requiresColorOption=option;
  }
  void UpdateRealWater(){
   UpdateWaterCameraCopy();ConfigureWaterSpectrum();
   Shader.SetGlobalFloat("_EverWaterClock",Time.time);
   waterImpact.z=Mathf.Max(0,Time.time-waterImpactStart);
   if(waterImpact.z>1.4f)waterImpact.w=0;
   Shader.SetGlobalVector("_EverWaterImpact",waterImpact);
   if(CanoeActive)UpdateCanoeWaterShader();
   bool capture=(cinematicActive||(!LightweightRendering&&titleQuality==3))&&!titleOpen;
   if(!capture){if(waterProbe!=null)waterProbe.enabled=false;Shader.SetGlobalFloat("_EverWaterProbe",0);return;}
   if(waterProbe==null){
    var go=new GameObject("Water environment probe");go.transform.SetParent(landscape,false);
    waterProbe=go.AddComponent<ReflectionProbe>();waterProbe.mode=ReflectionProbeMode.Realtime;
    waterProbe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;waterProbe.timeSlicingMode=ReflectionProbeTimeSlicingMode.IndividualFaces;
    waterProbe.resolution=128;waterProbe.hdr=false;waterProbe.size=new Vector3(160,80,160);waterProbe.boxProjection=false;
    waterProbe.cullingMask=~(1<<4);waterProbe.clearFlags=ReflectionProbeClearFlags.SolidColor;
    waterProbe.nearClipPlane=.15f;waterProbe.farClipPlane=85f;waterProbe.intensity=1;
   }
   waterProbe.clearFlags=cinematicActive&&cinemaSky!=null?ReflectionProbeClearFlags.Skybox:ReflectionProbeClearFlags.SolidColor;
   waterProbe.enabled=true;
   bool ready=waterProbeJob>=0&&waterProbe.IsFinishedRendering(waterProbeJob);
   Shader.SetGlobalFloat("_EverWaterProbe",ready?1:0);
   if(Time.unscaledTime>=nextWaterProbe&&(waterProbeJob<0||ready)&&CameraSeesWater(6f)&&(!cinematicActive||!LightweightRendering||cinemaFrameAverage<.040f||waterProbeJob<0)){
    waterProbe.transform.position=(cinematicActive?cam.transform.position:player.position)+Vector3.up*2;
    waterProbe.backgroundColor=RenderSettings.ambientSkyColor;
    waterProbeJob=waterProbe.RenderProbe();nextWaterProbe=Time.unscaledTime+(cinematicActive?(LightweightRendering?14:6):18);
   }
  }
  void WaterDisplacement(Vector2 p,out Vector2 horizontal,out float height){
   horizontal=Vector2.zero;height=0;
   float coast=Coast(p.x,p.y),inland=Inland(p.x,p.y);
   float sea=Smooth(.05f,1.4f,inland-coast);
   float ice=Smooth(.22f,.72f,seasonSnow)*seasonBlend.w*(1-sea);
   float scale=Smooth(.10f,1.35f,-Mathf.Min(coast,inland))*Mathf.Lerp(.28f,1f,sea)*WaterGeometryFade(p.x,p.y)*waterAmplitude*(.75f+weatherWind*.85f)*(1-ice*.98f);
   if(scale==0)return;
   float t=Time.time*waterSpeed;
   for(int i=0;i<3;i++){
    var wave=waterSpectrum[i];var dir=new Vector2(wave.x,wave.y);
    float a=wave.z*scale,phase=waveNumber[i]*Vector2.Dot(dir,p)-waveFrequency[i]*t;
    horizontal+=dir*(waterSteepness*a*Mathf.Cos(phase));height+=a*Mathf.Sin(phase);
   }
  }
  public float WaterSurfaceHeight(float x,float z){
   // Undo horizontal Gerstner displacement before evaluating world-space height.
   Vector2 target=new Vector2(x,z),p=target;
   for(int i=0;i<3;i++){WaterDisplacement(p,out var h,out _);p=target-h;}
   WaterDisplacement(p,out _,out float y);return WaterY+y;
  }
  public bool TryGetWaterSurface(Vector3 point,out float height){
   height=WaterSurfaceHeight(point.x,point.z);
   return Bank(point.x,point.z)<-.035f;
  }
  public void ReportWaterImpact(Vector3 point,float strength){
   waterImpact=new Vector4(point.x,point.z,0,Mathf.Clamp01(strength));waterImpactStart=Time.time;
  }
 }
}
