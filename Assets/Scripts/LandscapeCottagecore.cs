using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int CottageFirst=BoatSailId+1,CottageCount=51,CottageLast=CottageFirst+CottageCount-1;
  static bool CottageItem(int id)=>id>=CottageFirst&&id<=CottageLast;
  static readonly string[] CottageNames={"Mesa de chá","Armário campestre","Macramê","Ursinho de pelúcia","Cristaleira","Balcão de madeira","Lareira clara","Prato de biscoitos","Telefone antigo","Garrafas decorativas","Cômoda elegante","Cesta de pães","Caixa musical","Mesa redonda","Arandela floral","Vaso terracota","Placa de acampamento","Mesa rústica","Sacola de compras","Aparador campestre","Cama de retalhos","Tigela de sopa","Casa de pássaros","Escrivaninha antiga","Tapete bordado","Cerca de troncos","Cortina divisória","Bolo de laranja","Difusor de aromas","Caixa de abelhas","Bonsai","Bonsai florido","Pilha de livros","Estante de livros","Relógio redondo","Vela decorativa","Despertador","Rádio retrô","Varal de roupas","Cadeira dobrável","Cadeira almofadada","Cafeteira retrô","Lareira de tijolos","Barraca de feira","Caixote de feira","Poste de globo","Cerca viva","Piso de pedras","Banco verde","Buquê de flores","Pilha de lenha"};
  static readonly string[] CottageKeys={"cottage_tea_table","cottage_wardrobe","cottage_macrame","cottage_teddy","cottage_cupboard","cottage_counter","cottage_fireplace","cottage_scones","cottage_telephone","cottage_bottles","cottage_dresser","cottage_bread_basket","cottage_music_box","cottage_round_table","cottage_sconce","cottage_planter","cottage_camp_sign","cottage_wood_table","cottage_grocery_bag","cottage_lowboard","cottage_patchwork_bed","cottage_soup","cottage_birdhouse","cottage_bureau","cottage_rug","cottage_log_fence","cottage_curtain","cottage_cake","cottage_diffuser","cottage_bee_box","cottage_bonsai","cottage_cherry_bonsai","cottage_books","cottage_bookcase","cottage_wall_clock","cottage_candle","cottage_alarm_clock","cottage_radio","cottage_clothesline","cottage_director_chair","cottage_chair_cushion","cottage_coffee_machine","cottage_brick_fireplace","cottage_market_stall","cottage_market_crate","cottage_globe_lamp","cottage_hedge","cottage_paving","cottage_picnic_bench","cottage_flower_bouquet","cottage_firewood"};
  static readonly Vector2[] CottageHalf={new Vector2(0.725f,0.400f),new Vector2(0.525f,0.290f),new Vector2(0.390f,0.120f),new Vector2(0.300f,0.280f),new Vector2(0.525f,0.250f),new Vector2(0.520f,0.350f),new Vector2(0.690f,0.325f),new Vector2(0.240f,0.240f),new Vector2(0.225f,0.175f),new Vector2(0.270f,0.175f),new Vector2(0.535f,0.275f),new Vector2(0.350f,0.210f),new Vector2(0.280f,0.210f),new Vector2(0.480f,0.480f),new Vector2(0.200f,0.175f),new Vector2(0.210f,0.210f),new Vector2(0.465f,0.135f),new Vector2(0.640f,0.410f),new Vector2(0.230f,0.200f),new Vector2(0.700f,0.240f),new Vector2(0.650f,0.950f),new Vector2(0.240f,0.240f),new Vector2(0.260f,0.260f),new Vector2(0.480f,0.285f),new Vector2(0.750f,0.550f),new Vector2(0.575f,0.125f),new Vector2(0.625f,0.140f),new Vector2(0.325f,0.210f),new Vector2(0.135f,0.135f),new Vector2(0.375f,0.325f),new Vector2(0.315f,0.250f),new Vector2(0.350f,0.280f),new Vector2(0.225f,0.175f),new Vector2(0.560f,0.200f),new Vector2(0.250f,0.125f),new Vector2(0.160f,0.160f),new Vector2(0.260f,0.135f),new Vector2(0.320f,0.150f),new Vector2(0.860f,0.225f),new Vector2(0.320f,0.310f),new Vector2(0.310f,0.325f),new Vector2(0.275f,0.230f),new Vector2(0.690f,0.325f),new Vector2(0.850f,0.520f),new Vector2(0.350f,0.265f),new Vector2(0.240f,0.240f),new Vector2(0.650f,0.260f),new Vector2(0.500f,0.500f),new Vector2(0.725f,0.270f),new Vector2(0.240f,0.240f),new Vector2(0.330f,0.235f)};
  static bool CottageWalkable(int id)=>id==CottageFirst+7||id==CottageFirst+11||id==CottageFirst+21||id==CottageFirst+24||id==CottageFirst+27||id==CottageFirst+47;
  readonly Dictionary<string,Material> cottageMaterials=new Dictionary<string,Material>();
  void InitCottageIcons(){foreach(var key in System.Linq.Enumerable.Concat(CottageKeys,creativeKeys)){var a=Resources.Load<TextAsset>("CottageIcons/"+key);if(a==null)continue;var t=new Texture2D(2,2,TextureFormat.RGBA32,false);if(t.LoadImage(a.bytes,false)){t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;gatherIcons[key]=t;owned.Add(t);}else Destroy(t);}}
  Material CottageMaterial(string name){
   if(cottageMaterials.TryGetValue(name,out var cached))return cached;
   var m=Copy("LandscapeLit");string hex=name.Length>=7&&name[0]=='C'?name.Substring(1,6):"bb9568";
   Color color;if(!ColorUtility.TryParseHtmlString("#"+hex,out color))color=Color.white;
   m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.24f);
   string kind=name.Length>8?name.Substring(8):"plain";
   m.enableInstancing=true;
   if(kind=="wood")m.SetColor("_BaseColor",Color.Lerp(color,C("89664d"),.18f));
   var texture=Resources.Load<Texture2D>("CottageArt/Textures/"+kind+"_v2");
   if(texture==null)texture=Resources.Load<Texture2D>("CottageArt/Textures/"+kind);
   if(texture!=null&&m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",texture);
   if(kind=="metal"){m.SetFloat("_Metallic",.45f);m.SetFloat("_Smoothness",.55f);}
   else if(kind=="ceramic")m.SetFloat("_Smoothness",.48f);
   else if(kind=="linen"||kind=="bread"||kind=="soil")m.SetFloat("_Smoothness",.08f);
   cottageMaterials[name]=m;return m;
  }
  void RenderCottage(int id,Transform root){
   string key=CottageKeys[id-CottageFirst];var prefab=Resources.Load<GameObject>("CottageArt/"+key);
   if(prefab==null){Debug.LogError("Missing cottage asset "+key);return;}
   // FBX imports can carry the Blender-to-Unity axis conversion on their root.
   // Keep that rotation/scale; the placement parent already supplies the player's yaw.
   var obj=Instantiate(prefab,root,false);obj.transform.localPosition=Vector3.zero;
   float bottom=float.PositiveInfinity;
   foreach(var mf in obj.GetComponentsInChildren<MeshFilter>(true)){
    if(mf.sharedMesh==null)continue;
    var bounds=mf.sharedMesh.bounds;
    var toRoot=root.worldToLocalMatrix*mf.transform.localToWorldMatrix;
    for(int x=0;x<2;x++)for(int y=0;y<2;y++)for(int z=0;z<2;z++){
     var corner=new Vector3(x==0?bounds.min.x:bounds.max.x,y==0?bounds.min.y:bounds.max.y,z==0?bounds.min.z:bounds.max.z);
     bottom=Mathf.Min(bottom,toRoot.MultiplyPoint3x4(corner).y);
    }
   }
   if(!float.IsInfinity(bottom)&&!float.IsNaN(bottom))obj.transform.localPosition=Vector3.up*(-bottom);
   foreach(var col in obj.GetComponentsInChildren<Collider>())col.enabled=false;
   foreach(var rr in obj.GetComponentsInChildren<MeshRenderer>()){var ms=rr.sharedMaterials;for(int i=0;i<ms.Length;i++)ms[i]=CottageMaterial(ms[i]!=null?ms[i].name:"Cbb9568_plain");rr.sharedMaterials=ms;}
  }
 }
}
