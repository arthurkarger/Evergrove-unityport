using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int StoneSwordId=CreativeLast+1;
  const float CaveRollDuration=.38f;
  int caveHP=4;
  float caveAttackTime,caveAttackCooldown,caveRollTime,caveRollCooldown,caveHurtTime;
  bool caveAttackQueued,caveRollQueued,caveAttackApplied;
  Vector3 caveRollDir,caveAttackDir;
  Transform caveSword;
  readonly List<CaveEnemy> caveEnemies=new List<CaveEnemy>();
  Texture2D[] caveHealthIcons;
  sealed class CaveEnemy {public Transform root,body;public int hp=2;public float windup,cooldown,hit,phase;public Vector3 home;}
  void CaveCombatIcons(){
   if(caveHealthIcons!=null&&caveHealthIcons[0]!=null)return;
   caveHealthIcons=new Texture2D[5];
   var red=new Color32(229,110,104,255);var off=new Color32(75,66,73,255);var bg=new Color32(23,38,36,224);
   const int n=128;
   for(int hp=0;hp<=4;hp++){
    var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);var pixels=new Color32[n*n];
    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
     float px=(x+.5f)/n*100-50,py=50-(y+.5f)/n*100,r=Mathf.Sqrt(px*px+py*py);
     var c=r<48?bg:new Color32(0,0,0,0);
     float angle=Mathf.Repeat(Mathf.Atan2(py,px)*Mathf.Rad2Deg+85,360);
     int seg=Mathf.Min(3,Mathf.FloorToInt(angle/90));float local=angle-seg*90;
     if(r>=37&&r<=45&&local>=10&&local<=80)c=seg<hp?red:off;
     else if(r>=34&&r<=48){
      float a=(-85+seg*90+(local<45?10:80))*Mathf.Deg2Rad;
      float dx=px-41*Mathf.Cos(a),dy=py-41*Mathf.Sin(a);
      if(dx*dx+dy*dy<=16)c=seg<hp?red:off;
     }
     // Heart is decorative, never encodes the number of remaining hits.
     float hx=px/23f,hy=-(py+2)/22f;float f=hx*hx+hy*hy-1;
     if(f*f*f-hx*hx*hy*hy*hy<0&&Mathf.Abs(hx)<1.3f&&Mathf.Abs(hy)<1.4f)c=red;
     pixels[y*n+x]=c;
    }
    tex.SetPixels32(pixels);tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;tex.Apply(false,true);caveHealthIcons[hp]=tex;owned.Add(tex);
   }
   ItemArt("stone_sword",p=>{p.Poly("aab6bb",19,16,34,16,74,56,62,69,19,29);p.Line(21,19,66,64,4,"dce3de");p.Line(53,76,79,50,8,"a27d50");p.Line(70,69,87,86,9,"74533d");p.Ell(87,86,5,5,"c0a16c");});
   ItemArt("cave_dodge",p=>{p.Line(20,50,82,50,6,"f3ead2");p.Line(55,23,82,50,6,"f3ead2");p.Line(82,50,55,77,6,"f3ead2");p.Line(12,26,32,26,5,"f3ead2");p.Line(12,74,32,74,5,"f3ead2");});
  }
  Transform CavePrimitive(string name,PrimitiveType type,Transform parent,Vector3 pos,Vector3 size,Material mat){
   var o=GameObject.CreatePrimitive(type);o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=pos;o.transform.localScale=size;
   var collider=o.GetComponent<Collider>();if(collider!=null){collider.enabled=false;Destroy(collider);}
   var renderer=o.GetComponent<Renderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return o.transform;
  }
  void CaveCombatBegin(){
   CaveCombatIcons();caveHP=4;caveAttackTime=caveAttackCooldown=caveRollTime=caveRollCooldown=caveHurtTime=0;caveAttackQueued=caveRollQueued=false;caveEnemies.Clear();
   var blade=CaveMat("aeb9b9",null,.28f);var grip=CaveMat("765638",null,.1f);
   if(ItemCount(StoneSwordId)>0){
    caveSword=Pivot("Stone sword",rightArm,new Vector3(0,-.26f,.13f));
    CavePrimitive("Stone blade",PrimitiveType.Cube,caveSword,new Vector3(0,.37f,0),new Vector3(.13f,.54f,.065f),blade);
    CavePrimitive("Guard",PrimitiveType.Cube,caveSword,new Vector3(0,.10f,0),new Vector3(.27f,.07f,.10f),grip);
    CavePrimitive("Handle",PrimitiveType.Cube,caveSword,new Vector3(0,-.025f,0),new Vector3(.08f,.19f,.08f),grip);
   }
   var skin=CaveMat("70998b",null,.25f,"36574d",.18f);var eyes=CaveMat("f4c18b",null,.2f,"e3ab70",.5f);
   for(int i=1;i<caveRooms.Count;i++){
    var room=caveRooms[i];Vector3 at=CavePos(room+new Vector2(0,2),.025f);
    if(!CaveWalk(at)||CaveWading(at))at=CavePos(room,.025f);
    if(!CaveWalk(at)||CaveWading(at))continue;
    var root=Pivot("Cave slime",caveRoom,at-caveRoom.position);
    var body=CavePrimitive("Slime body",PrimitiveType.Sphere,root,new Vector3(0,.37f,0),new Vector3(.87f,.72f,.87f),skin);
    CavePrimitive("Eye L",PrimitiveType.Sphere,root,new Vector3(-.17f,.43f,.37f),new Vector3(.10f,.14f,.06f),eyes);
    CavePrimitive("Eye R",PrimitiveType.Sphere,root,new Vector3(.17f,.43f,.37f),new Vector3(.10f,.14f,.06f),eyes);
    caveEnemies.Add(new CaveEnemy{root=root,body=body,home=at,phase=i*1.7f});
   }
  }
  void CaveCombatEnd(){
   if(caveSword!=null){caveSword.gameObject.SetActive(false);Destroy(caveSword.gameObject);}caveSword=null;caveEnemies.Clear();
   caveHP=4;caveRollTime=caveAttackTime=0;caveAttackQueued=caveRollQueued=false;
   if(avatar!=null)avatar.localRotation=Quaternion.identity;
  }
  Vector2 CaveDodgeCenter()=>GatherGuiPoint(RunCenter());
  Vector2 CaveAttackCenter()=>CaveDodgeCenter()+new Vector2(0,-114);
  bool CaveCombatTouch(Vector2 screen){
   var p=GatherGuiPoint(screen);if(Vector2.Distance(p,CaveAttackCenter())<=52){caveAttackQueued=true;return true;}
   if(Vector2.Distance(p,CaveDodgeCenter())<=52){caveRollQueued=true;return true;}return false;
  }
  Rect CaveRegenButton(){var r=TitleArea();return new Rect(r.center.x-120,r.center.y+42,240,56);}
  void CaveDeathTick(){
   bool press=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
   if(!TouchControls&&Input.GetMouseButtonDown(0))press|=CaveRegenButton().Contains(GatherGuiPoint(Input.mousePosition));
   for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began&&CaveRegenButton().Contains(GatherGuiPoint(t.position)))press=true;}
   if(press){caveTransition=2;caveFade=0;HomeResetInput();}
  }
  Vector3 CaveCombatMovement(Vector3 dir,float dt,Vector3 normal){
   caveAttackCooldown=Mathf.Max(0,caveAttackCooldown-dt);caveRollCooldown=Mathf.Max(0,caveRollCooldown-dt);caveHurtTime=Mathf.Max(0,caveHurtTime-dt);
   if(!TouchControls){caveAttackQueued|=Input.GetMouseButtonDown(0)||Input.GetKeyDown(KeyCode.F);caveRollQueued|=Input.GetKeyDown(KeyCode.Space);}
   caveAttackQueued|=Input.GetKeyDown(KeyCode.JoystickButton2);caveRollQueued|=Input.GetKeyDown(KeyCode.JoystickButton1);
   if(caveRollQueued&&caveRollCooldown<=0&&caveAttackTime<=0){
    caveRollTime=CaveRollDuration;caveRollCooldown=.78f;caveRollDir=dir.sqrMagnitude>.01f?dir.normalized:player.forward;
    player.rotation=Quaternion.LookRotation(caveRollDir);
   }
   if(caveAttackQueued&&caveAttackCooldown<=0&&caveRollTime<=0&&caveAttackTime<=0){
    if(ItemCount(StoneSwordId)>0){caveAttackTime=.40f;caveAttackCooldown=.57f;caveAttackApplied=false;caveAttackDir=dir.sqrMagnitude>.01f?dir.normalized:player.forward;player.rotation=Quaternion.LookRotation(caveAttackDir);}
    else NotifyGather("Fabrique uma espada de pedra");
   }
   caveAttackQueued=caveRollQueued=false;
   if(caveRollTime>0)return caveRollDir*7.6f*dt;
   return caveAttackTime>0?normal*.20f:normal;
  }
  bool CaveCombatLine(Vector3 a,Vector3 b){for(int i=1;i<5;i++){var p=Vector3.Lerp(a,b,i/5f);if(!CaveVisualWalk(p.x+40,p.z+40))return false;}return true;}
  void CaveCombatAfterMove(float dt){
   bool rolling=caveRollTime>0;float rollElapsed=CaveRollDuration-caveRollTime;
   if(rolling){avatar.localRotation=Quaternion.Euler(360*Mathf.Clamp01((rollElapsed+dt)/CaveRollDuration),0,0);caveRollTime=Mathf.Max(0,caveRollTime-dt);if(caveRollTime<=0)avatar.localRotation=Quaternion.identity;}
   if(caveAttackTime>0){
    float elapsed=.40f-caveAttackTime;rightArm.localRotation=Quaternion.Euler(-40,Mathf.Lerp(-75,85,Mathf.Clamp01(elapsed/.29f)),-35);
    if(!caveAttackApplied&&elapsed+dt>=.13f){
     caveAttackApplied=true;
     foreach(var e in caveEnemies){
      if(e.hp<=0||e.root==null)continue;var d=e.root.position-player.position;d.y=0;
      if(d.sqrMagnitude<=2.35f*2.35f&&(d.sqrMagnitude<.1f||Vector3.Dot(caveAttackDir,d.normalized)>=.25f)&&CaveCombatLine(player.position,e.root.position)){
       e.hp--;e.hit=.23f;e.windup=0;e.cooldown=.65f;if(e.hp<=0)e.root.gameObject.SetActive(false);
      }
     }
    }
    caveAttackTime=Mathf.Max(0,caveAttackTime-dt);
   }
   foreach(var e in caveEnemies){
    if(e.hp<=0||e.root==null)continue;
    var p=e.root.position;var d=player.position-p;d.y=0;float distance=d.magnitude;
    e.cooldown=Mathf.Max(0,e.cooldown-dt);e.hit=Mathf.Max(0,e.hit-dt);
    if(distance>12&&e.windup<=0)continue;
    if(e.hit>0){e.body.localScale=new Vector3(.95f,.54f,.95f);continue;}
    if(distance>.05f)e.root.rotation=Quaternion.LookRotation(d);
    if(e.windup>0){
     e.windup-=dt;e.body.localScale=new Vector3(.99f,.49f,.99f);
     if(e.windup<=0){
      e.cooldown=1.1f;
      bool invulnerable=rolling&&rollElapsed>=.025f&&rollElapsed<=.32f;
      if(distance<=1.55f&&CaveCombatLine(p,player.position)&&!invulnerable&&caveHurtTime<=0){
       caveHP=Mathf.Max(0,caveHP-1);caveHurtTime=.85f;
       if(caveHP==0){HomeResetInput();return;}
      }
     }
     continue;
    }
    if(distance<1.25f&&e.cooldown<=0&&CaveCombatLine(p,player.position)){e.windup=.55f;continue;}
    if(distance>1.15f&&distance<9f&&CaveCombatLine(p,player.position)){
     var next=p+d.normalized*Mathf.Min(1.25f*dt,distance-1.1f);
     if(CaveWalk(next)&&!CaveWading(next)){next.y=CaveY+CaveFloorHeight(next.x+40,next.z+40)+.025f;e.root.position=next;}
    }
    e.phase+=dt*6f;float pulse=Mathf.Sin(e.phase)*.055f;e.body.localScale=new Vector3(.87f-pulse,.72f+pulse,.87f-pulse);
   }
  }
  void CaveCombatHUD(){
   if(caveHealthIcons==null)return;var safe=Screen.safeArea;float k=UiScale;
   var rect=new Rect(safe.xMin/k+18,(Screen.height-safe.yMax)/k+18,100,100);
   UiImage(rect,caveHealthIcons[Mathf.Clamp(caveHP,0,4)],new Rect(0,0,1,1));
   if(caveHP==0){
    var a=TitleArea();UiBox(new Rect(0,0,Screen.width/k,Screen.height/k),new Color(.035f,.055f,.065f,.93f),0);
    UiImage(new Rect(a.center.x-50,a.center.y-150,100,100),caveHealthIcons[0],new Rect(0,0,1,1));
    UiLabel(new Rect(a.center.x-180,a.center.y-44,360,62),"Você morreu",uiHeading);
    var b=CaveRegenButton();UiTile(b,true);UiLabel(b,"Regenerar",uiDarkCenter);return;
   }
   if(TouchControls){UiControl(CaveAttackCenter(),50,"stone_sword",46,caveAttackTime>0);UiControl(CaveDodgeCenter(),50,"cave_dodge",46,caveRollTime>0);}
   if(!TouchControls){var a=TitleArea();UiLabel(new Rect(a.center.x-210,a.yMax-46,420,32),"F / Mouse • Atacar   |   Espaço • Esquivar",uiSmall);}
   if(gatherNoticeTimer>0){var a=TitleArea();UiLabel(new Rect(a.center.x-210,a.y+20,420,32),gatherNotice,uiSmall);}
  }
 }
}
