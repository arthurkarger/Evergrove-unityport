using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int SeasonDays=28;
  static readonly string[] SeasonNames={"Primavera","Verão","Outono","Inverno"};
  int SeasonIndex(int d)=>WebDemo?0:DeveloperWorld&&developerSeason>=0?developerSeason:((Mathf.Max(1,d)-1)/SeasonDays)%4;
  string SeasonWeatherName(int d,WeatherKind kind){
   if(SeasonIndex(d)==3){
    if(kind==WeatherKind.Rain)return "Neve";
    if(kind==WeatherKind.Storm)return "Nevasca";
   }
   return kind==WeatherKind.Clear?"Ensolarado":kind==WeatherKind.Rain?"Chuva":kind==WeatherKind.Wind?"Ventania":"Tempestade";
  }
  const float SeasonTransitionDays=4f;
  Vector4 seasonBlend;
  float seasonSnow,seasonTemperature,seasonSurfaceApplied=-1;
  int snowCacheDay=-1,snowCacheOverride=-2;
  float snowAtDawn,snowAtDusk;
  bool seasonReady;
  ParticleSystem seasonalSnow,seasonalLeaves,seasonalPetals;
  readonly Dictionary<Material,Vector4> seasonSurfaces=new Dictionary<Material,Vector4>();
  void ResetSeasons(){
   Shader.SetGlobalVector("_EvergroveSeason",Vector4.zero);
   Shader.SetGlobalVector("_EvergroveSeasonClimate",Vector4.zero);
   Shader.SetGlobalTexture("_SeasonGround",Texture2D.grayTexture);
  }
  void RegisterSeasonSurface(Material m,float amount){
   Color c=m.GetColor("_BaseColor");
   seasonSurfaces[m]=new Vector4(c.r,c.g,c.b,amount);
   ApplySeasonSurface(m,seasonSurfaces[m]);
  }
  void ApplySeasonSurface(Material m,Vector4 original){
   m.SetColor("_BaseColor",Color.Lerp(new Color(original.x,original.y,original.z,1),C("d8e5ec"),seasonSnow*original.w));
  }
  void InitSeasons(){
   if(seasonReady)return;
   seasonReady=true;
   var detail=Resources.Load<Texture2D>("SeasonArt/ground_detail");
   Shader.SetGlobalTexture("_SeasonGround",detail!=null?detail:Texture2D.grayTexture);
   seasonalSnow=SeasonParticles("snowflake","Season snow",C("e7f3ff"),true);
   seasonalLeaves=SeasonParticles("autumn_leaf","Autumn drifting leaves",C("d78a37"),false);
   seasonalPetals=SeasonParticles("spring_petal","Spring petals",C("ffc6d8"),false);
  }
  ParticleSystem SeasonParticles(string asset,string label,Color tint,bool snow){
   var prefab=Resources.Load<GameObject>("SeasonArt/"+asset);
   if(prefab==null)return null;
   var mf=prefab.GetComponentInChildren<MeshFilter>();
   if(mf==null||mf.sharedMesh==null)return null;
   var go=new GameObject(label);go.transform.SetParent(transform,false);
   go.transform.rotation=Quaternion.Euler(90,0,0);
   var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
   main.maxParticles=snow?320:70;
   main.startLifetime=new ParticleSystem.MinMaxCurve(4,7);
   main.startSpeed=new ParticleSystem.MinMaxCurve(snow?.65f:.35f,snow?1.3f:.8f);
   main.startSize=new ParticleSystem.MinMaxCurve(snow?.045f:.08f,snow?.13f:.19f);
   main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
   var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(22,20,.25f);
   var emission=ps.emission;emission.rateOverTime=0;
   var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
   velocity.x=new ParticleSystem.MinMaxCurve(.35f);velocity.y=new ParticleSystem.MinMaxCurve(-.20f);velocity.z=new ParticleSystem.MinMaxCurve(.12f);
   var rotation=ps.rotationOverLifetime;rotation.enabled=true;rotation.z=new ParticleSystem.MinMaxCurve(-1.8f,1.8f);
   var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Mesh;
   renderer.mesh=mf.sharedMesh;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
   var mat=Copy("LandscapeLit");mat.SetColor("_BaseColor",tint);mat.SetFloat("_Smoothness",.12f);
   renderer.sharedMaterial=mat;
   ps.Play();return ps;
  }
  void SeasonEmission(ParticleSystem ps,float rate,Vector3 focus){
   if(!ActiveWeatherEmitter(ps,rate))return;ps.transform.position=focus;
   var v=ps.velocityOverLifetime;v.x=new ParticleSystem.MinMaxCurve(.2f+weatherWind*1.5f);
  }
  // Continuous calendar: four days on either side of the boundary.
  Vector4 CalendarSeasons(float date){
   if(WebDemo)return new Vector4(1,0,0,0);
   if(DeveloperWorld&&developerSeason>=0){Vector4 forced=Vector4.zero;forced[developerSeason]=1;return forced;}
   date=Mathf.Max(0,date);
   int index=Mathf.FloorToInt(date/SeasonDays)%4;
   float local=date%SeasonDays;
   Vector4 result=Vector4.zero;result[index]=1;
   // No imaginary previous winter on a new world's first morning.
   if(local<SeasonTransitionDays&&date>=SeasonDays){
    float blend=.5f+.5f*Mathf.SmoothStep(0,1,local/SeasonTransitionDays);
    result[index]=blend;result[(index+3)%4]=1-blend;
   }else if(local>SeasonDays-SeasonTransitionDays){
    float blend=.5f*Mathf.SmoothStep(0,1,(local-(SeasonDays-SeasonTransitionDays))/SeasonTransitionDays);
    result[index]=1-blend;result[(index+1)%4]=blend;
   }
   return result;
  }
  float SeasonalTemperature(Vector4 seasons)=>Vector4.Dot(seasons,new Vector4(.54f,.91f,.39f,.06f));
  float SnowAfterDay(float previous,int d){
   Vector4 seasons=CalendarSeasons(d-.5f);
   float temperature=SeasonalTemperature(seasons);
   var kind=WeatherForDay(d);
   float precipitation=kind==WeatherKind.Storm?1:kind==WeatherKind.Rain?.65f:0;
   float cold=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.14f,.39f,temperature));
   float gain=cold*(.10f+precipitation*.42f);
   float melt=Mathf.Lerp(.02f,.46f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,.65f,temperature)));
   return Mathf.Clamp01(previous+gain*(1-previous)-melt*previous);
  }
  void RefreshSnowForecast(){
   snowCacheDay=day;snowCacheOverride=DeveloperWorld?developerSeason:-1;
   float snow=0;
   // Reconstruct cover from the saved calendar/seed, so reloads don't erase snow.
   for(int d=Mathf.Max(1,day-28);d<day;d++)snow=SnowAfterDay(snow,d);
   snowAtDawn=snow;snowAtDusk=SnowAfterDay(snow,day);
  }
  void UpdateSeasons(float dt){
   if(!seasonReady)InitSeasons();
   float fraction=Mathf.Clamp01(dayClock/DaySeconds);
   float date=Mathf.Max(0,day-1)+fraction;
   Vector4 target=CalendarSeasons(date);
   seasonBlend=dt<=0?target:Vector4.MoveTowards(seasonBlend,target,dt*.24f);
   seasonTemperature=SeasonalTemperature(seasonBlend);
   int forced=DeveloperWorld?developerSeason:-1;
   if(snowCacheDay!=day||snowCacheOverride!=forced||dt<=0)RefreshSnowForecast();
   float cover=forced>=0?(forced==3?.90f:0):Mathf.Lerp(snowAtDawn,snowAtDusk,Mathf.SmoothStep(0,1,fraction));
   seasonSnow=dt<=0?cover:Mathf.MoveTowards(seasonSnow,cover,dt*.09f);
   Shader.SetGlobalVector("_EvergroveSeason",seasonBlend);
   Shader.SetGlobalVector("_EvergroveSeasonClimate",new Vector4(seasonSnow,seasonTemperature,weatherWetness,weatherCloud));
   if(Mathf.Abs(seasonSurfaceApplied-seasonSnow)>.008f||dt<=0){
    seasonSurfaceApplied=seasonSnow;
    foreach(var pair in seasonSurfaces)if(pair.Key!=null)ApplySeasonSurface(pair.Key,pair.Value);
   }
   if(player==null)return;
   Vector3 focus=(buildOpen?buildFocus:player.position)+Vector3.up*5.5f;
   SeasonEmission(seasonalSnow,weatherSnow*55,focus);
   SeasonEmission(seasonalLeaves,seasonBlend.z*Mathf.Lerp(1.5f,13f,weatherWind),focus);
   SeasonEmission(seasonalPetals,seasonBlend.x*Mathf.Lerp(1f,6f,weatherWind)*(1-weatherRain*.8f),focus);
  }
 }
}
