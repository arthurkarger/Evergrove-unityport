using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  bool titleOpen=true;
  int titlePage, currentWorldSlot, deleteSlot=-1;
  float titleTime,titleFade=1,masterVolume=.8f,titleVolume=.45f;
  int titleQuality=2;
  Texture2D titleWash;
  UiTextStyle titleLogo,titleHeading,titleText,titleButton;
  AudioSource titleMusic;
  readonly string[] qualityNames={"Leve","Médio","Alto","Ultra"};
  static string SlotKey(int slot)=>"evergrove.unity.roots.v1"+(slot==0?"":".slot"+(slot+1));
  void InitTitle(){
   titleQuality=Mathf.Clamp(PlayerPrefs.GetInt("evergrove.quality",2),0,3);
   masterVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("evergrove.master",.8f));
   titleVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("evergrove.titlemusic",.45f));
   titleWash=new Texture2D(128,1,TextureFormat.RGBA32,false);titleWash.wrapMode=TextureWrapMode.Clamp;titleWash.filterMode=FilterMode.Bilinear;
   var px=new Color[128];for(int i=0;i<128;i++){float u=i/127f;px[i]=new Color(.08f,.18f,.14f,.94f*(1-Mathf.SmoothStep(0,1,u)));}titleWash.SetPixels(px);titleWash.Apply(false,true);owned.Add(titleWash);
   titleMusic=SoundSource("Original title melody",true,1);titleMusic.clip=MakeTitleMusic();titleMusic.Play();
   ApplyTitleSettings();TitleCamera();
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
  void ApplyTitleSettings(){
   AudioListener.volume=masterVolume;
   if(titleMusic!=null)titleMusic.volume=titleVolume*.65f;
   if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe){pipe.renderScale=new[]{.65f,.82f,1f,1.1f}[titleQuality];pipe.msaaSampleCount=titleQuality==3?4:titleQuality==2?2:1;pipe.shadowDistance=new[]{0f,20f,36f,48f}[titleQuality];}
   if(RenderSettings.sun!=null)RenderSettings.sun.shadows=titleQuality==0?LightShadows.None:LightShadows.Soft;
  }
  void SaveTitleSettings(){
   PlayerPrefs.SetInt("evergrove.quality",titleQuality);PlayerPrefs.SetFloat("evergrove.master",masterVolume);PlayerPrefs.SetFloat("evergrove.titlemusic",titleVolume);PlayerPrefs.Save();ApplyTitleSettings();
  }
  void TitleCamera(){
   Vector3 target=new Vector3(-3+Mathf.Sin(titleTime*.12f)*1.6f,.8f,2);
   cam.orthographicSize=11.5f;cam.transform.position=target+new Vector3(11+Mathf.Sin(titleTime*.10f)*1.8f,15,19);cam.transform.LookAt(target);
  }
  void StartWorld(int slot){
   currentWorldSlot=slot;LoadRoots();InitWeather();SaveRoots();
   titleOpen=false;moveFinger=runFinger=-1;stick=Vector2.zero;
   if(titleMusic!=null)titleMusic.Stop();cam.orthographicSize=6.15f;CameraPose(true);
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
  Rect OptionsVolume(Rect p,int i)=>new Rect(p.x,p.y+250+i*77,p.width,30);
  Rect TitleBack(Rect p)=>new Rect(p.x,p.y+407,p.width,49);
  string SlotCaption(int i){
   if(!PlayerPrefs.HasKey(SlotKey(i)))return "Novo mundo";
   try{var save=JsonUtility.FromJson<RootsSave>(PlayerPrefs.GetString(SlotKey(i)));if(save!=null)return "Continuar • Dia "+Mathf.Max(1,save.day);}catch{}
   return "Save existente";
  }
  void TitleInput(Vector2 p){
   Rect r=TitleContent();
   if(titlePage==0){
    if(TitleMainButton(r,0).Contains(p))titlePage=1;
    else if(TitleMainButton(r,1).Contains(p))titlePage=2;
    else if(!Application.isMobilePlatform&&TitleMainButton(r,2).Contains(p))Application.Quit();
   }else if(titlePage==1){
    for(int i=0;i<3;i++){
     if(SlotButton(r,i).Contains(p)){StartWorld(i);return;}
     if(SlotTrash(r,i).Contains(p)&&PlayerPrefs.HasKey(SlotKey(i))){deleteSlot=i;titlePage=3;return;}
    }
    if(TitleBack(r).Contains(p))titlePage=0;
   }else if(titlePage==2){
    for(int i=0;i<4;i++)if(OptionsQuality(r,i).Contains(p)){titleQuality=i;SaveTitleSettings();return;}
    for(int i=0;i<2;i++){Rect v=OptionsVolume(r,i);if(new Rect(v.x,v.y-8,v.width,v.height+16).Contains(p)){float value=Mathf.Clamp01((p.x-v.x)/v.width);if(i==0)masterVolume=value;else titleVolume=value;SaveTitleSettings();return;}}
    if(TitleBack(r).Contains(p))titlePage=0;
   }else if(titlePage==3){
    if(TitleMainButton(r,0).Contains(p)&&deleteSlot>=0){PlayerPrefs.DeleteKey(SlotKey(deleteSlot));PlayerPrefs.Save();deleteSlot=-1;titlePage=1;}
    else if(TitleMainButton(r,1).Contains(p)){deleteSlot=-1;titlePage=1;}
   }
  }
  void UpdateTitle(){
   titleTime+=Time.unscaledDeltaTime;titleFade=Mathf.MoveTowards(titleFade,0,Time.unscaledDeltaTime*1.6f);TitleCamera();
   if(Input.GetKeyDown(KeyCode.Escape)){if(titlePage==3){deleteSlot=-1;titlePage=1;}else titlePage=0;}
   if(Input.GetKeyDown(KeyCode.Return)&&titlePage==0)titlePage=1;
   if(Application.isMobilePlatform){for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began){TitleInput(GatherGuiPoint(t.position));break;}}}
   else if(Input.GetMouseButtonDown(0))TitleInput(GatherGuiPoint(Input.mousePosition));
  }
  void InitTitleStyles(){
   if(titleLogo!=null)return;
   titleText=new UiTextStyle(uiLabel){fontSize=18,fontStyle=FontStyle.Normal};titleText.color=C("e5e9d5");
   titleHeading=new UiTextStyle(titleText){fontSize=36,fontStyle=FontStyle.Bold};titleHeading.color=C("fff1d4");
   titleLogo=new UiTextStyle(titleHeading){fontSize=70};try{var f=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Noto Serif","Droid Serif","serif"},70);if(f!=null){titleLogo.font=f;owned.Add(f);}}catch{}
   titleButton=new UiTextStyle(titleText){fontSize=21,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
  }
  void TitleBtn(Rect r,string s,bool primary=false){
   UiBox(new Rect(r.x,r.y+3,r.width,r.height),new Color(.03f,.08f,.06f,.28f),14);
   UiBox(r,primary?C("f1dfae"):C("395747"),14);
   titleButton.color=primary?C("203b30"):C("f5eddb");UiLabel(r,s,titleButton);
  }
  void DrawTitle(){
   InitTitleStyles();Rect a=TitleArea(),p=TitleContent();
   UiImage(new Rect(0,0,Screen.width/UiScale*.90f,Screen.height/UiScale),titleWash,new Rect(0,0,1,1));
   if(titlePage==0){
    UiLabel(new Rect(p.x,p.y+8,p.width,28),"UM LUGAR PARA CHAMAR DE LAR",titleText);
    titleLogo.fontSize=Mathf.Clamp(Mathf.FloorToInt(p.width/6),36,70);
    UiLabel(new Rect(p.x,p.y+33,p.width+15,104),"Evergrove",titleLogo);
    UiBox(new Rect(p.x,p.y+140,72,3),UiAccentColor,2);
    UiLabel(new Rect(p.x,p.y+154,p.width,38),"Viva no seu próprio ritmo.",titleText);
    TitleBtn(TitleMainButton(p,0),"Jogar",true);TitleBtn(TitleMainButton(p,1),"Opções");
    if(!Application.isMobilePlatform)TitleBtn(TitleMainButton(p,2),"Sair");
   }else if(titlePage==1){
    UiLabel(new Rect(p.x,p.y,p.width,50),"Escolha seu mundo",titleHeading);
    UiLabel(new Rect(p.x,p.y+50,p.width,28),"Três espaços para suas histórias.",titleText);
    for(int i=0;i<3;i++){
     bool exists=PlayerPrefs.HasKey(SlotKey(i));TitleBtn(SlotButton(p,i),"Mundo "+(i+1)+"  •  "+SlotCaption(i),!exists);
     if(exists)TitleBtn(SlotTrash(p,i),"×");
    }
    TitleBtn(TitleBack(p),"Voltar");
   }else if(titlePage==2){
    UiLabel(new Rect(p.x,p.y,p.width,52),"Opções",titleHeading);UiLabel(new Rect(p.x,p.y+56,p.width,32),"Qualidade gráfica",titleText);
    for(int i=0;i<4;i++)TitleBtn(OptionsQuality(p,i),qualityNames[i],titleQuality==i);
    for(int i=0;i<2;i++){Rect v=OptionsVolume(p,i);float value=i==0?masterVolume:titleVolume;UiLabel(new Rect(v.x,v.y-34,v.width,28),(i==0?"Volume geral":"Música do menu")+"  "+Mathf.RoundToInt(value*100)+"%",titleText);UiBox(new Rect(v.x,v.center.y-6,v.width,12),UiTileColor,6);if(value>0)UiBox(new Rect(v.x,v.center.y-6,v.width*value,12),UiAccentColor,6);Circle(new Vector2(v.x+value*v.width,v.center.y),10,UiAccentColor);}
    TitleBtn(TitleBack(p),"Voltar");
   }else{
    UiLabel(new Rect(p.x,p.y+30,p.width,60),"Apagar mundo "+(deleteSlot+1)+"?",titleHeading);
    UiLabel(new Rect(p.x,p.y+105,p.width,40),"Esta ação não pode ser desfeita.",titleText);
    TitleBtn(TitleMainButton(p,0),"Apagar definitivamente",true);TitleBtn(TitleMainButton(p,1),"Cancelar");
   }
   UiLabel(new Rect(a.xMax-115,a.yMax-42,110,32),"v0.5.4",titleText);
   if(titleFade>0)FillRect(new Rect(0,0,Screen.width/UiScale,Screen.height/UiScale),new Color(.08f,.18f,.14f,titleFade));
  }
 }
}
