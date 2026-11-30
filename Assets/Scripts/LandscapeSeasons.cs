using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int SeasonDays=28;
  static readonly string[] SeasonNames={"Primavera","Verão","Outono","Inverno"};
  int SeasonIndex(int d)=>DeveloperWorld&&developerSeason>=0?developerSeason:((Mathf.Max(1,d)-1)/SeasonDays)%4;
  string SeasonWeatherName(int d,WeatherKind kind){
   if(SeasonIndex(d)==3){
    if(kind==WeatherKind.Rain)return "Neve";
    if(kind==WeatherKind.Storm)return "Nevasca";
   }
   return kind==WeatherKind.Clear?"Ensolarado":kind==WeatherKind.Rain?"Chuva":kind==WeatherKind.Wind?"Ventania":"Tempestade";
  }
  Vector4 seasonBlend;
  bool seasonReady;
  ParticleSystem seasonalSnow,seasonalLeaves,seasonalPetals;
  readonly Dictionary<Material,Vector4> seasonSurfaces=new Dictionary<Material,Vector4>();
  void ResetSeasons(){
   Shader.SetGlobalVector("_EvergroveSeason",Vector4.zero);
   Shader.SetGlobalTexture("_SeasonGround",Texture2D.grayTexture);
  }
  void RegisterSeasonSurface(Material m,float amount){
   Color c=m.GetColor("_BaseColor");
   seasonSurfaces[m]=new Vector4(c.r,c.g,c.b,amount);
   ApplySeasonSurface(m,seasonSurfaces[m]);
  }
  void ApplySeasonSurface(Material m,Vector4 original){
   m.SetColor("_BaseColor",Color.Lerp(new Color(original.x,original.y,original.z,1),C("d8e5ec"),seasonBlend.w*original.w));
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
   if(ps==null)return;ps.transform.position=focus;
   var e=ps.emission;e.rateOverTime=rate;
   var v=ps.velocityOverLifetime;v.x=new ParticleSystem.MinMaxCurve(.2f+weatherWind*1.5f);
  }
  void UpdateSeasons(float dt){
   if(!seasonReady)InitSeasons();
   int s=SeasonIndex(day);Vector4 target=Vector4.zero;target[s]=1;
   Vector4 before=seasonBlend;
   seasonBlend=dt<=0?target:Vector4.MoveTowards(seasonBlend,target,dt*.25f);
   Shader.SetGlobalVector("_EvergroveSeason",seasonBlend);
   if(Mathf.Abs(before.w-seasonBlend.w)>.0001f)
    foreach(var pair in seasonSurfaces)if(pair.Key!=null)ApplySeasonSurface(pair.Key,pair.Value);
   if(player==null)return;
   Vector3 focus=(buildOpen?buildFocus:player.position)+Vector3.up*5.5f;
   SeasonEmission(seasonalSnow,s==3?(Stormy?62:Rainy?38:Windy?14:5):0,focus);
   SeasonEmission(seasonalLeaves,s==2?(Windy?13:5):0,focus);
   SeasonEmission(seasonalPetals,s==0?(Windy?7:2):0,focus);
  }
 }
}
