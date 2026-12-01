using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  float fishNoTargetClock;
  bool fleeTimeForFish(SwimmingFish f,float dt,out Vector3 dest){
   dest=f.position;
   if(f.fleeTime<=0)return false;
   f.fleeTime=Mathf.Max(0,f.fleeTime-dt);
   dest=f.position+f.fleeDirection*2.5f;
   if(!FishWater(dest)){
    for(int i=1;i<=6;i++){
     var dir=Quaternion.Euler(0,(i%2==0?1:-1)*((i+1)/2)*50,0)*f.fleeDirection;
     if(!FishWater(f.position+dir*.65f))continue;
     f.fleeDirection=dir;dest=f.position+dir*.65f;break;
    }
   }
   if(f.fleeTime<=0)f.home=f.position;
   return true;
  }
  void ScareSwimmingFish(SwimmingFish f){
   var away=f.position-player.position;away.y=0;
   f.fleeDirection=away.sqrMagnitude>.01f?away.normalized:player.forward;
   f.fleeTime=2.5f;
  }
  void FishingSplash(Vector3 p,float strength){
   FishingRipple(p);ReportWaterImpact(p,strength);
   EmitCanoeSpray(p,Vector3.zero,strength,Mathf.Max(3,Mathf.RoundToInt((LightweightRendering?20:32)*strength)));
   if(canoeSplashSound==null)canoeSplashSound=MakeStep(2,7);
   if(!soundMuted&&gatherAudio!=null)gatherAudio.PlayOneShot(canoeSplashSound,Mathf.Lerp(.18f,.85f,strength));
  }
  float FishReactionWindow(int kind){
   float baseTime=kind==12?.72f:RareFishKind(kind)?.88f:1.32f;
   return baseTime+rodTier*.26f;
  }
  void TickFishingEncounter(float dt){
   if(fishingState!=1&&fishingState!=2){fishNoTargetClock=0;return;}
   if(fishingState==2){
    fishTimer-=dt;biteSplashClock-=dt;
    if(fishTimer<=0){NotifyGather("O peixe escapou!");BeginReel(false);return;}
    if(biteSplashClock<=0){biteSplashClock=.22f;FishingSplash(castPoint,.65f);}
    return;
   }
   if(targetFish<0||targetFish>=swimmingFish.Length||swimmingFish[targetFish]==null){
    fishNoTargetClock+=dt;
    if(SelectSwimmingFish()){ApplyBaitToCast();fishTimer=waitDuration;fishNoTargetClock=0;}
    else if(fishNoTargetClock>12){NotifyGather("Nenhum peixe se aproximou.");BeginReel(false);}
    return;
   }
   var fish=swimmingFish[targetFish];
   nibbleClock+=dt;
   if(nibblePhase==1){
    if(nibbleClock>=.28f){nibblePhase=2;nibbleClock=0;}
    return;
   }
   if(nibblePhase==2){
    if(nibbleClock>=.58f){nibblePhase=0;nibbleClock=0;fishTimer=UnityEngine.Random.Range(.55f,1.15f);}
    return;
   }
   if(GatherDistance(fish.position,castPoint)>.40f&&nibbleClock<7f)return;
   if(nibbleClock>=7f&&GatherDistance(fish.position,castPoint)>.75f){NotifyGather("O peixe escapou!");BeginReel(false);return;}
   fishTimer-=dt;if(fishTimer>0)return;
   if(nibbleRemaining>0){
    nibbleRemaining--;nibblePhase=1;nibbleClock=0;
    FishingSplash(castPoint,.18f);
    return;
   }
   fishingState=2;fishTimer=FishReactionWindow(fishKind);biteSplashClock=.20f;
   FishingSplash(castPoint,1f);
   NotifyGather("Mordeu! Puxe a linha!");
  }
  bool CatchFish(int kind){
   if(kind<0||kind>=FishSpeciesCount)return false;
   int item=FishItemId(kind),previous=ItemCount(item);
   if(!AddItem(item,1)){NotifyGather("Mochila cheia");return false;}
   if(kind<6){if(discoveries[kind]<int.MaxValue)discoveries[kind]++;ShowWildCatch(kind);}
   else{if(extraFishCounts[kind-6]<int.MaxValue)extraFishCounts[kind-6]++;ShowExtendedFish(kind);}
   if(MigrationActive)leaves=(int)System.Math.Min(int.MaxValue,(long)leaves+(RareFishKind(kind)?40:15));
   RecordFishSize(kind,previous);PlayGather(pickupClip);villageCheckClock=0;SaveRoots();return true;
  }
 }
}
