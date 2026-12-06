using System.Collections.Generic;
using System;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const string GardenerId="evergrove.gardener";
  int harvested;
  float carrotBuff,potatoBuff;
  bool gardenShop;
  readonly int[] gardenPrices={18,27,35,42,40,55,24};
  int FarmSeedId(int c)=>c<4?3+c:40+c-4;
  int FarmProduceId(int c)=>c<4?7+c:43+c-4;
  int FarmSeedIndex(int id)=>id>=3&&id<=6?id-3:id>=40&&id<=42?id-36:-1;
  void TickFarmBuffs(float dt){
   if(carrotBuff>0){carrotBuff=Mathf.Max(0,carrotBuff-dt);if(carrotBuff==0)NotifyGather("O efeito da cenoura acabou.");}
   if(potatoBuff>0){potatoBuff=Mathf.Max(0,potatoBuff-dt);if(potatoBuff==0)NotifyGather("O efeito da batata acabou.");}
  }
  bool FarmItemUsable(int id)=>id==SaplingId||id==SaladId||id==StewId||id==HoneyId||id>=52&&id<=56||id==51||id==7||id==8||id==9||id==10||id==43||id==44||id==46||id==47||id==48||id==49;
  string FarmUseLabel(int id)=>id==SaplingId?"Plantar broto":id==SaladId||id==StewId||id==HoneyId?"Consumir":id==52?"Beber água de coco":id==53?"Fazer tábuas ×3 (bancada)":id==54?"Preparar fertilizante (bancada)":id==55?"Fazer floreira (bancada)":id==56?"Trocar cobre por 25 folhas":id==51?"Comer cogumelo":id==10?"Preparar lanche":id==8?"Moer trigo":id==43?"Fazer isca":id==44?"Presentear":id==46?"Fertilizar":id==47?"Fazer pão":id==49?"Usar isca":id==48?"Comer pão":"Comer";
  Rect FarmUseRect(Rect p)=>new Rect(p.x+10,p.yMax-28,p.width-20,26);
  void UseFarmItem(int id){
   if(!FarmItemUsable(id)||ItemCount(id)<=0)return;
   if(id==SaplingId){if(PlantSapling())inventoryOpen=false;return;}
   if(id==SaladId||id==StewId||id==HoneyId){SetCount(id,ItemCount(id)-1);if(id==SaladId)carrotBuff=Mathf.Max(carrotBuff,180);else if(id==StewId){carrotBuff=Mathf.Max(carrotBuff,180);potatoBuff=Mathf.Max(potatoBuff,180);}else carrotBuff=Mathf.Max(carrotBuff,90);NotifyGather("Energia renovada!");}
   else if(id==52){SetCount(id,ItemCount(id)-1);carrotBuff=Mathf.Max(carrotBuff,90);NotifyGather("Água de coco: corrida +25% por 90 segundos!");}
   else if(id>=53&&id<=55){
    if(!BenchNearby()){NotifyGather("Aproxime-se da bancada de trabalho");return;}
    int output=id==53?32:id==54?46:35,amount=id==53?3:1;
    SetCount(id,ItemCount(id)-1);if(!AddItem(output,amount)){SetCount(id,ItemCount(id)+1);SyncBag();NotifyGather("Mochila cheia");return;}
    NotifyGather("Fabricado: "+StackName(output));
   }else if(id==56){
    if(!BenchNearby()){NotifyGather("Aproxime-se da bancada para trocar cobre");return;}
    if(leaves>int.MaxValue-25)return;SetCount(id,ItemCount(id)-1);leaves+=25;NotifyGather("Cobre trocado: +25 folhas");
   }else if(id==51){SetCount(id,ItemCount(id)-1);carrotBuff=Mathf.Max(carrotBuff,240);NotifyGather("Cogumelo luminoso: corrida +25% por 4 minutos!");}
   else if(id==7||id==9){SetCount(id,ItemCount(id)-1);if(id==7)carrotBuff=180;else potatoBuff=180;NotifyGather(id==7?"Corrida +25% por 3 minutos!":"Força aumentada por 3 minutos!");}
   else if(id==10){
    if(!BenchNearby()||ItemCount(48)<1){NotifyGather("Prepare um pão e aproxime-se da bancada");return;}
    SetCount(10,ItemCount(10)-1);SetCount(48,ItemCount(48)-1);carrotBuff=Mathf.Max(carrotBuff,120);NotifyGather("Lanche de tomate: corrida +25% por 2 minutos!");
   }else if(id==8||id==47||id==43){
    if(!BenchNearby()){NotifyGather("Aproxime-se da bancada de trabalho");return;}
    int result=id==8?47:id==47?48:49;int count=id==43?3:1;
    SetCount(id,ItemCount(id)-1);if(!AddItem(result,count)){SetCount(id,ItemCount(id)+1);SyncBag();NotifyGather("Mochila cheia");return;}NotifyGather("Fabricado: "+StackName(result));
   }else if(id==49){
    if(fishingBait>=999){NotifyGather("Limite de iscas atingido");return;}SetCount(id,ItemCount(id)-1);fishingBait++;NotifyGather("Isca especial pronta para a pesca");
   }else if(id==44){
    var a=NearbyNpc(true);if(a==null||!IsLivingResident(a.data.id)){NotifyGather("Aproxime-se de um morador");return;}
    if(a.data.lastGiftDay==day||a.data.friendship>=10){NotifyGather("Já presenteou hoje ou amizade máxima");return;}
    a.data.lastGiftDay=day;a.data.friendship=Mathf.Min(10,a.data.friendship+2);SetCount(id,ItemCount(id)-1);NotifyGather("Presente entregue! Amizade +2");
   }else if(id==46){
    if((!farm.TryGetValue(TargetCell(),out var f)&&!farm.TryGetValue(FeetCell(),out f))||f.crop<0||f.fertilized||f.growth>=CropDays(f.crop)){NotifyGather("Vire-se para uma plantação em crescimento");return;}
    f.fertilized=true;SetCount(id,ItemCount(id)-1);RenderPlot(f);NotifyGather("Fertilizante aplicado");
   }else if(id==48){SetCount(id,ItemCount(id)-1);carrotBuff=Mathf.Max(carrotBuff,60);NotifyGather("Pão: corrida +25% por 1 minuto");}
   SyncBag();SaveRoots();PlayGather(pickupClip);if(ItemCount(id)==0)inventorySelected=-1;
  }
  void DrawFarmBuffs(float x,float y){
   if(carrotBuff<=0&&potatoBuff<=0)return;
   float yy=y+108;UiBox(new Rect(x,yy,204,30),UiPanelColor,8);
   UiLabel(new Rect(x+6,yy,192,30),(carrotBuff>0?"Corrida "+Mathf.CeilToInt(carrotBuff)+"s ":"")+(potatoBuff>0?"Força "+Mathf.CeilToInt(potatoBuff)+"s":""),uiSmall);
  }
  bool FlowerAttracts(Vector3 p){
   foreach(var obj in placedCrafts)if(obj.id==35&&GatherDistance(obj.position,p)<4f)return UnityEngine.Random.value<.65f;
   foreach(var f in farm.Values)if(f.crop==6&&f.growth>=CropDays(6)&&GatherDistance(CellPoint(new Vector2Int(f.x,f.z)),p)<4f)return UnityEngine.Random.value<.75f;
   return false;
  }
  string[] GardenDialogue(NpcActor a){
   var s=a.data;if(s.lastTalkDay!=day)s.friendship=Mathf.Min(10,s.friendship+1);s.lastTalkDay=day;s.met=true;s.talkCount++;
   if(Rainy)return new[]{"A chuva já está regando seus canteiros!","Quer negociar algumas sementes?"};
   return new[]{new[]{"Batatas fortalecem os braços. Cenouras ajudam a correr!","Tomates e morangos crescem novamente depois da colheita.","Milho vira isca na bancada. Flores atraem borboletas."}[day%3],"Quer negociar?"};
  }
  void OpenGardenShop(){OpenFishingShop();gardenShop=true;}
  int GardenRows=>fishingShopTab==0?7:8;
  Rect GardenRow(Rect p,int i){float h=Mathf.Min(39,(p.height-155)/8);return new Rect(p.x+16,p.y+108+i*h,p.width-32,h-2);}
  Rect GardenAction(Rect r)=>new Rect(r.xMax-90,r.y+2,86,r.height-4);
  int GardenItem(int i)=>fishingShopTab==0?FarmProduceId(i):i==7?46:FarmSeedId(i);
  int GardenPrice(int i)=>fishingShopTab==0?gardenPrices[i]:i==7?25:Mathf.Max(5,gardenPrices[i]/3);
  void GardenShopPointer(Vector2 screen){
   var q=GatherGuiPoint(screen);var p=FishingShopPanel();
   if(FishingShopClose(p).Contains(q)||!p.Contains(q)){CloseFishingShop();return;}
   for(int i=0;i<2;i++)if(FishingShopTab(p,i).Contains(q)){fishingShopTab=i;return;}
   for(int i=0;i<GardenRows;i++)if(GardenAction(GardenRow(p,i)).Contains(q)){
    int id=GardenItem(i),price=GardenPrice(i);
    if(fishingShopTab==0){if(ItemCount(id)<1||leaves>int.MaxValue-price){fishingShopMessage="Não é possível vender.";return;}SetCount(id,ItemCount(id)-1);leaves+=price;}
    else{if(leaves<price||!AddItem(id,1)){fishingShopMessage="Folhas insuficientes ou mochila cheia.";return;}leaves-=price;}
    SyncBag();SaveRoots();PlayGather(pickupClip);fishingShopMessage=(fishingShopTab==0?"Vendido: ":"Comprado: ")+StackName(id);return;
   }
  }
  void DrawGardenShop(){
   var p=FishingShopPanel();UiScrim();UiPanel(p);
   UiLabel(new Rect(p.x+20,p.y+8,p.width-250,42),"Jardineiro",uiHeading);UiLabel(new Rect(p.xMax-200,p.y+8,150,42),leaves+" folhas",uiLabel);UiClose(new Vector2(p.xMax-30,p.y+28));
   for(int i=0;i<2;i++){var tab=FishingShopTab(p,i);UiTile(tab,fishingShopTab==i);UiLabel(tab,i==0?"Vender colheita":"Comprar sementes",uiRun);}
   for(int i=0;i<GardenRows;i++){var r=GardenRow(p,i);int id=GardenItem(i),price=GardenPrice(i);UiTile(r);GatherIcon(StackIcon(id),new Vector2(r.x+18,r.center.y),r.height*.8f);
    UiLabel(new Rect(r.x+38,r.y,r.width-220,r.height),StackName(id)+" ×"+ItemCount(id),uiSmall);
    UiLabel(new Rect(r.xMax-180,r.y,85,r.height),price+" folhas",uiSmall);
    var a=GardenAction(r);UiTile(a,true);UiLabel(a,fishingShopTab==0?"Vender":"Comprar",uiDarkCenter);}
   UiLabel(new Rect(p.x+16,p.yMax-34,p.width-32,26),fishingShopMessage,uiSmall);
  }
  // Shared, vertex-coloured crop meshes: seven species, four growth stages.
  // Leaves are folded silhouettes, not scaled spheres. Each plot uses one renderer.
  readonly Mesh[,] cropMeshes=new Mesh[7,4];
  Material cropMaterial;
  sealed class CropMeshBuilder {
   readonly List<Vector3> vertices=new List<Vector3>();
   readonly List<Color> colors=new List<Color>();
   readonly List<Vector2> uv=new List<Vector2>();
   readonly List<int> tris=new List<int>();
   static Color Tint(string hex){var c=C(hex);return QualitySettings.activeColorSpace==ColorSpace.Linear?c.linear:c;}
   int Add(Vector3 p,Color color){int i=vertices.Count;vertices.Add(p);colors.Add(color);uv.Add(new Vector2(0,Mathf.Clamp01(p.y/.75f)));return i;}
   void Tri(int a,int b,int c){tris.Add(a);tris.Add(b);tris.Add(c);}
   void Quad(int a,int b,int c,int d){Tri(a,b,c);Tri(a,c,d);}
   static Vector3 Dir(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
   public void Stem(Vector3 start,Vector3 end,float radius,string hex){
    Vector3 axis=(end-start).normalized;
    Vector3 side=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;
    Vector3 up=Vector3.Cross(axis,side);var col=Tint(hex);int k=vertices.Count;
    for(int j=0;j<2;j++)for(int i=0;i<5;i++){float a=i*Mathf.PI*2/5;Add((j==0?start:end)+(side*Mathf.Cos(a)+up*Mathf.Sin(a))*radius*(j==0?1:.62f),col);}
    for(int i=0;i<5;i++){int n=(i+1)%5;Quad(k+i,k+n,k+5+n,k+5+i);}
    Tri(k,k+2,k+1);Tri(k,k+3,k+2);Tri(k,k+4,k+3);
    Tri(k+5,k+6,k+7);Tri(k+5,k+7,k+8);Tri(k+5,k+8,k+9);
   }
   public void Leaf(Vector3 root,float angle,float length,float width,float rise,string dark,string light){
    var d=Dir(angle);var side=new Vector3(-d.z,0,d.x);var lo=Tint(dark);var hi=Tint(light);
    int a=Add(root,lo),b=Add(root+d*length*.43f+side*width+Vector3.up*rise*.4f,lo),
     c=Add(root+d*length*.48f+Vector3.up*(rise*.55f+width*.32f),hi),
     e=Add(root+d*length*.43f-side*width+Vector3.up*rise*.4f,lo),
     tip=Add(root+d*length+Vector3.up*rise,hi);
    Tri(a,b,c);Tri(b,tip,c);Tri(a,c,e);Tri(c,tip,e);
   }
   public void Fruit(Vector3 center,Vector3 size,string dark,string light,int sides=7,float taper=1){
    int k=vertices.Count;var lo=Tint(dark);var hi=Tint(light);
    int bottom=Add(center-Vector3.up*size.y,lo);
    for(int r=0;r<2;r++)for(int i=0;i<sides;i++){
     float angle=i*Mathf.PI*2/sides;float width=r==0?.73f*taper:1;
     var p=center+new Vector3(Mathf.Cos(angle)*size.x*width,(r==0?-.40f:.35f)*size.y,Mathf.Sin(angle)*size.z*width);
     Add(p,Color.Lerp(lo,hi,(r==0?.28f:.72f)+.18f*Mathf.Cos(angle)));
    }
    int top=Add(center+Vector3.up*size.y,hi);
    for(int i=0;i<sides;i++){int n=(i+1)%sides;Tri(bottom,k+1+i,k+1+n);Quad(k+1+i,k+1+sides+i,k+1+sides+n,k+1+n);Tri(top,k+1+sides+n,k+1+sides+i);}
   }
   public Mesh Build(string name){
    var m=new Mesh{name=name};m.SetVertices(vertices);m.SetColors(colors);m.SetUVs(0,uv);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();
    var bounds=m.bounds;bounds.Expand(.08f);m.bounds=bounds;m.UploadMeshData(true);return m;
   }
  }
  Mesh CropMesh(int crop,int stage){
   if(cropMeshes[crop,stage]!=null)return cropMeshes[crop,stage];
   var m=new CropMeshBuilder();float scale=new[]{.35f,.62f,.83f,1f}[stage];bool ripe=stage==3;
   Vector3 P(float x,float y,float z)=>new Vector3(x,y,z)*scale;
   void Leaf(Vector3 p,float a,float l,float w,float h,string dark="387344",string light="83ad52")=>m.Leaf(p,a,l*scale,w*scale,h*scale,dark,light);
   void Fruit(Vector3 p,float x,float y,float z,string dark,string light,int sides=7,float taper=1)=>m.Fruit(p,new Vector3(x,y,z)*scale,dark,light,sides,taper);
   void Stem(Vector3 a,Vector3 b,float r=.014f,string col="578542")=>m.Stem(a,b,r*scale,col);
   float Ang(int i,int n)=>i*Mathf.PI*2/n+.28f;
   // 0 carrot: divided feathery tops and visible orange shoulders.
   if(crop==0){
    for(int j=0;j<3;j++){float a=Ang(j,3);var root=P(.19f*Mathf.Cos(a),.025f,.19f*Mathf.Sin(a));
     if(ripe)Fruit(root,.065f,.065f,.065f,"b95825","f2a34a",6,.55f);
     for(int i=0;i<4;i++){float b=Ang(i,4)+a;Leaf(root,b,.19f,.045f,.25f,"397940","8bb653");Leaf(root+P(0,.09f,0),b+.42f,.105f,.026f,.12f);}
    }
   // 1 wheat: slender stalks, long blades and golden paired grain heads.
   }else if(crop==1){
    for(int i=0;i<5;i++){float a=Ang(i,5);var root=P(Mathf.Cos(a)*.18f,0,Mathf.Sin(a)*.18f);var top=root+P(.025f*Mathf.Cos(a),.56f+(i%3)*.035f,.025f*Mathf.Sin(a));
     Stem(root,top,.012f,ripe?"b39243":"578542");
     Leaf(root+P(0,.08f,0),a,.19f,.024f,.23f,"6b9044","a1bc58");
     Leaf(root+P(0,.22f,0),a+2.5f,.13f,.022f,.18f,"6b9044","a1bc58");
     if(ripe)for(int k=0;k<3;k++){float b=a+k*2.4f;var p=top-P(0,k*.047f,0);Fruit(p+P(.022f*Mathf.Cos(b),0,.022f*Mathf.Sin(b)),.036f,.047f,.034f,"b68a33","edca6d",5,.64f);}
    }
   // 2 potato: rounded leafy mound; small flowers before maturity.
   }else if(crop==2){
    for(int j=0;j<3;j++){float a=Ang(j,3);var root=P(.12f*Mathf.Cos(a),0,.12f*Mathf.Sin(a));var top=root+P(.05f*Mathf.Cos(a),.29f,.05f*Mathf.Sin(a));Stem(root,top);
     for(int k=0;k<5;k++)Leaf(root+P(0,.075f+k*.035f,0),a+k*2.4f,.20f,.067f,.09f,"397647","79a65a");
     if(stage>=2){Fruit(top,.042f,.026f,.042f,"b3a6db","f1e5f5",5);Fruit(top+P(0,.021f,0),.018f,.012f,.018f,"b89139","f1ce64",5);}
    }
   // 3 tomato: branching stems, red fruit clusters and green calyx.
   }else if(crop==3){
    var top=P(0,.62f,0);Stem(Vector3.zero,top,.023f);
    for(int i=0;i<5;i++){float a=Ang(i,5);var root=P(0,.14f+i*.075f,0);var end=root+P(.16f*Mathf.Cos(a),.06f,.16f*Mathf.Sin(a));Stem(root,end,.010f);
     Leaf(end,a,.19f,.062f,.07f);Leaf(end,a+1.6f,.12f,.040f,.08f);
     if(ripe&&i<4){var p=end-P(0,.075f,0);Fruit(p,.078f,.072f,.078f,"a93c35","e66c4c");for(int j=0;j<4;j++)Leaf(p+P(0,.058f,0),Ang(j,4),.063f,.015f,.004f);}
    }
   // 4 corn: tall central stalks, broad folded leaves and golden ears.
   }else if(crop==4){
    for(int j=0;j<2;j++){float a=Ang(j,2);var root=P(.15f*Mathf.Cos(a),0,.15f*Mathf.Sin(a));var top=root+P(0,.75f,0);Stem(root,top,.024f);
     for(int i=0;i<5;i++)Leaf(root+P(0,.10f+i*.11f,0),a+i*2.5f,.25f,.048f,.16f,"427e42","9dbb5c");
     if(ripe){var p=root+P(.095f*Mathf.Cos(a),.44f,.095f*Mathf.Sin(a));Fruit(p,.063f,.15f,.063f,"bc8e31","f1cc5b",8,.76f);Leaf(p-P(0,.12f,0),a+.5f,.10f,.041f,.25f);Leaf(p-P(0,.10f,0),a+2.7f,.09f,.036f,.20f);
      for(int i=0;i<4;i++)Leaf(top,a+i*1.55f,.065f,.014f,.085f,"aa9246","e5c66e");}
    }
   // 5 strawberry: low rosette, hanging tapered berries and contrasting seeds.
   }else if(crop==5){
    for(int j=0;j<3;j++){float a=Ang(j,3);var root=P(.13f*Mathf.Cos(a),0,.13f*Mathf.Sin(a));var top=root+P(0,.18f,0);Stem(root,top,.012f);
     for(int k=0;k<3;k++){float b=a+k*2.1f;Leaf(top,b,.17f,.063f,.08f,"397b45","83af59");Leaf(top,b+.52f,.11f,.037f,.03f);}
     if(ripe){var p=top+P(.10f*Mathf.Cos(a),-.075f,.10f*Mathf.Sin(a));Fruit(p,.073f,.09f,.073f,"b82f42","ee5d61",7,.40f);for(int k=0;k<4;k++)Leaf(p+P(0,.066f,0),Ang(k,4),.052f,.014f,.004f);for(int k=0;k<5;k++){float b=Ang(k,5);Fruit(p+P(.064f*Mathf.Cos(b),.015f,.064f*Mathf.Sin(b)),.007f,.009f,.007f,"ddba71","fae5ae",4);}}
    }
   // 6 flower: distinct cream petals and golden centers, not generic foliage.
   }else{
    for(int j=0;j<3;j++){float a=Ang(j,3);var root=P(.15f*Mathf.Cos(a),0,.15f*Mathf.Sin(a));var top=root+P(0,.32f+j*.045f,0);Stem(root,top,.012f);
     Leaf(root+P(0,.075f,0),a,.15f,.035f,.12f);Leaf(root+P(0,.15f,0),a+2.3f,.13f,.032f,.09f);
     if(stage>=2){for(int i=0;i<6;i++)Leaf(top,Ang(i,6),.095f,.041f,.014f,"d9c49b","fff2cb");Fruit(top+P(0,.018f,0),.039f,.024f,.039f,"bd8e38","f4cc64",7);}
    }
   }
   var mesh=m.Build("Crop "+crop+" stage "+stage);cropMeshes[crop,stage]=mesh;owned.Add(mesh);return mesh;
  }
  void RenderCropMesh(FarmPlot f,int stage){
   if(cropMaterial==null){
    cropMaterial=Copy("LandscapeFoliage");cropMaterial.SetColor("_BaseColor",Color.white);cropMaterial.SetFloat("_GrassMode",0);cropMaterial.SetFloat("_WhiteBaseMap",1);cropMaterial.SetFloat("_CropMode",1);cropMaterial.SetFloat("_Wind",.023f);cropMaterial.enableInstancing=true;
   }
   if(f.visual==null){
    f.visual=Pivot("Crop",landscape,CellPoint(new Vector2Int(f.x,f.z)));
    f.visual.localRotation=Quaternion.Euler(0,Mathf.Abs((f.x*31+f.z*17)%4)*90,0);
    f.visual.gameObject.AddComponent<MeshFilter>();
    var r=f.visual.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=cropMaterial;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=true;
   }
   f.visual.position=CellPoint(new Vector2Int(f.x,f.z));
   var filter=f.visual.GetComponent<MeshFilter>();var mesh=CropMesh(f.crop,stage);if(filter.sharedMesh!=mesh)filter.sharedMesh=mesh;
  }
  bool FarmModel(string id,Transform parent){
   var prefab=Resources.Load<GameObject>((id=="iron_axe"||id=="iron_pick"||id=="iron_hoe"?"IronArt/":"FarmArt/")+id);if(prefab==null)return false;
   // FBX roots may carry the Blender Z-up to Unity Y-up conversion. Keep it.
   var o=Instantiate(prefab,parent,false);o.transform.localPosition=Vector3.zero;
   foreach(var col in o.GetComponentsInChildren<Collider>())col.enabled=false;
   foreach(var r in o.GetComponentsInChildren<MeshRenderer>()){
    var ms=r.sharedMaterials;for(int i=0;i<ms.Length;i++){string n=ms[i]!=null?ms[i].name:"";string hex=n.Length>=7&&n[0]=='C'?n.Substring(1,6):"739b50";ms[i]=AvatarMaterial(hex);}r.sharedMaterials=ms;
   }return true;
  }
  void InitFarmIcons(){
   ItemArt("event_star",p=>{p.Poly("f6c86b",50,8,62,37,92,40,69,59,75,90,50,72,25,90,31,59,8,40,38,37);p.Poly("fff3bb",50,18,59,42,50,64,41,42);});
   ItemArt("event_mushroom",p=>{p.Box(43,48,14,37,"b3d7c7");p.Ell(50,42,36,25,"61bfbf");p.Ell(50,31,18,9,"b5f2e2");p.Ell(29,43,5,5,"e4f9d2");p.Ell(67,39,6,5,"e4f9d2");});
   SeedArt("seed_corn","e2bc53",1);SeedArt("seed_berry","d16e65",3);SeedArt("seed_flower","e1ac74",0);
   ItemArt("corn",p=>{p.Ell(50,47,19,34,"e5bf56",-18);for(int j=0;j<5;j++)for(int i=0;i<3;i++)p.Ell(39+i*9,26+j*10,4,5,"f6d779");p.Poly("6e9950",25,44,44,67,59,86,35,77);});
   ItemArt("berry",p=>{p.Poly("d95c57",20,35,36,24,62,24,81,36,71,62,50,88,29,63);p.Poly("649848",28,24,43,31,51,13,59,30,76,24,63,40,43,38);for(int j=0;j<3;j++)for(int i=0;i<3;i++)p.Ell(35+i*13,44+j*10,2,3,"f5d0a2");});
   ItemArt("flower",p=>{p.Line(50,53,50,88,5,"60934a");for(int i=0;i<6;i++){float a=i*Mathf.PI/3;p.Ell(50+Mathf.Cos(a)*18,40+Mathf.Sin(a)*18,13,13,"f6dfb3");}p.Ell(50,40,12,12,"d9ac49");});
   ItemArt("fertilizer",p=>{p.Poly("b99064",20,20,78,20,84,81,16,81);p.Box(24,36,52,29,"e5d6ad");p.Ell(49,50,12,9,"698d4f");});
   ItemArt("flour",p=>{p.Poly("d3bd95",22,19,75,19,82,82,17,82);p.Ell(49,55,20,14,"f3e6ce");});
   ItemArt("bread",p=>{p.Ell(50,54,35,26,"b98145",-15);p.Line(34,37,45,51,4,"f4d29a");p.Line(51,30,62,44,4,"f4d29a");});
   ItemArt("bait_farm",p=>{p.Ell(50,52,31,23,"b9905e");for(int i=0;i<5;i++)p.Ell(29+i*10,47+i%2*10,5,6,"edce72");});
   foreach(string key in new[]{"seed_carrot","seed_wheat","seed_potato","seed_tomato","seed_corn","seed_berry","seed_flower","carrot","wheat","potato","tomato","corn","berry","flower","fertilizer","flour","bread","bait_farm","hoe","water","shovel"}){
    var asset=Resources.Load<TextAsset>("FarmIcons/"+key);if(asset==null)continue;
    var t=new Texture2D(2,2,TextureFormat.RGBA32,false);if(t.LoadImage(asset.bytes,false)){t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;gatherIcons[key]=t;owned.Add(t);}else Destroy(t);
   }
  }
 }
}
