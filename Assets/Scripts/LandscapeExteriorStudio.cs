using System;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Optional per-lot finishes. Missing fields in earlier saves retain the original shell.
  [Serializable] sealed class ExteriorFinish {
   public int shell,wall,roof,door,window,wallSurface,roofSurface,features,pitch;
   public ExteriorFinish Clone()=>(ExteriorFinish)MemberwiseClone();
  }
  HouseLotSave studioLot;
  ExteriorFinish draft;
  Transform studioPreview;
  Vector3 studioReturn;
  int studioField,studioAngle;
  readonly string[] studioFields={"Arquitetura","Cor da parede","Cor do telhado","Cor da porta","Vidraça","Material da parede","Material do telhado","Varanda e toldo","Degraus","Floreiras","Inclinação do telhado"};
  static readonly string[] shellNames={"Clássico","Costeiro","Campestre","Rústico"};
  static readonly string[] pigments={"efe4ce","879b61","809ba6","b57560","89664d"};
  static readonly string[] pigmentNames={"Marfim","Sálvia","Azul costeiro","Terracota","Nogueira"};
  static readonly string[] surfaces={"Plaster","Wood","Stone","Roof"};
  static readonly string[] surfaceNames={"Reboco","Madeira","Pedra","Telha"};
  Rect StudioLaunch(){var r=BuildExit();r.x-=r.width+8;return r;}
  Rect StudioControl(int n){
   var dock=BuildDock();float w=Mathf.Min(122,(Screen.safeArea.width/UiScale-32)/5);
   return new Rect(Screen.safeArea.center.x/UiScale-2.5f*w+n*w,dock.yMax-64,w-4,52);
  }
  void BeginStudio(){
   studioLot=ReadyHouse(HomeOwner);if(studioLot==null)return;
   studioReturn=buildFocus;studioField=0;studioAngle=0;
   int current=studioLot.exteriorStyle;
   draft=studioLot.hasCustomExterior&&studioLot.finish!=null?studioLot.finish.Clone():new ExteriorFinish{shell=current>=4?current-4:current==1?1:current==2?2:3};
   draft.shell=Mathf.Clamp(draft.shell,0,3);draft.wall=Mathf.Clamp(draft.wall,0,5);draft.roof=Mathf.Clamp(draft.roof,0,5);draft.door=Mathf.Clamp(draft.door,0,5);draft.window=Mathf.Clamp(draft.window,0,5);draft.wallSurface=Mathf.Clamp(draft.wallSurface,0,4);draft.roofSurface=Mathf.Clamp(draft.roofSurface,0,4);
   buildFocus=studioLot.position+Vector3.up*1.25f;studioLot.root.gameObject.SetActive(false);
   buildGrid.SetActive(false);buildPreview.SetActive(false);if(buildGhost!=null)buildGhost.SetActive(false);
   RefreshStudio();
  }
  void RefreshStudio(){
   if(studioPreview!=null){studioPreview.gameObject.SetActive(false);Destroy(studioPreview.gameObject);}
   studioPreview=Pivot("Exterior preview",landscape,studioLot.position);
   studioPreview.rotation=Quaternion.Euler(0,165+studioAngle,0);RenderFinish(studioPreview,draft);
  }
  void EndStudio(bool apply){
   if(studioLot==null)return;
   if(studioPreview!=null){studioPreview.gameObject.SetActive(false);Destroy(studioPreview.gameObject);}
   studioLot.root.gameObject.SetActive(true);
   if(apply){studioLot.finish=draft;studioLot.hasCustomExterior=true;studioLot.renderedStage=-1;RenderHouseLot(studioLot);SaveRoots();}
   studioLot=null;draft=null;buildFocus=studioReturn;buildGrid.SetActive(true);RefreshBuildVisuals();
  }
  int FinishChoice(){
   switch(studioField){case 0:return draft.shell;case 1:return draft.wall;case 2:return draft.roof;case 3:return draft.door;case 4:return draft.window;case 5:return draft.wallSurface;case 6:return draft.roofSurface;case 10:return Mathf.Clamp(draft.pitch,0,2);default:return (draft.features>>(studioField-7))&1;}
  }
  void NextFinish(){
   int v=FinishChoice()+1;
   switch(studioField){case 0:draft.shell=v%4;break;case 1:draft.wall=v%6;break;case 2:draft.roof=v%6;break;case 3:draft.door=v%6;break;case 4:draft.window=v%6;break;case 5:draft.wallSurface=v%5;break;case 6:draft.roofSurface=v%5;break;case 10:draft.pitch=v%3;break;default:draft.features^=1<<(studioField-7);break;}
   RefreshStudio();
  }
  string FinishLabel(){
   int v=FinishChoice();if(studioField==0)return shellNames[v];
   if(studioField==10)return v==0?"Original":v==1?"Baixa":"Alta";
   if(studioField>=7)return v==0?"Desativado":"Ativado";
   return v==0?"Original":studioField<5?pigmentNames[v-1]:surfaceNames[v-1];
  }
  void DrawStudio(){
   var r=StudioControl(0);r.width=StudioControl(4).xMax-r.x;r.y-=50;r.height=44;UiBox(r,UiPanelColor,8);
   UiLabel(r,studioFields[studioField]+"  ·  "+FinishLabel(),uiRun);
   string[] labels={"Componente","Alterar","Girar","Cancelar","Aplicar"};
   for(int i=0;i<5;i++){var button=StudioControl(i);UiTile(button,i==4);UiLabel(button,labels[i],uiRun);}
  }
  void StudioTouch(Vector2 p){
   for(int i=0;i<5;i++)if(StudioControl(i).Contains(p)){
    if(i==0)studioField=(studioField+1)%studioFields.Length;
    else if(i==1)NextFinish();else if(i==2){studioAngle=(studioAngle+45)%360;RefreshStudio();}
    else EndStudio(i==4);return;
   }
  }
  readonly System.Collections.Generic.Dictionary<string,Mesh> studioRoofs=new System.Collections.Generic.Dictionary<string,Mesh>();
  void ApplyRoofPitch(MeshFilter filter,string shell,int pitch){
   if(pitch!=1&&pitch!=2)return;
   string key=shell+pitch;
   if(!studioRoofs.TryGetValue(key,out var mesh)){
    mesh=Instantiate(filter.sharedMesh);
    var v=mesh.vertices;var n=mesh.normals;float factor=pitch==1?.78f:1.24f;
    for(int i=0;i<v.Length;i++)if(v[i].y>2.12f){
     v[i].y=2.12f+(v[i].y-2.12f)*factor;
     n[i]=new Vector3(n[i].x,n[i].y/factor,n[i].z).normalized;
    }
    mesh.vertices=v;mesh.normals=n;mesh.RecalculateBounds();studioRoofs.Add(key,mesh);owned.Add(mesh);
   }
   filter.sharedMesh=mesh;
  }
  static readonly string[][] partPalette={
   new[]{"eee8d6","b6c9c3","efe1bc","f0dfc1"},
   new[]{"e3dac5","d4dcd4","397b91","48859b","e7ad3c","f0c351","c95140","db6851","d45b48"},
   new[]{"d29a84","bc7b68","b97c2c","cb6851"},new[]{"415e58"}};
  void RenderFinish(Transform root,ExteriorFinish f){
   string shell=newCottageArt[Mathf.Clamp(f.shell,0,3)];
   if(!LoadHouseMesh(root,shell))return;
   var rr=root.GetChild(root.childCount-1).GetComponent<MeshRenderer>();var ms=rr.sharedMaterials;ApplyRoofPitch(rr.GetComponent<MeshFilter>(),shell,f.pitch);
   for(int i=0;i<ms.Length;i++){
    Color baseColor=ms[i].GetColor("_BaseColor");int group=-1;float best=.001f;
    for(int g=0;g<partPalette.Length;g++)foreach(var hex in partPalette[g]){
     float distance=((Vector4)(C(hex)-baseColor)).sqrMagnitude;if(distance<best){best=distance;group=g;}
    }
    if(group<0)continue;
    int pigment=group==0?f.wall:group==1?f.roof:group==2?f.door:f.window;
    int surface=group==0?f.wallSurface:group==1?f.roofSurface:0;
    var block=new MaterialPropertyBlock();
    if(pigment>0&&pigment<=pigments.Length)block.SetColor("_BaseColor",C(pigments[pigment-1]));
    if(surface>0&&surface<=surfaces.Length)block.SetTexture("_BaseMap",SurfaceTexture(surfaces[surface-1]));
    rr.SetPropertyBlock(block,i);
   }
   void Mount(string key,float x,float z){
    var t=new GameObject(key).transform;t.SetParent(root,false);t.localPosition=new Vector3(x,0,z);
    LoadHouseMesh(t,key,"CreativeArt/");
   }
   if((f.features&1)!=0)Mount("ch_porchtop",0,1.83f);
   if((f.features&2)!=0)Mount("ch_steps",0,1.94f);
   if((f.features&4)!=0){Mount("ch_windowbox",-1.09f,1.67f);Mount("ch_windowbox",1.09f,1.67f);}
  }
 }
}
