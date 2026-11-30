using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  static bool VillageDecor(int id)=>id>=60&&id<=64;
  readonly string[] decorNames={"Banco de praça","Poste de luz","Fonte de pedra","Placa de madeira","Vaso de flores"};
  readonly string[] decorIcons={"decor_bench","decor_lamp","decor_fountain","decor_sign","decor_pot"};
  readonly List<Light> villageLamps=new List<Light>();
  static Vector2 DecorHalf(int id,int rotation){
   Vector2 h=id==60?new Vector2(.95f,.48f):id==62?new Vector2(1.05f,1.05f):new Vector2(.5f,.5f);
   return rotation%2==0?h:new Vector2(h.y,h.x);
  }
  bool VillageDecorValid(int id,Vector3 p,int rotation){
   var h=DecorHalf(id,rotation);
   for(float x=-h.x;x<=h.x+.01f;x+=h.x)for(float z=-h.y;z<=h.y+.01f;z+=h.y){
    Vector3 q=p+new Vector3(x,0,z);
    if(Bank(q.x,q.z)<3.3f||!Walkable(q)||NpcNearPoint(q,.65f)||GatherDistance(q,player.position)<.65f||farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(q.x),Mathf.RoundToInt(q.z)))||Mathf.Abs(Ground(q.x,q.z)-p.y)>.30f)return false;
    foreach(var drop in gatherDrops)if(drop.root!=null&&GatherDistance(q,drop.point)<.48f)return false;
   }
   return true;
  }
  void PlaceVillageDecor(int id,Vector3 p,int rotation){
   p.y=Ground(p.x,p.z);placedCrafts.Add(new PlacedCraft{id=id,position=p,rotation=rotation});
   var t=Pivot(StackName(id),landscape,p);t.localRotation=Quaternion.Euler(0,90*rotation,0);
   RenderVillageDecor(id,t);
   var h=DecorHalf(id,rotation);blockers.Add(new Bounds(p+Vector3.up*.4f,new Vector3(h.x*1.75f,.8f,h.y*1.75f)));
   if(id==61){
    var bulb=Pivot("Warm village lamp",t,new Vector3(0,1.68f,0));
    var light=bulb.gameObject.AddComponent<Light>();light.type=LightType.Point;light.range=5.5f;light.color=new Color(1,.76f,.38f);light.intensity=2.2f;light.shadows=LightShadows.None;light.enabled=false;villageLamps.Add(light);
   }
  }
  void UpdateVillageDecorLights(){
   if(player==null)return;
   // Only the four closest lamps cast real light, preventing large decorated villages from overloading the renderer.
   for(int i=0;i<villageLamps.Count;i++){
    var l=villageLamps[i];if(l==null)continue;
    float d=(l.transform.position-player.position).sqrMagnitude;
    bool active=EventNight&&d<225f;
    if(active){int nearer=0;for(int j=0;j<villageLamps.Count;j++)if(i!=j&&villageLamps[j]!=null){float q=(villageLamps[j].transform.position-player.position).sqrMagnitude;if(q<d||q==d&&j<i)nearer++;if(nearer>=4){active=false;break;}}}
    l.enabled=active;
   }
  }
  void RenderVillageDecor(int id,Transform t){
   var prefab=Resources.Load<GameObject>("VillageArt/"+decorIcons[id-60]);
   if(prefab!=null){
    var obj=Instantiate(prefab,t,false);obj.transform.localPosition=Vector3.zero;obj.transform.localRotation=Quaternion.identity;
    foreach(var col in obj.GetComponentsInChildren<Collider>())col.enabled=false;
    foreach(var rr in obj.GetComponentsInChildren<MeshRenderer>()){var ms=rr.sharedMaterials;for(int j=0;j<ms.Length;j++){string n=ms[j]!=null?ms[j].name:"";ms[j]=AvatarMaterial(n.Length>=7&&n[0]=='C'?n.Substring(1,6):"ab8c67");}rr.sharedMaterials=ms;}
    return;
   }
   void Box(Vector3 p,Vector3 s,string c)=>GatherPrimitive(PrimitiveType.Cube,t,p,s,Quaternion.identity,c);
   void Cylinder(Vector3 p,Vector3 s,string c)=>GatherPrimitive(PrimitiveType.Cylinder,t,p,s,Quaternion.identity,c);
   if(id==60){
    for(int x=-1;x<=1;x+=2){Box(new Vector3(x*.66f,.26f,0),new Vector3(.13f,.52f,.52f),"59645e");Box(new Vector3(x*.66f,.66f,-.25f),new Vector3(.11f,.85f,.11f),"59645e");}
    for(int j=0;j<3;j++){Box(new Vector3(0,.51f,(j-1)*.17f),new Vector3(1.76f,.09f,.15f),"bc8957");Box(new Vector3(0,.75f+j*.16f,-.25f),new Vector3(1.76f,.12f,.09f),"bc8957");}
   }else if(id==61){
    Cylinder(new Vector3(0,.12f,0),new Vector3(.43f,.12f,.43f),"66746e");Cylinder(new Vector3(0,.83f,0),new Vector3(.12f,.73f,.12f),"4b5854");Box(new Vector3(0,1.67f,0),new Vector3(.32f,.38f,.32f),"f5cf83");Box(new Vector3(0,1.9f,0),new Vector3(.45f,.10f,.45f),"4b5854");
   }else if(id==62){
    Cylinder(new Vector3(0,.12f,0),new Vector3(1.9f,.12f,1.9f),"929d99");Cylinder(new Vector3(0,.26f,0),new Vector3(1.74f,.09f,1.74f),"72b9c2");Cylinder(new Vector3(0,.56f,0),new Vector3(.33f,.35f,.33f),"b8c4bf");Cylinder(new Vector3(0,.9f,0),new Vector3(.80f,.08f,.80f),"929d99");
   }else if(id==63){Box(new Vector3(0,.50f,0),new Vector3(.12f,1f,.12f),"79533b");Box(new Vector3(0,.91f,0),new Vector3(.82f,.35f,.12f),"bc8957");}
   else{Cylinder(new Vector3(0,.20f,0),new Vector3(.65f,.20f,.65f),"b97851");for(int j=-1;j<=1;j++){Cylinder(new Vector3(j*.15f,.46f,0),new Vector3(.045f,.16f,.045f),"66934a");GatherPrimitive(PrimitiveType.Sphere,t,new Vector3(j*.15f,.64f,0),Vector3.one*.18f,Quaternion.identity,j==0?"edc96c":"e2959a");}}
  }
  void InitVillageDecorIcons(){
   ItemArt("decor_bench",p=>{p.Box(19,49,8,36,"59645e");p.Box(74,49,8,36,"59645e");p.Box(13,48,74,12,"bc8957");p.Box(13,26,74,18,"bc8957");});
   ItemArt("decor_lamp",p=>{p.Box(46,36,8,49,"4b5854");p.Box(29,17,42,25,"f5cf83");p.Poly("4b5854",23,17,50,5,77,17);p.Box(33,83,34,8,"66746e");});
   ItemArt("decor_fountain",p=>{p.Ell(50,76,42,15,"929d99");p.Ell(50,70,34,10,"72b9c2");p.Box(45,28,10,42,"b8c4bf");p.Ell(50,30,24,9,"929d99");p.Ell(50,24,19,5,"72b9c2");});
   ItemArt("decor_sign",p=>{p.Box(45,22,10,65,"79533b");p.Box(12,19,76,33,"bc8957");p.Poly("79533b",31,30,61,30,61,24,76,36,61,47,61,40,31,40);});
   ItemArt("decor_pot",p=>{p.Poly("b97851",23,54,77,54,66,88,34,88);for(int i=-1;i<=1;i++){p.Line(50,60,50+i*17,25,4,"66934a");p.Ell(50+i*17,26,10,10,i==0?"edc96c":"e2959a");}});
  }
 }
}
