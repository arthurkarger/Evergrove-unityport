using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  bool titleOpen=true;
  static int pendingMapSlot=-1,pendingMapId;
  int newMapSlot=-1,selectedMap=1;
  bool loadingMap,worldEntryInProgress;
  string worldLoadError="";
  static string pendingTitleError="";
  string titleError="";
  readonly Texture2D[] mapPreviews=new Texture2D[4];
  readonly string[] mapNames={"Bosque Verde","Lagos Serenos","Planície Dourada","Colinas de Pedra"};
  readonly string[] mapAdvantages={"Mais árvores e madeira","Mais áreas de pesca","Mais espaço livre","Mais rochas"};
  readonly string[] mapDetails={"Ideal para crafting","Lago maior e lagoa","Terreno plano","Colinas mais elevadas"};
  int titlePage, currentWorldSlot, deleteSlot=-1;
  float titleTime,titleFade=1,masterVolume=.8f,titleVolume=.45f;
  int titleQuality=2;
  Texture2D titleWash;
  UiTextStyle titleLogo,titleHeading,titleText,titleButton;
  AudioSource titleMusic;
  readonly string[] qualityNames={"Leve","Médio","Alto","Ultra"};
  static string SlotKey(int slot)=>WebDemo?"evergrove.webdemo.world.v1":slot==DeveloperSlot?"evergrove.alpha.sandbox": "evergrove.unity.roots.v1"+(slot==0?"":".slot"+(slot+1));
  void InitTitle(bool playMenuMusic=true){
   titleError=pendingTitleError;pendingTitleError="";
   titleQuality=Mathf.Clamp(PlayerPrefs.GetInt("evergrove.quality",WebDemo?1:2),0,WebDemo?1:3);
   alphaFrameMode=Mathf.Clamp(PlayerPrefs.GetInt("evergrove.alpha.fps",0),0,3);
   masterVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("evergrove.master",.8f));
   titleVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("evergrove.titlemusic",.45f));
   titleWash=new Texture2D(128,1,TextureFormat.RGBA32,false);titleWash.wrapMode=TextureWrapMode.Clamp;titleWash.filterMode=FilterMode.Bilinear;
   var px=new Color[128];for(int i=0;i<128;i++){float u=i/127f;px[i]=new Color(.08f,.18f,.14f,.94f*(1-Mathf.SmoothStep(0,1,u)));}titleWash.SetPixels(px);titleWash.Apply(false,true);owned.Add(titleWash);
   ApplyTitleSettings();
   if(playMenuMusic){titleMusic=SoundSource("Original title melody",true,1);titleMusic.clip=MakeTitleMusic();titleMusic.volume=titleVolume*.65f;titleMusic.Play();TitleCamera();}
  }
  AudioClip MakeTitleMusic(){
   const float beat=.64f;var samples=new float[Mathf.RoundToInt(AudioRate*beat*16)];
   int[] notes={72,76,79,76,74,77,81,77,72,76,79,84,81,77,74,67};
   int[,] chords={{48,55,64},{50,57,65},{45,52,60},{43,55,62}};
   for(int i=0;i<16;i++)TitleNote(samples,notes[i],i*beat,.72f,.12f);
   for(int i=0;i<4;i++)for(int j=0;j<3;j++)TitleNote(samples,chords[i,j],(i*4+j*.28f)*beat,2.25f,.075f);
   return Clip("Evergrove classic theme",samples);
  }
  void TitleNote(float[] buffer,int note,float offset,float duration,float volume){
   float freq=440*Mathf.Pow(2,(note-69)/12f);int start=Mathf.RoundToInt(offset*AudioRate);
   for(int i=0;i<duration*AudioRate;i++){float t=i/(float)AudioRate,env=Mathf.Min(t/.025f,1)*Mathf.Exp(-t*3.5f)*Mathf.Clamp01((duration-t)/.12f);buffer[(start+i)%buffer.Length]+=(Mathf.Sin(t*freq*2*Mathf.PI)+.22f*Mathf.Sin(t*freq*4*Mathf.PI))*env*volume;}
  }
  int appliedQuality=-1,appliedFrameMode=-1;
  static readonly float[] presetScale={.65f,.82f,1f,1.1f};
  static readonly float[] presetShadowDistance={0f,20f,36f,48f};
  void ApplyTitleSettings(){
   if(WebDemo)titleQuality=Mathf.Clamp(titleQuality,0,1);
   AudioListener.volume=masterVolume;
   if(titleMusic!=null)titleMusic.volume=titleVolume*.65f;
   if(appliedFrameMode!=alphaFrameMode){ApplyAlphaFrameRate();appliedFrameMode=alphaFrameMode;}
   if(appliedQuality==titleQuality)return;
   appliedQuality=titleQuality;nextTreeLod=0;
   // Four mutually exclusive water shader variants; low/medium compile out refraction.
   Shader.DisableKeyword("EVERGROVE_WATER_MEDIUM");
   Shader.DisableKeyword("EVERGROVE_WATER_HIGH");
   Shader.DisableKeyword("EVERGROVE_WATER_ULTRA");
   if(titleQuality==1)Shader.EnableKeyword("EVERGROVE_WATER_MEDIUM");
   else if(titleQuality==2)Shader.EnableKeyword("EVERGROVE_WATER_HIGH");
   else if(titleQuality==3)Shader.EnableKeyword("EVERGROVE_WATER_ULTRA");
   if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe){pipe.supportsCameraDepthTexture=true;pipe.supportsCameraOpaqueTexture=titleQuality>=2;pipe.renderScale=presetScale[titleQuality];pipe.msaaSampleCount=titleQuality==3?4:titleQuality==2?2:1;pipe.shadowDistance=presetShadowDistance[titleQuality];}
   var outdoorShadows=titleQuality==0?LightShadows.None:LightShadows.Soft;
   if(CaveInside)caveSunShadows=outdoorShadows;
   else if(RenderSettings.sun!=null)RenderSettings.sun.shadows=outdoorShadows;
  }
  void SaveTitleSettings(){
   PlayerPrefs.SetInt("evergrove.alpha.fps",alphaFrameMode);
   PlayerPrefs.SetInt("evergrove.quality",titleQuality);PlayerPrefs.SetFloat("evergrove.master",masterVolume);PlayerPrefs.SetFloat("evergrove.titlemusic",titleVolume);PlayerPrefs.Save();ApplyTitleSettings();
  }
  void TitleCamera(){
   Vector3 target=new Vector3(-3+Mathf.Sin(titleTime*.12f)*1.6f,.8f,2);
   cam.orthographicSize=11.5f;cam.transform.position=target+new Vector3(11+Mathf.Sin(titleTime*.10f)*1.8f,15,19);cam.transform.LookAt(target);
  }
  void StartWorld(int slot){
   if(loadingMap||worldEntryInProgress)return;
   titleError="";
   if(WebDemo){EnterWorld(0);return;}
   if(!PlayerPrefs.HasKey(SlotKey(slot))&&!PlayerPrefs.HasKey(AlphaBackupKey(slot))){newMapSlot=slot;selectedMap=1;titlePage=4;RerollIslands();return;}
   int map=0;
   try{var data=ReadAlphaSave(slot);if(data==null)throw new InvalidOperationException("Invalid save");map=data.mapId;}catch(Exception ex){Debug.LogWarning(ex.Message);titleError="Não foi possível ler este save. Ele foi preservado.";return;}
   // Always use a clean scene for campaign restoration, including the legacy map.
   LoadSelectedMap(slot,map);
  }
  void LoadSelectedMap(int slot,int map){
   if(loadingMap)return;
   if(!ValidIslandId(map)){titleError="Ilha inválida. O save foi preservado.";return;}
   loadingMap=true;pendingMapSlot=slot;pendingMapId=map;pendingDevCity=false;
   var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
   try{if(scene.buildIndex<0||UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene.buildIndex)==null)throw new InvalidOperationException("Scene not in build settings");}catch(Exception ex){Debug.LogWarning(ex.Message);loadingMap=false;pendingMapSlot=-1;pendingMapId=0;titleError="Não foi possível carregar a ilha. Tente novamente.";}
  }
  void EnterWorld(int slot){
   if(demoFinished||worldEntryInProgress)return;
   worldEntryInProgress=true;loadingMap=true;currentWorldSlot=slot;worldLoadError="";
   bool fresh=slot==DeveloperSlot||(!PlayerPrefs.HasKey(SlotKey(slot))&&!PlayerPrefs.HasKey(AlphaBackupKey(slot)));
   string stage="save";
   try{
    // The dedicated developer scene is freshly generated, not restored from a campaign save.
    if(slot==DeveloperSlot){rootsReady=true;}
    else if(!LoadRoots())throw new InvalidOperationException(string.IsNullOrEmpty(worldLoadError)?"Save inválido ou ilha incompatível":worldLoadError);
    if(WebDemo&&day>WebDemoDays){worldEntryInProgress=false;loadingMap=false;FinishWebDemo();return;}
    titleOpen=false;
    stage="cidade dev";if(DeveloperWorld&&devCityActive)BuildDeveloperCity();
    stage="mundo";SpawnGoldenRuin();SpawnAbandonedLighthouse();SpawnCaveEntrances();
    stage="clima e recursos";InitWeather();RefreshBiomeResources();RefreshCotton();
    stage="guia";InitAlphaGuide(fresh);if(DeveloperWorld){alphaGuideStage=alphaGuideTips.Length;if(!devCityActive)leaves=1000;}
    moveFinger=runFinger=-1;stick=Vector2.zero;
    stage="moradores";CheckVillageProgress();
    stage="câmera";if(titleMusic!=null)titleMusic.Stop();cam.orthographicSize=6.15f;CameraPose(true);WorldStreamPrime();SeedSwimmingFish();
    worldEntryInProgress=false;loadingMap=false;
    SaveRoots();
    Debug.Log("Evergrove: world ready, slot "+slot+", map "+worldMap);
   }catch(Exception ex){
    worldEntryInProgress=false;loadingMap=false;rootsReady=false;titleOpen=true;
    Debug.LogError("Evergrove world entry failed at "+stage+": "+ex);
    pendingTitleError="Falha ao carregar ("+stage+"): "+ex.Message+". Save preservado.";
    pendingMapSlot=-1;pendingMapId=0;pendingDevCity=false;
    var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    try{if(scene.buildIndex>=0&&UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene.buildIndex)!=null){loadingMap=true;return;}}catch(Exception reloadError){Debug.LogException(reloadError);}
    titleError=pendingTitleError;pendingTitleError="";
   }
  }
  Rect TitleArea(){
   Rect s=Screen.safeArea;float k=UiScale;
   return new Rect(s.xMin/k,(Screen.height-s.yMax)/k,s.width/k,s.height/k);
  }
  Rect TitleContent(){
   Rect a=TitleArea();float w=Mathf.Min(420,a.width*.48f);
   return new Rect(a.x+Mathf.Max(18,(a.width*.52f-w)*.5f),a.center.y-235,w,470);
  }
  Rect TitleRow(Rect p,int row)=>new Rect(p.x,p.y+row*60,p.width,49);
  Rect TitleMainButton(Rect p,int i)=>new Rect(p.x,p.y+228+i*64,p.width,52);
  Rect SlotButton(Rect p,int i)=>new Rect(p.x,p.y+84+i*91,p.width-58,75);
  Rect SlotTrash(Rect p,int i)=>new Rect(p.xMax-50,p.y+84+i*91,50,75);
  Rect OptionsQuality(Rect p,int i)=>new Rect(p.x+(i%2)*(p.width+8)/2,p.y+95+(i/2)*55,(p.width-8)/2,47);
  Rect OptionsVolume(Rect p,int i)=>new Rect(p.x,p.y+267+i*77,p.width,30);
  Rect TitleBack(Rect p)=>new Rect(p.x,p.y+407,p.width,49);
  readonly string[] slotCaptions=new string[3];
  void ShowWorldSlots(){
   Array.Clear(slotCaptions,0,slotCaptions.Length);titlePage=1;
  }
  string SlotCaption(int i)=>slotCaptions[i]??(slotCaptions[i]=ReadSlotCaption(i));
  string ReadSlotCaption(int i){
   if(!PlayerPrefs.HasKey(SlotKey(i))&&!PlayerPrefs.HasKey(AlphaBackupKey(i)))return "Novo mundo";
   try{var save=ReadAlphaSave(i);if(save!=null)return (save.mapId>4?"Ilha "+save.mapId:save.mapId>=1&&save.mapId<=4?mapNames[save.mapId-1]:"Ilha original")+" • Dia "+Mathf.Max(1,save.day);}catch{}
   return "Save existente";
  }
  void TitleInput(Vector2 p){
   Rect r=TitleContent();
   if(titlePage==0){
    if(TitleMainButton(r,0).Contains(p))ShowWorldSlots();
    else if(TitleMainButton(r,1).Contains(p))titlePage=2;
    else if(!WebDemo&&!TouchControls&&TitleMainButton(r,2).Contains(p))Application.Quit();
   }else if(titlePage==1){
    for(int i=0;i<AvailableWorldSlots;i++){
     if(SlotButton(r,i).Contains(p)){StartWorld(i);return;}
     if(SlotTrash(r,i).Contains(p)&&(PlayerPrefs.HasKey(SlotKey(i))||PlayerPrefs.HasKey(AlphaBackupKey(i)))){deleteSlot=i;titlePage=3;return;}
    }
    if(TitleBack(r).Contains(p))titlePage=0;
   }else if(titlePage==6){if(LanguagePointer(p))titlePage=2;
   }else if(titlePage==2){
    if(LanguageEntry(r,true).Contains(p)){titlePage=6;return;}
    if(!WebDemo&&DevTitleButton(r).Contains(p)){titlePage=5;return;}
    for(int i=0;i<(WebDemo?2:4);i++)if(OptionsQuality(r,i).Contains(p)){titleQuality=i;SaveTitleSettings();return;}
    for(int i=0;i<alphaFpsNames.Length;i++)if(AlphaFpsButton(r,i).Contains(p)){alphaFrameMode=i;SaveTitleSettings();return;}
    for(int i=0;i<2;i++){Rect v=OptionsVolume(r,i);if(new Rect(v.x,v.y-8,v.width,v.height+16).Contains(p)){float value=Mathf.Clamp01((p.x-v.x)/v.width);if(i==0)masterVolume=value;else titleVolume=value;SaveTitleSettings();return;}}
    if(DevTitleBack(r).Contains(p))titlePage=0;
   }else if(titlePage==5){
    if(TitleMainButton(r,0).Contains(p)){StartDeveloperWorld(1);return;}
     if(TitleMainButton(r,1).Contains(p)){StartDeveloperWorld(3,true);return;}
     if(TitleMainButton(r,2).Contains(p))titlePage=2;
   }else if(titlePage==4){
    if(loadingMap)return;
    for(int i=0;i<4;i++)if(MapCard(i).Contains(p)){selectedMap=i+1;return;}
    if(MapReroll().Contains(p)){RerollIslands();return;}
    if(MapConfirm().Contains(p)&&newMapSlot>=0){LoadSelectedMap(newMapSlot,islandChoices[selectedMap-1]);return;}
    if(MapBack().Contains(p)){newMapSlot=-1;ShowWorldSlots();}
   }else if(titlePage==3){
    if(TitleMainButton(r,0).Contains(p)&&deleteSlot>=0){PlayerPrefs.DeleteKey(SlotKey(deleteSlot));PlayerPrefs.DeleteKey(AlphaBackupKey(deleteSlot));PlayerPrefs.DeleteKey(AlphaGuideKey(deleteSlot));PlayerPrefs.Save();deleteSlot=-1;ShowWorldSlots();}
    else if(TitleMainButton(r,1).Contains(p)){deleteSlot=-1;ShowWorldSlots();}
   }
  }
  void UpdateTitle(){
   titleTime+=Time.unscaledDeltaTime;titleFade=Mathf.MoveTowards(titleFade,0,Time.unscaledDeltaTime*1.6f);TitleCamera();
   if(loadingMap)return;
   if(Input.GetKeyDown(KeyCode.Escape)){if(titlePage==6){titlePage=2;return;}if(titlePage==3||titlePage==4){deleteSlot=-1;newMapSlot=-1;ShowWorldSlots();}else titlePage=0;}
   if(Input.GetKeyDown(KeyCode.Return)&&titlePage==4&&newMapSlot>=0){LoadSelectedMap(newMapSlot,islandChoices[selectedMap-1]);return;}
   if(Input.GetKeyDown(KeyCode.Return)&&titlePage==0)ShowWorldSlots();
   if(TouchControls){for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began){TitleInput(GatherGuiPoint(t.position));break;}}}
   else if(Input.GetMouseButtonDown(0))TitleInput(GatherGuiPoint(Input.mousePosition));
  }
  void EnsureMapPreviews(){
   int previous=worldMap;
   try{
    for(int i=0;i<4;i++){
     if(mapPreviews[i]!=null)continue;
     worldMap=islandChoices[i];const int w=180,h=128;
     var tex=new Texture2D(w,h,TextureFormat.RGBA32,false);tex.name="Island preview "+worldMap;tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
     var colors=new Color32[w*h];
     for(int y=0;y<h;y++)for(int x=0;x<w;x++){
      float wx=((x+.5f)/w*2-1)*Extent,wz=((y+.5f)/h*2-1)*(Extent-8);
      float coast=Coast(wx,wz),bank=Bank(wx,wz);
      Color col=bank<-.55f?C(coast<0?"397f99":"68aeb6"):bank<2.6f?C("e5cb94"):BiomeTerrainColor(wx,wz,Mathf.Clamp01(Ground(wx,wz)*.42f));
      if(bank>2.6f&&Mathf.Abs(wx+3)<.65f&&Mathf.Abs(wz+1)<.65f)col=C("fff2d5");
      colors[y*w+x]=col;
     }
     tex.SetPixels32(colors);tex.Apply(false,true);mapPreviews[i]=tex;owned.Add(tex);
    }
   }finally{worldMap=previous;}
  }
  Rect MapPanel(){var a=TitleArea();float w=Mathf.Min(1080,a.width-36),h=Mathf.Min(594,a.height-36);return new Rect(a.center.x-w/2,a.center.y-h/2,w,h);}
  Rect MapCard(int i){var p=MapPanel();float gap=14,w=(p.width-54)/2,h=(p.height-159)/2;return new Rect(p.x+20+(i%2)*(w+gap),p.y+76+(i/2)*(h+gap),w,h);}
  Rect MapBack(){var p=MapPanel();return new Rect(p.x+20,p.yMax-56,155,40);}
  Rect MapReroll(){var p=MapPanel();return new Rect(p.center.x-103,p.yMax-56,206,40);}
  Rect MapConfirm(){var p=MapPanel();return new Rect(p.xMax-230,p.yMax-56,210,40);}
  void DrawMapSelection(){
   EnsureMapPreviews();var p=MapPanel();UiScrim();UiPanel(p);
   UiLabel(new Rect(p.x+20,p.y+9,p.width-40,38),"Escolha sua ilha",uiHeading);
   UiLabel(new Rect(p.x+20,p.y+46,p.width-40,23),"Quatro ilhas inéditas. Gere outras ou escolha sua favorita.",uiSecondary);
   for(int i=0;i<4;i++){
    var r=MapCard(i);bool active=selectedMap==i+1;UiTile(r,active);
    float tw=Mathf.Min(r.width*.52f,(r.height-16)*180/128f),th=tw*128/180f;
    UiImage(new Rect(r.x+8,r.center.y-th/2,tw,th),mapPreviews[i],new Rect(0,0,1,1));
    float x=r.x+tw+20,w=r.xMax-x-10;
    var main=new UiTextStyle(uiLabel){color=active?UiPanelColor:C("f5eddb"),fontSize=19};
    var sub=new UiTextStyle(uiSecondary){color=active?UiPanelColor:C("b7c8af")};
    UiLabel(new Rect(x,r.y+12,w,35),"Ilha "+islandChoices[i],main);
    UiLabel(new Rect(x,r.y+53,w,25),IslandDescription(islandChoices[i]),sub);
    UiLabel(new Rect(x,r.y+80,w,25),"Seed: "+islandChoices[i],sub);
   }
   TitleBtn(MapBack(),"Voltar");TitleBtn(MapReroll(),"Novas ilhas");TitleBtn(MapConfirm(),loadingMap?"Carregando...":"Criar mundo",true);
  }
  void InitTitleStyles(){
   if(titleLogo!=null)return;
   titleText=new UiTextStyle(uiLabel){fontSize=18,fontStyle=FontStyle.Normal};titleText.color=C("e5e9d5");
   titleHeading=new UiTextStyle(titleText){fontSize=36,fontStyle=FontStyle.Bold};titleHeading.color=C("fff1d4");
   titleLogo=new UiTextStyle(titleHeading){fontSize=70};try{var f=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Noto Serif","Droid Serif","serif"},70);if(f!=null){titleLogo.font=f;owned.Add(f);}}catch{}
   titleButton=new UiTextStyle(titleText){fontSize=21,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
  }
  void TitleBtn(Rect r,string s,bool primary=false,int fontSize=21){
   UiBox(new Rect(r.x,r.y+3,r.width,r.height),new Color(.03f,.08f,.06f,.28f),14);
   UiBox(r,primary?C("f1dfae"):C("395747"),14);
   titleButton.fontSize=fontSize;titleButton.color=primary?C("203b30"):C("f5eddb");UiLabel(r,s,titleButton);
  }
  void DrawTitle(){
   InitTitleStyles();Rect a=TitleArea(),p=TitleContent();
   UiImage(new Rect(0,0,Screen.width/UiScale*.90f,Screen.height/UiScale),titleWash,new Rect(0,0,1,1));
   if(titlePage==0){
    UiLabel(new Rect(p.x,p.y+8,p.width,28),WebDemo?"WEB DEMO":"UM LUGAR PARA CHAMAR DE LAR",titleText);
    titleLogo.fontSize=Mathf.Clamp(Mathf.FloorToInt(p.width/6),36,70);
    UiLabel(new Rect(p.x,p.y+33,p.width+15,104),"Evergrove",titleLogo);
    UiBox(new Rect(p.x,p.y+140,72,3),UiAccentColor,2);
    UiLabel(new Rect(p.x,p.y+154,p.width,38),"Viva no seu próprio ritmo.",titleText);
    TitleBtn(TitleMainButton(p,0),"Jogar",true);TitleBtn(TitleMainButton(p,1),"Opções");
    if(!TouchControls&&!WebDemo)TitleBtn(TitleMainButton(p,2),"Sair");
   }else if(titlePage==1){
    UiLabel(new Rect(p.x,p.y,p.width,50),"Escolha seu mundo",titleHeading);
    UiLabel(new Rect(p.x,p.y+50,p.width,28),WebDemo?"Uma ilha para experimentar.":"Três espaços para suas histórias.",titleText);
    for(int i=0;i<AvailableWorldSlots;i++){
     bool exists=PlayerPrefs.HasKey(SlotKey(i))||PlayerPrefs.HasKey(AlphaBackupKey(i));TitleBtn(SlotButton(p,i),"Mundo "+(i+1)+"  •  "+SlotCaption(i),!exists);
     if(exists)TitleBtn(SlotTrash(p,i),"×");
    }
    TitleBtn(TitleBack(p),"Voltar");
   }else if(titlePage==6){DrawLanguagePanel();}
   else if(titlePage==2){
    UiLabel(new Rect(p.x,p.y,p.width*.55f,52),"Opções",titleHeading);TitleBtn(LanguageEntry(p,true),LanguageEntryLabel());UiLabel(new Rect(p.x,p.y+56,p.width,32),"Qualidade gráfica",titleText);
    for(int i=0;i<(WebDemo?2:4);i++)TitleBtn(OptionsQuality(p,i),qualityNames[i],titleQuality==i);
    for(int i=0;i<alphaFpsNames.Length;i++)TitleBtn(AlphaFpsButton(p,i),alphaFpsNames[i],alphaFrameMode==i,16);
    for(int i=0;i<2;i++){Rect v=OptionsVolume(p,i);float value=i==0?masterVolume:titleVolume;UiLabel(new Rect(v.x,v.y-34,v.width,28),(i==0?"Volume geral":"Música do menu")+"  "+Mathf.RoundToInt(value*100)+"%",titleText);UiBox(new Rect(v.x,v.center.y-6,v.width,12),UiTileColor,6);if(value>0)UiBox(new Rect(v.x,v.center.y-6,v.width*value,12),UiAccentColor,6);Circle(new Vector2(v.x+value*v.width,v.center.y),10,UiAccentColor);}
    if(!WebDemo)TitleBtn(DevTitleButton(p),"Modo dev");TitleBtn(DevTitleBack(p),"Voltar");
   }else if(titlePage==5){
    UiLabel(new Rect(p.x,p.y+25,p.width,60),"Modo Desenvolvedor",titleHeading);
    UiLabel(new Rect(p.x,p.y+100,p.width,40),"Ilha temporária para testes.",titleText);
    UiLabel(new Rect(p.x,p.y+143,p.width,40),"Seus três saves ficam intactos.",titleText);
    TitleBtn(TitleMainButton(p,0),"Ilha vazia");TitleBtn(TitleMainButton(p,1),"Vila do Bosque Branco • Dia 45",true);TitleBtn(TitleMainButton(p,2),"Voltar");
   }else if(titlePage==4){DrawMapSelection();}
   else{
    UiLabel(new Rect(p.x,p.y+30,p.width,60),"Apagar mundo "+(deleteSlot+1)+"?",titleHeading);
    UiLabel(new Rect(p.x,p.y+105,p.width,40),"Esta ação não pode ser desfeita.",titleText);
    TitleBtn(TitleMainButton(p,0),"Apagar definitivamente",true);TitleBtn(TitleMainButton(p,1),"Cancelar");
   }
   if(titleError!=""){var error=new Rect(a.x+20,a.yMax-50,Mathf.Min(a.width-150,620),38);UiBox(error,UiPanelColor,10);UiLabel(new Rect(error.x+10,error.y,error.width-20,error.height),titleError,uiSecondary);}
   UiLabel(new Rect(a.xMax-310,a.yMax-42,305,32),"v0.6.1 • WILD HORIZONS",titleText);
   if(titleFade>0)FillRect(new Rect(0,0,Screen.width/UiScale,Screen.height/UiScale),new Color(.08f,.18f,.14f,titleFade));
  }

  // Alpha readiness: keep the chosen URP profile intact; adapt frame pacing, not art.
  int alphaFrameMode;
  readonly string[] alphaFpsNames={"Auto FPS","30 FPS","60 FPS","Ilimitado"};
  string alphaMetrics="-- FPS";
  float alphaMetricsClock,alphaGuideClock;
  int alphaGuideStage=6;
  static string AlphaBackupKey(int slot)=>SlotKey(slot)+".backup";
  static string AlphaGuideKey(int slot)=>SlotKey(slot)+".guide";
  static RootsSave ParseAlphaSave(string json){
   if(string.IsNullOrEmpty(json))return null;
   try{var s=JsonUtility.FromJson<RootsSave>(json);return s!=null&&ValidIslandId(s.mapId)&&s.day>=1&&s.resources!=null&&s.items!=null?s:null;}catch{return null;}
  }
  static RootsSave ReadAlphaSave(int slot){
   var primary=ParseAlphaSave(PlayerPrefs.GetString(SlotKey(slot),""));
   if(primary!=null)return primary;
   var backup=ParseAlphaSave(PlayerPrefs.GetString(AlphaBackupKey(slot),""));
   if(backup!=null)Debug.LogWarning("Evergrove: recovered previous save snapshot for slot "+slot);
   return backup;
  }
  void ApplyAlphaFrameRate(){
   QualitySettings.vSyncCount=0;
   int target=60;
   if(alphaFrameMode==3){
    // -1 is a 30 FPS default on mobile, not unlimited. Request the display rate instead.
    target=Application.isMobilePlatform?Mathf.Max(60,Mathf.CeilToInt((float)Screen.currentResolution.refreshRateRatio.value)):-1;
   }
   else if(alphaFrameMode==1)target=30;
   else if(alphaFrameMode==0&&LightweightRendering){
    string gpu=(SystemInfo.graphicsDeviceName??"").ToLowerInvariant();
    // Conservative first-run target for known entry/midrange Adreno and low RAM.
    if(SystemInfo.systemMemorySize<5000||gpu.Contains("adreno (tm) 610")||gpu.Contains("adreno (tm) 619")||gpu.Contains("adreno 610")||gpu.Contains("adreno 619"))target=30;
   }
   Application.targetFrameRate=target;
  }
  Rect AlphaFpsButton(Rect p,int i){float w=(p.width-6*(alphaFpsNames.Length-1))/alphaFpsNames.Length;return new Rect(p.x+i*(w+6),p.y+203,w,29);}
  void UpdateAlphaMetrics(){
   float dt=Time.unscaledDeltaTime;
   if(dt>0)fps=fps<=0?1f/dt:Mathf.Lerp(fps,1f/dt,1-Mathf.Exp(-dt*3));
   alphaMetricsClock+=dt;if(alphaMetricsClock<.75f)return;alphaMetricsClock=0;
   long mb=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/(1024L*1024L);
   alphaMetrics=Mathf.RoundToInt(fps)+" FPS"+(mb>0?"  •  "+mb+" MB":"");
  }
  readonly string[] alphaGuideTips={
   "Use o controle de movimento e explore a ilha.",
   "Recolha galhos do chão usando o botão de coleta.",
   "Use machado e picareta para obter troncos e pedras.",
   "Abra o crafting e fabrique sua bancada com os recursos.",
   "Posicione a bancada no modo construção e interaja com ela.",
   "Na bancada, fabrique ferramentas para plantar e pescar."
  };
  void InitAlphaGuide(bool fresh){
   alphaGuideStage=Mathf.Clamp(PlayerPrefs.GetInt(AlphaGuideKey(currentWorldSlot),fresh?0:alphaGuideTips.Length),0,alphaGuideTips.Length);
   alphaGuideClock=0;PlayerPrefs.SetInt(AlphaGuideKey(currentWorldSlot),alphaGuideStage);
  }
  void UpdateAlphaGuide(){
   if(alphaGuideStage>=alphaGuideTips.Length||inventoryOpen||craftOpen||journalOpen||buildOpen||fishingState>0)return;
   alphaGuideClock+=Mathf.Min(Time.unscaledDeltaTime,.1f);
   bool completed=alphaGuideStage==0&&stick.sqrMagnitude>.1f&&alphaGuideClock>4f
    ||alphaGuideStage==1&&gathered[1]>0||alphaGuideStage==2&&gathered[0]>0&&gathered[2]>0
    ||alphaGuideStage==3&&(ItemCount(11)>0||benchPoints.Count>0)||alphaGuideStage==4&&benchPoints.Count>0;
   if(alphaGuideClock<3f||(!completed&&alphaGuideClock<16f))return;
   alphaGuideStage++;alphaGuideClock=0;PlayerPrefs.SetInt(AlphaGuideKey(currentWorldSlot),alphaGuideStage);PlayerPrefs.Save();
  }
  void DrawAlphaGuide(){
   if(alphaGuideStage>=alphaGuideTips.Length)return;
   Rect safe=Screen.safeArea;float k=UiScale,w=Mathf.Min(570,safe.width/k-30),top=(Screen.height-safe.yMax)/k;
   Rect box=new Rect(safe.center.x/k-w/2,top+140,w,52);
   UiBox(box,new Color(.13f,.23f,.19f,.86f),12);
   UiLabel(new Rect(box.x+12,box.y+2,w-24,20),"PRIMEIROS PASSOS  "+(alphaGuideStage+1)+"/"+alphaGuideTips.Length,uiSmall);
   UiLabel(new Rect(box.x+12,box.y+22,w-24,26),alphaGuideTips[alphaGuideStage],uiSecondary);
  }

 }
}
