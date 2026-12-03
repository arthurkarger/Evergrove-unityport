using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  readonly Dictionary<Material,Material> flutterMaterials=new Dictionary<Material,Material>();
  float puffTimer;
  int chimneyIndex;
  Vector3 VillageFocus=>cinematicActive&&cam!=null?cam.transform.position+cam.transform.forward*cinemaFocus:player.position;
  void VillageFlutter(int id,Transform root){
   bool plants=id==CreativeFirst+4||id==CreativeFirst+6||id==CreativeFirst+7||id==CreativeFirst+8||id==CreativeFirst+12;
   bool canopy=id==CreativeFirst+9||id==CreativeFirst+11||id==CreativeFirst+13||id==CreativeFirst+28;
   if(!plants&&!canopy&&id!=PirateFlagId&&id!=CottageFirst+38)return;
   foreach(var rr in root.GetComponentsInChildren<MeshRenderer>()){
    var slots=rr.sharedMaterials;bool changed=false;
    for(int i=0;i<slots.Length;i++){
     var source=slots[i];if(source==null||!source.HasProperty("_BaseColor"))continue;
     Color c=source.GetColor("_BaseColor");
     if(id==CottageFirst+38){var tex=source.mainTexture;if(tex==null||!tex.name.StartsWith("linen"))continue;}
     else if(id==PirateFlagId){if(!LampGlassColor(c,C("303a37"))&&!LampGlassColor(c,C("eae1c8")))continue;}
     else if(canopy){if(!LampGlassColor(c,C("879b61"))&&!LampGlassColor(c,C("efe4ce")))continue;}
     else if(!(c.g>c.r&&c.g>c.b)&&!LampGlassColor(c,C("ce897e"))&&!LampGlassColor(c,C("efcb80")))continue;
     if(!flutterMaterials.TryGetValue(source,out var mat)){
      mat=Copy("LandscapeFoliage");mat.SetColor("_BaseColor",c);if(source.mainTexture!=null)mat.SetTexture("_BaseMap",source.mainTexture);
      mat.SetFloat("_Wind",.018f);mat.enableInstancing=true;flutterMaterials[source]=mat;
     }
     slots[i]=mat;changed=true;
    }
    if(changed)rr.sharedMaterials=slots;
   }
  }
  void VillageMote(Vector3 p,Vector3 velocity,Color color,float size,float life){
   if(dust[0]==null)return;
   var d=dust[dustCursor++%DustCount];d.t.position=p;d.velocity=velocity;d.tint=color;d.size=size;d.total=d.life=life;d.r.enabled=true;d.drift=true;
  }
  void VillageAir(float dt){
   puffTimer-=dt;if(puffTimer>0||HomeInside||titleOpen)return;
   puffTimer=cinematicActive?.28f:titleQuality==0?1.25f:.65f;
   Vector3 center=VillageFocus;
   if(houseLots.Count>0){
    chimneyIndex=(chimneyIndex+1)%houseLots.Count;var lot=houseLots[chimneyIndex];
    if(lot.root!=null&&lot.root.gameObject.activeInHierarchy&&HouseStage(lot)==2&&GatherDistance(lot.position,center)<19){
     bool round=lot.resident==TravelerId||lot.resident==HomeOwner&&(lot.hasCustomExterior?lot.finish!=null&&lot.finish.shell==0:lot.exteriorStyle==4);
     float height=round?3.46f:3.50f;
     if(lot.hasCustomExterior&&lot.finish!=null)height=2.12f+(height-2.12f)*(lot.finish.pitch==1?.78f:lot.finish.pitch==2?1.24f:1);
     var top=lot.root.TransformPoint(round?new Vector3(.72f,height,-.40f):new Vector3(1.03f,height,-.65f));
     VillageMote(top,new Vector3(.12f+weatherWind*.38f,.43f,.05f),new Color(.76f,.76f,.73f,.45f),.20f,2.1f);
    }
   }
   if(festival&&fairRoot!=null&&(fairSeason==0||fairSeason==2)&&GatherDistance(center,fairRoot.position)<22){
    var pos=fairRoot.position+new Vector3((Rand()-.5f)*5,1.3f+Rand(),(Rand()-.5f)*3);
    VillageMote(pos,new Vector3(.3f,-.24f,.08f),C(fairSeason==0?"edb6bd":"bf7845"),.09f,2.7f);
   }
  }
  bool BuildingPerch(DetailBird bird,int index){
   if(index%3==0)return false;
   Transform perch=null;Vector3 local=Vector3.zero;float best=25;
   void Offer(Transform target,Vector3 point){
    if(target==null||target==bird.structure||!target.gameObject.activeInHierarchy)return;
    float d=GatherDistance(target.position,VillageFocus);if(d<3||d>=best)return;
    foreach(var b in detailBirds)if(b!=null&&b!=bird&&b.structure==target)return;
    best=d;perch=target;local=point;
   }
   foreach(var h in houseLots)if(HouseStage(h)==2)Offer(h.root,new Vector3(0,3.36f,0));
   foreach(var stop in villageStops)if(stop.fence)Offer(stop.root,new Vector3(.30f,.76f,0));
   if(perch==null)return false;
   bird.tree=null;bird.structure=perch;bird.perch=perch.TransformPoint(local);
   bird.from=bird.root.gameObject.activeSelf?bird.root.position:bird.perch+Vector3.up+Vector3.right*1.3f;
   bird.clock=0;bird.root.position=bird.from;bird.root.gameObject.SetActive(true);return true;
  }
  void FindFlowerPerch(WildBug bug){
   float best=5;bug.hasFlower=false;
   void Offer(Vector3 p){float d=GatherDistance(bug.home,p);if(d>=best)return;best=d;bug.flower=p;bug.hasFlower=true;}
   foreach(var stop in villageStops)if(stop.action=="tend"&&stop.root!=null)Offer(stop.root.position+Vector3.up*.5f);
   foreach(var plot in farm.Values)if(plot.crop==6&&plot.growth>=CropDays(6))Offer(CellPoint(new Vector2Int(plot.x,plot.z))+Vector3.up*.43f);
  }
 }
}
