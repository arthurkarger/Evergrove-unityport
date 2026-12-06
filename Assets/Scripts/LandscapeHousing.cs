using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  [Serializable] sealed class HouseLotSave {
   public Vector3 position;public int rotation,placedDay;public string resident;public int interiorStyle,exteriorStyle;public bool hasCustomExterior;public ExteriorFinish finish;public bool interiorInitialized,homeExpanded;public List<HomeFurnitureSave> furniture;
   [NonSerialized] public Transform root;[NonSerialized] public int renderedStage=-1;
  }
  readonly List<HouseLotSave> houseLots=new List<HouseLotSave>();
  readonly string[] ownHouseStyles={"Campestre","Costeiro","Florestal","Rústico","Redonda de marfim","Azul colonial","Chalé dourado","Chalé de madeira vermelho"};
  readonly string[] newCottageArt={"cottage_cream_round","cottage_blue_scallop","cottage_golden_scallop","cottage_red_gable"};
  string PlayerHouseArt(int style)=>style>=4&&style<8?newCottageArt[style-4]:style==1?"new_fisher_house":style==2?"new_gardener_house":style==3?"new_traveler_house":"new_player_house";
  int HouseStage(HouseLotSave lot)=>Mathf.Clamp(day-lot.placedDay,0,2);
  Vector3 HouseDoor(HouseLotSave lot)=>lot.position+Quaternion.Euler(0,90*lot.rotation,0)*new Vector3(0,0,2.5f);
  HouseLotSave ReadyHouse(string resident){foreach(var lot in houseLots)if(lot.resident==resident&&HouseStage(lot)==2)return lot;return null;}
  bool HouseLotValid(Vector3 p,int rotation){
    if(CaveReserved(p,3.5f))return false;
   Vector3 forward=Quaternion.Euler(0,90*rotation,0)*Vector3.forward;
   Vector3 side=Vector3.Cross(Vector3.up,forward);
   for(int i=0;i<3;i++)for(int j=-1;j<=1;j++){
    Vector3 door=p+forward*(2.5f+i*.4f)+side*(j*.4f);
    if(!Walkable(door)||!ResidentPlotClear(door)||Mathf.Abs(Ground(door.x,door.z)-Ground(p.x,p.z))>.65f)return false;
   }
   float height=Ground(p.x,p.z);
   for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++){
    Vector3 q=p+new Vector3(x,0,z);
    if(Mathf.Abs(q.x)>Extent-1||Mathf.Abs(q.z)>Extent-1||Bank(q.x,q.z)<3.3f||PathDistance(q.x,q.z)<2f||!Walkable(q)||Mathf.Abs(Ground(q.x,q.z)-height)>.55f||farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(q.x),Mathf.RoundToInt(q.z)))||NpcNearPoint(q,1.1f)||GatherDistance(q,player.position)<1.1f)return false;
    foreach(var drop in gatherDrops)if(drop.root!=null&&GatherDistance(drop.point,q)<.7f)return false;
   }
   foreach(var b in blockers)if(p.x+2.1f>b.min.x&&p.x-2.1f<b.max.x&&p.z+2.1f>b.min.z&&p.z-2.1f<b.max.z)return false;
   return true;
  }
  void PlaceHouseLot(Vector3 position,int rotation,bool own=false){
   string resident=own?HomeOwner:"";
   if(!own)resident=NextHouseResident();
   var h=new HouseLotSave{position=position,rotation=rotation,placedDay=day,resident=resident,interiorStyle=resident==FisherId?1:resident==GardenerId||resident==EntomologistId?2:0};
   houseLots.Add(h);RegisterHouseLot(h);NotifyGather("Lote reservado. Amanhã começa a obra!");
  }
  void RegisterHouseLot(HouseLotSave lot){
   blockers.Add(new Bounds(lot.position+Vector3.up,new Vector3(4f,2f,4f)));
   RenderHouseLot(lot);
  }
  void RenderDoorstepGarden(HouseLotSave lot){
   if(string.IsNullOrEmpty(lot.resident)||lot.resident==HomeOwner)return;
   // The existing two-metre half-footprint leaves two planted corners beside the steps.
   string detail=lot.resident==EntomologistId?"bee_box":lot.resident==CookId?"planter":
    lot.resident==CarpenterId?"firewood":lot.resident==GardenerId?"cherry_bonsai":
    lot.resident==TravelerId?"birdhouse":"market_crate";
   void Corner(string key,float x,float scale){
    int index=Array.IndexOf(CottageKeys,"cottage_"+key);
    if(index<0)return;
    var mount=new GameObject("Jardim "+key).transform;
    mount.SetParent(lot.root,false);mount.localPosition=new Vector3(x,0,1.76f);
    mount.localScale=Vector3.one*scale;RenderCottage(CottageFirst+index,mount);
   }
   Corner(detail,1.38f,.65f);Corner("planter",-.78f,.70f);
  }
  void RenderHouseLot(HouseLotSave lot){
   int stage=HouseStage(lot);if(lot.renderedStage==stage&&lot.root!=null)return;
   if(lot.root!=null){lot.root.gameObject.SetActive(false);Destroy(lot.root.gameObject);}
   lot.root=Pivot("House lot "+lot.resident,landscape,lot.position);lot.root.rotation=Quaternion.Euler(0,90*lot.rotation,0);lot.renderedStage=stage;
   string art=stage==0?"lot":stage==1?"construction":lot.resident==FisherId?"fisher_house":lot.resident==GardenerId?"gardener_house":"traveler_house";
   if(stage==2){
    if(lot.resident==HomeOwner&&lot.hasCustomExterior&&lot.finish!=null){RenderFinish(lot.root,lot.finish);return;}
    RenderDoorstepGarden(lot);
    string variant=lot.resident==TravelerId?newCottageArt[0]:lot.resident==FisherId?newCottageArt[1]:lot.resident==GardenerId?newCottageArt[2]:lot.resident==CarpenterId?newCottageArt[3]:lot.resident==PirateId?newCottageArt[1]:lot.resident==DevMerchantId?newCottageArt[2]:null;
    if(variant!=null&&LoadHouseMesh(lot.root,variant))return;
    string newArt=lot.resident==HomeOwner?PlayerHouseArt(lot.exteriorStyle):lot.resident==FisherId?"new_fisher_house":lot.resident==GardenerId?"new_gardener_house":lot.resident==CarpenterId?"new_carpenter_house":lot.resident==CookId?"new_cook_house":lot.resident==EntomologistId?"new_entomologist_house":"new_traveler_house";if(LoadHouseMesh(lot.root,newArt))return;}
   if(LoadHouseMesh(lot.root,art))return;
   GatherPrimitive(PrimitiveType.Cube,lot.root,new Vector3(0,.09f,0),new Vector3(3.8f,.18f,3.8f),Quaternion.identity,"b99d78");
   if(stage==0){
    for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)GatherPrimitive(PrimitiveType.Cube,lot.root,new Vector3(x*1.7f,.4f,z*1.7f),new Vector3(.13f,.8f,.13f),Quaternion.identity,"a46e42");
   }else if(stage==1){
    for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)GatherPrimitive(PrimitiveType.Cube,lot.root,new Vector3(x*1.4f,1.15f,z*1.3f),new Vector3(.19f,2.3f,.19f),Quaternion.identity,"b17d4d");
    for(int z=-1;z<=1;z+=2)GatherPrimitive(PrimitiveType.Cube,lot.root,new Vector3(0,2.2f,z*1.3f),new Vector3(3f,.17f,.2f),Quaternion.identity,"b17d4d");
   }else{
    GatherPrimitive(PrimitiveType.Cube,lot.root,new Vector3(0,1.15f,0),new Vector3(3,2.15f,2.8f),Quaternion.identity,"dfc9a1");
    for(int side=-1;side<=1;side+=2)GatherPrimitive(PrimitiveType.Cube,lot.root,new Vector3(side*.78f,2.55f,0),new Vector3(1.83f,.18f,3.1f),Quaternion.Euler(0,0,-side*30),lot.resident==FisherId?"527d87":lot.resident==GardenerId?"769554":"a36d4d");
    GatherPrimitive(PrimitiveType.Cube,lot.root,new Vector3(0,.83f,1.42f),new Vector3(.65f,1.6f,.1f),Quaternion.identity,"775136");
   }
  }
  sealed class CachedHouseArt {public Mesh mesh;public Material[] materials;}
  readonly Dictionary<string,CachedHouseArt> cachedHouseArt=new Dictionary<string,CachedHouseArt>();
  readonly List<Material> villageWindowGlass=new List<Material>();
  void AttachHouseArt(Transform root,string name,CachedHouseArt art){var visual=new GameObject("Blender "+name);visual.transform.SetParent(root,false);visual.AddComponent<MeshFilter>().sharedMesh=art.mesh;visual.AddComponent<MeshRenderer>().sharedMaterials=art.materials;}
  static bool IsHouseExterior(string name)=>name.StartsWith("cottage_",StringComparison.Ordinal)||name.EndsWith("_house",StringComparison.Ordinal)||name=="lot"||name=="construction";
  static bool HouseWindingInverted(Vector3[] vertices,Vector3[] normals,int[] triangles){
   // Compare face direction to the exported vertex normals. Ignore degenerate faces
   // and use a majority vote so bevels and small geometry do not dominate.
   int aligned=0,inverted=0;
   for(int i=0;i<triangles.Length;i+=3){
    int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
    Vector3 face=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);
    Vector3 expected=normals[a]+normals[b]+normals[c];
    if(face.sqrMagnitude<1e-16f||expected.sqrMagnitude<1e-8f)continue;
    float dot=Vector3.Dot(face.normalized,expected.normalized);
    if(dot>.1f)aligned++;else if(dot<-.1f)inverted++;
   }
   return inverted>aligned;
  }
  bool DetailedToolModel(string id,Transform root)=>LoadHouseMesh(root,id,"ToolArtV2/");
  bool LoadHouseMesh(Transform root,string name,string folder="HousingArt/"){
   string cacheKey=folder+name;
   if(cachedHouseArt.TryGetValue(cacheKey,out var cached)){AttachHouseArt(root,name,cached);return true;}
   string model=name,roof=null,accent=null;
   if(folder=="HousingArt/"){
    // Use the reviewed shells while retaining a distinct finish for each saved style.
    switch(name){
     case "new_player_house": model=newCottageArt[3];roof="a95c49";accent="bb7055";break;
     case "new_fisher_house": model=newCottageArt[1];roof="4d8491";accent="659ca4";break;
     case "new_gardener_house": case "new_entomologist_house": model=newCottageArt[2];roof="658254";accent="82996c";break;
     case "new_traveler_house": case "new_carpenter_house": model=newCottageArt[3];roof="795743";accent="986e51";break;
     case "new_cook_house": model=newCottageArt[1];roof="ae5e47";accent="c07754";break;
    }
   }
   bool interior=folder=="InteriorArt/";
   var asset=interior?GetInteriorAsset(folder+model):Resources.Load<TextAsset>(folder+model);if(asset==null)return false;
   Mesh mesh=null;
   try{using(var bytes=new MemoryStream(asset.bytes))
   using(var reader=new BinaryReader(interior?(Stream)new BufferedStream(new System.IO.Compression.GZipStream(bytes,System.IO.Compression.CompressionMode.Decompress),32768):bytes)){
    if(reader.ReadUInt32()!=0x45564831)throw new InvalidDataException("House magic");
    int count=reader.ReadInt32();if(count<1||count>64)throw new InvalidDataException("Palette");
    var colors=new Color[count];for(int k=0;k<count;k++)colors[k]=new Color(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),1).gamma;
    if(roof!=null){
     Color primary=C(model==newCottageArt[1]?"397b91":model==newCottageArt[2]?"e7ad3c":"c95140");
     Color highlight=C(model==newCottageArt[1]?"48859b":model==newCottageArt[2]?"f0c351":"db6851");
     for(int k=0;k<count;k++){
      if(((Vector4)(colors[k]-primary)).sqrMagnitude<.0006f)colors[k]=C(roof);
      else if(((Vector4)(colors[k]-highlight)).sqrMagnitude<.0006f)colors[k]=C(accent);
     }
    }
    int size=reader.ReadInt32();if(size<3||size>150000)throw new InvalidDataException("Vertices");
    var vertices=new Vector3[size];var normals=new Vector3[size];for(int k=0;k<size;k++){vertices[k]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());normals[k]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());}
    mesh=new Mesh{name=name,indexFormat=size<=65535?UnityEngine.Rendering.IndexFormat.UInt16:UnityEngine.Rendering.IndexFormat.UInt32};mesh.vertices=vertices;mesh.normals=normals;mesh.subMeshCount=count;
    bool exterior=folder=="CreativeArt/"||folder=="HousingArt/"&&IsHouseExterior(name);
    if(exterior){
     // EVH1 stores positions and normals. Project metre-scaled UVs for legacy and new meshes alike.
     var uv=new Vector2[size];
     for(int v=0;v<size;v++){
      var p=vertices[v];var n=normals[v];
      uv[v]=Mathf.Abs(n.y)>.70f?new Vector2(p.x,p.z):Mathf.Abs(n.x)>Mathf.Abs(n.z)?new Vector2(p.z,p.y):new Vector2(p.x,p.y);
     }
     mesh.uv=uv;
    }
    var interiorUV=interior?new Vector2[size]:null;
    var interiorIndices=interior?new List<int>():null;
    for(int k=0;k<count;k++){int len=reader.ReadInt32();if(len<0||len>900000||len%3!=0)throw new InvalidDataException("Triangles");var tri=new int[len];for(int j=0;j<len;j++){tri[j]=reader.ReadInt32();if(tri[j]<0||tri[j]>=size)throw new InvalidDataException("Index");}// EVH1 housing exporters rotate (x,y,z) to (x,z,-y), then reverse triangle order.
     // Restore outward-facing triangles for buildings, using their exported normals to
     // detect the winding; already-correct assets remain unchanged.
     if(folder=="ToolArtV2/"||(exterior&&HouseWindingInverted(vertices,normals,tri)))for(int j=0;j<tri.Length;j+=3){int temp=tri[j+1];tri[j+1]=tri[j+2];tri[j+2]=temp;}if(interior){
      Vector2 uv=HomePaletteUV(colors[k]);foreach(int v in tri)interiorUV[v]=uv;
      interiorIndices.AddRange(tri);
     }else mesh.SetTriangles(tri,k,false);}
    if(interior){
     mesh.subMeshCount=1;mesh.uv=interiorUV;mesh.SetTriangles(interiorIndices,0);mesh.UploadMeshData(true);
     var interiorArt=new CachedHouseArt{mesh=mesh,materials=new[]{homePaletteMaterial}};
     cachedHouseArt.Add(cacheKey,interiorArt);AttachHouseArt(root,name,interiorArt);owned.Add(mesh);return true;
    }
    mesh.RecalculateBounds();var materials=new Material[count];for(int k=0;k<count;k++){if(folder=="CreativeArt/"){
      Color col=colors[k];
      bool Near(string value)=>((Vector4)(col-C(value))).sqrMagnitude<.002f;
      string kind=Near("89664d")||Near("cfaa78")?"wood":Near("52635f")?"metal":Near("b5ada0")||Near("c1b6a0")||Near("a29888")?"stone":Near("efe4ce")?"linen":Near("b57560")?"ceramic":"plain";
      materials[k]=CottageMaterial("C"+ColorUtility.ToHtmlStringRGB(col)+"_"+kind);continue;
     }
     materials[k]=Copy("LandscapeLit");materials[k].SetColor("_BaseColor",colors[k]);materials[k].SetFloat("_Smoothness",.16f);if(exterior){var m=materials[k];m.enableInstancing=true;m.SetTexture("_BaseMap",SurfaceTexture("Plaster"));
      // All four reviewed shells use this palette entry exclusively for window panes.
      if(((Vector4)(colors[k]-C("415e58"))).sqrMagnitude<.0008f){
       m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",VillageLampColor*(VillageLampNight*2.4f));villageWindowGlass.Add(m);
      }
      if(m.HasProperty("_Surface"))m.SetFloat("_Surface",0);if(m.HasProperty("_AlphaClip"))m.SetFloat("_AlphaClip",0);if(m.HasProperty("_SrcBlend"))m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.One);if(m.HasProperty("_DstBlend"))m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.Zero);if(m.HasProperty("_ZWrite"))m.SetFloat("_ZWrite",1);if(m.HasProperty("_Cull"))m.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Back);m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");m.DisableKeyword("_ALPHATEST_ON");m.DisableKeyword("_ALPHAPREMULTIPLY_ON");m.SetOverrideTag("RenderType","Opaque");m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Geometry;}}
    var art=new CachedHouseArt{mesh=mesh,materials=materials};cachedHouseArt.Add(cacheKey,art);AttachHouseArt(root,name,art);owned.Add(mesh);return true;
   }}catch(Exception e){if(mesh!=null)Destroy(mesh);Debug.LogWarning("House model unavailable: "+e.Message);return false;}
  }
  void RefreshHouseLots(){foreach(var lot in houseLots)RenderHouseLot(lot);}
  void AssignResidentHouses(){
   foreach(var pair in npcActors){
    if(pair.Value.data.visitUntil!=0)continue;
    var lot=ReadyHouse(pair.Key);if(lot==null)continue;
    var actor=pair.Value;var door=HouseDoor(lot);door.y=Ground(door.x,door.z)+.025f;
    if(!Walkable(door))continue;
    if(!actor.data.routineHomeSet||GatherDistance(actor.data.routineHome,door)>.3f){actor.data.routineHome=door;actor.data.routineHomeSet=true;actor.routineTimer=0;actor.scheduleSlot=-1;}
   }
  }
  HouseLotSave[] CaptureHouseLots()=>houseLots.ToArray();
  void RestoreHouseLots(HouseLotSave[] saved){if(saved==null)return;foreach(var lot in saved){
   if(lot==null||float.IsNaN(lot.position.x)||float.IsNaN(lot.position.z)||Mathf.Abs(lot.position.x)>Extent||Mathf.Abs(lot.position.z)>Extent)continue;
   lot.interiorStyle=Mathf.Clamp(lot.interiorStyle,0,HomeStyleCount-1);lot.exteriorStyle=Mathf.Clamp(lot.exteriorStyle,0,ownHouseStyles.Length-1);
   lot.placedDay=Mathf.Clamp(lot.placedDay,1,day);lot.rotation=((lot.rotation%4)+4)%4;houseLots.Add(lot);RegisterHouseLot(lot);
  }}
 }
}
