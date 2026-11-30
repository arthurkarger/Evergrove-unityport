using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Alpha only. Test-world state is never serialized to a regular slot.
  const int DeveloperSlot=3;
  bool DeveloperWorld=>currentWorldSlot==DeveloperSlot&&!titleOpen || currentWorldSlot==DeveloperSlot&&rootsReady;
  readonly Dictionary<int,IslandEvent> developerEvents=new Dictionary<int,IslandEvent>();
  readonly Dictionary<int,WeatherKind> developerWeather=new Dictionary<int,WeatherKind>();
  string developerNotice="";
  Rect DevTitleButton(Rect p){var r=TitleBack(p);return new Rect(r.x,r.y,(r.width-10)*.5f,r.height);}
  Rect DevTitleBack(Rect p){var r=TitleBack(p);return new Rect(r.center.x+5,r.y,(r.width-10)*.5f,r.height);}
  Rect DevOptionsButton(Rect p)=>new Rect(p.x+40,p.yMax-74,(p.width-92)*.5f,50);
  Rect DevOptionsBack(Rect p)=>new Rect(p.center.x+6,p.yMax-74,(p.width-92)*.5f,50);
  void StartDeveloperWorld(int map){
   if(loadingMap||leavingWorld)return;
   bool fromGame=!titleOpen;
   try{
    if(fromGame)SaveRoots();
    var scene=SceneManager.GetActiveScene();
    if(scene.buildIndex<0)throw new InvalidOperationException("Cena indisponível");
    // Clear the dedicated test key only; normal slots and their backups are untouched.
    PlayerPrefs.DeleteKey(SlotKey(DeveloperSlot));
    PlayerPrefs.DeleteKey(AlphaBackupKey(DeveloperSlot));
    PlayerPrefs.DeleteKey(AlphaGuideKey(DeveloperSlot));
    PlayerPrefs.Save();
    pendingMapSlot=DeveloperSlot;pendingMapId=Mathf.Clamp(map,1,4);
    loadingMap=true;
    if(fromGame){RestorePauseClock();leavingWorld=true;}
    if(SceneManager.LoadSceneAsync(scene.buildIndex)==null)throw new InvalidOperationException("Falha ao carregar ilha de testes");
    if(fromGame)rootsReady=false;
   }catch(Exception e){
    pendingMapSlot=-1;pendingMapId=0;loadingMap=false;leavingWorld=false;
    if(fromGame){if(!pausedClock){previousTimeScale=Time.timeScale;previousAudioPause=AudioListener.pause;pausedClock=true;Time.timeScale=0;AudioListener.pause=true;}pauseNotice=e.Message;}
    else titleError=e.Message;
   }
  }
  Rect DeveloperPanel()=>PausePanel(950,620);
  Rect DevCell(Rect p,int column,int row){
   float w=(p.width-70)*.5f;return new Rect(p.x+24+column*(w+22),p.y+103+row*47,w,40);
  }
  Rect DevFooter(Rect p,int i){float w=(p.width-68)/3;return new Rect(p.x+24+i*(w+10),p.yMax-63,w,43);}
  readonly string[] devActions={"06:00 • Amanhecer","12:00 • Meio-dia","18:00 • Entardecer","00:00 • Noite","Sol","Chuva","Ventania","Tempestade","Avançar um dia","Recursos e ferramentas"};
  void DrawDeveloperPanel(){
   var p=DeveloperPanel();UiPanel(p);
   UiLabel(new Rect(p.x+24,p.y+12,p.width-48,40),"Modo Desenvolvedor",uiHeading);
   UiLabel(new Rect(p.x+24,p.y+53,p.width-48,25),"ALPHA • Ilha temporária • Progresso descartado ao sair",uiSecondary);
   for(int i=0;i<6;i++)PauseButton(DevCell(p,0,i),eventLabels[i+1],EventForDay(day)==(IslandEvent)(i+1));
   PauseButton(DevCell(p,0,6),"Fragmentos de meteoros");
   PauseButton(DevCell(p,0,7),"Evento natural");
   // right column has paired time and weather actions to keep targets large on phone.
   for(int i=0;i<4;i++)PauseButton(DevHalf(p,i%2,i/2),devActions[i]);
   for(int i=0;i<4;i++)PauseButton(DevHalf(p,i%2,2+i/2),devActions[4+i],WeatherForDay(day)==(WeatherKind)i);
   PauseButton(DevCell(p,1,4),"Clima natural");
   PauseButton(DevCell(p,1,5),devActions[8]);
   PauseButton(DevCell(p,1,6),devActions[9]);
   PauseButton(DevCell(p,1,7),"Ir até evento / água");
   UiLabel(new Rect(p.x+24,p.yMax-106,p.width-48,34),developerNotice==""?"Escolha uma ação; o mundo continua pausado.":developerNotice,uiSmall);
   PauseButton(DevFooter(p,0),"Opções");PauseButton(DevFooter(p,1),"Sair do teste");PauseButton(DevFooter(p,2),"Voltar ao jogo",true);
  }
  Rect DevHalf(Rect p,int i,int row){var r=DevCell(p,1,row);float w=(r.width-8)*.5f;return new Rect(r.x+i*(w+8),r.y,w,r.height);}
  void DeveloperPointer(Vector2 q){
   if(!DeveloperWorld)return;
   var p=DeveloperPanel();
   if(DevFooter(p,0).Contains(q)){pausePage=2;return;}
   if(DevFooter(p,1).Contains(q)){pausePage=4;return;}
   if(DevFooter(p,2).Contains(q)){ResumePause();return;}
   for(int i=0;i<6;i++)if(DevCell(p,0,i).Contains(q)){ForceDevEvent((IslandEvent)(i+1));return;}
   if(DevCell(p,0,6).Contains(q)){developerEvents[day-1]=IslandEvent.Meteors;developerEvents[day]=IslandEvent.None;RebuildDevEvent();DevClock(9);developerNotice="Fragmentos disponíveis para coleta.";return;}
   if(DevCell(p,0,7).Contains(q)){developerEvents.Remove(day);developerEvents.Remove(day-1);RebuildDevEvent();developerNotice="Eventos naturais restaurados.";return;}
   for(int i=0;i<4;i++)if(DevHalf(p,i%2,i/2).Contains(q)){DevClock(new[]{6,12,18,0}[i]);developerNotice="Horário alterado.";return;}
   for(int i=0;i<4;i++)if(DevHalf(p,i%2,2+i/2).Contains(q)){DevWeather((WeatherKind)i);developerNotice="Clima: "+weatherNames[i];return;}
   if(DevCell(p,1,4).Contains(q)){developerWeather.Remove(day);lastWeatherDay=-1;UpdateWeather(0);developerNotice="Clima natural restaurado.";return;}
   if(DevCell(p,1,5).Contains(q)){AdvanceWorldDay(0);lastWeatherDay=-1;UpdateWeather(0);RebuildDevEvent();developerNotice="Dia "+day+" iniciado.";return;}
   if(DevCell(p,1,6).Contains(q)){GrantDevResources();return;}
   if(DevCell(p,1,7).Contains(q)){TeleportDevEvent();return;}
  }
  void DevClock(int hour){
   dayClock=((hour+18)%24)*DaySeconds/24f;UpdateWeather(0);UpdateEvents(0);
  }
  void DevWeather(WeatherKind kind){developerWeather[day]=kind;lastWeatherDay=-1;UpdateWeather(0);}
  void ForceDevEvent(IslandEvent e){
   developerEvents[day]=e;developerEvents[day-1]=IslandEvent.None;
   // Rebuild before DevClock calls UpdateEvents, so a forced event never reuses a stale object.
   RebuildDevEvent();
   if(e==IslandEvent.Meteors||e==IslandEvent.Glow){DevWeather(WeatherKind.Clear);DevClock(22);}
   else if(e==IslandEvent.Merchant)DevClock(12);
   if(e==IslandEvent.Meteors)meteorTimer=.1f;
   if(e==IslandEvent.Migration)SeedSwimmingFish();
   developerNotice="Ativado: "+eventLabels[(int)e];
  }
  void RebuildDevEvent(){
   foreach(var t in eventObjects)if(t!=null){t.gameObject.SetActive(false);Destroy(t.gameObject);}
   Array.Clear(eventObjects,0,eventObjects.Length);eventRenderedDay=-1;eventDay=-1;meteorLife=0;
   UpdateEvents(0);
  }
  void GrantDevResources(){
   for(int i=0;i<rootTools.Length;i++)rootTools[i]=true;
   for(int i=0;i<wildTools.Length;i++)wildTools[i]=true;
   SyncBag();int ok=0;
   foreach(int id in new[]{0,1,2,37,11,3,4,5,6,32,33,38,39,49,50})if(AddItem(id,id==11||id==38||id==39?1:20))ok++;
   leaves=(int)Math.Min(int.MaxValue,(long)leaves+1000);fishingBait=Mathf.Min(999,fishingBait+20);
   developerNotice="Ferramentas liberadas, +1000 folhas, "+ok+" tipos de itens (limite da mochila).";
  }
  void TeleportDevEvent(){
   UpdateEvents(0);
   if(EventForDay(day)==IslandEvent.Meteors&&EventForDay(day-1)!=IslandEvent.Meteors){developerNotice="Veja o céu à noite ou avance um dia para coletar fragmentos.";return;}
   int best=-1;float dist=float.MaxValue;
   for(int i=0;i<8;i++)if(EventVisible(i)&&eventObjects[i]!=null){float d=GatherDistance(player.position,eventPoints[i]);if(d<dist){dist=d;best=i;}}
   Vector3 target=Vector3.zero;
   if(best>=0){
    var center=eventPoints[best];bool found=false;
    for(int j=0;j<24;j++){float a=j*Mathf.PI/12;var v=center+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*1.35f;if(Walkable(v)&&!NpcNearPoint(v,.8f)){target=v;found=true;break;}}
    if(!found){developerNotice="Não há posição segura próxima do evento.";return;}
   }else if(MigrationActive){
    var rng=new System.Random(913+worldMap);bool found=false;
    for(int i=0;i<3500;i++){float x=(float)rng.NextDouble()*120-60,z=(float)rng.NextDouble()*112-56;var v=new Vector3(x,0,z);
     if(Bank(x,z)<1.1f||Bank(x,z)>1.8f||!Walkable(v)||NpcNearPoint(v,.8f))continue;
     target=v;found=true;break;}
    if(!found){developerNotice="Margem segura não encontrada.";return;}
   }else{developerNotice="Nenhum objeto de evento visível. Confira o horário.";return;}
   CancelFishing();target.y=Ground(target.x,target.z)+.025f;player.position=target;focus=target+Vector3.up*.75f;CameraPose(true);
   if(MigrationActive)SeedSwimmingFish();
   developerNotice=best>=0?"Teleportado para perto do evento.":"Teleportado à margem para testar pesca.";
  }
 }
}
