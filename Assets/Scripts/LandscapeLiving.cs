using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  Transform headRig,eyeLeft,eyeRight,eyeGlintLeft,eyeGlintRight;
  float motionBlend,runBlend,idleClock,blinkClock=3.6f,stepDistance;
  bool stepSide,soundMuted;
  readonly System.Random lifeRandom=new System.Random(8137);
  AudioSource windSource,waterSource,stepSource,birdSource,fallsSource;
  AudioClip[,] footsteps=new AudioClip[3,3];
  AudioClip[] birds=new AudioClip[3];
  float birdTimer=3.8f;
  const int AudioRate=22050;
  const int DustCount=20,ButterflyCount=7;
  sealed class Dust {public Transform t;public MeshRenderer r;public Vector3 velocity;public float life,total,size;public Color tint;public bool drift;public MaterialPropertyBlock block;}
  sealed class Butterfly {public Transform root,left,right;public Vector2 home;public float phase,speed;}
  readonly Dust[] dust=new Dust[DustCount];
  readonly Butterfly[] butterflies=new Butterfly[ButterflyCount];
  int dustCursor;
  Mesh moteMesh,wingMesh;

  float Rand()=> (float)lifeRandom.NextDouble();
  Vector2 SoundCenter(){Rect safe=Screen.safeArea;return new Vector2(safe.xMax-55*UiScale,safe.yMax-52*UiScale);}
  void ToggleSound(){
   soundMuted=!soundMuted;
   foreach(var source in new[]{windSource,waterSource,stepSource,birdSource,fallsSource})if(source!=null)source.mute=soundMuted;
  }
  void InitLivingWorld(){
   InitLivingAudio();
   InitMotes();
   // Capturable wildlife now supplies all insects; avoid decorative duplicates.
  }
  void AnimateLivingPlayer(float moved,float dt){
   float speed=moved/Mathf.Max(.0001f,dt);
   float wanted=Mathf.Clamp01(speed/WalkSpeed);
   motionBlend=Mathf.Lerp(motionBlend,wanted,1-Mathf.Exp(-dt*13));
   runBlend=Mathf.Lerp(runBlend,running&&speed>WalkSpeed*.9f?1:0,1-Mathf.Exp(-dt*9));
   idleClock+=dt;
   gait=Mathf.Repeat(gait+moved*Mathf.Lerp(5.5f,4.8f,runBlend),Mathf.PI*2);
   float cycle=Mathf.Sin(gait),lift=Mathf.Cos(gait);
   float amplitude=Mathf.Lerp(27,46,runBlend)*motionBlend;
   float strideWave=cycle+.08f*Mathf.Sin(gait*3);
   float leftSwing=strideWave*amplitude,rightSwing=-leftSwing;
   float jointBlend=1-Mathf.Exp(-dt*22);
   leftLeg.localRotation=Quaternion.Slerp(leftLeg.localRotation,Quaternion.Euler(leftSwing+Mathf.Max(0,lift)*Mathf.Lerp(8,16,runBlend)*motionBlend,0,-2*motionBlend),jointBlend);
   rightLeg.localRotation=Quaternion.Slerp(rightLeg.localRotation,Quaternion.Euler(rightSwing+Mathf.Max(0,-lift)*Mathf.Lerp(8,16,runBlend)*motionBlend,0,2*motionBlend),jointBlend);
   float armSwing=amplitude*Mathf.Lerp(.72f,.92f,runBlend);
   float holding=(int)gatherTool==0?0:1;
   float leftPitch=-cycle*armSwing-9*runBlend*motionBlend;
   float rightPitch=Mathf.Lerp(cycle*armSwing-9*runBlend*motionBlend,-17+cycle*armSwing*.25f,holding);
   leftArm.localRotation=Quaternion.Slerp(leftArm.localRotation,Quaternion.Euler(leftPitch,0,Mathf.Lerp(6,12,runBlend)),jointBlend);
   if(swingClock<=0&&fishingState==0)rightArm.localRotation=Quaternion.Slerp(rightArm.localRotation,Quaternion.Euler(rightPitch,0,-Mathf.Lerp(6,12,runBlend)),jointBlend);
   float breathe=Mathf.Sin(idleClock*2.5f)*.009f*(1-motionBlend);
   float bob=(1-Mathf.Cos(gait*2))*.5f*Mathf.Lerp(.038f,.075f,runBlend)*motionBlend;
   avatar.localPosition=Vector3.Lerp(avatar.localPosition,new Vector3(cycle*.017f*motionBlend,bob+breathe,0),jointBlend);
   if(swingClock<=0&&fishingState==0)avatar.localRotation=Quaternion.Slerp(avatar.localRotation,Quaternion.Euler(9*runBlend*motionBlend,cycle*3.2f*motionBlend,-cycle*2.4f*motionBlend),jointBlend);
   headRig.localRotation=Quaternion.Slerp(headRig.localRotation,Quaternion.Euler(-5*runBlend*motionBlend+Mathf.Sin(idleClock*1.7f)*1.8f*(1-motionBlend),-cycle*3.4f*motionBlend,cycle*1.5f*motionBlend),jointBlend);
   blinkClock-=dt;
   if(blinkClock<-.16f)blinkClock=2.5f+Rand()*3.7f;
   float open=blinkClock>0?1:Mathf.Max(.07f,1-Mathf.Sin(Mathf.Clamp01(-blinkClock/.16f)*Mathf.PI));
   eyeLeft.localScale=new Vector3(1,open,1);eyeRight.localScale=new Vector3(1,open,1);
   eyeGlintLeft.gameObject.SetActive(open>.45f);eyeGlintRight.gameObject.SetActive(open>.45f);
   if(moved>.0001f){
    stepDistance+=moved;float stride=Mathf.Lerp(.57f,.69f,runBlend);
    if(stepDistance>=stride){stepDistance-=stride;stepSide=!stepSide;
     Vector3 p=player.position+player.right*(stepSide?.11f:-.11f)-player.forward*.06f;
     if(!HomeInside){p.y=Ground(p.x,p.z)+.035f;PlayFootstep(p);EmitStep(p,runBlend);DetailStep(p);}}
   }else if(motionBlend<.1f)stepDistance=Mathf.Min(stepDistance,.18f);
  }
  // Anticipation, impact and recovery; each tool has a distinct silhouette.
  void AnimateToolSwing(float u){
   float wind=Mathf.SmoothStep(0,1,Mathf.Clamp01(u/.32f));
   float hit=Mathf.SmoothStep(0,1,Mathf.Clamp01((u-.32f)/.28f));
   float recover=Mathf.SmoothStep(0,1,Mathf.Clamp01((u-.60f)/.40f));
   int tool=(int)gatherTool;
   float prep=tool==4?-48:tool==7?-85:tool==3||tool==10?-73:-112;
   float strike=tool==4?18:tool==7?12:tool==3||tool==10?40:26;
   float pitch=Mathf.Lerp(Mathf.Lerp(-17,prep,wind),strike,hit);
   pitch=Mathf.Lerp(pitch,tool==0?0:-17,recover);
   float envelope=Mathf.Sin(u*Mathf.PI);
   float twist=tool==7?34:tool==4?8:18;
   rightArm.localRotation=Quaternion.Euler(pitch,Mathf.Lerp(-twist,twist,hit)*envelope,-8-14*envelope);
   leftArm.localRotation=Quaternion.Euler(-15*envelope,0,9+10*envelope);
   avatar.localRotation=Quaternion.Euler((hit-wind*.5f)*9*envelope,-twist*.35f*envelope,-3*envelope);
   headRig.localRotation=Quaternion.Euler((tool==3||tool==5||tool==10?15:6)*envelope,twist*.18f*envelope,0);
  }
  AudioSource SoundSource(string name,bool loop,float volume){
   var o=new GameObject(name);o.transform.SetParent(transform,false);var a=o.AddComponent<AudioSource>();
   a.playOnAwake=false;a.loop=loop;a.spatialBlend=0;a.volume=volume;return a;
  }
  AudioClip Clip(string name,float[] samples){
   var clip=AudioClip.Create(name,samples.Length,1,AudioRate,false);clip.SetData(samples,0);owned.Add(clip);return clip;
  }
  AudioClip LoopNoise(string name,bool water){
   const int seconds=7;int n=seconds*AudioRate,cross=AudioRate/4;
   float[] raw=new float[n+cross];float low=0,mid=0;
   var rng=new System.Random(water?93:94);
   for(int i=0;i<raw.Length;i++){
    float t=(float)i/AudioRate,white=(float)rng.NextDouble()*2-1;
    low+=(white-low)*(water?.045f:.012f);mid+=(white-mid)*.13f;
    float swell=.55f+.23f*Mathf.Sin(t*1.7f)+.17f*Mathf.Sin(t*3.13f+.5f);
    raw[i]=water?(low*.74f+(mid-low)*.30f)*swell:(low*.80f+(mid-low)*.11f)*(.70f+.22f*Mathf.Sin(t*.9f));
   }
   var result=new float[n];Array.Copy(raw,result,n);
   for(int i=0;i<cross;i++){float b=(float)i/cross;result[i]=Mathf.Lerp(raw[n+i],raw[i],b);}
   return Clip(name,result);
  }
  AudioClip MakeStep(int surface,int variant){
   int n=(int)(AudioRate*(surface==2?.21f:.16f));var data=new float[n];float lp=0,bp=0;
   var rng=new System.Random(1900+surface*29+variant*7);
   for(int i=0;i<n;i++){
    float t=(float)i/AudioRate,white=(float)rng.NextDouble()*2-1;
    lp+=(white-lp)*(surface==2?.065f:.19f);bp+=(white-bp)*.43f;
    float env=Mathf.Min(1,t/.007f)*Mathf.Exp(-t*(surface==2?21:28))*(1-(float)i/n);
    float thump=Mathf.Sin(t*(surface==1?480:355))*Mathf.Exp(-t*53);
    float texture=surface==0?(bp-lp)*.46f+lp*.18f:surface==1?lp*.45f+white*.10f:lp*.58f+(bp-lp)*.23f;
    data[i]=(texture+thump*.21f)*env;
   }
   return Clip("Step "+surface+" "+variant,data);
  }
  AudioClip MakeBird(int variant){
   float duration=.66f+variant*.11f;int n=(int)(duration*AudioRate);var samples=new float[n];float phase=0;
   for(int i=0;i<n;i++){
    float t=(float)i/AudioRate;float group=Mathf.Repeat(t*(variant==1?4.5f:5.8f),1);
    float envelope=Mathf.Sin(group*Mathf.PI);envelope=envelope*envelope*envelope;
    float freq=1750+variant*430+750*Mathf.Sin(group*Mathf.PI)+160*Mathf.Sin(t*47);
    phase+=freq*(2*Mathf.PI/AudioRate);
    samples[i]=(Mathf.Sin(phase)+.16f*Mathf.Sin(phase*2))*envelope*.16f*Mathf.Sin(Mathf.PI*i/n);
   }
   return Clip("Original synthesized bird "+variant,samples);
  }
  void InitLivingAudio(){
   windSource=SoundSource("Ambient breeze",true,.26f);windSource.clip=LoopNoise("Original breeze",false);windSource.Play();
   waterSource=SoundSource("Shore and river",true,.03f);waterSource.clip=LoopNoise("Original water ambience",true);waterSource.Play();
   if(Highlands){
    var s=Island;fallsSource=SoundSource("Falling stream",true,.54f);
    fallsSource.transform.position=new Vector3(s.lipX+1.15f,WaterY+.55f,s.StreamZ(s.lipX+1.15f));
    fallsSource.clip=waterSource.clip;fallsSource.spatialBlend=1;fallsSource.pitch=1.24f;
    fallsSource.minDistance=5;fallsSource.maxDistance=28;fallsSource.dopplerLevel=0;
    fallsSource.rolloffMode=AudioRolloffMode.Linear;fallsSource.Play();
   }
   stepSource=SoundSource("Footsteps",false,.76f);birdSource=SoundSource("Distant birds",false,.44f);
   for(int s=0;s<3;s++)for(int i=0;i<3;i++)footsteps[s,i]=MakeStep(s,i);
   for(int i=0;i<birds.Length;i++)birds[i]=MakeBird(i);
  }
  void PlayFootstep(Vector3 p){
   if(stepSource==null||soundMuted)return;
   int surface=Bank(p.x,p.z)<2.45f?2:PathDistance(p.x,p.z)<1.08f?1:0;
   stepSource.pitch=.91f+Rand()*.18f+runBlend*.08f;
   stepSource.PlayOneShot(footsteps[surface,lifeRandom.Next(3)],Mathf.Lerp(.65f,1,runBlend));
  }
  void StopLivingAudio(){
   if(fallsSource!=null)fallsSource.Stop();if(windSource!=null)windSource.Stop();if(waterSource!=null)waterSource.Stop();
   if(stepSource!=null)stepSource.Stop();if(birdSource!=null)birdSource.Stop();
  }
  Mesh Quad(string name,Vector3[] v,int[] indices){
   var m=new Mesh{name=name};m.vertices=v;m.triangles=indices;m.RecalculateNormals();m.RecalculateBounds();owned.Add(m);return m;
  }
  void InitMotes(){
   var shader=Resources.Load<Material>("LandscapeMote");
   if(shader==null){Debug.LogWarning("Mote material not available");return;}
   moteMesh=Quad("Soft dust billboard",new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)},new[]{0,1,2,0,2,3});
   moteMesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
   for(int i=0;i<DustCount;i++){
    var t=Pivot("Pooled step mote",landscape,Vector3.zero);
    t.gameObject.AddComponent<MeshFilter>().sharedMesh=moteMesh;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=shader;
    r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.enabled=false;
    dust[i]=new Dust{t=t,r=r,block=new MaterialPropertyBlock()};
   }
  }
  void EmitStep(Vector3 p,float run){
   if(dust[0]==null||weatherRain>.25f)return;
   bool sand=Bank(p.x,p.z)<2.45f,trail=PathDistance(p.x,p.z)<1.08f||PaintedPathAt(new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z)))==1;
   int count=run>.5f?3:1;
   for(int i=0;i<count;i++){
    var d=dust[dustCursor++%DustCount];d.t.position=p+new Vector3((Rand()-.5f)*.20f,.035f,(Rand()-.5f)*.20f);
    d.drift=false;d.velocity=-player.forward*(.25f+Rand()*.24f)+player.right*(Rand()-.5f)*.38f+Vector3.up*(.28f+Rand()*.27f);
    d.total=d.life=.30f+Rand()*.25f;d.size=.085f+Rand()*.055f;d.tint=sand?C("e7ce98"):trail?C("c5a779"):C("97b465");d.r.enabled=true;
   }
  }
  void InitButterflies(){
   // Two shared, low-poly wing meshes; no extra particle or animation packages.
   wingMesh=Quad("Butterfly wing",new[]{Vector3.zero,new Vector3(.16f,.045f,.08f),new Vector3(.24f,.02f,-.04f),new Vector3(.13f,0,-.12f),new Vector3(.025f,0,-.06f)},new[]{0,1,2,0,2,3,0,3,4});
   var wingA=AvatarMaterial("f0cf83");var wingB=AvatarMaterial("e9e4c4");
   wingA.SetFloat("_Cull",0);wingB.SetFloat("_Cull",0);
   for(int i=0;i<ButterflyCount;i++){
    float angle=i*Mathf.PI*2/ButterflyCount;
    var home=new Vector2(-4+Mathf.Cos(angle)*5.8f,-1+Mathf.Sin(angle)*5.8f);
    if(Bank(home.x,home.y)<3)home=new Vector2(-5-i*.5f,-3);
    var root=Pivot("Ambient butterfly",landscape,new Vector3(home.x,Ground(home.x,home.y)+1,home.y));
    Transform MakeWing(string name,bool mirror){
     var pivot=Pivot(name,root,Vector3.zero);
     var t=Pivot("Wing mesh",pivot,Vector3.zero);
     if(mirror)t.localScale=new Vector3(-1,1,1);
     t.gameObject.AddComponent<MeshFilter>().sharedMesh=wingMesh;
     var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=i%3==0?wingB:wingA;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return pivot;
    }
    butterflies[i]=new Butterfly{root=root,left=MakeWing("Left wing",true),right=MakeWing("Right wing",false),home=home,phase=Rand()*6.28f,speed=.45f+Rand()*.25f};
   }
  }
  void UpdateLivingWorld(float dt){
   DetailUpdate(dt);VillageAir(dt);
   if(windSource!=null){
    float proximity=1-Smooth(.7f,11f,Bank(player.position.x,player.position.z));
    waterSource.volume=Mathf.Lerp(waterSource.volume,.025f+.40f*proximity,1-Mathf.Exp(-dt*2));
    windSource.volume=.12f+.36f*weatherWind+.035f*Mathf.Sin(idleClock*.7f);
    birdTimer-=dt;
    if(birdTimer<=0){birdTimer=5.5f+Rand()*9;if(!soundMuted&&!Rainy&&weatherDaylight>.48f){birdSource.panStereo=(Rand()-.5f)*1.3f;birdSource.pitch=.94f+Rand()*.12f;birdSource.PlayOneShot(birds[lifeRandom.Next(birds.Length)]);}}
   }
   foreach(var d in dust){
    if(d==null||d.life<=0)continue;d.life-=dt;
    if(d.life<=0){d.r.enabled=false;continue;}
    d.t.position+=d.velocity*dt;if(!d.drift)d.velocity*=Mathf.Exp(-dt*3);
    d.t.rotation=cam.transform.rotation;
    float remaining=d.life/d.total;d.t.localScale=Vector3.one*d.size*Mathf.Lerp(1.8f,.7f,remaining);
    Color tint=d.tint;tint.a*=remaining*.55f;d.block.SetColor("_MoteColor",tint);d.r.SetPropertyBlock(d.block);
   }
   foreach(var b in butterflies){
    if(b==null)continue;
    bool visible=(b.root.position-player.position).sqrMagnitude<22*22;
    if(b.root.gameObject.activeSelf!=visible)b.root.gameObject.SetActive(visible);
    if(!visible)continue;
    b.phase+=dt*b.speed;
    float x=b.home.x+Mathf.Sin(b.phase)*1.25f,z=b.home.y+Mathf.Sin(b.phase*.78f+1)*1.1f;
    if(Bank(x,z)<2.2f){x=b.home.x;z=b.home.y;}
    Vector3 next=new Vector3(x,Ground(x,z)+.65f+.22f*Mathf.Sin(b.phase*2.7f),z);
    Vector3 heading=next-b.root.position;heading.y=0;
    if(heading.sqrMagnitude>.000001f)b.root.rotation=Quaternion.Slerp(b.root.rotation,Quaternion.LookRotation(heading),1-Mathf.Exp(-dt*6));
    b.root.position=next;
    float flap=20+53*Mathf.Sin(idleClock*29+b.phase*4);
    b.left.localRotation=Quaternion.Euler(0,0,-flap);b.right.localRotation=Quaternion.Euler(0,0,flap);
   }
  }
 }
}
