using UnityEngine;
using UnityEngine.SceneManagement;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Figma: Evergrove — Pausa e opções.
  int pausePage,settingsFinger=-999,layoutDrag=-1;
  bool dynamicStick,pausedClock,leavingWorld,previousAudioPause,gameHudHidden;
  void SetGameHudHidden(bool hidden){gameHudHidden=hidden;PlayerPrefs.SetInt("evergrove.hud.hidden",hidden?1:0);PlayerPrefs.Save();}
  float previousTimeScale=1;
  Vector2 dynamicOrigin,layoutOffset;
  string pauseNotice="";
  readonly Vector2[] controlLayout=new Vector2[9],layoutBackup=new Vector2[9];
  readonly string[] controlNames={"Mover","Correr","Usar","Mochila","Criar","Diário","Construir","Pegar","Bancada"};
  readonly float[] controlRadius={74,52,46,40,40,40,38,42,42};
  void LoadPauseSettings(){
   dynamicStick=PlayerPrefs.GetInt("evergrove.touch.dynamic",0)==1;
   gameHudHidden=PlayerPrefs.GetInt("evergrove.hud.hidden",0)==1;
   for(int i=0;i<9;i++)controlLayout[i]=new Vector2(PlayerPrefs.GetFloat("evergrove.touch.x"+i,-1),PlayerPrefs.GetFloat("evergrove.touch.y"+i,-1));
  }
  void SaveTouchSettings(){
   PlayerPrefs.SetInt("evergrove.touch.dynamic",dynamicStick?1:0);
   for(int i=0;i<9;i++){PlayerPrefs.SetFloat("evergrove.touch.x"+i,controlLayout[i].x);PlayerPrefs.SetFloat("evergrove.touch.y"+i,controlLayout[i].y);}
   PlayerPrefs.Save();
  }
  Vector2 TouchCenter(int i){
   Rect s=Screen.safeArea;float k=UiScale;Vector2 p=controlLayout[i];
   if(p.x>=0&&p.y>=0){float r=(controlRadius[i]+8)*k;return new Vector2(Mathf.Clamp(s.xMin+p.x*s.width,s.xMin+r,s.xMax-r),Mathf.Clamp(s.yMin+p.y*s.height,s.yMin+r,s.yMax-r));}
   switch(i){
    case 0:return new Vector2(s.xMin+112*k,s.yMin+112*k);
    case 1:return new Vector2(s.xMax-95*k,s.yMin+106*k);
    case 2:return new Vector2(s.xMax-207*k,s.yMin+106*k);
    case 3:return new Vector2(s.xMax-95*k,s.yMin+213*k);
    case 4:return new Vector2(s.xMax-191*k,s.yMin+213*k);
    case 5:return new Vector2(s.xMax-287*k,s.yMin+213*k);
    case 6:return new Vector2(s.xMin+112*k,s.yMax-128*k);
    case 7:return new Vector2(s.xMax-207*k,s.yMin+311*k);
    default:return new Vector2(s.xMax-313*k,s.yMin+106*k);
   }
  }
  Vector2 ActiveMoveCenter()=>dynamicStick&&moveFinger>=0?dynamicOrigin:MoveCenter();
  bool CanStartMove(Vector2 p){
   if(!dynamicStick)return Vector2.Distance(p,MoveCenter())<105*UiScale;
   Rect s=Screen.safeArea;float k=UiScale;Vector2 a=MoveCenter();
   return s.Contains(p)&&Mathf.Abs(p.x-a.x)<190*k&&Mathf.Abs(p.y-a.y)<155*k&&p.y<s.yMax-95*k;
  }
  Vector2 PauseCenter()=>SoundCenter()+new Vector2(-82*UiScale,0);
  void DrawPauseEntry(){if(inventoryOpen||craftOpen||journalOpen)return;Vector2 p=GatherGuiPoint(PauseCenter());Circle(p,32,UiTileColor);UiBox(new Rect(p.x-9,p.y-12,6,24),UiAccentColor,2);UiBox(new Rect(p.x+3,p.y-12,6,24),UiAccentColor,2);}
  void OpenPause(){
   pausePage=1;pauseNotice="";moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;CancelBagDrag();
   previousTimeScale=Time.timeScale;previousAudioPause=AudioListener.pause;pausedClock=true;Time.timeScale=0;AudioListener.pause=true;
  }
  void RestorePauseClock(){if(!pausedClock)return;Time.timeScale=previousTimeScale;AudioListener.pause=previousAudioPause;pausedClock=false;}
  void ResumePause(){pausePage=0;settingsFinger=-999;layoutDrag=-1;RestorePauseClock();}
  Rect PausePanel(float w,float h){var a=TitleArea();w=Mathf.Min(w,a.width-24);h=Mathf.Min(h,a.height-24);return new Rect(a.center.x-w/2,a.center.y-h/2,w,h);}
  Rect PauseMain(Rect p,int i)=>new Rect(p.x+40,p.y+171+i*72,p.width-80,58);
  Rect PauseBack(Rect p)=>new Rect(p.center.x-165,p.yMax-74,330,50);
  Rect QualityChoice(Rect p,int i){float w=(p.width-110)/4;return new Rect(p.x+40+i*(w+10),p.y+110,w,40);}
  Rect PauseFpsChoice(Rect p,int i){float w=(p.width-80-10*(alphaFpsNames.Length-1))/alphaFpsNames.Length;return new Rect(p.x+40+i*(w+10),p.y+157,w,38);}
  Rect HudVisibilityButton(Rect p)=>new Rect(p.x+40,p.y+202,p.width-80,43);
  Rect EditLayoutButton(Rect p)=>new Rect(p.x+40,p.y+280,p.width-80,39);
  Rect StickChoice(Rect p,int i){float w=(p.width-90)/2;return new Rect(p.x+40+i*(w+10),p.y+369,w,48);}
  Rect GameVolume(Rect p)=>new Rect(p.x+40,p.y+(TouchControls?467:302),p.width-80,32);
  Rect PauseSettingsFooter(Rect p,int i){float w=(p.width-100)/3;return new Rect(p.x+40+i*(w+10),p.yMax-74,w,50);}
  Rect LayoutFooter(int i){var a=TitleArea();float w=Mathf.Min(220,(a.width-48)/3);return new Rect(a.center.x+(i-1)*(w+12)-w/2,a.yMax-58,w,48);}
  void BeginLayout(){System.Array.Copy(controlLayout,layoutBackup,9);pausePage=3;settingsFinger=-999;layoutDrag=-1;}
  void CancelLayout(){System.Array.Copy(layoutBackup,controlLayout,9);pausePage=2;settingsFinger=-999;layoutDrag=-1;}
  void ExitWorld(){
   if(leavingWorld)return;
   try{SaveRoots();PlayerPrefs.Save();var scene=SceneManager.GetActiveScene();if(scene.buildIndex<0)throw new System.InvalidOperationException("Cena não disponível");
    leavingWorld=true;rootsReady=false;RestorePauseClock();pendingMapSlot=-1;pendingMapId=0;
    if(SceneManager.LoadSceneAsync(scene.buildIndex)==null)throw new System.InvalidOperationException("Falha ao abrir menu");
   }catch(System.Exception e){Debug.LogWarning(e.Message);leavingWorld=false;rootsReady=true;if(!pausedClock){previousTimeScale=Time.timeScale;previousAudioPause=AudioListener.pause;pausedClock=true;Time.timeScale=0;AudioListener.pause=true;}pauseNotice="Não foi possível sair. Tente novamente.";}
  }
  bool UpdatePauseInput(){
   if(leavingWorld)return true;
   if(pausePage==0){
    if(buildOpen||fishingShopOpen||npcDialogue!=null||inventoryOpen||craftOpen||journalOpen)return false;
    bool open=Input.GetKeyDown(KeyCode.Escape);
    if(TouchControls){for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began&&Vector2.Distance(t.position,PauseCenter())<36*UiScale)open=true;}}
    // Desktop opens the pause menu with Escape, never with an invisible touch target.
    if(open){OpenPause();return true;}return false;
   }
   if(Input.GetKeyDown(KeyCode.Escape)){if(pausePage==3)CancelLayout();else if(pausePage==1)ResumePause();else if(pausePage==5||pausePage==6||pausePage==7)pausePage=2;else pausePage=1;return true;}
   if(TouchControls){for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);PausePointer(t.fingerId,t.position,t.phase);if(pausePage==0||leavingWorld)break;}}
   else if(Input.GetMouseButtonDown(0))PausePointer(-10,Input.mousePosition,TouchPhase.Began);
   else if(Input.GetMouseButtonUp(0))PausePointer(-10,Input.mousePosition,TouchPhase.Ended);
   else if(Input.GetMouseButton(0))PausePointer(-10,Input.mousePosition,TouchPhase.Moved);
   return true;
  }
  void PausePointer(int finger,Vector2 screen,TouchPhase phase){
   Vector2 p=GatherGuiPoint(screen);
   if(phase==TouchPhase.Ended||phase==TouchPhase.Canceled){if(settingsFinger==finger){if(layoutDrag<0&&pausePage==2)SaveTitleSettings();settingsFinger=-999;layoutDrag=-1;}return;}
   if(settingsFinger==finger){if(pausePage==3&&layoutDrag>=0)MoveLayoutControl(layoutDrag,screen-layoutOffset);else if(pausePage==2){var v=GameVolume(PausePanel(760,590));masterVolume=Mathf.Clamp01((p.x-v.x)/v.width);AudioListener.volume=masterVolume;}return;}
   if(phase!=TouchPhase.Began||settingsFinger!=-999)return;
   if(pausePage==1){var r=PausePanel(410,470);if(PauseMain(r,0).Contains(p))ResumePause();else if(PauseMain(r,1).Contains(p))pausePage=2;else if(PauseMain(r,2).Contains(p))pausePage=4;}
   else if(pausePage==7){if(LanguagePointer(p))pausePage=2;}
   else if(pausePage==2){
    var r=PausePanel(760,590);
    if(LanguageEntry(r,false).Contains(p)){pausePage=7;return;}
    for(int i=0;i<(WebDemo?2:4);i++)if(QualityChoice(r,i).Contains(p)){titleQuality=i;SaveTitleSettings();return;}
    for(int i=0;i<alphaFpsNames.Length;i++)if(PauseFpsChoice(r,i).Contains(p)){alphaFrameMode=i;SaveTitleSettings();return;}
    if(HudVisibilityButton(r).Contains(p)){SetGameHudHidden(!gameHudHidden);return;}
    if(TouchControls){
     if(EditLayoutButton(r).Contains(p)){BeginLayout();return;}
     for(int i=0;i<2;i++)if(StickChoice(r,i).Contains(p)){dynamicStick=i==1;SaveTouchSettings();return;}
    }
    if(GameVolume(r).Contains(p)){settingsFinger=finger;var v=GameVolume(r);masterVolume=Mathf.Clamp01((p.x-v.x)/v.width);AudioListener.volume=masterVolume;SaveTitleSettings();return;}
    if(!WebDemo&&PauseSettingsFooter(r,0).Contains(p)){pausePage=DeveloperWorld?5:6;return;}
    if(PauseSettingsFooter(r,1).Contains(p)){SetDevPerformance(!devPerformance);return;}
    if(PauseSettingsFooter(r,2).Contains(p)){SaveTitleSettings();pausePage=1;}
   }else if(pausePage==5&&DeveloperWorld){DeveloperPointer(p);}
   else if(pausePage==6){var r=PausePanel(530,470);if(PauseMain(r,0).Contains(p))StartDeveloperWorld(worldMap==0?1:worldMap);else if(PauseMain(r,1).Contains(p))StartDeveloperWorld(3,true);else if(PauseMain(r,2).Contains(p))pausePage=2;}
   else if(pausePage==3){
    if(LayoutFooter(0).Contains(p)){CancelLayout();return;}
    if(LayoutFooter(1).Contains(p)){for(int i=0;i<9;i++)controlLayout[i]=new Vector2(-1,-1);return;}
    if(LayoutFooter(2).Contains(p)){SaveTouchSettings();pausePage=2;return;}
    for(int i=8;i>=0;i--)if(Vector2.Distance(screen,TouchCenter(i))<controlRadius[i]*UiScale){layoutDrag=i;settingsFinger=finger;layoutOffset=screen-TouchCenter(i);return;}
   }else if(pausePage==4){var r=PausePanel(410,470);if(PauseMain(r,0).Contains(p))ExitWorld();else if(PauseMain(r,1).Contains(p))pausePage=1;}
  }
  void MoveLayoutControl(int i,Vector2 p){
   Rect s=Screen.safeArea;float k=UiScale,r=(controlRadius[i]+8)*k;
   p.x=Mathf.Clamp(p.x,s.xMin+r,s.xMax-r);p.y=Mathf.Clamp(p.y,s.yMin+r,s.yMax-r);
   if(Vector2.Distance(p,PauseCenter())<r+36*k||Vector2.Distance(p,SoundCenter())<r+36*k)return;
   for(int j=0;j<9;j++)if(j!=i&&Vector2.Distance(p,TouchCenter(j))<(controlRadius[i]+controlRadius[j]+4)*k)return;
   if(p.y<s.yMin+90*k&&Mathf.Abs(p.x-s.center.x)<(218+controlRadius[i])*k)return;
   for(int j=0;j<3;j++)if(LayoutFooter(j).Contains(GatherGuiPoint(p)))return;
   controlLayout[i]=new Vector2((p.x-s.xMin)/s.width,(p.y-s.yMin)/s.height);
  }
  void PauseButton(Rect r,string label,bool selected=false){UiBox(r,selected?UiAccentColor:UiTileColor,14);UiLabel(r,label,selected?uiDarkCenter:uiRun);}
  void DrawPauseUI(){
   UiScrim();
   if(pausePage==1||pausePage==4){
    var r=PausePanel(410,470);UiPanel(r);
    UiLabel(new Rect(r.x+40,r.y+26,r.width-80,25),"JOGO PAUSADO",uiSecondary);
    UiLabel(new Rect(r.x+40,r.y+60,r.width-80,48),pausePage==4?"Salvar e sair?":"Seu refúgio",new UiTextStyle(uiHeading){fontSize=36});
    UiLabel(new Rect(r.x+40,r.y+113,r.width-80,36),pausePage==4?"Voltar ao menu principal.":"A ilha espera por você.",uiSecondary);
    if(pausePage==1){PauseButton(PauseMain(r,0),"Voltar",true);PauseButton(PauseMain(r,1),"Opções");PauseButton(PauseMain(r,2),"Sair");}
    else{PauseButton(PauseMain(r,0),"Salvar e sair",true);PauseButton(PauseMain(r,1),"Cancelar");}
    UiLabel(new Rect(r.x+40,r.yMax-75,r.width-80,38),pauseNotice==""?"Seu progresso será salvo ao sair.":pauseNotice,uiSecondary);
   }else if(pausePage==2){
    var r=PausePanel(760,590);UiPanel(r);
    UiLabel(new Rect(r.x+40,r.y+25,r.width-265,45),"Opções",new UiTextStyle(uiHeading){fontSize=34});PauseButton(LanguageEntry(r,false),LanguageEntryLabel());
    UiLabel(new Rect(r.x+40,r.y+76,r.width-80,30),"Gráficos",uiHeading);
    for(int i=0;i<(WebDemo?2:4);i++)PauseButton(QualityChoice(r,i),qualityNames[i],i==titleQuality);
    for(int i=0;i<alphaFpsNames.Length;i++)PauseButton(PauseFpsChoice(r,i),alphaFpsNames[i],i==alphaFrameMode);
    PauseButton(HudVisibilityButton(r),gameHudHidden?"HUD: oculto • Mostrar":"HUD: visível • Ocultar",gameHudHidden);
    if(TouchControls){
     UiLabel(new Rect(r.x+40,r.y+249,r.width-80,28),"Personalizar botões",uiHeading);PauseButton(EditLayoutButton(r),"Editar posição dos controles  ›");
     UiLabel(new Rect(r.x+40,r.y+327,r.width-80,32),"Analógico",uiHeading);PauseButton(StickChoice(r,0),"Fixo",!dynamicStick);PauseButton(StickChoice(r,1),"Dinâmico",dynamicStick);
    }else{
     UiLabel(new Rect(r.x+40,r.y+348,r.width-80,32),"Teclado e mouse",uiHeading);
     UiLabel(new Rect(r.x+40,r.y+382,r.width-80,28),"WASD • Shift • E • Espaço / clique esquerdo • 1–6",uiSecondary);
     UiLabel(new Rect(r.x+40,r.y+414,r.width-80,28),"I mochila • C criar • J diário • B construir • H HUD • Esc pausa",uiSecondary);
    }
    UiLabel(new Rect(r.x+40,r.y+(TouchControls?434:269),r.width-80,30),"Volume do jogo   "+Mathf.RoundToInt(masterVolume*100)+"%",uiLabel);
    var v=GameVolume(r);UiBox(new Rect(v.x,v.center.y-6,v.width,12),UiTileColor,6);if(masterVolume>0)UiBox(new Rect(v.x,v.center.y-6,v.width*masterVolume,12),UiAccentColor,6);Circle(new Vector2(v.x+masterVolume*v.width,v.center.y),10,UiAccentColor);PauseButton(PauseSettingsFooter(r,0),"Modo dev");PauseButton(PauseSettingsFooter(r,1),devPerformance?"Monitor: ON":"Monitor: OFF",devPerformance);PauseButton(PauseSettingsFooter(r,2),"Voltar");
   }else if(pausePage==7){DrawLanguagePanel();}
   else if(pausePage==5&&DeveloperWorld){DrawDeveloperPanel();}
   else if(pausePage==6){var r=PausePanel(530,470);UiPanel(r);UiLabel(new Rect(r.x+20,r.y+28,r.width-40,48),"Ilha de testes",uiHeading);UiLabel(new Rect(r.x+20,r.y+86,r.width-40,30),"Seu mundo atual será salvo.",uiSecondary);UiLabel(new Rect(r.x+20,r.y+122,r.width-40,30),"Os testes não alteram seus saves.",uiSecondary);PauseButton(PauseMain(r,0),"Ilha de testes vazia");PauseButton(PauseMain(r,1),"Vila do Bosque Branco • Dia 45",true);PauseButton(PauseMain(r,2),"Cancelar");UiLabel(new Rect(r.x+20,r.yMax-65,r.width-40,35),pauseNotice,uiSmall);}
   else if(pausePage==3){
    var a=TitleArea();float w=Mathf.Min(660,a.width-24);var h=new Rect(a.center.x-w/2,a.y+18,w,94);UiPanel(h);
    UiLabel(new Rect(h.x+20,h.y+10,h.width-40,35),"Personalizar botões",uiHeading);UiLabel(new Rect(h.x+20,h.y+47,h.width-40,30),"Arraste os controles para ajustar a posição.",uiSecondary);
    for(int i=0;i<9;i++){Vector2 p=GatherGuiPoint(TouchCenter(i));float rad=controlRadius[i];Circle(p,rad,layoutDrag==i?UiSelectedColor:UiTileColor);UiLabel(new Rect(p.x-rad,p.y-15,rad*2,30),controlNames[i],uiRun);}
    PauseButton(LayoutFooter(0),"Cancelar");PauseButton(LayoutFooter(1),"Restaurar");PauseButton(LayoutFooter(2),"Salvar",true);
   }
  }
 }
}
