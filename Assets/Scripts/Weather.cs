using System;
using UnityEngine;
namespace Evergrove {
 [Serializable] public class Weather {
  public string kind="sun";public float remaining=80;public Vector3 levels=new Vector3(0,.08f,0);
  static readonly string[][] Next={new[]{"wind","rain"},new[]{"sun","wind","storm"},new[]{"sun","sun","rain","storm"},new[]{"rain","wind"}};
  public bool Rainy=>kind=="rain"||kind=="storm";
  public float SpawnMultiplier(string group)=>kind=="wind"&&(group=="insects"||group=="butterflies")?2.25f:kind=="storm"&&group=="fish"?2:1;
  public void Step(float dt,float phase){remaining-=dt;if(remaining<=0){int i=kind=="rain"?1:kind=="wind"?2:kind=="storm"?3:0;var choices=Next[i];kind=choices[UnityEngine.Random.Range(0,choices.Length)];remaining=UnityEngine.Random.Range(46f,132f)*((Rainy&&phase>.65f||kind=="sun"&&phase<.48f)?1.2f:1); }Vector3 target=kind=="rain"?new Vector3(.55f,.28f,.62f):kind=="wind"?new Vector3(0,.84f,.24f):kind=="storm"?Vector3.one:new Vector3(0,.08f,0);levels=Vector3.Lerp(levels,target,1-Mathf.Exp(-dt*.46f));}
 }
}
