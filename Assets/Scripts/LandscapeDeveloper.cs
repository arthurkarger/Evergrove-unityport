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
  int developerSeason=-1;
  bool developerSeasonPage;
  bool developerGradualSeason;
  Rect DevTitleButton(Rect p){var r=TitleBack(p);return new Rect(r.x,r.y,(r.width-10)*.5f,r.height);}
  Rect DevTitleBack(Rect p){var r=TitleBack(p);return new Rect(r.center.x+5,r.y,(r.width-10)*.5f,r.height);}
  Rect DevOptionsButton(Rect p)=>new Rect(p.x+40,p.yMax-74,(p.width-92)*.5f,50);
  Rect DevOptionsBack(Rect p)=>new Rect(p.center.x+6,p.yMax-74,(p.width-92)*.5f,50);
  void StartDeveloperWorld(int map,bool city=false){
   if(WebDemo)return;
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
    pendingDevCity=city;pendingMapSlot=DeveloperSlot;pendingMapId=city?3:Mathf.Clamp(map,1,4);
    loadingMap=true;
    if(fromGame){RestorePauseClock();leavingWorld=true;}
    if(SceneManager.LoadSceneAsync(scene.buildIndex)==null)throw new InvalidOperationException("Falha ao carregar ilha de testes");
    if(fromGame)rootsReady=false;
   }catch(Exception e){
    pendingDevCity=false;pendingMapSlot=-1;pendingMapId=0;loadingMap=false;leavingWorld=false;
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
  Rect DevCinemaButton(Rect p)=>new Rect(p.x+24,p.y+479,(p.width-58)*.5f,31);
  Rect DevCityButton(Rect p)=>new Rect(p.center.x+5,p.y+479,(p.width-58)*.5f,31);
  void DrawDeveloperPanel(){
   if(developerSeasonPage){DrawDeveloperSeasonPanel();return;}
   var p=DeveloperPanel();UiPanel(p);
   UiLabel(new Rect(p.x+24,p.y+12,p.width-48,40),"Modo Desenvolvedor",uiHeading);
   UiLabel(new Rect(p.x+24,p.y+53,p.width-48,25),"ALPHA • Ilha temporária • Progresso descartado ao sair",uiSecondary);
   for(int i=0;i<6;i++)PauseButton(DevCell(p,0,i),eventLabels[i+1],EventForDay(day)==(IslandEvent)(i+1));
   PauseButton(DevCell(p,0,6),"Fragmentos de meteoros");
   PauseButton(DevStreamHalf(p,0),"Evento natural");PauseButton(DevStreamHalf(p,1),externalStreamingEnabled?"Streaming: ON":"Streaming: OFF",externalStreamingEnabled);
   // right column has paired time and weather actions to keep targets large on phone.
   for(int i=0;i<4;i++)PauseButton(DevHalf(p,i%2,i/2),devActions[i]);
   for(int i=0;i<4;i++)PauseButton(DevHalf(p,i%2,2+i/2),SeasonWeatherName(day,(WeatherKind)i),WeatherForDay(day)==(WeatherKind)i);
   PauseButton(DevHalf(p,0,4),"Clima natural");
   PauseButton(DevHalf(p,1,4),"Estações");
   PauseButton(DevCell(p,1,5),devActions[8]);
   PauseButton(DevHalf(p,0,6),devActions[9]);PauseButton(DevHalf(p,1,6),decorInstancingRequested?"Instancing: ON":"Instancing: OFF",decorInstancingRequested);
   PauseButton(DevHalf(p,0,7),"Ir até evento");PauseButton(DevHalf(p,1,7),devPerformance?"Monitor: ON":"Monitor: OFF",devPerformance);
   PauseButton(DevCinemaButton(p),"Câmera cinema • NPCs",true);
   PauseButton(DevCityButton(p),devCityActive?"Recriar cidade":"Cidade completa");
   UiLabel(new Rect(p.x+24,p.yMax-106,p.width-48,34),developerNotice==""?"Escolha uma ação; o mundo continua pausado.":developerNotice,uiSmall);
   PauseButton(DevFooter(p,0),"Opções");PauseButton(DevFooter(p,1),"Sair do teste");PauseButton(DevFooter(p,2),"Voltar ao jogo",true);
  }
  Rect DevStreamHalf(Rect p,int i){var r=DevCell(p,0,7);float w=(r.width-8)*.5f;return new Rect(r.x+i*(w+8),r.y,w,r.height);}
  Rect DevHalf(Rect p,int i,int row){var r=DevCell(p,1,row);float w=(r.width-8)*.5f;return new Rect(r.x+i*(w+8),r.y,w,r.height);}
  void DeveloperPointer(Vector2 q){
   if(!DeveloperWorld)return;
   if(developerSeasonPage){DeveloperSeasonPointer(q);return;}
   var p=DeveloperPanel();
   if(DevCinemaButton(p).Contains(q)){BeginCinematic();return;}
   if(DevCityButton(p).Contains(q)){StartDeveloperWorld(3,true);return;}
   if(DevFooter(p,0).Contains(q)){pausePage=2;return;}
   if(DevFooter(p,1).Contains(q)){pausePage=4;return;}
   if(DevFooter(p,2).Contains(q)){ResumePause();return;}
   for(int i=0;i<6;i++)if(DevCell(p,0,i).Contains(q)){ForceDevEvent((IslandEvent)(i+1));return;}
   if(DevCell(p,0,6).Contains(q)){developerEvents[day-1]=IslandEvent.Meteors;developerEvents[day]=IslandEvent.None;RebuildDevEvent();DevClock(9);developerNotice="Fragmentos disponíveis para coleta.";return;}
   if(DevStreamHalf(p,1).Contains(q)){ToggleExternalStreaming();return;}
   if(DevStreamHalf(p,0).Contains(q)){developerEvents.Remove(day);developerEvents.Remove(day-1);RebuildDevEvent();developerNotice="Eventos naturais restaurados.";return;}
   for(int i=0;i<4;i++)if(DevHalf(p,i%2,i/2).Contains(q)){DevClock(new[]{6,12,18,0}[i]);developerNotice="Horário alterado.";return;}
   for(int i=0;i<4;i++)if(DevHalf(p,i%2,2+i/2).Contains(q)){DevWeather((WeatherKind)i);developerNotice="Clima: "+SeasonWeatherName(day,(WeatherKind)i);return;}
   if(DevHalf(p,0,4).Contains(q)){developerWeather.Remove(day);lastWeatherDay=-1;UpdateWeather(0);developerNotice="Clima natural restaurado.";return;}
   if(DevHalf(p,1,4).Contains(q)){developerSeasonPage=true;developerNotice="";return;}
   if(DevCell(p,1,5).Contains(q)){AdvanceWorldDay(0);lastWeatherDay=-1;UpdateWeather(0);RebuildDevEvent(false);developerNotice="Dia "+day+" iniciado.";return;}
   if(DevHalf(p,0,6).Contains(q)){GrantDevResources();return;}
   if(DevHalf(p,1,6).Contains(q)){ToggleDecorInstancing();return;}
   if(DevHalf(p,0,7).Contains(q)){TeleportDevEvent();return;}
   if(DevHalf(p,1,7).Contains(q)){SetDevPerformance(!devPerformance);developerNotice=devPerformance?"Monitor ativo ao voltar ao jogo.":"Monitor desativado.";return;}
  }
  Rect DevSeasonCell(Rect p,int i){
   float gap=16,w=(p.width-64-gap)*.5f;
   return new Rect(p.x+32+(i%2)*(w+gap),p.y+116+(i/2)*76,w,62);
  }
  Rect DevSeasonNatural(Rect p)=>new Rect(p.x+32,p.y+276,(p.width-76)*.5f,48);
  Rect DevSeasonTransition(Rect p)=>new Rect(p.center.x+6,p.y+276,(p.width-76)*.5f,48);
  void DrawDeveloperSeasonPanel(){
   var p=DeveloperPanel();UiPanel(p);
   UiLabel(new Rect(p.x+24,p.y+12,p.width-48,40),"Estações do ano",uiHeading);
   UiLabel(new Rect(p.x+24,p.y+53,p.width-48,34),"Atual: "+SeasonNames[SeasonIndex(day)]+(developerSeason<0?" • Calendário natural":" • Estação forçada"),uiSecondary);
   for(int i=0;i<4;i++)PauseButton(DevSeasonCell(p,i),SeasonNames[i],SeasonIndex(day)==i);
   PauseButton(DevSeasonNatural(p),"Calendário natural",developerSeason<0);
   PauseButton(DevSeasonTransition(p),developerGradualSeason?"Transição gradual: SIM":"Transição gradual: NÃO",developerGradualSeason);
   UiLabel(new Rect(p.x+24,p.y+333,p.width-48,38),"A mudança não altera o dia, inventário ou saves normais.",uiSmall);
   UiLabel(new Rect(p.x+24,p.yMax-106,p.width-48,34),developerNotice==""?"Escolha uma estação para testar.":developerNotice,uiSmall);
   PauseButton(DevFooter(p,0),"Voltar ao painel");
   PauseButton(DevFooter(p,1),"Sair do teste");
   PauseButton(DevFooter(p,2),"Voltar ao jogo",true);
  }
  void DeveloperSeasonPointer(Vector2 q){
   var p=DeveloperPanel();
   if(DevFooter(p,0).Contains(q)){developerSeasonPage=false;return;}
   if(DevFooter(p,1).Contains(q)){developerSeasonPage=false;pausePage=4;return;}
   if(DevFooter(p,2).Contains(q)){developerSeasonPage=false;ResumePause();return;}
   for(int i=0;i<4;i++)if(DevSeasonCell(p,i).Contains(q)){DevSetSeason(i);return;}
   if(DevSeasonNatural(p).Contains(q)){DevSetSeason(-1);return;}
   if(DevSeasonTransition(p).Contains(q)){developerGradualSeason=!developerGradualSeason;developerNotice=developerGradualSeason?"Transição ao voltar ao jogo.":"Mudança imediata ativada.";return;}
  }
  void DevSetSeason(int index){
   if(!DeveloperWorld)return;
   developerSeason=index;
   snowCacheDay=-1;
   if(developerGradualSeason){developerNotice="Transição preparada: "+SeasonNames[SeasonIndex(day)];return;}
   if(seasonalSnow!=null)seasonalSnow.Clear();
   if(seasonalLeaves!=null)seasonalLeaves.Clear();
   if(seasonalPetals!=null)seasonalPetals.Clear();
   if(rainParticles!=null)rainParticles.Clear();
   lastWeatherDay=-1;UpdateWeather(0);
   developerNotice=(index<0?"Calendário natural: ":"Estação ativada: ")+SeasonNames[SeasonIndex(day)];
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
  void RebuildDevEvent(bool reset=true){
   foreach(var t in eventObjects)if(t!=null){t.gameObject.SetActive(false);Destroy(t.gameObject);}
   Array.Clear(eventObjects,0,eventObjects.Length);eventRenderedDay=-1;if(reset)eventDay=-1;meteorLife=0;
   UpdateEvents(0);
  }
  void GrantDevResources(){
   for(int i=1;i<toolDurability.Length;i++)RestoreToolDurability(i);
   for(int i=0;i<rootTools.Length;i++)rootTools[i]=true;
   for(int i=0;i<wildTools.Length;i++)wildTools[i]=true;
   SyncBag();int ok=0;
   foreach(int id in new[]{0,1,2,37,11,3,4,5,6,32,33,38,39,49,50})if(AddItem(id,id==11||id==38||id==39?1:20))ok++;
   leaves=(int)Math.Min(int.MaxValue,(long)leaves+1000);fishingBait=Mathf.Min(999,fishingBait+20);
   developerNotice="Ferramentas liberadas, +1000 folhas, "+ok+" tipos de itens (limite da mochila).";
  }
  void TeleportDevEvent(){
   UpdateEvents(0);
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
   }else{developerNotice=MeteorEventToday?"Aguarde a queda de um meteoro após voltar ao jogo.":"Nenhum objeto de evento visível. Confira o horário.";return;}
   CancelFishing();target.y=Ground(target.x,target.z)+.025f;player.position=target;focus=target+Vector3.up*.75f;CameraPose(true);
   if(MigrationActive)SeedSwimmingFish();
   developerNotice=best>=0?"Teleportado para perto do evento.":"Teleportado à margem para testar pesca.";
  }
 }
}
