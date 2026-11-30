using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int CottonId=80,FabricId=81,GoldOreId=82,HelmId=83,PirateFlagId=84,FakeChestId=85,CottonDrop=10;
  int cottonResourceDay,pirateRecipeFlags;
  bool treasureReceiptOpen;
  float treasureReceiptReady;
  readonly List<string> treasureReceiptLabels=new List<string>(6),treasureReceiptIcons=new List<string>(6);
  readonly string[] pirateItemNames={"Algodão","Tecido","Minério de ouro","Leme","Bandeira pirata","Baú do tesouro falso"};
  readonly string[] pirateItemIcons={"cotton","fabric","gold_ore","helm","pirate_flag","fake_chest"};
  bool PirateRecipeUnlocked(int r)=>r==39?canoeRecipe:r!=37&&r!=38||r==37&&(pirateRecipeFlags&1)!=0||r==38&&(pirateRecipeFlags&2)!=0;
  void RefreshCotton(){
   if(!rootsReady||cottonResourceDay==day||Resources.Load<GameObject>("FarmArt/cotton")==null)return;
   int count=0,cap=LargeIsland?9:5;foreach(var d in gatherDrops)if(d.kind==CottonDrop&&d.root!=null)count++;
   var rng=new System.Random(unchecked(82193+worldMap*1949+day*7117));
   for(int i=0;i<1800&&count<cap;i++){
    float x=((float)rng.NextDouble()*120-60)*IslandSizeScale,z=((float)rng.NextDouble()*112-56)*IslandSizeScale;
    var p=new Vector3(x,Ground(x,z),z);var biome=BiomeAt(x,z);
    if(!ValidSavedPoint(p)||(biome!=Biome.Meadow&&biome!=Biome.Forest&&biome!=Biome.Golden)||Bank(x,z)<2.0f||!Walkable(p)||NpcNearPoint(p,1.3f)||farm.ContainsKey(new Vector2Int(Mathf.RoundToInt(x),Mathf.RoundToInt(z))))continue;
    bool near=false;foreach(var d in gatherDrops)if(GatherDistance(p,d.point)<2.5f){near=true;break;}if(near)continue;
    int before=gatherDrops.Count;SpawnGatherDrop(CottonDrop,p);if(gatherDrops.Count>before)count++;
   }
   cottonResourceDay=day;
  }
  bool ClaimPirateTreasure(out string message){
   // Deterministic for each map purchase: closing the game or a full backpack cannot reroll loot.
   var rng=new System.Random(unchecked(worldMap*73856093+pirateMapSaleDay*19349663+92821));
   int reward=rng.Next(500,1251),iron=rng.NextDouble()<.50?rng.Next(2,6):0,gold=rng.NextDouble()<.25?rng.Next(1,4):0,helm=rng.NextDouble()<.05?1:0;
   bool flag=rng.NextDouble()<.20&&(pirateRecipeFlags&1)==0,chest=rng.NextDouble()<.15&&(pirateRecipeFlags&2)==0;
   int[] ids={IronId,GoldOreId,HelmId};int[] amounts={iron,gold,helm};int[] previous={ItemCount(IronId),ItemCount(GoldOreId),ItemCount(HelmId)};
   int map=ItemCount(TreasureMapId);var oldIds=(int[])bagIds.Clone();var oldAmounts=(int[])bagAmounts.Clone();int oldQuick=activeQuick;SetCount(TreasureMapId,0);SyncBag();
   for(int i=0;i<ids.Length;i++){
    if(amounts[i]==0)continue;
    if(!AddItem(ids[i],amounts[i])){
     for(int j=0;j<ids.Length;j++)SetCount(ids[j],previous[j]);SetCount(TreasureMapId,map);RestoreBag(oldIds,oldAmounts,oldQuick);
     message="Mochila cheia";NotifyGather(message);return false;
    }
   }
   leaves+=reward;if(flag)pirateRecipeFlags|=1;if(chest)pirateRecipeFlags|=2;
   var parts=new List<string>{"Tesouro encontrado! +"+reward+" folhas"};
   if(iron>0)parts.Add("+"+iron+" "+StackName(IronId));if(gold>0)parts.Add("+"+gold+" "+StackName(GoldOreId));if(helm>0)parts.Add("+1 Leme");
   if(flag)parts.Add("Receita: Bandeira pirata");if(chest)parts.Add("Receita: Baú do tesouro falso");
   message=string.Join(" • ",parts);
   OpenTreasureReceipt(reward,iron,gold,helm,flag,chest);return true;
  }
  void OpenTreasureReceipt(int reward,int iron,int gold,int helm,bool flag,bool chest){
   treasureReceiptLabels.Clear();treasureReceiptIcons.Clear();
   void Add(string icon,string label){treasureReceiptIcons.Add(icon);treasureReceiptLabels.Add(label);}
   Add("treasure_map","+"+reward+" folhas");
   if(iron>0)Add("iron","+"+iron+" "+StackName(IronId));
   if(gold>0)Add("gold_ore","+"+gold+" "+StackName(GoldOreId));
   if(helm>0)Add("helm","+1 Leme");
   if(flag)Add("pirate_flag","Receita: Bandeira pirata");
   if(chest)Add("fake_chest","Receita: Baú do tesouro falso");
   treasureReceiptOpen=true;treasureReceiptReady=Time.unscaledTime+.35f;
   moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;CancelBagDrag();
  }
  Rect TreasureReceiptPanel(){
   var safe=Screen.safeArea;float k=UiScale;
   float w=Mathf.Min(510,safe.width/k-32),h=Mathf.Min(142+treasureReceiptLabels.Count*49,safe.height/k-28);
   return new Rect(safe.center.x/k-w/2,(Screen.height-safe.center.y)/k-h/2,w,h);
  }
  Rect TreasureReceiptButton(Rect p)=>new Rect(p.x+18,p.yMax-56,p.width-36,42);
  void DrawTreasureReceipt(){
   var p=TreasureReceiptPanel();UiScrim();UiPanel(p);
   UiLabel(new Rect(p.x+18,p.y+8,p.width-36,40),"Tesouro encontrado!",uiHeading);
   int n=treasureReceiptLabels.Count;
   float step=Mathf.Min(49,(p.height-120)/Mathf.Max(1,n));
   for(int i=0;i<n;i++){
    var row=new Rect(p.x+18,p.y+53+i*step,p.width-36,step-4);
    UiTile(row);GatherIcon(treasureReceiptIcons[i],new Vector2(row.x+22,row.center.y),Mathf.Min(32,step-8));
    UiLabel(new Rect(row.x+45,row.y,row.width-52,row.height),treasureReceiptLabels[i],uiLabel);
   }
   var button=TreasureReceiptButton(p);UiTile(button,true);UiLabel(button,"Continuar",uiDarkCenter);
  }
  void UpdateTreasureReceipt(){
   // Finish the shovel animation while the world is paused.
   if(swingClock>0){
    swingClock=Mathf.Max(0,swingClock-Time.unscaledDeltaTime);
    rightArm.localRotation=Quaternion.Euler(-105*Mathf.Sin((1-swingClock/.32f)*Mathf.PI),0,-14);
   }
   if(Time.unscaledTime<treasureReceiptReady)return;
   bool close=Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space);
   var rect=TreasureReceiptButton(TreasureReceiptPanel());
   if(!TouchControls&&Input.GetMouseButtonDown(0))close|=rect.Contains(GatherGuiPoint(Input.mousePosition));
   for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);if(t.phase==TouchPhase.Began&&rect.Contains(GatherGuiPoint(t.position)))close=true;}
   if(close){treasureReceiptOpen=false;actionQueued=false;moveFinger=runFinger=-1;stick=Vector2.zero;running=false;}
  }

 }
}
