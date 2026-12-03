using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  enum WeatherKind { Clear, Rain, Wind, Storm }
  readonly string[] weatherNames={"Ensolarado","Chuva","Ventania","Tempestade"};
  int weatherSeed=0;
  WeatherKind weatherKind;
  float weatherRain,weatherWind=.22f,weatherDaylight=1,weatherFlash,thunderClock=12,thunderDelay=-1;
  int lastWeatherDay=-1;
  float weatherCloud,weatherWetness,weatherSnow,weatherStorm;
  WeatherKind previousWeatherKind;
  ParticleSystem rainParticles,leafParticles;
  AudioSource rainAudio,thunderAudio;
  AudioClip thunderClip;
  bool Rainy=>weatherKind==WeatherKind.Rain||weatherKind==WeatherKind.Storm;
  bool Windy=>weatherKind==WeatherKind.Wind;
  bool Stormy=>weatherKind==WeatherKind.Storm;
  int BugLimit=>Stormy?1:Rainy?2:Windy?5:4;
  float BugInterval=>Stormy?15f:Rainy?12f:Windy?5.5f:8f;
  WeatherKind WeatherForDay(int d){
   if(WebDemo)return d>1&&d%3==0?WeatherKind.Rain:WeatherKind.Clear;
   if(DeveloperWorld&&developerWeather.TryGetValue(d,out var forced))return forced;
   if(d<=1)return WeatherKind.Clear;
   // Stable forecast: world seed + day, so reloading cannot reroll weather.
   uint h=unchecked((uint)weatherSeed+(uint)d*747796405u);
   h=unchecked((h^(h>>16))*2246822519u);h=unchecked((h^(h>>13))*3266489917u);h^=h>>16;
   int n=(int)(h%100u);return n<49?WeatherKind.Clear:n<74?WeatherKind.Rain:n<91?WeatherKind.Wind:WeatherKind.Storm;
  }
  void InitWeather(){
   if(weatherSeed==0)weatherSeed=UnityEngine.Random.Range(1,2000000000);
   weatherKind=WeatherForDay(day);previousWeatherKind=WeatherForDay(Mathf.Max(1,day-1));lastWeatherDay=day;
   weatherRain=Rainy?(Stormy?1f:.62f):0f;weatherWind=Stormy?1f:Windy?.85f:Rainy?.32f:.18f;
   rainParticles=WeatherParticles("Local rain",false);
   leafParticles=WeatherParticles("Windborne leaves",true);
   rainAudio=SoundSource("Rain ambience",true,0);rainAudio.clip=MakeRainLoop();rainAudio.Play();
   thunderAudio=SoundSource("Distant thunder",false,.65f);thunderClip=MakeThunder();
   InitSeasons();
   UpdateWeather(0);
  }
  ParticleSystem WeatherParticles(string name,bool leaves){
   var obj=new GameObject(name);obj.transform.SetParent(transform,false);
   obj.transform.position=player.position+Vector3.up*6;
   obj.transform.rotation=Quaternion.Euler(leaves?65:90,leaves?65:0,0);
   var ps=obj.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
   main.maxParticles=leaves?32:560;main.startLifetime=new ParticleSystem.MinMaxCurve(leaves?2.2f:.72f,leaves?3.5f:1.12f);
   main.startSpeed=new ParticleSystem.MinMaxCurve(leaves?1.7f:11f,leaves?3.2f:16f);
   main.startSize=new ParticleSystem.MinMaxCurve(leaves?.13f:.020f,leaves?.23f:.040f);
   main.startRotation=leaves?new ParticleSystem.MinMaxCurve(0f,6.28f):new ParticleSystem.MinMaxCurve(0f);
   var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=leaves?new Vector3(19,16,.25f):new Vector3(29,28,1.2f);
   var emission=ps.emission;emission.rateOverTime=0;
   var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
   velocity.x=new ParticleSystem.MinMaxCurve(leaves?1.8f:.45f);velocity.y=new ParticleSystem.MinMaxCurve(0f);velocity.z=new ParticleSystem.MinMaxCurve(leaves?.7f:.15f);
   var rend=ps.GetComponent<ParticleSystemRenderer>();rend.shadowCastingMode=ShadowCastingMode.Off;rend.receiveShadows=false;
   if(leaves){
    var mesh=Quad("Wind leaf",new[]{new Vector3(-.55f,0,0),new Vector3(-.12f,.25f,0),new Vector3(.55f,0,0),new Vector3(.12f,-.25f,0)},new[]{0,1,2,0,2,3});
    mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
    rend.renderMode=ParticleSystemRenderMode.Mesh;rend.mesh=mesh;rend.sharedMaterial=AvatarMaterial("9aaf58");
    var rotation=ps.rotationOverLifetime;rotation.enabled=true;rotation.z=new ParticleSystem.MinMaxCurve(-2.5f,2.5f);
   }else{
    // Fine translucent streaks in world space; no screen-space rain overlay.
    var material=Copy("LandscapeRain");
    rend.sharedMaterial=material;rend.renderMode=ParticleSystemRenderMode.Stretch;rend.lengthScale=4.8f;rend.velocityScale=.035f;
    rend.minParticleSize=0;rend.maxParticleSize=.12f;
    rend.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>{
     ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
    main.startColor=new ParticleSystem.MinMaxGradient(new Color(.80f,.88f,.96f,.32f),new Color(.90f,.95f,1f,.68f));
    var fade=ps.colorOverLifetime;fade.enabled=true;
    var gradient=new Gradient();
    gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
     new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(.85f,.78f),new GradientAlphaKey(0,1)});
    fade.color=new ParticleSystem.MinMaxGradient(gradient);
   }
   ps.Play();return ps;
  }
  AudioClip MakeRainLoop(){
   int n=AudioRate*5;var samples=new float[n];var rng=new System.Random(410);float low=0,mid=0;
   for(int i=0;i<n;i++){float w=(float)rng.NextDouble()*2-1;low+=(w-low)*.035f;mid+=(w-mid)*.31f;samples[i]=(w-mid)*.10f+(mid-low)*.28f+low*.18f;}
   int fade=AudioRate/12;for(int i=0;i<fade;i++){float a=i/(float)fade;samples[i]*=a;samples[n-1-i]*=a;}
   return Clip("Original rain ambience",samples);
  }
  AudioClip MakeThunder(){
   int n=AudioRate*3;var samples=new float[n];var rng=new System.Random(419);float lo=0,mid=0;
   for(int i=0;i<n;i++){float t=i/(float)AudioRate,w=(float)rng.NextDouble()*2-1;lo+=(w-lo)*.008f;mid+=(w-mid)*.035f;float env=Mathf.Min(1,t/.06f)*Mathf.Exp(-t*1.25f);samples[i]=(lo*1.7f+mid*.85f+Mathf.Sin(t*155f)*.13f)*env;}
   return Clip("Original distant thunder",samples);
  }
  // x: precipitation, y: wind, z: cloud, w: thunder potential
  static Vector4 WeatherProfile(WeatherKind k){
   switch(k){
    case WeatherKind.Rain:return new Vector4(.64f,.34f,.78f,0);
    case WeatherKind.Wind:return new Vector4(0,.85f,.36f,0);
    case WeatherKind.Storm:return new Vector4(1,1,1,1);
    default:return new Vector4(0,.18f,.06f,0);
   }
  }
  // Empty emitters need no simulation or transform updates; never clear live particles.
  bool ActiveWeatherEmitter(ParticleSystem ps,float rate){
   if(ps==null)return false;
   if(rate<=0){if(ps.isEmitting)ps.Stop(false,ParticleSystemStopBehavior.StopEmitting);return ps.particleCount>0;}
   var emission=ps.emission;emission.rateOverTime=rate;
   if(!ps.isEmitting)ps.Play(false);return true;
  }
  void UpdateWeather(float dt){
   if(lastWeatherDay!=day){lastWeatherDay=day;weatherKind=WeatherForDay(day);previousWeatherKind=WeatherForDay(Mathf.Max(1,day-1));thunderClock=UnityEngine.Random.Range(10f,22f);}
   float fraction=Mathf.Clamp01(dayClock/DaySeconds);
   bool force=DeveloperWorld&&developerWeather.ContainsKey(day);
   // Cloud front arrives first, then wind, then precipitation; the first six in-game hours blend yesterday with today.
   float front=force?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.18f,fraction));
   float windFront=force?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.015f,.22f,fraction));
   float rainFront=force?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(.035f,.25f,fraction));
   Vector4 from=WeatherProfile(previousWeatherKind),to=WeatherProfile(weatherKind);
   // The temperature follows the same continuous seasonal calendar used by terrain.
   float temperature=SeasonalTemperature(CalendarSeasons(Mathf.Max(0,day-1)+fraction));
   float snowFraction=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,.36f,temperature));
   float precipitation=Mathf.Lerp(from.x,to.x,rainFront);
   float blend=dt==0?1f:1-Mathf.Exp(-dt*.32f);
   weatherRain=Mathf.Lerp(weatherRain,precipitation*(1-snowFraction),blend);
   weatherSnow=Mathf.Lerp(weatherSnow,precipitation*snowFraction,blend);
   weatherWind=Mathf.Lerp(weatherWind,Mathf.Lerp(from.y,to.y,windFront),blend);
   weatherCloud=Mathf.Lerp(weatherCloud,Mathf.Lerp(from.z,to.z,front),blend);
   weatherStorm=Mathf.Lerp(weatherStorm,Mathf.Lerp(from.w,to.w,rainFront)*(1-snowFraction),blend);
   // Damp soil persists after rain and during thaw rather than drying in one frame.
   float moisture=Mathf.Clamp01(weatherRain+weatherSnow*.13f);
   if(dt<=0)weatherWetness=moisture;
   else weatherWetness=Mathf.MoveTowards(weatherWetness,moisture,dt*(moisture>weatherWetness?.055f:.012f));
   UpdateSeasons(dt);
   // 14-minute day, starting at 06:00; dawn and dusk tint the light independently.
   float progress=Mathf.Clamp01(dayClock/DaySeconds);
   float hour=6+progress*24;
   float h=hour%24;
   float sunlight=Smooth(5.5f,8f,h)*(1-Smooth(17f,19.5f,h));
   float dawn=Mathf.Clamp01(1-Mathf.Abs(h-6.3f)/2.1f);
   float dusk=Mathf.Clamp01(1-Mathf.Abs(h-18.2f)/2.5f);
   float twilight=Mathf.Max(dawn,dusk);
   weatherDaylight=Mathf.Lerp(weatherDaylight,Mathf.Lerp(.10f,1f,sunlight),dt==0?1:blend);
   weatherFlash=Mathf.MoveTowards(weatherFlash,0,dt*3.8f);
   if(weatherStorm>.55f){thunderClock-=dt;if(thunderClock<=0){weatherFlash=.38f;thunderClock=UnityEngine.Random.Range(12f,27f);thunderDelay=UnityEngine.Random.Range(.45f,1.15f);}}
   if(thunderDelay>=0){thunderDelay-=dt;if(thunderDelay<0&&!soundMuted&&thunderAudio!=null)thunderAudio.PlayOneShot(thunderClip);}
   if(weatherStorm<.20f)thunderDelay=-1;
   float light=weatherDaylight*(1-weatherCloud*.40f);
   float night=1-Smooth(.10f,.80f,weatherDaylight);
   Quaternion moonRotation=Quaternion.Euler(28,180,0);
   Vector3 moonDirection=-(moonRotation*Vector3.forward);
   var sun=RenderSettings.sun;
   if(sun!=null){
    sun.intensity=Mathf.Lerp(.12f+.30f*(1-weatherCloud*.8f),1.18f*(1-weatherCloud*.38f),sunlight)+weatherFlash*.7f;
    Color warm=Color.Lerp(C("91b5ff"),C("fff2de"),weatherDaylight);
    warm=Color.Lerp(warm,Color.Lerp(C("ffb6b1"),C("ff945c"),dusk),twilight*.88f);
    warm=Color.Lerp(warm,C("dbe9ff"),seasonBlend.w*.38f*weatherDaylight);
    warm=Color.Lerp(warm,C("ffe0b2"),seasonBlend.z*.20f*weatherDaylight);
    sun.color=Color.Lerp(warm,C("a7b8d4"),weatherCloud*.65f);
    sun.shadowStrength=Mathf.Lerp(.50f,.78f,sunlight)*(1-weatherCloud*.4f);
    sun.transform.rotation=Quaternion.Slerp(Quaternion.Euler(Mathf.Lerp(20,63,Mathf.Sin(progress*Mathf.PI)),-64+progress*115,0),moonRotation,night);
   }
   RenderSettings.ambientSkyColor=Color.Lerp(Color.Lerp(C("354e83"),C("c7dff3"),light),C("e9a5ac"),twilight*.62f*(1-weatherCloud));
   RenderSettings.ambientEquatorColor=Color.Lerp(Color.Lerp(C("263e66"),C("c4c3a7"),light),C("b77870"),twilight*.4f*(1-weatherCloud));
   RenderSettings.ambientGroundColor=Color.Lerp(C("151d38"),C("7a795d"),light);
   Color clearSky=Color.Lerp(C("121a40"),C("b0d3dc"),weatherDaylight);
   clearSky=Color.Lerp(clearSky,Color.Lerp(C("f2a8b6"),C("ee9a69"),dusk),twilight*.9f);
   clearSky=Color.Lerp(clearSky,C("d3e2ec"),seasonBlend.w*.18f*weatherDaylight);
   cam.backgroundColor=Color.Lerp(clearSky,Color.Lerp(C("253249"),C("8396aa"),weatherDaylight),weatherCloud*.8f);
   if(ProceduralIsland&&player!=null)ApplyIslandAtmosphere(weatherDaylight);
   RenderSettings.fog=!HomeInside;RenderSettings.fogMode=FogMode.ExponentialSquared;
   RenderSettings.fogColor=cam.backgroundColor;RenderSettings.fogDensity=Mathf.Lerp(.008f,.017f,weatherCloud)+twilight*.002f;
   Shader.SetGlobalVector("_EvergroveWeather",new Vector4(weatherRain,weatherWind,weatherDaylight,weatherFlash));
   Shader.SetGlobalFloat("_EvergroveNight",night);
   Shader.SetGlobalVector("_EvergroveMoon",new Vector4(moonDirection.x,moonDirection.y,moonDirection.z,night*(1-weatherCloud*.87f)));
   if(ActiveWeatherEmitter(rainParticles,weatherRain*410f)){
    Vector3 rainFocus=cinematicActive?cam.transform.position:buildOpen?buildFocus:player.position;
    rainParticles.transform.position=rainFocus+Vector3.up*9.5f;
    // Constant downward velocity, with a coherent wind-driven slant.
    rainParticles.transform.rotation=Quaternion.Euler(90,0,0);
    var drift=rainParticles.velocityOverLifetime;
    drift.x=new ParticleSystem.MinMaxCurve(.30f+weatherWind*3.2f);
    drift.z=new ParticleSystem.MinMaxCurve(.12f+weatherWind*.9f);
   }
   if(ActiveWeatherEmitter(leafParticles,Mathf.Max(0,weatherWind-.35f)*12f*(1-weatherRain*.65f)*(1-seasonBlend.z)*(1-seasonBlend.w)))leafParticles.transform.position=(cinematicActive?cam.transform.position:player.position)+Vector3.up*2.8f;
   if(rainAudio!=null){rainAudio.mute=soundMuted;rainAudio.volume=weatherRain*.55f;}
   if(thunderAudio!=null)thunderAudio.mute=soundMuted;
  }
  void StopWeather(){
   RenderSettings.fog=false;
   ResetSeasons();
   if(rainAudio!=null)rainAudio.Stop();if(thunderAudio!=null)thunderAudio.Stop();
   Shader.SetGlobalVector("_EvergroveWeather",new Vector4(0,.18f,1,0));Shader.SetGlobalFloat("_EvergroveNight",0);Shader.SetGlobalVector("_EvergroveMoon",Vector4.zero);
  }
  void WeatherHUD(){
   if(ItemCount(WeatherRadioId)<=0||inventoryOpen||craftOpen||journalOpen||fishingState==2)return;
   var safe=Screen.safeArea;float k=UiScale,top=(Screen.height-safe.yMax)/k;
   float center=safe.center.x/k;
   int hour=(6+Mathf.FloorToInt(dayClock/DaySeconds*24))%24;
   int minute=Mathf.FloorToInt(dayClock/DaySeconds*1440)%60;
   var r=new Rect(center-190,top+97,380,41);
   UiBox(r,new Color(.13f,.23f,.19f,.84f),10);
   GatherIcon("weather_radio",new Vector2(r.x+22,r.center.y),32);
   UiLabel(new Rect(r.x+39,r.y+1,r.width-43,20),Localize(SeasonNames[SeasonIndex(day)])+" • "+Localize(SeasonWeatherName(day,weatherKind))+" • "+hour.ToString("00")+":"+minute.ToString("00"),uiSmall);
   int tomorrow=day==int.MaxValue?day:day+1;
   UiLabel(new Rect(r.x+39,r.y+20,r.width-43,20),Localize("Amanhã:")+" "+Localize(SeasonWeatherName(tomorrow,WeatherForDay(tomorrow))),uiSmall);
  }
 }
}
