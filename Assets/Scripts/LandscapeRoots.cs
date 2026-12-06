using System;
using System.Collections.Generic;
using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  // Stack ids: existing resources 0-2, seeds 3-6, harvested produce 7-10, bench 11.
  readonly string[] itemNames={"Troncos","Gravetos","Pedras","Semente de cenoura","Semente de trigo","Semente de batata","Semente de tomate","Cenoura","Trigo","Batata","Tomate","Bancada","Lambari","Carpa","Perca","Truta","Sardinha","Atum","Borboleta amarela","Borboleta azul","Libélula","Besouro","Joaninha","Libélula dourada"};
  readonly string[] itemIcons={"log","branch","stone","seed_carrot","seed_wheat","seed_potato","seed_tomato","carrot","wheat","potato","tomato","bench","fish_lambari","fish_carp","fish_perch","fish_trout","fish_sardine","fish_tuna","bug_yellow","bug_blue","bug_dragon","bug_beetle","bug_lady","bug_gold"};
  const int IronId=37,HouseLotId=38,SleepingBagId=39,WeatherRadioId=87,CopperId=56,MaxStackId=StoneSwordId;
  readonly string[] recipes={"Enxada","Regador","Pá","Bancada","Semente de cenoura","Semente de trigo","Semente de batata","Semente de tomate","Vara de pesca","Rede de insetos","Tábuas","Corda","Banquinho","Floreira","Cerca","Lote de casa","Saco de dormir","Machado inicial","Picareta inicial","Machado de ferro","Picareta de ferro","Enxada de ferro","Banco de praça","Poste de luz","Fonte de pedra","Placa de madeira","Vaso de flores","Kit de ponte de madeira","Cama de madeira","Cadeira","Mesa","Sofá","Estante","Luminária","Lote da minha casa","Kit de píer de madeira","Tecido","Bandeira pirata","Baú do tesouro falso","Canoa","Previsão do tempo","Mural de pedidos","Isca artesanal","Mesa de chá","Armário campestre","Macramê","Ursinho de pelúcia","Cristaleira","Balcão de madeira","Lareira clara","Prato de biscoitos","Telefone antigo","Garrafas decorativas","Cômoda elegante","Cesta de pães","Caixa musical","Mesa redonda","Arandela floral","Vaso terracota","Placa de acampamento","Mesa rústica","Sacola de compras","Aparador campestre","Cama de retalhos","Tigela de sopa","Casa de pássaros","Escrivaninha antiga","Tapete bordado","Cerca de troncos","Cortina divisória","Bolo de laranja","Difusor de aromas","Caixa de abelhas","Bonsai","Bonsai florido","Pilha de livros","Estante de livros","Relógio redondo","Vela decorativa","Despertador","Rádio retrô","Varal de roupas","Cadeira dobrável","Cadeira almofadada","Cafeteira retrô","Lareira de tijolos","Barraca de feira","Caixote de feira","Poste de globo","Cerca viva","Piso de pedras","Banco verde","Buquê de flores","Pilha de lenha","Caminho de terra florida","Tijolos com musgo","Tijolos naturais","Cordão de luzes âmbar","Lanterna de alameda","Lanterna de gancho","Velas de cera de abelha","Treliça com trepadeira","Sebe em curva","Arco de flores silvestres","Árvore de jardim florida","Arbusto de flores rosadas","Barraca de hortaliças","Vitrine de cerâmica","Toldo listrado","Carrinho de flores","Barraca de café","Balanço de corda","Rede de jardim","Mesa de piquenique comprida","Cadeira de ripas verdes","Bebedouro de pássaros","Pérgola de cedro","Gazebo octogonal","Muro de pedra arredondada","Ponte ornamental arqueada","Fonte de lótus","Caixa de correio verde","Placa de jardim","Lixeira de praça","Relógio de praça","Mural da comunidade","Espada de pedra"};
  readonly string[] recipeIcons={"hoe","water","shovel","bench","seed_carrot","seed_wheat","seed_potato","seed_tomato","rod","net","plank","rope","stool","planter","fence","house_lot","sleeping_bag","axe","pick","iron_axe","iron_pick","iron_hoe","decor_bench","decor_lamp","decor_fountain","decor_sign","decor_pot","wood_bridge","home_bed","home_chair","home_table","home_sofa","home_shelf","home_lamp","house_lot","wood_pier","fabric","pirate_flag","fake_chest","canoe","weather_radio","request_board","bait_farm","cottage_tea_table","cottage_wardrobe","cottage_macrame","cottage_teddy","cottage_cupboard","cottage_counter","cottage_fireplace","cottage_scones","cottage_telephone","cottage_bottles","cottage_dresser","cottage_bread_basket","cottage_music_box","cottage_round_table","cottage_sconce","cottage_planter","cottage_camp_sign","cottage_wood_table","cottage_grocery_bag","cottage_lowboard","cottage_patchwork_bed","cottage_soup","cottage_birdhouse","cottage_bureau","cottage_rug","cottage_log_fence","cottage_curtain","cottage_cake","cottage_diffuser","cottage_bee_box","cottage_bonsai","cottage_cherry_bonsai","cottage_books","cottage_bookcase","cottage_wall_clock","cottage_candle","cottage_alarm_clock","cottage_radio","cottage_clothesline","cottage_director_chair","cottage_chair_cushion","cottage_coffee_machine","cottage_brick_fireplace","cottage_market_stall","cottage_market_crate","cottage_globe_lamp","cottage_hedge","cottage_paving","cottage_picnic_bench","cottage_flower_bouquet","cottage_firewood","path_flower_dirt","path_moss_brick","path_natural_brick","ch_festoon","ch_garden_lantern","ch_hanging_lantern","ch_candle_ring","ch_vine","ch_curved_hedge","ch_flower_arch","ch_ornamental_tree","ch_blossom_shrub","ch_produce_stall","ch_showcase","ch_shop_awning","ch_florist_cart","ch_coffee_kiosk","ch_swing","ch_hammock","ch_picnic_table","ch_garden_chair","ch_birdbath","ch_pergola","ch_gazebo","ch_fieldstone_wall","ch_footbridge","ch_lotus_fountain","ch_mailbox","ch_signpost","ch_sorting_bin","ch_plaza_clock","ch_community_board","stone_sword"};
  readonly int[,] costs={{1,2,1,0,0,0,0,0,0,0,0,0,0},{1,1,2,0,0,0,0,0,0,0,0,0,0},{1,2,2,0,0,0,0,0,0,0,0,0,0},{4,2,2,0,0,0,0,0,0,0,0,0,0},{0,1,0,0,0,0,0,0,0,0,0,0,0},{0,1,0,0,0,0,0,0,0,0,0,0,0},{0,1,0,0,0,0,0,0,0,0,0,0,0},{0,1,0,0,0,0,0,0,0,0,0,0,0},{1,3,0,0,1,0,0,0,0,0,0,0,0},{1,2,1,0,1,0,0,0,0,0,0,0,0},{1,0,0,0,0,0,0,0,0,0,0,0,0},{0,3,0,0,0,0,0,0,0,0,0,0,0},{0,0,0,3,0,0,0,0,0,0,0,0,0},{0,0,1,2,0,0,0,0,0,0,0,0,0},{0,1,0,2,0,0,0,0,0,0,0,0,0},{15,15,10,0,0,5,0,0,0,0,0,0,0},{0,3,0,2,2,0,0,0,0,0,0,0,0},{0,3,0,0,0,0,0,0,0,0,0,0,0},{0,4,0,0,0,0,0,0,0,0,0,0,0},{0,2,0,0,0,3,0,0,0,0,0,0,0},{0,2,0,0,0,3,0,0,0,0,0,0,0},{0,2,0,0,0,2,0,0,0,0,0,0,0},{0,0,2,5,0,0,0,0,0,0,0,0,0},{0,0,2,2,0,2,0,0,0,0,0,0,0},{0,0,12,0,0,2,0,0,0,0,0,0,0},{0,1,0,3,0,0,0,0,0,0,0,0,0},{0,0,3,0,0,0,0,0,0,0,0,0,0},{20,12,0,0,6,4,0,0,0,0,0,0,0},{0,0,0,6,3,0,0,0,0,0,0,0,0},{0,0,0,3,0,0,0,0,0,0,0,0,0},{0,0,0,5,0,0,0,0,0,0,0,0,0},{0,0,0,6,4,0,0,0,0,0,0,0,0},{0,0,0,7,0,0,0,0,0,0,0,0,0},{0,0,0,2,0,2,0,0,0,0,0,0,0},{15,15,10,0,0,5,0,0,0,0,0,0,0},{12,0,0,16,4,2,0,0,0,0,0,0,0},{0,0,0,0,0,0,3,0,0,0,0,0,0},{0,0,0,6,2,0,0,2,0,0,0,0,0},{0,0,4,8,2,0,0,0,0,0,0,0,0},{0,0,0,20,4,0,0,0,0,0,0,0,0},{0,0,0,0,3,8,0,0,2,0,0,0,0},{0,0,0,8,2,2,0,0,0,0,0,0,0},{0,0,0,0,0,0,0,0,0,1,1,0,0},{0,0,0,4,0,0,0,0,0,0,0,0,0},{0,0,0,7,0,1,0,0,0,0,0,0,0},{0,0,0,1,0,0,0,3,0,0,0,0,0},{0,0,0,0,0,0,0,3,0,0,0,0,0},{0,0,0,6,0,1,0,0,0,0,0,0,0},{0,0,0,5,0,0,0,0,0,0,0,0,0},{0,0,8,3,0,1,0,0,0,0,0,0,0},{0,0,0,0,0,0,0,0,0,2,0,0,0},{0,0,0,2,0,2,0,0,0,0,0,0,0},{0,0,2,0,0,0,0,0,0,0,0,0,0},{0,0,0,5,0,1,0,0,0,0,0,0,0},{0,0,0,1,0,0,0,1,0,2,0,0,0},{0,0,0,3,0,1,0,0,0,0,0,0,0},{0,0,0,4,0,0,0,0,0,0,0,0,0},{0,0,0,1,0,1,0,1,0,0,0,0,0},{0,0,2,0,0,0,0,0,0,0,0,0,0},{0,0,0,4,0,0,0,0,0,0,0,0,0},{0,0,0,5,0,0,0,0,0,0,0,0,0},{0,0,0,1,0,0,0,1,0,0,0,0,0},{0,0,0,5,0,0,0,0,0,0,0,0,0},{0,0,0,6,0,0,0,4,0,0,0,0,0},{0,0,0,0,0,0,0,0,0,2,0,0,0},{0,0,0,3,0,0,0,0,0,0,0,0,0},{0,0,0,6,0,1,0,0,0,0,0,0,0},{0,0,0,0,0,0,0,4,0,0,0,0,0},{0,0,0,3,0,0,0,0,0,0,0,0,0},{0,0,0,2,0,0,0,4,0,0,0,0,0},{0,0,0,0,0,0,0,0,0,2,0,0,0},{0,0,1,0,0,0,0,0,0,0,0,0,0},{0,0,0,5,0,0,0,0,0,0,0,0,0},{0,0,1,2,0,0,0,0,0,0,0,0,0},{0,0,1,2,0,0,0,0,0,0,0,0,0},{0,0,0,2,0,0,0,1,0,0,0,0,0},{0,0,0,7,0,0,0,0,0,0,0,0,0},{0,0,0,2,0,1,0,0,0,0,0,0,0},{0,0,1,0,0,0,0,0,0,0,0,0,0},{0,0,0,1,0,2,0,0,0,0,0,0,0},{0,0,0,2,0,2,0,0,0,0,0,0,0},{0,0,0,4,0,0,0,3,0,0,0,0,0},{0,0,0,3,0,0,0,2,0,0,0,0,0},{0,0,0,3,0,0,0,1,0,0,0,0,0},{0,0,0,2,0,3,0,0,0,0,0,0,0},{0,0,8,3,0,1,0,0,0,0,0,0,0},{0,0,0,9,0,0,0,3,0,0,0,0,0},{0,0,0,3,0,0,0,0,0,0,0,0,0},{0,0,2,1,0,2,0,0,0,0,0,0,0},{0,2,0,0,0,0,0,0,0,0,0,0,0},{0,0,5,0,0,0,0,0,0,0,0,0,0},{0,0,0,4,0,0,0,0,0,0,0,0,0},{0,0,0,0,0,0,0,1,0,0,0,0,0},{0,0,0,3,0,0,0,0,0,0,0,0,0},{0,1,0,0,0,0,0,0,0,0,0,2,1},{0,0,4,0,0,0,0,0,0,0,0,1,0},{0,0,5,0,0,0,0,0,0,0,0,1,0},{2,2,2,0,0,0,0,0,2,0,0,0,0},{3,2,2,0,0,0,0,0,2,0,0,0,0},{4,2,2,0,0,0,0,0,2,0,0,0,0},{2,2,2,0,0,0,0,0,0,0,0,0,0},{3,2,2,0,0,0,0,0,0,0,0,0,3},{4,2,2,0,0,0,0,0,0,0,0,0,0},{2,2,2,0,0,0,0,0,0,0,0,0,3},{3,2,2,0,0,0,0,0,0,0,0,0,3},{4,2,2,0,0,0,0,0,0,0,0,0,3},{2,2,2,0,0,0,0,2,0,0,0,0,0},{3,2,2,0,0,0,0,0,0,0,0,0,0},{4,2,2,0,0,0,0,2,0,0,0,0,0},{2,2,2,0,0,0,0,0,0,0,0,0,3},{3,2,2,0,0,0,0,2,0,0,0,0,0},{4,2,2,0,0,0,0,0,0,0,0,0,0},{2,2,2,0,0,0,0,2,0,0,0,0,0},{3,2,2,0,0,0,0,0,0,0,0,0,0},{4,2,2,0,0,0,0,0,0,0,0,0,0},{2,2,8,0,0,0,0,0,0,0,0,0,0},{3,2,2,6,0,0,0,0,0,0,0,0,0},{4,2,2,6,0,0,0,0,0,0,0,0,0},{2,2,8,0,0,0,0,0,0,0,0,0,0},{3,2,2,6,0,0,0,0,0,0,0,0,0},{4,2,8,0,0,0,0,0,0,0,0,0,3},{2,2,2,0,0,0,0,0,0,0,0,0,0},{3,2,2,0,0,0,0,0,0,0,0,0,0},{4,2,2,0,0,0,0,0,2,0,0,0,0},{2,2,2,0,0,0,0,0,2,0,0,0,0},{3,2,2,0,0,0,0,0,0,0,0,0,0},{0,2,3,0,0,0,0,0,0,0,0,0,0}};
  readonly int[] ingredientIds={0,1,2,32,33,IronId,CottonId,FabricId,CopperId,8,43,55,45};
  readonly int[] recipeCategory={1,1,1,2,0,0,0,0,1,1,0,0,3,4,5,5,3,1,1,6,6,6,3,4,4,4,4,5,7,7,7,7,7,7,5,5,0,4,4,2,2,2,0,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,7,5,5,5,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,4,1};
  readonly int[] recipeOutput={27,28,29,11,3,4,5,6,30,31,32,33,34,35,36,HouseLotId,SleepingBagId,25,26,57,58,59,60,61,62,63,64,BridgeId,66,67,68,69,70,71,HomeLotId,PierId,FabricId,PirateFlagId,FakeChestId,CanoeId,WeatherRadioId,RequestBoardId,49,CottageFirst+0,CottageFirst+1,CottageFirst+2,CottageFirst+3,CottageFirst+4,CottageFirst+5,CottageFirst+6,CottageFirst+7,CottageFirst+8,CottageFirst+9,CottageFirst+10,CottageFirst+11,CottageFirst+12,CottageFirst+13,CottageFirst+14,CottageFirst+15,CottageFirst+16,CottageFirst+17,CottageFirst+18,CottageFirst+19,CottageFirst+20,CottageFirst+21,CottageFirst+22,CottageFirst+23,CottageFirst+24,CottageFirst+25,CottageFirst+26,CottageFirst+27,CottageFirst+28,CottageFirst+29,CottageFirst+30,CottageFirst+31,CottageFirst+32,CottageFirst+33,CottageFirst+34,CottageFirst+35,CottageFirst+36,CottageFirst+37,CottageFirst+38,CottageFirst+39,CottageFirst+40,CottageFirst+41,CottageFirst+42,CottageFirst+43,CottageFirst+44,CottageFirst+45,CottageFirst+46,CottageFirst+47,CottageFirst+48,CottageFirst+49,CottageFirst+50,PaintPathFirst,PaintPathFirst+1,PaintPathLast,CreativeFirst+0,CreativeFirst+1,CreativeFirst+2,CreativeFirst+3,CreativeFirst+4,CreativeFirst+5,CreativeFirst+6,CreativeFirst+7,CreativeFirst+8,CreativeFirst+9,CreativeFirst+10,CreativeFirst+11,CreativeFirst+12,CreativeFirst+13,CreativeFirst+14,CreativeFirst+15,CreativeFirst+16,CreativeFirst+17,CreativeFirst+18,CreativeFirst+19,CreativeFirst+20,CreativeFirst+21,CreativeFirst+22,CreativeFirst+23,CreativeFirst+24,CreativeFirst+25,CreativeFirst+26,CreativeFirst+27,CreativeFirst+28,StoneSwordId};
  readonly int[] recipeAmount={1,1,1,1,3,3,3,3,1,1,2,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,5,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,8,8,8,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1};
  readonly string[] craftCategories={"Materiais","Ferramentas","Utilidades","Móveis","Decoração","Construção","Ferro","Interior"};
  readonly string[] craftCategoryIcons={"log","axe","bench","stool","planter","fence","iron","home_bed"};
  readonly string[] addedNames={"Tábuas","Corda","Banquinho","Floreira","Cerca","Minério de ferro","Lote de casa","Saco de dormir","Semente de milho","Semente de morango","Semente de flores","Milho","Morango","Flores","Fertilizante","Farinha","Pão","Isca artesanal","Fragmento estelar","Cogumelo luminoso","Coco","Madeira nobre","Erva natural","Argila","Minério de cobre"};
  readonly string[] addedIcons={"plank","rope","stool","planter","fence","iron","house_lot","sleeping_bag","seed_corn","seed_berry","seed_flower","corn","berry","flower","fertilizer","flour","bread","bait_farm","event_star","event_mushroom","biome_coconut","biome_hardwood","biome_herb","biome_clay","biome_copper"};
  readonly List<PlacedCraft> placedCrafts=new List<PlacedCraft>();
  [Serializable] sealed class PlacedCraft {public int id;public Vector3 position;public int rotation;public Vector3 bridgeEnd;public string sign;}
  bool craftAtBench;
  int craftCategory,craftSelected=-1,pendingCraft=-1,craftPage;
  string craftFeedback="";
  bool IsStackItem(int id)=>id>=0&&(id<ToolBase||id>=32&&id<=56||id>=60&&id<=MaxStackId);
  string StackName(int id)=>id==StoneSwordId?"Espada de pedra":CreativeItem(id)?creativeNames[id-CreativeFirst]:PaintPathItem(id)?PaintPathNames[id-PaintPathFirst]:CottageItem(id)?CottageNames[id-CottageFirst]:id==BoatSailId?"Vela de barco":id>=ExtraFishBase&&id<=LastFishItem?FishName(id-ExtraFishBase+6):id==RequestBoardId?"Mural de pedidos":id==WeatherRadioId?"Previsão do tempo":id==CanoeId?"Canoa":id>=CottonId&&id<=FakeChestId?pirateItemNames[id-CottonId]:id==TreasureMapId?"Mapa do tesouro":id==PierId?"Kit de píer de madeira":id==SaplingId?"Broto de árvore":id==ApiaryId?"Colmeia":id==HoneyId?"Mel":id==SaladId?"Salada fresca":id==StewId?"Ensopado de peixe":HomeFurniture(id)?homeNames[id-66]:id==HomeLotId?"Lote da minha casa":id==BridgeId?"Kit de ponte de madeira":VillageDecor(id)?decorNames[id-60]:id>=32?addedNames[id-32]:itemNames[id];
  string StackIcon(int id)=>id==StoneSwordId?"stone_sword":CreativeItem(id)?creativeKeys[id-CreativeFirst]:PaintPathItem(id)?PaintPathKeys[id-PaintPathFirst]:CottageItem(id)?CottageKeys[id-CottageFirst]:id==BoatSailId?"boat_sail":id>=ExtraFishBase&&id<=LastFishItem?FishIcon(id-ExtraFishBase+6):id==RequestBoardId?"request_board":id==WeatherRadioId?"weather_radio":id==CanoeId?"canoe":id>=CottonId&&id<=FakeChestId?pirateItemIcons[id-CottonId]:id==TreasureMapId?"treasure_map":id==PierId?"wood_pier":id==SaplingId?"tree_sapling":id==ApiaryId?"house_lot":id==HoneyId?"fertilizer":id==SaladId?"carrot":id==StewId?"fish_lambari":HomeFurniture(id)?homeArt[id-66]:id==HomeLotId?"house_lot":id==BridgeId?"wood_bridge":VillageDecor(id)?decorIcons[id-60]:id>=32?addedIcons[id-32]:itemIcons[id];
  bool AdvancedRecipe(int r)=>recipeOutput[r]!=StoneSwordId&&(r<3||r==8||r==9||r>=12&&r<=16||r>=19);
  bool BenchNearby(){if(player==null)return false;foreach(var p in benchPoints)if(GatherDistance(p,player.position)<=2.3f)return true;return false;}
  Vector2 BenchInteractCenter()=>TouchCenter(8);
  void OpenCraft(bool atBench){craftOpen=true;craftAtBench=atBench&&BenchNearby();inventoryOpen=false;journalOpen=false;craftCategory=0;craftPage=0;craftSelected=-1;craftFeedback="";CancelFishing();}
  bool InteractBench(){if(inventoryOpen||craftOpen||journalOpen||!BenchNearby())return false;OpenCraft(true);return true;}
  bool RecipeOwned(int r)=>recipeOutput[r]==StoneSwordId?ItemCount(StoneSwordId)>0:ToolIndex(recipeOutput[r])>0&&ToolUnlocked(ToolIndex(recipeOutput[r]));
  bool RecipeAccessible(int r)=>!AdvancedRecipe(r)||craftAtBench&&BenchNearby();
  bool RecipeAffordable(int r){for(int i=0;i<ingredientIds.Length;i++)if(ItemCount(ingredientIds[i])<costs[r,i])return false;return true;}
  List<int> CategoryRecipes(){var list=new List<int>();for(int i=0;i<recipes.Length;i++)if(recipeCategory[i]==craftCategory&&DemoRecipe(i)&&PirateRecipeUnlocked(i))list.Add(i);return list;}

  readonly int[] extraItems=new int[MaxStackId-10];
  readonly bool[] rootTools=new bool[3];
  readonly Transform[] rootToolModels=new Transform[3];
  readonly Dictionary<string,Rect> iconUV=new Dictionary<string,Rect>();
  readonly Dictionary<Vector2Int,FarmPlot> farm=new Dictionary<Vector2Int,FarmPlot>();
  readonly List<Vector3> benchPoints=new List<Vector3>();
  readonly List<int> benchRotations=new List<int>();
  readonly HashSet<string> removedNodes=new HashSet<string>();
  bool craftOpen,pendingBench,rootsReady;
  int selectedSeed=0,day=1,inventorySelected=-1;
  float dayClock,saveClock;
  const float DaySeconds=720f; // Full 24-hour world cycle: 12 real minutes.
  string RootsSaveKey=>SlotKey(currentWorldSlot);
  [Serializable] sealed class FarmPlot {public int x,z,crop=-1,growth;public float growthFraction;public bool wet,fertilized;[NonSerialized] public Transform visual;[NonSerialized] public int renderedCrop=-2,renderedStage=-1;}
  [Serializable] sealed class DropState { public int kind; public Vector3 position; }
  [Serializable] sealed class NodeState { public string key; public int hp; }
  [Serializable] sealed class RootsSave {
    public Vector3[] caveSites;
   public int fairCompletedWeek,fairOpenedDay,fairStockWeek,fairSoldMask,fairChallengeWeek,fairChallengeBase,fairRewardWeek;public bool fairSiteSaved,fairCompact;public Vector3 fairSite;
   public ReliefPoint[] reliefPoints;public Vector2Int[] channels;
   public int[] extraFishCounts;public float[] fishRecordLength,fishRecordWeight,fishMeanSize;public int requestBoardDay,requestBoardDone;public bool requestBoardIntroDone;public bool canoeRecipe,canoeFishingUnlocked;public bool goldenRuinPlaced,goldenRuinClaimed,goldenRuinPreReserved;public Vector3 goldenRuinPoint;public float goldenRuinScale;public int goldenRuinTurn;public bool lighthousePlaced;public Vector3 lighthousePoint;public float lighthouseYaw;public int cottonResourceDay,pirateRecipeFlags;public int pirateMapSaleDay;public bool treasureActive;public Vector3 treasureTarget;public TreasureHole[] treasureHoles;
   public int[] resources,items,discoveries,bagIds,bagAmounts,toolWear; public int durabilityVersion; public int quick=-1; public bool[] tools,wildTools; public Vector3 position;public int day,seed,weatherSeed,mapId;public float clock;
   public int lifetimeLogs,lifetimeFurniture,netTier,apiaryHoney,bugCommissionDay; public int biomeResourceDay; public int eventDay,eventMask,meteorStateVersion;public Vector3[] eventPoints;public float[] meteorLandedClock; public int timeVersion,leaves,rodTier,bait,harvested;public float carrotBuff,potatoBuff;public bool travelerHint;
   public PaintedPathSave[] paintedPaths;public PlantedTree[] plantedTrees;public HouseLotSave[] houses;public NpcSave[] npcs, pastVisitors; public int nextVisitDay; public string lastVisitor;public FarmPlot[] plots;public string[] removed;public Vector3[] benches;public int[] benchAngles;public PlacedCraft[] placed;public DropState[] drops;public NodeState[] damaged;
  }
  int ItemCount(int i)=>i<3?gathered[i]:extraItems[i>=32?i-11:i-3];
  void SetCount(int i,int n){if(i<3)gathered[i]=n;else extraItems[i>=32?i-11:i-3]=n;}
  int SlotsUsed(){int n=0;for(int i=0;i<=MaxStackId;i++)if(IsStackItem(i))n+=(ItemCount(i)+98)/99;return n;}
  bool AddItem(int i,int n){if(!IsStackItem(i)||n<=0||ItemCount(i)>int.MaxValue-n||!HasBagSpace(i,n))return false;SetCount(i,ItemCount(i)+n);SyncBag();return true;}
  static string NodeKey(Vector3 p)=>Mathf.RoundToInt(p.x*100)+":"+Mathf.RoundToInt(p.z*100);
  static bool FiniteSaveValue(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
  static bool ValidSavedPoint(Vector3 p)=>FiniteSaveValue(p.x)&&FiniteSaveValue(p.y)&&FiniteSaveValue(p.z)&&Mathf.Abs(p.x)<=Extent&&Mathf.Abs(p.z)<=Extent;
  void InitRootsArt(){CaveCombatIcons();InitSaplingIcon();InitCanoeIcon();InitRequestBoardIcon();InitExtraFishIcons();InitBoatSailIcon();
   // Figma exports retain a shared 64x64 canvas. Trim alpha for true visual centering.
   foreach(var entry in RootsArt.Png){
    var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
    if(t.LoadImage(Convert.FromBase64String(entry.Value),false)){t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;gatherIcons[entry.Key]=t;owned.Add(t);}else Destroy(t);
   }
   foreach(var entry in WildlifeArt.Png){var t=new Texture2D(2,2,TextureFormat.RGBA32,false);if(t.LoadImage(Convert.FromBase64String(entry.Value),false)){t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;gatherIcons[entry.Key]=t;owned.Add(t);}else Destroy(t);}
   // Decode gathering icons once for alpha bounds.
   foreach(var entry in GatheringArt.Png){
    var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
    if(t.LoadImage(Convert.FromBase64String(entry.Value),false)){t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;gatherIcons[entry.Key]=t;owned.Add(t);}else Destroy(t);
   }
   InitItemIllustrations();InitFarmIcons();InitBiomeIcons();InitVillageDecorIcons();InitCottageIcons();InitPaintPathIcons();
   foreach(var entry in WeatherRadioArt.Png){var t=new Texture2D(2,2,TextureFormat.RGBA32,false);if(t.LoadImage(Convert.FromBase64String(entry.Value),false)){t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;gatherIcons[entry.Key]=t;owned.Add(t);}else Destroy(t);}
   ItemArt("treasure_map",p=>{p.Poly("b18a56",11,24,37,13,62,24,89,13,89,78,62,89,37,78,11,89);p.Poly("eed6a2",15,25,37,18,62,29,85,19,85,74,62,84,37,73,15,84);p.Line(37,18,37,73,2,"c4a270");p.Line(62,29,62,84,2,"c4a270");for(int i=0;i<5;i++)p.Ell(23+i*10,66-i*7,3,3,"8d664a");p.Line(66,31,79,44,5,"b64f3d");p.Line(79,31,66,44,5,"b64f3d");});
   ItemArt("home_bed",p=>{p.Box(15,17,70,18,"966542");p.Box(19,32,62,56,"a87b4f");p.Box(23,35,54,17,"f4e6cf");p.Box(23,53,54,30,"7eaaa0");p.Line(19,82,81,82,5,"966542");});
   ItemArt("home_chair",p=>{p.Box(27,15,46,34,"bd9468");p.Box(24,47,52,13,"e1bc85");p.Line(29,58,29,88,7,"8b613f");p.Line(70,58,70,88,7,"8b613f");});
   ItemArt("home_table",p=>{p.Poly("c39a65",10,29,65,17,92,39,38,53);p.Line(15,43,15,83,7,"956844");p.Line(38,53,38,90,7,"956844");p.Line(88,41,88,78,7,"956844");});
   ItemArt("home_sofa",p=>{p.Box(16,25,68,39,"85a798");p.Box(12,47,76,30,"6e9184");p.Box(9,42,15,37,"a0b9aa");p.Box(76,42,15,37,"a0b9aa");p.Box(25,49,24,19,"c1d1bd");p.Box(51,49,24,19,"c1d1bd");});
   ItemArt("home_shelf",p=>{p.Box(19,10,62,80,"a17750");for(int i=0;i<3;i++){p.Box(25,17+i*25,50,18,"593f32");p.Box(28,19+i*25,9,15,"cba56b");p.Box(40,19+i*25,9,15,"84a6a3");p.Box(52,19+i*25,14,15,"b77865");}});
   ItemArt("home_lamp",p=>{p.Line(50,36,50,83,6,"98734d");p.Ell(50,85,20,5,"98734d");p.Poly("e8cf97",31,15,69,15,79,43,21,43);p.Line(27,43,73,43,3,"b89866");});
   ItemArt("wood_pier",p=>{p.Poly("4b9caa",5,48,73,17,96,46,29,91);p.Poly("8b5b38",15,60,67,13,85,28,33,75);p.Poly("d1aa71",15,52,67,5,85,20,33,67);for(int i=0;i<6;i++)p.Line(20+i*8,48-i*7,38+i*8,62-i*7,2,"91653e");p.Line(15,52,15,79,5,"805332");p.Line(33,67,33,91,5,"805332");p.Line(85,20,85,46,5,"805332");});
   ItemArt("wood_bridge",p=>{p.Poly("98653c",12,61,60,17,89,35,41,81);p.Poly("c9a16a",12,53,60,9,89,27,41,73);for(int i=0;i<5;i++)p.Line(18+i*8,48-i*7,47+i*8,67-i*7,2,"835632");p.Line(12,50,60,6,6,"a57748");p.Line(41,70,89,26,6,"a57748");p.Line(12,50,12,36,5,"805332");p.Line(41,70,41,56,5,"805332");});
   ItemArt("rod_long",p=>{p.Line(20,88,80,13,7,"426f73");p.Line(20,88,35,69,12,"735036");p.Ell(40,65,13,13,"b8d6db");p.Ell(40,65,7,7,"426f73");p.Line(80,13,83,62,2,"d8e8e2");});
   ItemArt("rod_pro",p=>{p.Line(16,91,87,9,7,"344957");p.Line(16,91,33,71,12,"302c2a");p.Ell(39,66,15,15,"d9b26d");p.Ell(39,66,8,8,"344957");p.Line(87,9,91,61,2,"e5e8e0");});
   ItemArt("iron_axe",p=>{p.Line(25,86,66,20,12,"79543a");p.Poly("7d939e",57,16,77,17,88,30,71,52,44,41);p.Poly("e2edf0",76,18,88,30,71,52,67,42);p.Line(55,31,64,37,4,"455863");});
   ItemArt("iron_pick",p=>{p.Line(25,87,60,28,12,"79543a");p.Poly("7d939e",12,38,25,15,54,10,79,23,93,50,70,35,53,28,36,26);p.Line(29,21,53,16,4,"e2edf0");});
   ItemArt("iron_hoe",p=>{p.Line(25,86,67,18,12,"79543a");p.Poly("7d939e",61,16,85,28,74,49,48,36);p.Poly("e2edf0",48,36,74,49,68,55,43,41);});
   foreach(var entry in PirateItemArt.Png){var t=new Texture2D(2,2,TextureFormat.RGBA32,false);if(t.LoadImage(Convert.FromBase64String(entry.Value),false)){t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;gatherIcons[entry.Key]=t;owned.Add(t);}else Destroy(t);}
   foreach(var entry in gatherIcons){
    var t=entry.Value;if(t==null)continue;
    // Optional icon cropping must never abort world startup. Unreadable textures can still render.
    if(!t.isReadable){if(!iconUV.ContainsKey(entry.Key))iconUV[entry.Key]=new Rect(0,0,1,1);continue;}
    Color32[] px;
    try{px=t.GetPixels32();}catch(UnityException ex){Debug.LogWarning("Cannot trim inventory icon "+entry.Key+": "+ex.Message);iconUV[entry.Key]=new Rect(0,0,1,1);continue;}
    int width=t.width,height=t.height,left=width,bottom=height,right=-1,top=-1;
    for(int y=0;y<height;y++)for(int x=0;x<width;x++)if(px[y*width+x].a>18){left=Mathf.Min(left,x);right=Mathf.Max(right,x);bottom=Mathf.Min(bottom,y);top=Mathf.Max(top,y);}
    if(right>=left)iconUV[entry.Key]=new Rect((float)left/t.width,(float)bottom/t.height,(float)(right-left+1)/t.width,(float)(top-bottom+1)/t.height);
   }
   BuildInventoryAtlases();
   foreach(var t in gatherIcons.Values)if(t!=null&&t.isReadable)t.Apply(false,true);
   for(int i=0;i<3;i++){
    var t=Pivot("Equipped "+recipeIcons[i],rightArm,new Vector3(0,-.32f,.055f));rootToolModels[i]=t;
    string id=i==0?"hoe":i==1?"water":"shovel";
    if(DetailedToolModel(id,t)||FarmModel(id,t))continue;
    if(i==1){
     GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,-.06f,.16f),new Vector3(.27f,.18f,.27f),Quaternion.identity,"91afb2");
     GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,-.01f,.34f),new Vector3(.085f,.20f,.085f),Quaternion.Euler(75,0,0),"91afb2");
    }else{
     GatherPrimitive(PrimitiveType.Cylinder,t,new Vector3(0,0,.19f),new Vector3(.052f,.28f,.052f),Quaternion.Euler(90,0,0),"a36e44");
     GatherPrimitive(PrimitiveType.Cube,t,new Vector3(0,i==0?-.07f:0,.44f),i==0?new Vector3(.27f,.11f,.09f):new Vector3(.22f,.065f,.25f),Quaternion.identity,"b8c4bb");
    }
   }RefreshRootTools();
  }

  // Small hand-illustrated-style texture painter: all item art is generated once at startup.
  // Coordinates are in a 100x100 canvas, with upper-left light and warm outlines.
  sealed class ItemPainter {
   const int N=96; readonly Color32[] pixels=new Color32[N*N];
   static Color Tone(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
   static Color Shade(Color c,float v){return new Color(Mathf.Clamp01(c.r*v),Mathf.Clamp01(c.g*v),Mathf.Clamp01(c.b*v),1);}
   void Paint(int x,int y,Color c,float a){
    int i=(N-1-y)*N+x;Color old=pixels[i];float alpha=a+old.a*(1-a);if(alpha<.0001f)return;
    pixels[i]=(Color32)new Color((c.r*a+old.r*old.a*(1-a))/alpha,(c.g*a+old.g*old.a*(1-a))/alpha,(c.b*a+old.b*old.a*(1-a))/alpha,alpha);
   }
   public void Ell(float cx,float cy,float rx,float ry,string color,float rot=0,bool outline=true){
    Color c=Tone(color);float rad=rot*Mathf.Deg2Rad,co=Mathf.Cos(rad),si=Mathf.Sin(rad);
    float bound=Mathf.Max(rx,ry)+4;int x0=Mathf.Max(0,Mathf.FloorToInt((cx-bound)*N/100)),x1=Mathf.Min(N-1,Mathf.CeilToInt((cx+bound)*N/100));
    int y0=Mathf.Max(0,Mathf.FloorToInt((cy-bound)*N/100)),y1=Mathf.Min(N-1,Mathf.CeilToInt((cy+bound)*N/100));
    for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
     float dx=(x+.5f)*100/N-cx,dy=(y+.5f)*100/N-cy,u=(dx*co+dy*si)/rx,v=(-dx*si+dy*co)/ry;
     float q=Mathf.Sqrt(u*u+v*v),a=Mathf.Clamp01((1-q)*Mathf.Min(rx,ry)+.5f);if(a<=0)continue;
     float light=1.04f-.14f*v-.09f*u+.09f*Mathf.Sqrt(Mathf.Max(0,1-q*q));Color col=Shade(c,light);
     if(outline)col=Color.Lerp(Shade(c,.48f),col,Mathf.Clamp01((1-q)*Mathf.Min(rx,ry)-.2f));
     Paint(x,y,col,a);
    }
   }
   public void Line(float ax,float ay,float bx,float by,float width,string color){
    float dx=bx-ax,dy=by-ay;float angle=Mathf.Atan2(dy,dx)*Mathf.Rad2Deg;float len=Mathf.Sqrt(dx*dx+dy*dy);
    Poly(color,ax-dy/Mathf.Max(1,len)*width/2,ay+dx/Mathf.Max(1,len)*width/2,bx-dy/Mathf.Max(1,len)*width/2,by+dx/Mathf.Max(1,len)*width/2,bx+dy/Mathf.Max(1,len)*width/2,by-dx/Mathf.Max(1,len)*width/2,ax+dy/Mathf.Max(1,len)*width/2,ay-dx/Mathf.Max(1,len)*width/2);
    Ell(ax,ay,width*.5f,width*.5f,color,angle,false);Ell(bx,by,width*.5f,width*.5f,color,angle,false);
   }
   public void Poly(string color,params float[] xy){
    Color c=Tone(color);int count=xy.Length/2;float minx=100,miny=100,maxx=0,maxy=0;
    for(int i=0;i<count;i++){minx=Mathf.Min(minx,xy[i*2]);maxx=Mathf.Max(maxx,xy[i*2]);miny=Mathf.Min(miny,xy[i*2+1]);maxy=Mathf.Max(maxy,xy[i*2+1]);}
    int x0=Mathf.Max(0,Mathf.FloorToInt((minx-2)*N/100)),x1=Mathf.Min(N-1,Mathf.CeilToInt((maxx+2)*N/100));
    int y0=Mathf.Max(0,Mathf.FloorToInt((miny-2)*N/100)),y1=Mathf.Min(N-1,Mathf.CeilToInt((maxy+2)*N/100));
    for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
     float px=(x+.5f)*100/N,py=(y+.5f)*100/N,dist=100;bool inside=false;
     for(int i=0,j=count-1;i<count;j=i++){
      float ax=xy[j*2],ay=xy[j*2+1],bx=xy[i*2],by=xy[i*2+1],dx=bx-ax,dy=by-ay;
      if((ay>py)!=(by>py)&&px<(bx-ax)*(py-ay)/(by-ay)+ax)inside=!inside;
      float k=Mathf.Clamp01(((px-ax)*dx+(py-ay)*dy)/Mathf.Max(.001f,dx*dx+dy*dy));
      dist=Mathf.Min(dist,Mathf.Sqrt(Mathf.Pow(px-ax-dx*k,2)+Mathf.Pow(py-ay-dy*k,2)));
     }
     float sd=inside?dist:-dist,a=Mathf.Clamp01(sd+.5f);if(a<=0)continue;
     float light=1.16f-.26f*(py-miny)/Mathf.Max(1,maxy-miny)-.08f*(px-minx)/Mathf.Max(1,maxx-minx);
     Paint(x,y,Color.Lerp(Shade(c,.48f),Shade(c,light),Mathf.Clamp01(sd-.1f)),a);
    }
   }
   public void Box(float x,float y,float w,float h,string c){Poly(c,x,y,x+w,y,x+w,y+h,x,y+h);}
   public void Eye(float x,float y){Ell(x,y,3.5f,3.5f,"f4e6bd");Ell(x+.4f,y,2.4f,2.4f,"272e29",0,false);Ell(x-.4f,y-.8f,1,1,"ffffff",0,false);}
   public Texture2D Finish(){var t=new Texture2D(N,N,TextureFormat.RGBA32,false);t.SetPixels32(pixels);t.Apply(false,false);t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;return t;}
  }
  void ItemArt(string key,Action<ItemPainter> draw){var p=new ItemPainter();draw(p);var t=p.Finish();t.name="Evergrove item "+key;gatherIcons[key]=t;owned.Add(t);}
  void SeedArt(string key,string tint,int kind){
   ItemArt(key,p=>{p.Poly("c9a66c",19,17,77,17,83,77,67,87,23,83,16,72);p.Box(19,21,58,13,"ead6a1");p.Box(25,39,46,35,"f1e3b9");
    for(int i=0;i<3;i++)p.Ell(39+i*10,51+(i%2)*10,5+kind%2,8-kind%2,tint,(-35+i*35),true);
    p.Line(30,79,70,79,2,"9d794c");});
  }
  void FishArt(string key,string tint,string belly,int shape,bool stripes,bool spots){
   ItemArt(key,p=>{
    p.Poly(tint,66,45,91,24,86,49,92,72,64,58);
    p.Poly(tint,33,38,49,16,64,41);p.Poly(belly,46,59,59,78,65,56);
    p.Ell(46,50,shape==2?33:30,shape==0?15:shape==1?21:12,tint,-6);
    p.Ell(43,56,23,shape==1?9:6,belly,-5,false);
    p.Poly(tint,42,49,59,50,49,65);
    if(stripes)for(int i=0;i<3;i++)p.Line(42+i*8,34,45+i*8,46,3,"62694e");
    if(spots)for(int i=0;i<5;i++)p.Ell(38+i*7,42+(i%2)*5,1.8f,1.7f,"a95843",0,false);
    p.Eye(24,46);p.Line(17,53,21,54,1.5f,"574f46");
   });
  }
  void ButterflyArt(string key,string tint,string light){
   ItemArt(key,p=>{p.Ell(32,35,19,27,tint,-34);p.Ell(68,35,19,27,tint,34);p.Ell(33,66,16,20,tint,30);p.Ell(67,66,16,20,tint,-30);p.Ell(28,30,8,13,light,-34,false);p.Ell(72,30,8,13,light,34,false);p.Ell(33,67,6,8,light,0,false);p.Ell(67,67,6,8,light,0,false);p.Ell(50,52,5,25,"534535");p.Ell(50,25,6,7,"62513c");p.Line(48,24,39,12,2,"534535");p.Line(52,24,61,12,2,"534535");});
  }
  void DragonArt(string key,string tint,string wings){
   ItemArt(key,p=>{p.Ell(29,32,24,8,wings,23);p.Ell(71,32,24,8,wings,-23);p.Ell(27,50,23,7,wings,-20);p.Ell(73,50,23,7,wings,20);p.Ell(50,60,5,26,tint);p.Ell(50,39,8,12,tint);p.Ell(50,24,9,9,tint);p.Eye(46,22);p.Eye(54,22);for(int i=0;i<4;i++)p.Line(46,57+i*5,54,57+i*5,1.8f,"665f42");});
  }
  void InitItemIllustrations(){
    ItemArt("sleeping_bag",p=>{p.Poly("486749",24,18,67,12,87,68,75,88,29,92,15,34);p.Poly("8cac70",30,33,70,26,80,69,70,83,32,87,21,38);p.Ell(46,26,23,12,"e9d7ae",-12);p.Line(29,47,72,40,2,"54764b");p.Line(31,61,76,54,2,"54764b");p.Line(35,75,77,68,2,"54764b");p.Line(72,35,84,69,3,"d8c49a");});
   ItemArt("iron",p=>{p.Poly("666d79",18,51,32,20,70,25,85,57,63,82,28,77);p.Poly("bdc8ce",33,34,55,23,70,40,49,52);p.Poly("a9b1bd",54,57,76,48,80,62,61,73);});
   ItemArt("house_lot",p=>{p.Poly("b99c6b",12,68,48,48,88,65,52,88);p.Box(25,34,48,35,"d8bf8a");p.Poly("79513e",17,40,49,13,81,40,73,46,49,24,25,46);p.Box(45,49,12,20,"9a6343");});
   ItemArt("log",p=>{p.Poly("98603e",18,37,66,15,87,43,37,78,17,68);p.Line(25,40,67,21,4,"c28c55");p.Line(23,58,73,34,3,"6f492f");p.Ell(32,57,19,23,"e0b17a",-24);p.Ell(32,57,13,17,"b77c48",-24);p.Ell(32,57,10,13,"e9c48b",-24);p.Ell(32,57,3,5,"a36c41",-24);});
   ItemArt("branch",p=>{p.Line(17,81,77,17,13,"a87549");p.Line(43,52,20,29,10,"b28454");p.Line(57,38,83,44,8,"94633e");p.Ell(77,17,5,7,"e6bb82",38);p.Ell(20,29,4,5,"d5a575",45);p.Line(24,74,47,48,2,"d7ab77");});
   ItemArt("stone",p=>{p.Poly("979f9d",12,61,23,34,47,18,75,26,90,55,80,75,42,85,20,76);p.Poly("c1c7be",23,34,47,18,75,26,61,49,37,55);p.Poly("737f80",37,55,61,49,90,55,80,75,42,85);p.Line(26,40,36,35,2,"e0dfce");});
   SeedArt("seed_carrot","ae7042",0);SeedArt("seed_wheat","d6aa4f",1);SeedArt("seed_potato","9f7952",2);SeedArt("seed_tomato","c49a65",3);
   ItemArt("carrot",p=>{p.Ell(65,21,7,19,"6e9e50",28);p.Ell(78,23,6,17,"8cb85c",59);p.Ell(55,19,6,15,"4d8646",-9);p.Poly("e89342",56,26,76,42,64,60,21,87,36,51,47,33);p.Line(47,41,58,48,2.5f,"bc602b");p.Line(39,57,48,62,2.5f,"bc602b");});
   ItemArt("wheat",p=>{for(int j=0;j<3;j++){float x=33+j*17;p.Line(49,91,x,18+j*4,3,"b38a40");for(int i=0;i<4;i++){p.Ell(x-5+i*1.5f,27+i*12+j*3,5,10,"d9b355",-35);p.Ell(x+5+i*1.5f,30+i*12+j*3,5,10,"efcf77",40);}}p.Line(41,78,61,81,6,"c1844b");});
   ItemArt("potato",p=>{p.Ell(45,51,31,24,"b99161",-24);p.Ell(65,66,20,17,"c7a674",20);p.Ell(34,42,3,2,"806344");p.Ell(53,57,3,2,"806344");p.Ell(69,63,3,2,"806344");p.Ell(29,60,2,2,"806344");});
   ItemArt("tomato",p=>{p.Ell(43,54,29,31,"ca5342",-15);p.Ell(60,55,24,30,"e26c4e",10);p.Poly("537d40",32,26,48,32,55,14,58,32,77,26,67,39,48,35,36,45);p.Ell(34,43,6,10,"f6a081",-22,false);});
   ItemArt("bench",p=>{p.Poly("875a39",18,39,27,39,27,88,18,84);p.Box(69,37,10,47,"99653e");p.Box(37,50,10,39,"8b5a37");p.Poly("bd8650",16,26,65,17,88,35,37,48);p.Poly("a36e40",16,26,37,48,37,58,16,36);p.Poly("875a39",37,48,88,35,88,45,37,58);p.Line(35,28,69,23,2,"e6b77d");p.Line(44,39,76,31,2,"7b512f");});
   FishArt("fish_lambari","a7b9b2","ded8b7",0,false,false);
   FishArt("fish_carp","c6a05f","ebd5a0",1,false,false);
   FishArt("fish_perch","899a54","d7c77c",1,true,false);
   FishArt("fish_trout","9ca9a5","e9b4a0",0,false,true);
   FishArt("fish_sardine","6e9cae","c5d7d5",2,false,false);
   FishArt("fish_tuna","527d97","c9d3d0",2,false,false);
   ButterflyArt("bug_yellow","e9ba46","fce5a3");ButterflyArt("bug_blue","548ec6","a4d6ee");
   DragonArt("bug_dragon","509b86","c2dcca");DragonArt("bug_gold","bfa54d","f0d8a2");
   ItemArt("bug_beetle",p=>{for(int i=0;i<3;i++){p.Line(36,40+i*12,19,33+i*20,4,"594b35");p.Line(64,40+i*12,81,33+i*20,4,"594b35");}p.Ell(50,52,23,30,"627b46");p.Ell(50,26,15,15,"564737");p.Line(50,38,50,79,3,"3d4a32");p.Line(44,17,34,7,3,"54442f");p.Line(56,17,66,7,3,"54442f");p.Ell(38,46,5,12,"a5a86a",-9,false);});
   ItemArt("bug_lady",p=>{p.Ell(50,24,14,13,"4e4436");p.Ell(50,54,30,32,"cc5343");p.Line(50,29,50,83,3,"554038");foreach(var x in new[]{36,64}){p.Ell(x,44,5,5,"473b32");p.Ell(x,65,6,6,"473b32");}p.Ell(38,36,4,7,"f6aa8e",25,false);});
   ItemArt("axe",p=>{p.Line(25,86,66,20,12,"a8794c");p.Poly("9faeaf",57,16,77,17,88,30,71,52,44,41);p.Poly("d2d9d4",76,18,88,30,71,52,67,42);p.Line(55,31,64,37,3,"75634c");});
   ItemArt("pick",p=>{p.Line(25,87,60,28,12,"a8794c");p.Poly("9aacae",16,36,26,17,54,12,78,24,90,48,70,35,53,28,36,26);p.Line(29,21,53,16,2,"d5dbd5");});
   ItemArt("hoe",p=>{p.Line(25,86,67,18,10,"b48754");p.Poly("a7b4ae",61,16,82,28,74,47,51,35);p.Poly("d0d6c9",51,35,74,47,68,52,45,40);});
   ItemArt("shovel",p=>{p.Line(28,22,65,65,10,"b48754");p.Ell(24,17,13,10,"9a7047",-40);p.Ell(24,17,7,4,"e3bd7f",-40);p.Poly("a8b8b6",49,57,64,44,85,62,86,74,74,87,64,85);p.Line(65,56,79,70,2,"d6dfd7");});
   ItemArt("water",p=>{p.Ell(48,43,24,26,"7faeaf");p.Ell(33,39,16,20,"9cc9c4");p.Ell(33,39,9,12,"587c7a");p.Ell(50,57,29,25,"86b4b3");p.Poly("83adad",63,52,84,23,93,28,73,65);p.Ell(87,24,9,5,"bdcec4",-35);p.Ell(49,36,17,6,"4e7778");p.Ell(45,58,13,15,"abd4c8",-15,false);});
   ItemArt("rod",p=>{p.Line(15,87,78,12,7,"a47745");p.Line(15,87,34,64,12,"755136");p.Ell(39,65,10,10,"aab6ad");p.Ell(39,65,5,5,"596b67");p.Line(78,12,84,70,1.8f,"bdc6b6");p.Ell(84,70,5,8,"ce5d49");p.Ell(84,72,4,4,"f0ddbd",0,false);});
   ItemArt("net",p=>{p.Line(17,87,52,48,9,"ad8050");p.Ell(67,32,25,27,"83a99a",35);p.Ell(67,32,21,23,"d1dfbd",35);for(int i=0;i<4;i++){p.Line(48+i*9,16,58+i*9,50,1.5f,"80a18d");p.Line(48,20+i*9,85,17+i*9,1.5f,"80a18d");}});
   ItemArt("plank",p=>{for(int i=0;i<3;i++){float x=16+i*9,y=57-i*16;p.Poly("bd8b52",x,y,x+57,y-15,x+68,y-2,x+12,y+14);p.Poly("8c5d37",x+12,y+14,x+68,y-2,x+68,y+4,x+12,y+20);p.Line(x+12,y+3,x+48,y-7,2,"e1b879");}});
   ItemArt("rope",p=>{p.Ell(50,55,32,25,"b78b4d",-9);p.Ell(50,52,22,15,"d3ad68",-9);p.Ell(50,52,12,8,"725332",-9);for(int i=0;i<4;i++)p.Line(26+i*10,71,35+i*10,76,2,"795a33");p.Line(72,65,85,85,7,"d3ad68");});
   ItemArt("stool",p=>{p.Box(28,48,10,36,"875937");p.Box(65,45,10,36,"875937");p.Box(47,52,10,38,"a36c40");p.Ell(51,42,35,13,"9a653c");p.Ell(51,36,35,13,"c99359");p.Line(32,34,68,36,2,"e7ba7e");});
   ItemArt("planter",p=>{p.Poly("ba7951",15,53,85,53,76,82,24,82);p.Ell(50,53,35,9,"74553a");for(int i=0;i<3;i++){float x=30+i*20;p.Line(x,57,x,25+i%2*7,3,"4f824a");p.Ell(x-7,43,8,4,"79a853",-30);p.Ell(x+6,39,7,4,"6c9d55",25);p.Ell(x,23+i%2*7,10,10,i==1?"e2b64e":"da8c88");p.Ell(x,23+i%2*7,4,4,"f2d98d");}});
   ItemArt("buildmode",p=>{p.Line(20,83,72,30,13,"d0ad79");p.Poly("d6d8ce",53,20,68,7,87,26,74,40,65,30,53,39,42,28);p.Line(20,20,78,82,11,"a8b8b6");p.Poly("d9ded3",12,8,27,10,38,23,26,35,12,25,8,14,18,20,23,15);});
   ItemArt("fence",p=>{p.Box(14,19,13,68,"a77343");p.Box(73,19,13,68,"a77343");p.Poly("c7965f",14,19,20,10,27,19);p.Poly("c7965f",73,19,79,10,86,19);p.Box(21,34,58,12,"c99b63");p.Box(21,60,58,12,"c99b63");p.Ell(21,40,2,2,"736451");p.Ell(79,66,2,2,"736451");});
  }

  void RefreshRootTools(){for(int i=0;i<3;i++)if(rootToolModels[i]!=null)rootToolModels[i].gameObject.SetActive((int)gatherTool==i+3);}
  Vector2Int TargetCell(){Vector3 p=player.position+player.forward*1.15f;return new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));}
  Vector2Int FeetCell()=>new Vector2Int(Mathf.RoundToInt(player.position.x),Mathf.RoundToInt(player.position.z));
  Vector3 CellPoint(Vector2Int c)=>new Vector3(c.x,Ground(c.x,c.y),c.y);
  bool SoilValid(Vector2Int c){Vector3 p=CellPoint(c);if(CaveReserved(p,.65f)||LighthouseReserved(p,.65f)||GoldenRuinReserved(p,.65f)||BridgeReserved(p,.55f)||Bank(p.x,p.z)<3.3f||PathDistance(p.x,p.z)<2f||!Walkable(p)||NpcNearPoint(p,.85f))return false;
   return !blockers.ContainsExpandedXZ(p,.6f);}
  void RenderPlot(FarmPlot f){
   SetFarmSurface(new Vector2Int(f.x,f.z),f);
   int stage=f.crop<0?0:Mathf.Clamp(Mathf.FloorToInt((f.growth+f.growthFraction)*3/CropDays(f.crop)),0,3);
   if(f.crop>=0&&f.visual!=null&&f.renderedCrop==f.crop&&f.renderedStage==stage)return;
   if(f.visual!=null){f.visual.gameObject.SetActive(false);Destroy(f.visual.gameObject);f.visual=null;}
   f.renderedCrop=f.crop;f.renderedStage=stage;
   if(f.crop<0)return; // bare tilled cells need no renderer, collider or GameObject.
   f.visual=Pivot("Farm crop",landscape,CellPoint(new Vector2Int(f.x,f.z)));
   if(RenderDetailedCrop(f,stage))return;
   // Existing crop assets remain a safe fallback if the shared shader is unavailable.
   FarmModel("crop_"+f.crop+"_"+stage,f.visual);
  }
  int CropDays(int c)=>c==0||c==6?2:c==3||c==5?4:3;
  bool RootsAction(){
   var cell=TargetCell();farm.TryGetValue(cell,out var plot);
   if(pendingCraft>=34){
    if(CreativeItem(pendingCraft)||PaintPathItem(pendingCraft)||pendingCraft==HouseLotId||pendingCraft==HomeLotId||pendingCraft==SleepingBagId||pendingCraft==BridgeId||pendingCraft==ApiaryId||pendingCraft==RequestBoardId){OpenBuild(pendingCraft);return true;}
    if(ItemCount(pendingCraft)<1){pendingCraft=-1;return true;}
    if(plot!=null||!SoilValid(cell)){NotifyGather("Local ocupado");return true;}
    SetCount(pendingCraft,ItemCount(pendingCraft)-1);PlaceCraft(pendingCraft,CellPoint(cell));pendingCraft=-1;gatherCooldown=.35f;SaveRoots();return true;
   }
   if(pendingBench){
    if(ItemCount(11)<1){pendingBench=false;return true;}
    if(plot!=null||!SoilValid(cell)){NotifyGather("Local ocupado");return true;}
    SetCount(11,ItemCount(11)-1);PlaceBench(CellPoint(cell));pendingBench=false;gatherCooldown=.35f;SaveRoots();return true;
   }
   // Keep forward targeting, but let the player plant, water or dig the tile they just tilled.
   if(plot==null&&(gatherTool==GatherTool.Hand||gatherTool==GatherTool.Water||gatherTool==GatherTool.Shovel)&&farm.TryGetValue(FeetCell(),out var under)){cell=FeetCell();plot=under;}
   if(gatherTool==GatherTool.Hand&&plot==null&&selectedSeed==6&&ItemCount(FarmSeedId(6))>0&&PaintedPathAt(cell)==0&&SoilValid(cell)){
    plot=new FarmPlot{x=cell.x,z=cell.y,wet=Rainy};farm.Add(cell,plot);
   }
   if(gatherTool==GatherTool.Hoe||gatherTool==GatherTool.IronHoe){
    cell=FeetCell();
    farm.TryGetValue(cell,out plot);
    if(plot!=null){NotifyGather("Solo já preparado");return true;}
    if(PaintedPathAt(cell)!=0){NotifyGather("Remova o caminho antes de plantar");return true;}
    if(!SoilValid(cell)){NotifyGather("Escolha uma área de grama livre");return true;}
    plot=new FarmPlot{x=cell.x,z=cell.y,wet=Rainy};farm.Add(cell,plot);RenderPlot(plot);NotifyGather("Solo preparado");}
   else if(gatherTool==GatherTool.Water){
    if(plot==null||plot.crop<0){NotifyGather("Aproxime-se de uma plantação");return true;}if(plot.wet){NotifyGather("Plantação já regada");return true;}plot.wet=true;RenderPlot(plot);NotifyGather("Plantação regada");}
   else if(gatherTool==GatherTool.Shovel){
    if(plot==null)return DigTreasureCell(cell);
    if(plot.crop>=0&&!AddItem(FarmSeedId(plot.crop),1)){NotifyGather("Mochila cheia");return true;}
    if(plot.visual!=null){plot.visual.gameObject.SetActive(false);Destroy(plot.visual.gameObject);}
    farm.Remove(cell);SetFarmSurface(cell,null);NotifyGather("Grama restaurada");}
   else if(gatherTool==GatherTool.Hand&&plot!=null){
    if(plot.crop<0){
     if(ItemCount(FarmSeedId(selectedSeed))<=0){NotifyGather("Selecione e fabrique sementes");return true;}
     SetCount(FarmSeedId(selectedSeed),ItemCount(FarmSeedId(selectedSeed))-1);plot.crop=selectedSeed;plot.growth=0;plot.growthFraction=0;plot.fertilized=false;plot.wet=Rainy;RenderPlot(plot);NotifyGather("Semente plantada");
    }else if(plot.growth>=CropDays(plot.crop)){
     if(!AddItem(FarmProduceId(plot.crop),1)){NotifyGather("Mochila cheia");return true;}
     if(!AddItem(FarmSeedId(plot.crop),1)){
      SetCount(FarmProduceId(plot.crop),ItemCount(FarmProduceId(plot.crop))-1);SyncBag();NotifyGather("Mochila cheia");return true;
     }
     harvested=Mathf.Min(harvested+1,1000000);villageCheckClock=0;if(plot.crop==3||plot.crop==5)plot.growth=2;else{plot.crop=-1;plot.growth=0;}plot.fertilized=false;plot.growthFraction=0;plot.wet=Rainy;RenderPlot(plot);NotifyGather("Colheita realizada");
    }else{NotifyGather("Ainda crescendo");return true;}
   }else return false;
   int used=(int)gatherTool;if(used>=3&&used<=5||used==10)WearTool(used);
   gatherCooldown=.38f;swingClock=.32f;SaveRoots();return true;
  }
  void RenderLegacyGardenItem(Transform anchor,string key,float scale){
   var visual=new GameObject(key).transform;
   visual.SetParent(anchor,false);
   var position=anchor.position;
   visual.position=new Vector3(position.x,Ground(position.x,position.z),position.z);
   visual.localScale=Vector3.one*scale;
   RenderCottage(CottageFirst+System.Array.IndexOf(CottageKeys,"cottage_"+key),visual);
  }
  void PlaceBench(Vector3 p,int rotation=0){benchPoints.Add(p);benchRotations.Add(rotation);var t=Pivot("Crafting workbench",landscape,p);t.localRotation=Quaternion.Euler(0,90*rotation,0);
   RenderLegacyGardenItem(t,"wood_table",.80f);
   blockers.Add(new Bounds(p+Vector3.up*.35f,rotation%2==0?new Vector3(1.05f,.7f,.6f):new Vector3(.6f,.7f,1.05f)));
  }
  void PlaceCraft(int id,Vector3 p,int rotation=0){
   if(id==ApiaryId){PlaceApiary(p,rotation);return;}
   if(id==SleepingBagId){PlaceSleepingBag(p,rotation);return;}
   if(VillageDecor(id)){PlaceVillageDecor(id,p,rotation);return;}
    if(id<34||id>36)return;
   placedCrafts.Add(new PlacedCraft{id=id,position=p,rotation=rotation});
   var t=Pivot(StackName(id),landscape,p);t.localRotation=Quaternion.Euler(0,90*rotation,0);
   string model=id==34?"chair_cushion":id==35?"planter":"log_fence";
   IndexVillageStop(id,t);RenderLegacyGardenItem(t,model,id==36?.78f:id==35?1.25f:1f);
   blockers.Add(new Bounds(p+Vector3.up*.35f,rotation%2==0?new Vector3(.9f,.7f,.65f):new Vector3(.65f,.7f,.9f)));
  }
  void CraftRecipe(int r){
   if(r<0||r>=recipes.Length||!DemoRecipe(r)||!PirateRecipeUnlocked(r)||!RecipeAccessible(r)){craftFeedback="Requer bancada de trabalho";return;}
   if(RecipeOwned(r)){craftFeedback="Você já possui esta ferramenta";return;}
   if(recipeOutput[r]==HomeLotId&&(ReservedHouse(HomeOwner)||ItemCount(HomeLotId)>0)){craftFeedback="Você já tem uma casa ou lote próprio";return;}
   if(!RecipeAffordable(r)){craftFeedback="Materiais insuficientes";return;}
   int id=recipeOutput[r],amount=recipeAmount[r];
   for(int i=0;i<ingredientIds.Length;i++)SetCount(ingredientIds[i],ItemCount(ingredientIds[i])-costs[r,i]);
   if((IsStackItem(id)&&ItemCount(id)>int.MaxValue-amount)||!HasBagSpace(id,amount)){
    for(int i=0;i<ingredientIds.Length;i++)SetCount(ingredientIds[i],ItemCount(ingredientIds[i])+costs[r,i]);
    SyncBag();craftFeedback="Mochila cheia";return;
   }
   if(ToolIndex(id)>0){
    int tool=ToolIndex(id);RestoreToolDurability(tool);
    if(tool>=3&&tool<=5)rootTools[tool-3]=true;
    else if(tool>=6&&tool<=7)wildTools[tool-6]=true;
   }else SetCount(id,ItemCount(id)+amount);
   if(HomeFurniture(id))lifetimeFurniture=Mathf.Min(1000000,lifetimeFurniture+amount);
   if(r>=4&&r<8)selectedSeed=r-4;
   SyncBag();craftFeedback="Fabricado: "+recipes[r];PlayGather(pickupClip);NotifyGather(craftFeedback);SaveRoots();
  }
  void UpdateRoots(float dt){if(!rootsReady||demoFinished)return;UpdateVillageDecorLights();TickFarmBuffs(Time.unscaledDeltaTime);dayClock+=Time.unscaledDeltaTime;saveClock+=Time.unscaledDeltaTime;
   if(dayClock>=DaySeconds){AdvanceWorldDay(dayClock-DaySeconds);}
    if(saveClock>=12){saveClock=0;SaveRoots();}
   }
   void AdvanceWorldDay(float nextClock){
    if(WebDemo&&(demoFinished||day>=WebDemoDays)){FinishWebDemo();return;}
     var previousWeather=WeatherForDay(day);bool wasRainy=previousWeather==WeatherKind.Rain||previousWeather==WeatherKind.Storm;
     FairBeforeDayAdvance();dayClock=Mathf.Max(0,nextClock);day++;
    villageCheckClock=0;RefreshHouseLots();AssignResidentHouses();
    var next=WeatherForDay(day);bool nextRain=next==WeatherKind.Rain||next==WeatherKind.Storm;
    foreach(var f in farm.Values){
     if(f.crop>=0&&(f.wet||wasRainy)){
      float progress=Mathf.Min(CropDays(f.crop),f.growth+f.growthFraction+(wasRainy?1.5f:1f)+(f.fertilized?1f:0f)+(ApiaryPollination(f)&&!wasRainy?.5f:0f));
      f.growth=Mathf.FloorToInt(progress);f.growthFraction=progress-f.growth;f.fertilized=false;
     }
     f.wet=nextRain;RenderPlot(f);
    }
    ProduceHoney(wasRainy);AdvancePlantedTrees();RenewNaturalResources();RefreshBiomeResources();RefreshCotton();RenewNaturalBranches();SaveRoots();
   }
  string lastWrittenSnapshot;
  int lastWrittenSlot=-1,lastWrittenMap=-1;
   void SaveRoots(){if(worldEntryInProgress||DeveloperWorld||!rootsReady||player==null)return;
   var plots=new List<FarmPlot>(farm.Values);var drops=new List<DropState>();foreach(var d in gatherDrops)if(d.root!=null)drops.Add(new DropState{kind=d.kind,position=d.point});
   var damaged=new List<NodeState>();foreach(var n in gatherNodes)if(n.root!=null&&n.hp>0&&n.hp<GatherNodeMaxHp)damaged.Add(new NodeState{key=NodeKey(n.root.position),hp=n.hp});
   SyncBag();var s=new RootsSave{caveSites=caveSites,nextVisitDay=nextVisitDay,lastVisitor=lastVisitor,pastVisitors=pastVisitors.ToArray(),fairCompletedWeek=fairCompletedWeek,fairOpenedDay=fairOpenedDay,fairStockWeek=fairStockWeek,fairSoldMask=fairSoldMask,fairChallengeWeek=fairChallengeWeek,fairChallengeBase=fairChallengeBase,fairRewardWeek=fairRewardWeek,fairSiteSaved=fairSiteSaved,fairCompact=fairCompact,fairSite=fairSite,reliefPoints=CaptureRelief(),channels=new List<Vector2Int>(waterways).ToArray(),lighthousePlaced=lighthousePlaced,lighthousePoint=lighthousePoint,lighthouseYaw=lighthouseYaw,goldenRuinPlaced=goldenRuinPlaced,goldenRuinPreReserved=goldenRuinPreReserved,goldenRuinClaimed=goldenRuinClaimed,goldenRuinPoint=goldenRuinPoint,goldenRuinScale=goldenRuinScale,goldenRuinTurn=goldenRuinTurn,extraFishCounts=extraFishCounts,fishRecordLength=fishRecordLength,fishRecordWeight=fishRecordWeight,fishMeanSize=fishMeanSize,requestBoardIntroDone=requestBoardIntroDone,requestBoardDay=requestBoardDay,requestBoardDone=requestBoardDone,canoeRecipe=canoeRecipe,canoeFishingUnlocked=canoeFishingUnlocked,cottonResourceDay=cottonResourceDay,pirateRecipeFlags=pirateRecipeFlags,pirateMapSaleDay=pirateMapSaleDay,treasureActive=treasureActive,treasureTarget=treasureTarget,treasureHoles=treasureHoles.ToArray(),plantedTrees=plantedTrees.ToArray(),lifetimeLogs=lifetimeLogs,lifetimeFurniture=lifetimeFurniture,netTier=netTier,apiaryHoney=apiaryHoney,bugCommissionDay=bugCommissionDay,durabilityVersion=2,toolWear=(int[])toolDurability.Clone(),biomeResourceDay=biomeResourceDay,eventDay=eventDay,eventMask=eventMask,eventPoints=eventPoints,meteorStateVersion=meteorStateVersion,meteorLandedClock=meteorLandedClock,mapId=worldMap,timeVersion=2,harvested=harvested,carrotBuff=carrotBuff,potatoBuff=potatoBuff,leaves=leaves,rodTier=rodTier,bait=fishingBait,travelerHint=travelerHint,houses=CaptureHouseLots(),npcs=CaptureNpcState(),bagIds=bagIds,bagAmounts=bagAmounts,quick=activeQuick,resources=gathered,items=extraItems,tools=rootTools,wildTools=wildTools,discoveries=discoveries,position=CaveInside?caveReturn:HomeInside?homeReturn:CanoeActive?canoeSafeShore:player.position,day=day,clock=dayClock,seed=selectedSeed,weatherSeed=weatherSeed,plots=plots.ToArray(),removed=new List<string>(removedNodes).ToArray(),benches=benchPoints.ToArray(),benchAngles=benchRotations.ToArray(),placed=placedCrafts.ToArray(),paintedPaths=CapturePaintedPaths(),drops=drops.ToArray(),damaged=damaged.ToArray()};
   string next=JsonUtility.ToJson(s);string previous=PlayerPrefs.GetString(RootsSaveKey,"");
   if(next==previous)return;
   if((lastWrittenSlot==currentWorldSlot&&lastWrittenMap==worldMap&&previous==lastWrittenSnapshot)||ParseAlphaSave(previous)?.mapId==worldMap)PlayerPrefs.SetString(AlphaBackupKey(currentWorldSlot),previous);
   PlayerPrefs.SetString(RootsSaveKey,next);PlayerPrefs.Save();
   lastWrittenSlot=currentWorldSlot;lastWrittenMap=worldMap;lastWrittenSnapshot=next;
  }
  bool LoadRoots(){rootsReady=false;try{
   if(!PlayerPrefs.HasKey(RootsSaveKey)&&!PlayerPrefs.HasKey(AlphaBackupKey(currentWorldSlot))){rootsReady=true;return true;}
   ResetTreasure();
   var s=ReadAlphaSave(currentWorldSlot);if(s==null||s.mapId!=worldMap)throw new InvalidOperationException("Invalid world save or island identifier");
   fairCompletedWeek=Mathf.Clamp(s.fairCompletedWeek,0,Mathf.Max(0,s.day/7));fairOpenedDay=s.fairOpenedDay==s.day?s.day:0;fairStockWeek=s.fairStockWeek;fairSoldMask=s.fairSoldMask&15;fairChallengeWeek=s.fairChallengeWeek;fairChallengeBase=Mathf.Max(0,s.fairChallengeBase);fairRewardWeek=s.fairRewardWeek;fairSiteSaved=s.fairSiteSaved&&ValidSavedPoint(s.fairSite);fairSite=s.fairSite;fairCompact=s.fairCompact;
   RestoreRelief(s.reliefPoints,s.channels);caveSites=s.caveSites;
   if(s.resources!=null)Array.Copy(s.resources,gathered,Math.Min(s.resources.Length,gathered.Length));
   lifetimeLogs=Mathf.Max(s.lifetimeLogs,Mathf.Max(0,gathered[0]));lifetimeFurniture=Mathf.Clamp(s.lifetimeFurniture,0,1000000);netTier=Mathf.Clamp(s.netTier,0,2);apiaryHoney=Mathf.Clamp(s.apiaryHoney,0,999);bugCommissionDay=Mathf.Max(0,s.bugCommissionDay);
   if(s.items!=null)Array.Copy(s.items,extraItems,Math.Min(s.items.Length,extraItems.Length));
   for(int i=0;i<gathered.Length;i++)gathered[i]=Mathf.Max(0,gathered[i]);
   for(int i=0;i<extraItems.Length;i++)extraItems[i]=Mathf.Max(0,extraItems[i]);
   if(s.tools!=null)Array.Copy(s.tools,rootTools,Math.Min(s.tools.Length,rootTools.Length));
   if(s.wildTools!=null)Array.Copy(s.wildTools,wildTools,Math.Min(s.wildTools.Length,wildTools.Length));
   rodTier=Mathf.Clamp(s.rodTier,0,2);
   for(int i=1;i<toolDurability.Length;i++){
    toolDurability[i]=i>=8?0:ToolMaxDurability(i);
    if(s.durabilityVersion>=1&&s.toolWear!=null&&i<s.toolWear.Length)toolDurability[i]=Mathf.Clamp(s.toolWear[i],0,ToolMaxDurability(i));
    if(toolDurability[i]==0){if(i>=3&&i<6)rootTools[i-3]=false;else if(i>=6&&i<=7)wildTools[i-6]=false;}
   }
   if(s.discoveries!=null)Array.Copy(s.discoveries,discoveries,Math.Min(s.discoveries.Length,discoveries.Length));
   for(int i=0;i<discoveries.Length;i++)discoveries[i]=Mathf.Max(0,discoveries[i]);
   biomeResourceDay=s.biomeResourceDay;eventDay=s.eventDay;eventMask=s.eventMask;eventPoints=s.eventPoints;meteorStateVersion=s.meteorStateVersion;meteorLandedClock=s.meteorLandedClock!=null&&s.meteorLandedClock.Length==4?s.meteorLandedClock:new float[4];weatherSeed=s.weatherSeed;day=Mathf.Max(1,s.day);float savedDaySeconds=s.timeVersion==0?120f:s.timeVersion==1?840f:DaySeconds;float clockScale=DaySeconds/savedDaySeconds;dayClock=FiniteSaveValue(s.clock)?Mathf.Clamp(s.clock*clockScale,0,DaySeconds-.001f):0;selectedSeed=Mathf.Clamp(s.seed,0,6);harvested=Mathf.Clamp(s.harvested,0,1000000);carrotBuff=FiniteSaveValue(s.carrotBuff)?Mathf.Clamp(s.carrotBuff,0,240):0;potatoBuff=FiniteSaveValue(s.potatoBuff)?Mathf.Clamp(s.potatoBuff,0,180):0;
   if(eventPoints!=null&&eventPoints.Length==8)for(int i=0;i<eventPoints.Length;i++)if(!ValidSavedPoint(eventPoints[i]))eventPoints[i]=Vector3.zero;
   for(int i=0;i<meteorLandedClock.Length;i++)meteorLandedClock[i]=FiniteSaveValue(meteorLandedClock[i])?Mathf.Clamp(meteorLandedClock[i]*clockScale,0,DaySeconds):0;
   if(s.removed!=null)foreach(var key in s.removed)if(!string.IsNullOrEmpty(key))removedNodes.Add(key);
   var damaged=new Dictionary<string,int>();if(s.damaged!=null)foreach(var n in s.damaged)if(n!=null&&!string.IsNullOrEmpty(n.key))damaged[n.key]=n.hp;
   for(int i=gatherNodes.Count-1;i>=0;i--){var n=gatherNodes[i];string key=NodeKey(n.root.position);if(removedNodes.Contains(key)){blockers.Remove(n.obstacle);Destroy(n.root.gameObject);UnregisterGatherNode(i);}else if(damaged.TryGetValue(key,out int hp))n.hp=Mathf.Clamp(hp+(s.durabilityVersion==0?2:0),1,GatherNodeMaxHp);}
   if(s.drops!=null){
    foreach(var d in gatherDrops)if(d.root!=null){d.root.gameObject.SetActive(false);Destroy(d.root.gameObject);}gatherDrops.Clear();
    int savedBranches=0;foreach(var d in s.drops)if(d!=null&&d.kind==1&&ValidSavedPoint(d.position))savedBranches++;
    int branchCap=Mathf.Max(8,naturalBranches.Count);
    // Thin only excess loose branches from older worlds, not collected inventory.
    foreach(var d in s.drops)if(d!=null&&d.kind>=0&&d.kind<=CottonDrop&&ValidSavedPoint(d.position)){
     if(d.kind==1&&savedBranches>branchCap&&ResourceHash(d.position)%100u<38u){savedBranches--;continue;}
     SpawnGatherDrop(d.kind,d.position);
    }
   }
   if(s.plots!=null)foreach(var f in s.plots){
    if(f==null||f.crop < -1||f.crop>6||Mathf.Abs((float)f.x)>Extent||Mathf.Abs((float)f.z)>Extent)continue;
    var cell=new Vector2Int(f.x,f.z);if(farm.ContainsKey(cell))continue;
    if(f.crop>=0){f.growth=Mathf.Clamp(f.growth,0,CropDays(f.crop));f.growthFraction=FiniteSaveValue(f.growthFraction)?Mathf.Clamp01(f.growthFraction):0;}
    farm[cell]=f;RenderPlot(f);
   }
   if(s.benches!=null)for(int i=0;i<s.benches.Length;i++)if(ValidSavedPoint(s.benches[i]))PlaceBench(s.benches[i],s.benchAngles!=null&&i<s.benchAngles.Length?((s.benchAngles[i]%4)+4)%4:0);
   if(s.placed!=null)foreach(var obj in s.placed){if(obj==null||!ValidSavedPoint(obj.position))continue;if(DeckItem(obj.id)){if(ValidSavedPoint(obj.bridgeEnd))RestoreWoodenBridge(obj);}else if(obj.id==CreativeFirst+25)PlaceVillageDecor(obj.id,obj.position,((obj.rotation%4)+4)%4,obj.sign);else PlaceCraft(obj.id,obj.position,((obj.rotation%4)+4)%4);}
   RestorePaintedPaths(s.paintedPaths);RestoreHouseLots(s.houses);RestorePlantedTrees(s.plantedTrees,damaged);
   // New deposits must not overlap structures or farms from an existing save.
   for(int i=gatherNodes.Count-1;i>=0;i--){
    var n=gatherNodes[i];if(!n.copper||n.root==null)continue;
    var p=n.root.position;blockers.Remove(n.obstacle);
    bool clear=!blockers.IntersectsCircle(p,.65f)&&ResidentPlotClear(p);
    if(clear){blockers.Add(n.obstacle);continue;}
    removedNodes.Add(NodeKey(p));n.root.gameObject.SetActive(false);Destroy(n.root.gameObject);UnregisterGatherNode(i);
   }
   RestoreGoldenRuin(s);RestoreLighthouse(s);RestoreFishStats(s);requestBoardIntroDone=s.requestBoardIntroDone;requestBoardDay=s.requestBoardDay;requestBoardDone=s.requestBoardDone&127;RefreshRequestBoard();if(clockScale!=1f){if(s.treasureHoles!=null)foreach(var hole in s.treasureHoles)if(hole!=null&&FiniteSaveValue(hole.dugClock))hole.dugClock*=clockScale;if(s.npcs!=null)foreach(var npc in s.npcs)if(npc!=null&&FiniteSaveValue(npc.homeUntil))npc.homeUntil*=clockScale;}RestoreTreasure(s);canoeFishingUnlocked=canoeRecipe&&s.canoeFishingUnlocked;RestoreBag(s.bagIds,s.bagAmounts,s.quick);
   if(ValidSavedPoint(s.position)&&Walkable(s.position)){var p=s.position;p.y=WalkingGround(p)+.025f;player.position=p;}
   leaves=Mathf.Max(0,s.leaves);rodTier=Mathf.Clamp(s.rodTier,0,2);fishingBait=Mathf.Clamp(s.bait,0,999);travelerHint=s.travelerHint;
   nextVisitDay=s.nextVisitDay;lastVisitor=s.lastVisitor;if(s.pastVisitors!=null)pastVisitors.AddRange(s.pastVisitors);
   ApplyRodUpgrade();RestoreNpcState(s.npcs);AssignResidentHouses();
   rootsReady=true;return true;
  }catch(Exception ex){worldLoadError=ex.GetType().Name+": "+ex.Message;Debug.LogError("Could not load Roots save: "+ex);rootsReady=false;return false;}}
  Vector2 CraftCenter()=>TouchCenter(4);
  Rect RootsPanel(){var s=Screen.safeArea;float k=UiScale,w=Mathf.Min(790,s.width/k-28),h=Mathf.Min(500,s.height/k-30);return new Rect(s.center.x/k-w/2,(Screen.height-s.center.y)/k-h/2,w,h);}
  Rect CraftTab(Rect p,int i){float w=(p.width-32)/craftCategories.Length;return new Rect(p.x+16+i*w,p.y+51,w-4,60);}
  float CraftListWidth(Rect p)=>p.width*.52f;
  Rect RecipeCell(Rect p,int i){float w=(CraftListWidth(p)-25)/2,h=(p.height-180)/(craftCategory==1||craftCategory==0||craftCategory==4?4:3);return new Rect(p.x+16+(i%2)*(w+5),p.y+125+(i/2)*h,w,h-5);}
  Rect CraftDetail(Rect p)=>new Rect(p.x+CraftListWidth(p)+15,p.y+125,p.width-CraftListWidth(p)-31,p.height-180);
  Rect CraftMake(Rect p){var d=CraftDetail(p);return new Rect(d.x+6,p.yMax-48,d.width-12,38);}
  Rect BenchButton(Rect p)=>new Rect(p.x+58,p.yMax-48,CraftListWidth(p)-94,38);
   Rect CraftPageButton(Rect p,int i)=>new Rect(i==0?p.x+16:p.x+CraftListWidth(p)-30,p.yMax-48,38,38);
   int CraftPageSize=>craftCategory==1||craftCategory==0||craftCategory==4?8:6;
  bool RootsPointer(Vector2 screen){
   var pt=GatherGuiPoint(screen);var panel=RootsPanel();
   if(TouchControls&&Vector2.Distance(screen,CraftCenter())<43*UiScale){if(craftOpen)craftOpen=false;else OpenCraft(false);return true;}
   if(!craftOpen)return false;
   if(!panel.Contains(pt)||new Rect(panel.xMax-55,panel.y+8,42,42).Contains(pt)){craftOpen=false;return true;}
   for(int i=0;i<craftCategories.Length;i++)if(CraftTab(panel,i).Contains(pt)){craftCategory=i;craftPage=0;craftSelected=-1;craftFeedback="";return true;}
   var list=CategoryRecipes();int pages=Mathf.Max(1,(list.Count+CraftPageSize-1)/CraftPageSize);craftPage=Mathf.Clamp(craftPage,0,pages-1);
    for(int k=0;k<2;k++)if(CraftPageButton(panel,k).Contains(pt)){craftPage=(craftPage+(k==0?pages-1:1))%pages;craftSelected=-1;craftFeedback="";return true;}
    for(int i=0;i<CraftPageSize&&craftPage*CraftPageSize+i<list.Count;i++)if(RecipeCell(panel,i).Contains(pt)){craftSelected=list[craftPage*CraftPageSize+i];craftFeedback="";return true;}
   if(CraftMake(panel).Contains(pt)&&craftSelected>=0){CraftRecipe(craftSelected);return true;}
   if(BenchButton(panel).Contains(pt)&&craftSelected>=0){
    int id=recipeOutput[craftSelected];
    if(BuildItem(id)&&ItemCount(id)>0){
     OpenBuild(id);
    }
   }
   return true;
  }
  void FillRect(Rect r,Color c){UiBox(r,c,0);}
  void RootsHUD(){
   if(!craftOpen)return;
   if(craftAtBench&&!BenchNearby()){craftAtBench=false;craftFeedback="Você se afastou da bancada";}
   var p=RootsPanel();UiScrim();UiPanel(p);
   UiLabel(new Rect(p.x+18,p.y+5,p.width-85,40),craftAtBench?"Bancada de trabalho":"Crafting pessoal",uiHeading);
   UiClose(new Vector2(p.xMax-34,p.y+27));
   for(int i=0;i<craftCategories.Length;i++){
    var t=CraftTab(p,i);bool selected=i==craftCategory;UiTile(t,selected);GatherIcon(craftCategoryIcons[i],new Vector2(t.center.x,t.y+19),29);
    UiLabel(new Rect(t.x,t.y+33,t.width,23),craftCategories[i],selected?uiDarkCenter:uiSmall);
   }
   var list=CategoryRecipes();int pages=Mathf.Max(1,(list.Count+CraftPageSize-1)/CraftPageSize);craftPage=Mathf.Clamp(craftPage,0,pages-1);int start=craftPage*CraftPageSize;
    if(craftSelected<0&&start<list.Count)craftSelected=list[start];
    for(int k=0;k<2;k++){var q=CraftPageButton(p,k);UiTile(q,pages>1);UiLabel(q,k==0?"‹":"›",uiSmall);}
    for(int i=0;i<CraftPageSize&&start+i<list.Count;i++){
     int id=list[start+i];var r=RecipeCell(p,i);bool access=RecipeAccessible(id);
    UiTile(r,id==craftSelected);GatherIcon(id==8?RodIcon(rodTier):recipeIcons[id],new Vector2(r.center.x,r.y+r.height*.36f),Mathf.Min(43,r.height*.55f));
    UiLabel(new Rect(r.x+2,r.y+r.height*.62f,r.width-4,r.height*.35f),recipes[id],id==craftSelected?uiDarkCenter:uiSmall);
    if(!access)UiLabel(new Rect(r.x+2,r.y+2,72,16),"Bancada",id==craftSelected?uiDarkCenter:uiSmall);
   }
   var d=CraftDetail(p);UiBox(d,UiTileColor,12);
   if(craftSelected>=0){
    int r=craftSelected;
    GatherIcon(r==8?RodIcon(rodTier):recipeIcons[r],new Vector2(d.x+40,d.y+35),52);
    UiLabel(new Rect(d.x+73,d.y+5,d.width-79,40),recipes[r],uiLabel);
    UiLabel(new Rect(d.x+73,d.y+44,d.width-79,24),AdvancedRecipe(r)?"Requer bancada":"Receita pessoal",uiSecondary);
    float y=d.y+69;
    for(int i=0;i<ingredientIds.Length;i++)if(costs[r,i]>0){
     int id=ingredientIds[i],have=ItemCount(id),need=costs[r,i];
     GatherIcon(StackIcon(id),new Vector2(d.x+23,y+12),22);
     UiLabel(new Rect(d.x+39,y,d.width-102,24),StackName(id),uiSecondary);
     var style=new UiTextStyle(uiSmall){color=have>=need?C("b8e39a"):C("f2a28e")};
     UiLabel(new Rect(d.xMax-60,y,55,24),have+"/"+need,style);y+=24;
    }
    UiLabel(new Rect(d.x+8,d.yMax-38,d.width-16,34),craftFeedback!=""?craftFeedback:RecipeOwned(r)?"Já fabricada":!RecipeAccessible(r)?"Interaja com uma bancada":!RecipeAffordable(r)?"Materiais insuficientes":"Produz "+recipeAmount[r]+" unidade(s)",uiSmall);
    bool ready=RecipeAccessible(r)&&RecipeAffordable(r)&&!RecipeOwned(r);
    var make=CraftMake(p);UiTile(make,ready);UiLabel(make,"Fabricar",ready?uiDarkCenter:uiSmall);
    int output=recipeOutput[r];if(BuildItem(output)&&ItemCount(output)>0){var place=BenchButton(p);UiTile(place,true);UiLabel(place,"Posicionar ("+ItemCount(output)+")",uiDarkCenter);}
   }
  }
 }
}
