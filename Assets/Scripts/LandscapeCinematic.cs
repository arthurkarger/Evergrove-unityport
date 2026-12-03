using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  Volume villageGlow;
  UniversalAdditionalCameraData villageCamera;
  int villageAtmosphereTier=-1;
  void UpdateVillageAtmosphere(float night){
   if(cam==null||cinematicActive)return;
   if(villageCamera==null)villageCamera=cam.GetUniversalAdditionalCameraData();
   if(villageAtmosphereTier!=titleQuality){
    villageAtmosphereTier=titleQuality;
    villageCamera.SetRenderer(titleQuality==3&&Resources.Load<UniversalRendererData>("EvergroveCinemaRenderer")!=null?1:-1);
    cam.useOcclusionCulling=true;
   }
   if(titleQuality>=2&&villageGlow==null){
    var root=new GameObject("Village evening glow");root.transform.SetParent(cam.transform,false);
    villageGlow=root.AddComponent<Volume>();villageGlow.isGlobal=true;villageGlow.priority=-5;
    var profile=ScriptableObject.CreateInstance<VolumeProfile>();owned.Add(profile);villageGlow.sharedProfile=profile;
    var bloom=profile.Add<Bloom>(true);owned.Add(bloom);bloom.threshold.Override(.92f);bloom.scatter.Override(.48f);bloom.intensity.Override(.13f);
   }
   if(villageGlow!=null)villageGlow.weight=titleQuality>=2&&!HomeInside?night:0;
   villageCamera.renderPostProcessing=villageGlow!=null&&villageGlow.weight>.01f;
  }
  // Cinematic tools are available only on the disposable developer island.
  const string DevMerchantId="evergrove.dev.merchant";
  bool cinematicActive,cinematicHidden,cinematicNpcPage,cinematicFreeze;
  Vector3 cinemaPosition,cinemaVelocity;
  float cinemaYaw,cinemaPitch,cinemaFov=55f,cinemaSpeed=4f;
  float cinemaSavedFar,cinemaSavedNear,cinemaSavedFov,cinemaSavedSize;
  bool cinemaSavedOrtho;
  int cinemaMoveFinger=-1,cinemaLookFinger=-1,cinemaHeightFinger=-1;
  Vector2 cinemaStick,cinemaLookLast;
  float cinemaVertical,cinemaLastReveal=-10;
  readonly HashSet<string> cinemaStaged=new HashSet<string>();
  readonly string[] cinemaNpcIds={TravelerId,FisherId,GardenerId,CarpenterId,CookId,EntomologistId,PirateId,DevMerchantId};
  readonly string[] cinemaNpcNames={"Viajante","Pescador","Jardineiro","Carpinteiro","Cozinheiro","Entomólogo","Pirata","Vendedor ambulante"};
  string cinemaNotice="";
  void ResetCinemaTouch(){cinemaMoveFinger=cinemaLookFinger=cinemaHeightFinger=-1;cinemaStick=Vector2.zero;cinemaVertical=0;cinemaVelocity=Vector3.zero;}
  void BeginCinematic(){
   if(!DeveloperWorld||WebDemo||HomeInside||CanoeActive||cam==null||titleOpen)return;
   if(cinematicActive)return;
   cinemaSavedOrtho=cam.orthographic;cinemaSavedSize=cam.orthographicSize;cinemaSavedNear=cam.nearClipPlane;cinemaSavedFar=cam.farClipPlane;cinemaSavedFov=cam.fieldOfView;
   cinemaPosition=cam.transform.position;var angles=cam.transform.eulerAngles;
   cinemaYaw=angles.y;cinemaPitch=Mathf.DeltaAngle(0,angles.x);
   cinemaFov=55;cinemaSpeed=4;cinematicFreeze=false;cinematicHidden=false;cinematicNpcPage=false;cinemaNotice="";
   ResetCinemaTouch();CancelFishing();actionQueued=false;running=false;stick=Vector2.zero;cinematicActive=true;
   cam.orthographic=false;cam.nearClipPlane=.05f;cam.farClipPlane=Mathf.Max(160,cinemaSavedFar);cam.fieldOfView=cinemaFov;
   ResumePause();ApplyCinemaPose(true);BeginCinemaGraphics();
  }
  void EndCinematic(bool menu){
   if(!cinematicActive)return;
   if(menu){cinemaExiting=true;return;}
   FinishCinematic(false);
  }
  void FinishCinematic(bool menu){
   cinematicActive=false;EndCinemaGraphics();cinematicHidden=false;cinematicNpcPage=false;ResetCinemaTouch();cinemaStaged.Clear();
   cam.orthographic=cinemaSavedOrtho;cam.orthographicSize=cinemaSavedSize;cam.nearClipPlane=cinemaSavedNear;cam.farClipPlane=cinemaSavedFar;cam.fieldOfView=cinemaSavedFov;
   CameraPose(true);nextTreeLod=0;
   if(menu){OpenPause();pausePage=5;}
  }
  Rect CinemaArea()=>TitleArea();
  Rect CinemaTop(int i){var p=CinemaArea();float w=Mathf.Min(116,(p.width-32)/6);return new Rect(p.x+8+i*(w+3),p.y+8,w,42);}
  Rect CinemaHide(){var p=CinemaArea();return new Rect(p.xMax-106,p.y+8,98,42);}
  Rect CinemaPad(){var p=CinemaArea();return new Rect(p.x+22,p.yMax-204,176,176);}
  Rect CinemaHeight(int i){var p=CinemaArea();return new Rect(p.xMax-94,p.yMax-196+i*76,72,64);}
  Rect CinemaOpt(int i){var p=CinemaArea();return new Rect(p.center.x-172+i*86,p.yMax-54,80,42);}
  Rect CinemaNpcPanel()=>PausePanel(710,430);
  Rect CinemaNpcCell(Rect p,int i){float w=(p.width-60)/2;return new Rect(p.x+20+(i%2)*(w+20),p.y+94+(i/2)*58,w,48);}
  Rect CinemaNpcBack(Rect p)=>new Rect(p.x+20,p.yMax-58,p.width-40,44);
  void DrawCinemaUI(){
   if(cinemaLetterbox){
    float w=Screen.width/UiScale,h=Screen.height/UiScale;
    float bar=Mathf.Clamp((h-w/2.39f)*.5f,h*.035f,h*.13f)*Mathf.SmoothStep(0,1,cinemaBlend);
    UiBox(new Rect(0,0,w,bar),Color.black,0);UiBox(new Rect(0,h-bar,w,bar),Color.black,0);
   }
   if(cinematicHidden)return;
   if(cinematicNpcPage){
    var p=CinemaNpcPanel();UiPanel(p);
    UiLabel(new Rect(p.x+20,p.y+10,p.width-40,38),"Elenco da cena",uiHeading);
    UiLabel(new Rect(p.x+20,p.y+48,p.width-40,35),"Invocar ou trazer o NPC ao enquadramento atual.",uiSecondary);
    for(int i=0;i<cinemaNpcIds.Length;i++)PauseButton(CinemaNpcCell(p,i),cinemaNpcNames[i]+(HasNpc(cinemaNpcIds[i])?" • Trazer":" • Invocar"),cinemaStaged.Contains(cinemaNpcIds[i]));
    UiLabel(new Rect(p.x+20,p.yMax-100,p.width-40,34),cinemaNotice,uiSmall);
    PauseButton(CinemaNpcBack(p),"Voltar à câmera",true);return;
   }
   PauseButton(CinemaTop(0),"Menu dev");
   PauseButton(CinemaTop(1),"NPCs");
   PauseButton(CinemaTop(2),cinematicFreeze?"Mundo: pausa":"Mundo: vivo",cinematicFreeze);
   PauseButton(CinemaTop(3),"Jogador");
   PauseButton(CinemaTop(4),cinemaLetterbox?"Barras: ON":"Barras: OFF",cinemaLetterbox);
   PauseButton(CinemaHide(),"Ocultar");
   var pad=CinemaPad();
   UiBox(pad,new Color(.1f,.18f,.15f,.52f),88);
   var knob=pad.center+new Vector2(cinemaStick.x,-cinemaStick.y)*52;
   UiBox(new Rect(knob.x-26,knob.y-26,52,52),new Color(.84f,.91f,.82f,.78f),26);
   PauseButton(CinemaHeight(0),"Subir");PauseButton(CinemaHeight(1),"Descer");
   PauseButton(CinemaOpt(0),"Vel −");PauseButton(CinemaOpt(1),"Vel +");
   PauseButton(CinemaOpt(2),"Zoom +");PauseButton(CinemaOpt(3),"Zoom −");
   var a=CinemaArea();UiLabel(new Rect(a.center.x-210,a.y+58,420,30),"Câmera livre • "+cinemaSpeed.ToString("0.0")+" m/s • FOV "+Mathf.RoundToInt(cinemaFov),uiSmall);
   UiLabel(new Rect(a.center.x-240,a.yMax-89,480,28),TouchControls?"Arraste à direita para olhar • dois toques no canto superior direito mostram a UI":"WASD • mouse direito • Q/E altura • roda zoom • H ocultar • Esc voltar",uiSmall);
  }
  bool CinemaPress(Vector2 q){
   if(cinematicNpcPage){
    var p=CinemaNpcPanel();if(CinemaNpcBack(p).Contains(q)){cinematicNpcPage=false;return true;}
    for(int i=0;i<cinemaNpcIds.Length;i++)if(CinemaNpcCell(p,i).Contains(q)){CinemaSpawnNpc(i);return true;}return true;
   }
   if(CinemaTop(0).Contains(q)){EndCinematic(true);return true;}
   if(CinemaTop(1).Contains(q)){cinematicNpcPage=true;ResetCinemaTouch();return true;}
   if(CinemaTop(2).Contains(q)){cinematicFreeze=!cinematicFreeze;return true;}
   if(CinemaTop(3).Contains(q)){CinemaFocusPlayer();return true;}
   if(CinemaTop(4).Contains(q)){cinemaLetterbox=!cinemaLetterbox;return true;}
   if(CinemaHide().Contains(q)){cinematicHidden=true;cinemaLastReveal=-10;ResetCinemaTouch();return true;}
   for(int i=0;i<4;i++)if(CinemaOpt(i).Contains(q)){if(i<2)cinemaSpeed=Mathf.Clamp(cinemaSpeed*(i==0?.65f:1.55f),.35f,20f);else cinemaFov=Mathf.Clamp(cinemaFov+(i==2?-5:5),20,85);return true;}
   return false;
  }
  void CinemaFocusPlayer(){
   cinemaPosition=player.position+player.forward*4.5f+Vector3.up*2.0f;
   var direction=player.position+Vector3.up*.9f-cinemaPosition;
   var a=Quaternion.LookRotation(direction).eulerAngles;cinemaYaw=a.y;cinemaPitch=Mathf.DeltaAngle(0,a.x);cinemaVelocity=Vector3.zero;
  }
  void ApplyCinemaPose(bool immediate=false){
   cinemaPitch=Mathf.Clamp(cinemaPitch,-85,85);
   cinemaPosition.x=Mathf.Clamp(cinemaPosition.x,-Extent-24,Extent+24);cinemaPosition.z=Mathf.Clamp(cinemaPosition.z,-Extent-24,Extent+24);
   cinemaPosition.y=Mathf.Clamp(cinemaPosition.y,Mathf.Max(WaterY,Ground(cinemaPosition.x,cinemaPosition.z))+.12f,80);
   float blend=immediate?1:1-Mathf.Exp(-Mathf.Min(Time.unscaledDeltaTime,.05f)*20);
   cam.transform.SetPositionAndRotation(cinemaPosition,Quaternion.Slerp(cam.transform.rotation,Quaternion.Euler(cinemaPitch,cinemaYaw,0),blend));cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,cinemaFov,blend);
  }
  void ReadCinemaTouch(){
   bool moveSeen=false,lookSeen=false,heightSeen=false;
   for(int i=0;i<Input.touchCount;i++){
    var t=Input.GetTouch(i);var q=GatherGuiPoint(t.position);
    if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled){if(t.fingerId==cinemaMoveFinger)cinemaMoveFinger=-1;if(t.fingerId==cinemaLookFinger)cinemaLookFinger=-1;if(t.fingerId==cinemaHeightFinger)cinemaHeightFinger=-1;continue;}
    if(t.phase==TouchPhase.Began){
     if(cinematicHidden){
      var a=CinemaArea();if(q.x>a.xMax-120&&q.y<a.y+100){if(Time.unscaledTime-cinemaLastReveal<.45f){cinematicHidden=false;ResetCinemaTouch();return;}cinemaLastReveal=Time.unscaledTime;continue;}
     }else if(CinemaPress(q)){if(!cinematicActive)return;continue;}
     if(cinematicNpcPage)continue;
     if(CinemaPad().Contains(q)&&cinemaMoveFinger<0)cinemaMoveFinger=t.fingerId;
     else if((CinemaHeight(0).Contains(q)||CinemaHeight(1).Contains(q))&&cinemaHeightFinger<0){cinemaHeightFinger=t.fingerId;cinemaVertical=CinemaHeight(0).Contains(q)?1:-1;}
     else if(cinemaLookFinger<0){cinemaLookFinger=t.fingerId;cinemaLookLast=t.position;}
    }
    if(t.fingerId==cinemaMoveFinger){moveSeen=true;var d=q-CinemaPad().center;cinemaStick=Vector2.ClampMagnitude(new Vector2(d.x,-d.y)/62,1);}
    if(t.fingerId==cinemaHeightFinger)heightSeen=true;
    if(t.fingerId==cinemaLookFinger){lookSeen=true;var d=(t.position-cinemaLookLast)/UiScale;cinemaYaw+=d.x*.22f;cinemaPitch-=d.y*.22f;cinemaLookLast=t.position;}
   }
   if(!moveSeen){cinemaMoveFinger=-1;cinemaStick=Vector2.zero;}if(!lookSeen)cinemaLookFinger=-1;if(!heightSeen){cinemaHeightFinger=-1;cinemaVertical=0;}
  }
  void UpdateCinematic(){
   if(!DeveloperWorld){EndCinematic(false);return;}
   float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
   if(cinemaExiting){TickCinemaLens(dt);if(cinemaBlend<=0)FinishCinematic(true);return;}
   if(Input.GetKeyDown(KeyCode.Escape)){if(cinematicNpcPage){cinematicNpcPage=false;return;}EndCinematic(true);return;}
   if(Input.GetKeyDown(KeyCode.H)){cinematicHidden=!cinematicHidden;cinematicNpcPage=false;ResetCinemaTouch();}
   if(TouchControls)ReadCinemaTouch();
   else{
    if(Input.GetMouseButtonDown(0)&&!cinematicHidden)CinemaPress(GatherGuiPoint(Input.mousePosition));
    if(!cinematicActive)return;
    cinemaStick=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
    cinemaVertical=(Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0);
    if(Input.GetMouseButton(1)){cinemaYaw+=Input.GetAxisRaw("Mouse X")*3;cinemaPitch-=Input.GetAxisRaw("Mouse Y")*3;}
    cinemaFov=Mathf.Clamp(cinemaFov-Input.mouseScrollDelta.y*3,20,85);
    if(Input.GetKeyDown(KeyCode.N)){cinematicNpcPage=!cinematicNpcPage;cinematicHidden=false;}
   }
   if(!cinematicActive)return;
   if(!cinematicNpcPage){
    var orientation=Quaternion.Euler(cinemaPitch,cinemaYaw,0);
    var target=Vector3.ClampMagnitude(orientation*Vector3.forward*cinemaStick.y+orientation*Vector3.right*cinemaStick.x+Vector3.up*cinemaVertical,1)*cinemaSpeed;
    if(!TouchControls&&Input.GetKey(KeyCode.LeftShift))target*=2;
    cinemaVelocity=Vector3.Lerp(cinemaVelocity,target,1-Mathf.Exp(-dt*9));cinemaPosition+=cinemaVelocity*dt;
   }else cinemaVelocity=Vector3.zero;
   ApplyCinemaPose();
   UpdateVillageLampLighting();UpdateVillageFountains();
   // The in-game clock remains fixed for continuity while recording; only living animations run.
   if(!cinematicFreeze&&!cinematicNpcPage){AnimateLivingPlayer(0,dt);UpdateWeather(dt);CaptureCinemaLightBase();UpdateEvents(dt);UpdateWildlife(dt);UpdateNpcs(dt);UpdateLivingWorld(dt);}
   TickCinemaLens(dt);ApplyCinemaLighting();
   UpdateCinemaSky(cinematicFreeze||cinematicNpcPage?0:dt);
  }

  // Runtime-only cinematic preset; never writes the player's graphics preference.
  int cinemaQualityBefore;
  Material cinemaSky,cinemaPreviousSky;
  CameraClearFlags cinemaPreviousClear;
  bool cinemaPreviousHdr,cinemaPreviousPost,cinemaPreviousMsaa;
  LayerMask cinemaPreviousVolumeMask;
  CameraOverrideOption cinemaPreviousColor,cinemaPreviousDepth;
  UniversalAdditionalCameraData cinemaCameraData;
  UniversalRenderPipelineAsset cinemaPipeline;
  float cinemaPreviousScale,cinemaPreviousShadowDistance;
  int cinemaPreviousSamples;
  bool cinemaPreviousOpaque,cinemaPreviousDepthTexture,cinemaPreviousPipelineHdr,cinemaPreviousOcclusion;
  bool cinemaExiting,cinemaLetterbox=true,cinemaRendererSelected;
  UpscalingFilterSelection cinemaPreviousUpscaling;
  float cinemaBlend,cinemaFocus=8f,cinemaFocusTarget=8f,cinemaNextFocus,cinemaFrameAverage,cinemaBudgetClock;
  float cinemaBaseSun,cinemaBaseStrength;
  Color cinemaBaseSky,cinemaBaseEquator,cinemaBaseGround;
  DepthOfField cinemaDof;
  WhiteBalance cinemaWhite;
  readonly Dictionary<ParticleSystem,ParticleSystemCullingMode> cinemaParticleModes=new Dictionary<ParticleSystem,ParticleSystemCullingMode>();
  float cinemaNextParticles;
  float CinemaShadowDistance=>LightweightRendering?36f:55f;
  Volume cinemaVolume;
  VolumeProfile cinemaProfile;
  float cinemaCloudTime;
  Light cinemaSun;
  LightShadows cinemaPreviousSunShadows;
  UnityEngine.Rendering.LightShadowResolution cinemaPreviousSunResolution;
  float cinemaPreviousSunIntensity,cinemaPreviousSunStrength;
  Color cinemaPreviousAmbientSky,cinemaPreviousAmbientEquator,cinemaPreviousAmbientGround;
  void BeginCinemaGraphics(){
   cinemaQualityBefore=titleQuality;
   cinemaPreviousSky=RenderSettings.skybox;cinemaPreviousClear=cam.clearFlags;
   cinemaPreviousHdr=cam.allowHDR;cinemaPreviousMsaa=cam.allowMSAA;cinemaPreviousOcclusion=cam.useOcclusionCulling;
   cinemaCameraData=cam.GetUniversalAdditionalCameraData();
   cinemaPreviousPost=cinemaCameraData.renderPostProcessing;cinemaPreviousVolumeMask=cinemaCameraData.volumeLayerMask;
   cinemaPreviousColor=cinemaCameraData.requiresColorOption;cinemaPreviousDepth=cinemaCameraData.requiresDepthOption;
   cinemaPipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
   if(cinemaPipeline!=null){
    cinemaPreviousScale=cinemaPipeline.renderScale;cinemaPreviousShadowDistance=cinemaPipeline.shadowDistance;cinemaPreviousSamples=cinemaPipeline.msaaSampleCount;
    cinemaPreviousUpscaling=cinemaPipeline.upscalingFilter;cinemaPreviousPipelineHdr=cinemaPipeline.supportsHDR;cinemaPreviousOpaque=cinemaPipeline.supportsCameraOpaqueTexture;cinemaPreviousDepthTexture=cinemaPipeline.supportsCameraDepthTexture;
   }
   cinemaSun=RenderSettings.sun;
   cinemaPreviousAmbientSky=RenderSettings.ambientSkyColor;cinemaPreviousAmbientEquator=RenderSettings.ambientEquatorColor;cinemaPreviousAmbientGround=RenderSettings.ambientGroundColor;
   if(cinemaSun!=null){cinemaPreviousSunShadows=cinemaSun.shadows;cinemaPreviousSunResolution=cinemaSun.shadowResolution;cinemaPreviousSunIntensity=cinemaSun.intensity;cinemaPreviousSunStrength=cinemaSun.shadowStrength;}
   titleQuality=3;ApplyTitleSettings();
   if(cinemaPipeline!=null){cinemaPipeline.supportsHDR=true;if(SystemInfo.graphicsShaderLevel>=45)cinemaPipeline.upscalingFilter=UpscalingFilterSelection.FSR;cinemaPipeline.renderScale=LightweightRendering?.95f:1.05f;cinemaPipeline.shadowDistance=CinemaShadowDistance;cinemaPipeline.msaaSampleCount=LightweightRendering?1:2;cinemaPipeline.supportsCameraOpaqueTexture=true;cinemaPipeline.supportsCameraDepthTexture=true;}
   cam.allowHDR=true;cam.allowMSAA=true;cam.useOcclusionCulling=true;cinemaCameraData.renderPostProcessing=true;
   cinemaCameraData.requiresColorOption=CameraOverrideOption.On;cinemaCameraData.requiresDepthOption=CameraOverrideOption.On;
   cinemaRendererSelected=cinemaPipeline!=null&&Resources.Load<UniversalRendererData>("EvergroveCinemaRenderer")!=null;
   if(cinemaRendererSelected)cinemaCameraData.SetRenderer(1);
   var shader=Resources.Load<Shader>("CinematicSky");
   if(shader!=null&&shader.isSupported){cinemaSky=new Material(shader);RenderSettings.skybox=cinemaSky;cam.clearFlags=CameraClearFlags.Skybox;}
   var volumeObject=new GameObject("Cinema color and lens");volumeObject.hideFlags=HideFlags.DontSave;
   volumeObject.transform.SetParent(cam.transform,false);
   cinemaVolume=volumeObject.AddComponent<Volume>();cinemaVolume.isGlobal=true;cinemaVolume.priority=1000;cinemaVolume.weight=0;
   cinemaCameraData.volumeLayerMask=cinemaPreviousVolumeMask.value|1;
   cinemaProfile=ScriptableObject.CreateInstance<VolumeProfile>();cinemaVolume.sharedProfile=cinemaProfile;
   var tone=cinemaProfile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.ACES);
   var bloom=cinemaProfile.Add<Bloom>(true);bloom.threshold.Override(1.05f);bloom.intensity.Override(.26f);bloom.scatter.Override(.65f);
   var grade=cinemaProfile.Add<ColorAdjustments>(true);grade.postExposure.Override(.08f);grade.contrast.Override(11);grade.saturation.Override(3);
   var vignette=cinemaProfile.Add<Vignette>(true);vignette.intensity.Override(.12f);vignette.smoothness.Override(.45f);
   var chroma=cinemaProfile.Add<ChromaticAberration>(true);chroma.intensity.Override(.035f);
   cinemaWhite=cinemaProfile.Add<WhiteBalance>(true);cinemaWhite.temperature.Override(0);cinemaWhite.tint.Override(2);
   cinemaDof=cinemaProfile.Add<DepthOfField>(true);
   cinemaDof.mode.Override(LightweightRendering?DepthOfFieldMode.Gaussian:DepthOfFieldMode.Bokeh);
   cinemaDof.gaussianMaxRadius.Override(.65f);cinemaDof.gaussianStart.Override(8);cinemaDof.gaussianEnd.Override(17);
   cinemaDof.focalLength.Override(48);cinemaDof.aperture.Override(5.6f);cinemaDof.focusDistance.Override(8);
   cinemaCloudTime=0;nextTreeLod=0;nextWaterProbe=0;
   cinemaBlend=0;cinemaExiting=false;cinemaLetterbox=true;cinemaFocus=cinemaFocusTarget=8f;cinemaNextFocus=0;cinemaFrameAverage=0;cinemaBudgetClock=0;cinemaNextParticles=0;
   CaptureCinemaLightBase();ApplyCinemaLighting();UpdateCinemaSky(0);
  }
  // Cache unmodified weather lighting to prevent brightness accumulating.
  void CaptureCinemaLightBase(){
   if(cinemaSun!=null){cinemaBaseSun=cinemaSun.intensity;cinemaBaseStrength=cinemaSun.shadowStrength;}
   cinemaBaseSky=RenderSettings.ambientSkyColor;cinemaBaseEquator=RenderSettings.ambientEquatorColor;cinemaBaseGround=RenderSettings.ambientGroundColor;
  }
  void ApplyCinemaLighting(){
   float w=Mathf.SmoothStep(0,1,cinemaBlend);
   if(cinemaSun!=null){cinemaSun.shadows=LightShadows.Soft;cinemaSun.shadowResolution=UnityEngine.Rendering.LightShadowResolution.High;cinemaSun.intensity=cinemaBaseSun*Mathf.Lerp(1,Mathf.Lerp(1.08f,1.18f,weatherDaylight),w);cinemaSun.shadowStrength=Mathf.Clamp01(cinemaBaseStrength*Mathf.Lerp(1,1.15f,w));}
   RenderSettings.ambientSkyColor=cinemaBaseSky*Mathf.Lerp(1,1.06f,w);RenderSettings.ambientEquatorColor=cinemaBaseEquator*Mathf.Lerp(1,.93f,w);RenderSettings.ambientGroundColor=cinemaBaseGround*Mathf.Lerp(1,.83f,w);
  }
  void TickCinemaLens(float dt){
   cinemaBlend=Mathf.MoveTowards(cinemaBlend,cinemaExiting?0:1,dt/.45f);
   if(cinemaVolume!=null)cinemaVolume.weight=Mathf.SmoothStep(0,1,cinemaBlend);
   if(cinemaExiting){ApplyCinemaLighting();return;}
   if(Time.unscaledTime>=cinemaNextFocus){
    cinemaNextFocus=Time.unscaledTime+.12f;
    var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
    float distance=70f;
    if(Physics.Raycast(ray,out var hit,70f,~(1<<4),QueryTriggerInteraction.Ignore))distance=hit.distance;
    else for(float d=.5f;d<70f;d+=1.5f){var point=ray.GetPoint(d);if(Mathf.Abs(point.x)<=Extent&&Mathf.Abs(point.z)<=Extent&&point.y<=Ground(point.x,point.z)+.15f){distance=d;break;}}
    void Subject(Vector3 point){var v=cam.WorldToViewportPoint(point);if(v.z>.25f&&v.z<distance+.5f&&Mathf.Abs(v.x-.5f)<.12f&&Mathf.Abs(v.y-.5f)<.19f)distance=v.z;}
    if(player!=null)Subject(player.position+Vector3.up*.9f);
    foreach(var actor in npcActors.Values)if(actor.root!=null&&actor.root.gameObject.activeInHierarchy)Subject(actor.root.position+Vector3.up*.9f);
    cinemaFocusTarget=Mathf.Clamp(distance,.6f,70);
   }
   cinemaFocus=Mathf.Lerp(cinemaFocus,cinemaFocusTarget,1-Mathf.Exp(-dt*5));
   if(cinemaDof!=null){cinemaDof.focusDistance.Override(cinemaFocus);cinemaDof.gaussianStart.Override(cinemaFocus+.65f);cinemaDof.gaussianEnd.Override(cinemaFocus+Mathf.Max(3,cinemaFocus*.7f));}
   if(cinemaWhite!=null)cinemaWhite.temperature.Override(Mathf.Lerp(-12f,9f,weatherDaylight));
   // Adapt the internal render scale, never the player's saved preset.
   float frame=Time.unscaledDeltaTime;
   if(frame>0&&frame<.25f){cinemaFrameAverage=cinemaFrameAverage<=0?frame:Mathf.Lerp(cinemaFrameAverage,frame,1-Mathf.Exp(-frame*2));cinemaBudgetClock+=frame;}
   if(cinemaPipeline!=null&&cinemaBudgetClock>=1.25f){
    cinemaBudgetClock=0;
    float targetFps=Application.targetFrameRate>0?Mathf.Min(60,Application.targetFrameRate):60;
    float targetFrame=1f/targetFps;
    float min=LightweightRendering?.70f:.80f,max=LightweightRendering?1f:1.1f;
    float scale=cinemaPipeline.renderScale;
    if(cinemaFrameAverage>targetFrame*1.15f)scale-=.05f;
    else if(cinemaFrameAverage<targetFrame*1.04f)scale+=.025f;
    scale=Mathf.Clamp(scale,min,max);
    if(Mathf.Abs(scale-cinemaPipeline.renderScale)>.005f)cinemaPipeline.renderScale=scale;
   }
   // Offscreen looped particles pause; colliders, NPCs and one-shot effects remain intact.
   if(Time.unscaledTime>=cinemaNextParticles&&landscape!=null){
    cinemaNextParticles=Time.unscaledTime+2f;
    foreach(var ps in landscape.GetComponentsInChildren<ParticleSystem>(true)){
     if(ps==null||cinemaParticleModes.ContainsKey(ps)||!ps.main.loop)continue;
     var main=ps.main;cinemaParticleModes.Add(ps,main.cullingMode);main.cullingMode=ParticleSystemCullingMode.Pause;
    }
   }
  }
  void UpdateCinemaSky(float dt){
   if(cinemaSky==null)return;
   cinemaCloudTime+=dt*Mathf.Lerp(.35f,1.8f,weatherWind);
   float dayLight=Mathf.InverseLerp(.10f,1,weatherDaylight);
   float h=(6+Mathf.Clamp01(dayClock/DaySeconds)*24)%24;
   float dusk=Mathf.Clamp01(1-Mathf.Abs(h-18.2f)/2.5f);
   float dawn=Mathf.Clamp01(1-Mathf.Abs(h-6.3f)/2.1f);
   float twilight=Mathf.Max(dusk,dawn)*(1-weatherCloud*.65f);
   Color zenith=Color.Lerp(C("101b45"),C("387fce"),dayLight);
   zenith=Color.Lerp(zenith,C("6574a8"),twilight*.5f);
   Color horizon=Color.Lerp(C("293653"),C("c2e5f7"),dayLight);
   horizon=Color.Lerp(horizon,Color.Lerp(C("ffb4c1"),C("ffae76"),dusk),twilight);
   Color cloud=Color.Lerp(C("283650"),C("fff8ec"),dayLight);
   cloud=Color.Lerp(cloud,C("ffc1a8"),twilight*.55f);
   zenith=Color.Lerp(zenith,Color.Lerp(C("111b32"),C("65798e"),dayLight),weatherCloud*.65f);
   cloud=Color.Lerp(cloud,Color.Lerp(C("202b40"),C("8b9caf"),dayLight),weatherCloud*.72f);
   cinemaSky.SetColor("_Zenith",zenith);cinemaSky.SetColor("_Horizon",horizon);cinemaSky.SetColor("_CloudColor",cloud);
   cinemaSky.SetColor("_SunColor",cinemaSun!=null?cinemaSun.color:Color.white);
   Vector3 dir=cinemaSun!=null?-cinemaSun.transform.forward:Vector3.up;
   cinemaSky.SetVector("_SunDir",new Vector4(dir.x,dir.y,dir.z,0));
   cinemaSky.SetFloat("_CloudCover",Mathf.Lerp(.32f,.94f,weatherCloud));cinemaSky.SetFloat("_Night",1-dayLight);cinemaSky.SetFloat("_CloudTime",cinemaCloudTime);
  }
  void EndCinemaGraphics(){
   titleQuality=cinemaQualityBefore;ApplyTitleSettings();
   if(cinemaPipeline!=null){cinemaPipeline.upscalingFilter=cinemaPreviousUpscaling;cinemaPipeline.supportsHDR=cinemaPreviousPipelineHdr;cinemaPipeline.renderScale=cinemaPreviousScale;cinemaPipeline.shadowDistance=cinemaPreviousShadowDistance;cinemaPipeline.msaaSampleCount=cinemaPreviousSamples;cinemaPipeline.supportsCameraOpaqueTexture=cinemaPreviousOpaque;cinemaPipeline.supportsCameraDepthTexture=cinemaPreviousDepthTexture;}
   if(cam!=null){cam.clearFlags=cinemaPreviousClear;cam.allowHDR=cinemaPreviousHdr;cam.allowMSAA=cinemaPreviousMsaa;cam.useOcclusionCulling=cinemaPreviousOcclusion;}
   if(cinemaCameraData!=null){if(cinemaRendererSelected)cinemaCameraData.SetRenderer(-1);villageAtmosphereTier=-1;cinemaCameraData.renderPostProcessing=cinemaPreviousPost;cinemaCameraData.volumeLayerMask=cinemaPreviousVolumeMask;cinemaCameraData.requiresColorOption=cinemaPreviousColor;cinemaCameraData.requiresDepthOption=cinemaPreviousDepth;}
   RenderSettings.skybox=cinemaPreviousSky;
   RenderSettings.ambientSkyColor=cinemaPreviousAmbientSky;RenderSettings.ambientEquatorColor=cinemaPreviousAmbientEquator;RenderSettings.ambientGroundColor=cinemaPreviousAmbientGround;
   if(cinemaSun!=null){cinemaSun.shadows=cinemaPreviousSunShadows;cinemaSun.shadowResolution=cinemaPreviousSunResolution;cinemaSun.intensity=cinemaPreviousSunIntensity;cinemaSun.shadowStrength=cinemaPreviousSunStrength;}
   if(cinemaVolume!=null){cinemaVolume.enabled=false;Destroy(cinemaVolume.gameObject);}if(cinemaProfile!=null)Destroy(cinemaProfile);if(cinemaSky!=null)Destroy(cinemaSky);
   foreach(var pair in cinemaParticleModes)if(pair.Key!=null){var main=pair.Key.main;main.cullingMode=pair.Value;}cinemaParticleModes.Clear();
   cinemaVolume=null;cinemaProfile=null;cinemaSky=null;cinemaDof=null;cinemaWhite=null;cinemaExiting=false;cinemaRendererSelected=false;cinemaBlend=0;nextWaterProbe=0;
  }

  Vector3 CinemaSpawnCenter(){
   var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f,0));
   for(float d=.5f;d<=cam.farClipPlane;d+=.5f){
    var p=ray.GetPoint(d);if(Mathf.Abs(p.x)>Extent||Mathf.Abs(p.z)>Extent)continue;
    if(p.y<=Ground(p.x,p.z)+.1f)return p;
   }
   var front=cam.transform.position+cam.transform.forward*4;return new Vector3(Mathf.Clamp(front.x,-Extent+2,Extent-2),0,Mathf.Clamp(front.z,-Extent+2,Extent-2));
  }
  void CinemaSpawnNpc(int index){
   if(!DeveloperWorld||!cinematicActive||index<0||index>=cinemaNpcIds.Length)return;
   string id=cinemaNpcIds[index];npcActors.TryGetValue(id,out var actor);Vector3 center=CinemaSpawnCenter(),point=Vector3.zero;bool found=false;
   for(int ring=0;ring<20&&!found;ring++)for(int j=0;j<16;j++){
    float angle=j*Mathf.PI/8;var p=center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*ring*.65f;
    if(!NpcValidPoint(p,actor,true)||!ResidentPlotClear(p))continue;
    point=p;point.y=WalkingGround(p)+.025f;found=true;break;
   }
   if(!found){cinemaNotice="Não há chão livre no enquadramento. Mova a câmera para terra firme.";return;}
   if(actor==null){
    if(!SpawnNpc(id,cinemaNpcNames[index],point,new[]{"Olá! Vamos gravar uma cena?"})){cinemaNotice="Não foi possível invocar este NPC.";return;}
    npcActors.TryGetValue(id,out actor);
   }
   if(actor==null)return;
   if(ResidentChatMember(actor))ClearResidentChat(false);
   ResidentClearTasks(actor);actor.data.atHome=false;actor.data.travelerSleeping=false;actor.travelerWaking=false;actor.homeDoorPhase=0;actor.returningHome=false;
   actor.root.SetParent(landscape,true);actor.root.position=point;actor.root.gameObject.SetActive(true);actor.data.position=point;
   actor.visual.localPosition=Vector3.zero;actor.visual.localRotation=Quaternion.identity;actor.root.localScale=Vector3.one;
   Vector3 face=cinemaPosition-point;face.y=0;if(face.sqrMagnitude>.001f)actor.root.rotation=Quaternion.LookRotation(face);
   actor.activity="idle";actor.motionBlend=0;actor.scheduleDay=-1;actor.scheduleSlot=-1;
   cinemaStaged.Add(id);AnimateResidentActivity(actor,false,.05f);
   cinemaNotice=cinemaNpcNames[index]+" • pronto para a cena.";
  }
 }
}
