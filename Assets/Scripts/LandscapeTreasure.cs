using System;
using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int TreasureMapId=79, TreasureMapPrice=100;
  [Serializable] sealed class TreasureHole {
   public Vector3 position;
   public int dugDay;
   public float dugClock;
   [NonSerialized] public Transform visual;
  }
  readonly List<TreasureHole> treasureHoles=new List<TreasureHole>();
  int pirateMapSaleDay;
  bool pirateShop,treasureActive;
  Vector3 treasureTarget,treasureLastRoute;
  float treasureRouteAt,treasureCleanupAt,treasureLastRefresh;
  Mesh treasureRouteMesh;
  GameObject treasureRouteObject;
  readonly List<Vector3> treasureVertices=new List<Vector3>();
  readonly List<int> treasureIndices=new List<int>();
  static readonly Vector2Int[] treasureSteps={Vector2Int.right,Vector2Int.left,Vector2Int.up,Vector2Int.down};
  void OpenPirateShop(){OpenFishingShop();pirateShop=true;}
  string PirateStock(){
   if(pirateMapSaleDay==day)return "Mapa de hoje esgotado. Volte amanhã.";
   if(treasureActive)return "Encontre o tesouro atual primeiro.";
   if(leaves<TreasureMapPrice)return "Folhas insuficientes.";
   return "Um mapa por dia.";
  }
  Rect PirateBuyRect(Rect p)=>new Rect(p.x+20,p.y+180,p.width-40,54);
  void DrawPirateShop(){
   var p=FishingShopPanel();UiScrim();UiPanel(p);
   UiLabel(new Rect(p.x+20,p.y+10,p.width-230,42),"Pirata",uiHeading);
   UiLabel(new Rect(p.xMax-215,p.y+12,165,42),leaves+" folhas",uiLabel);
   UiClose(new Vector2(p.xMax-30,p.y+28));
   var row=new Rect(p.x+20,p.y+68,p.width-40,96);UiTile(row);
   GatherIcon("treasure_map",new Vector2(row.x+48,row.center.y),64);
   UiLabel(new Rect(row.x+94,row.y+8,row.width-104,32),"Mapa do tesouro",uiLabel);
   UiLabel(new Rect(row.x+94,row.y+42,row.width-104,44),"Siga a trilha pontilhada. Use uma pá no X.",uiSecondary);
   bool enabled=pirateMapSaleDay!=day&&!treasureActive&&leaves>=TreasureMapPrice;
   var buy=PirateBuyRect(p);UiBox(buy,enabled?UiAccentColor:UiSelectedColor,9);
   UiLabel(buy,pirateMapSaleDay==day?"Esgotado":treasureActive?"Mapa ativo":"Comprar • 100 folhas",enabled?uiDarkCenter:uiSmall);
   UiLabel(new Rect(p.x+20,p.y+242,p.width-40,42),PirateStock(),uiSecondary);
   UiLabel(new Rect(p.x+20,p.yMax-54,p.width-40,44),fishingShopMessage,uiSecondary);
  }
  void PirateShopPointer(Vector2 screen){
   var p=FishingShopPanel();var q=GatherGuiPoint(screen);
   if(FishingShopClose(p).Contains(q)||!p.Contains(q)){CloseFishingShop();return;}
   if(!PirateBuyRect(p).Contains(q))return;
   if(pirateMapSaleDay==day||treasureActive||leaves<TreasureMapPrice){fishingShopMessage=PirateStock();return;}
   if(!HasBagSpace(TreasureMapId,1)){fishingShopMessage="Mochila cheia";return;}
   if(!FindTreasureRoute(false,out var target,out var route)){fishingShopMessage="Não encontrei um local livre para o tesouro.";return;}
   if(!AddItem(TreasureMapId,1)){fishingShopMessage="Mochila cheia";return;}
   leaves-=TreasureMapPrice;pirateMapSaleDay=day;treasureActive=true;treasureTarget=target;
   treasureLastRoute=player.position;treasureRouteAt=0;DrawTreasureRoute(route);
   SaveRoots();PlayGather(pickupClip);CloseFishingShop();NotifyGather("Mapa comprado! Siga a trilha pontilhada.");
  }
  Vector2Int TreasureKey(Vector3 p)=>new Vector2Int(Mathf.RoundToInt(p.x),Mathf.RoundToInt(p.z));
  bool TreasureGround(Vector3 p){
   if(!ValidSavedPoint(p)||Mathf.Abs(p.x)>=Extent-2||Mathf.Abs(p.z)>=Extent-2||Bank(p.x,p.z)<1.7f||BridgeReserved(p,.55f)||!Walkable(p)||!ResidentPlotClear(p))return false;
   foreach(var h in treasureHoles)if(GatherDistance(h.position,p)<.8f)return false;
   foreach(var b in blockers)if(p.x>=b.min.x-.55f&&p.x<=b.max.x+.55f&&p.z>=b.min.z-.55f&&p.z<=b.max.z+.55f)return false;
   return true;
  }
  // Bounded breadth-first search over walkable land. Runs only on purchase or throttled route refresh.
  bool FindTreasureRoute(bool existing,out Vector3 target,out List<Vector3> route){
   target=treasureTarget;route=null;
   if(player==null||HomeInside)return false;
   var start=player.position;var from=TreasureKey(start);var goal=TreasureKey(treasureTarget);
   var parents=new Dictionary<Vector2Int,Vector2Int>();var frontier=new Queue<Vector2Int>();
   for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
    var k=from+new Vector2Int(dx,dz);var p=CellPoint(k);
    if(!RouteTerrain(p)||!RouteSegment(start,p))continue;
    parents[k]=k;frontier.Enqueue(k);
   }
   var candidates=new List<Vector2Int>();bool reached=false;int visits=0;
   while(frontier.Count>0&&visits++<2800){
    var k=frontier.Dequeue();var p=CellPoint(k);
    if(existing&&k==goal){reached=true;break;}
    float distance=GatherDistance(start,p);
    if(!existing&&distance>=10f&&distance<=23f&&TreasureGround(p))candidates.Add(k);
    foreach(var offset in treasureSteps){
     var next=k+offset;
     if(parents.ContainsKey(next)||(!existing&&Vector2Int.Distance(from,next)>25f))continue;
     var q=CellPoint(next);if(!RouteTerrain(q)||!RouteSegment(p,q))continue;
     parents[next]=k;frontier.Enqueue(next);
    }
   }
   if(!existing){
    if(candidates.Count==0)return false;
    goal=candidates[UnityEngine.Random.Range(0,candidates.Count)];target=CellPoint(goal);
   }else if(!reached)return false;
   route=new List<Vector3>();var current=goal;
   while(true){route.Add(CellPoint(current));var prev=parents[current];if(prev==current)break;current=prev;}
   route.Reverse();route.Insert(0,start);
   return true;
  }
  void TreasureQuad(Vector3 center,Vector3 direction,float length,float width){
   direction.y=0;if(direction.sqrMagnitude<.0001f)return;direction.Normalize();
   var side=new Vector3(-direction.z,0,direction.x)*width*.5f;var along=direction*length*.5f;
   int i=treasureVertices.Count;
   foreach(var raw in new[]{center-along-side,center-along+side,center+along+side,center+along-side}){
    var p=raw;p.y=WalkingGround(p)+.065f;treasureVertices.Add(p);
   }
   treasureIndices.Add(i);treasureIndices.Add(i+1);treasureIndices.Add(i+2);
   treasureIndices.Add(i);treasureIndices.Add(i+2);treasureIndices.Add(i+3);
  }
  void DrawTreasureRoute(List<Vector3> route){
   if(treasureRouteObject==null){
    treasureRouteMesh=new Mesh{name="Treasure dotted trail"};treasureRouteMesh.MarkDynamic();
    treasureRouteObject=MeshObject("Treasure dotted trail",treasureRouteMesh,AvatarMaterial("f5cf70"));
    var renderer=treasureRouteObject.GetComponent<MeshRenderer>();renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
   }
   treasureVertices.Clear();treasureIndices.Clear();
   if(route!=null)for(int i=1;i<route.Count;i++){
    var a=route[i-1];var b=route[i];float distance=GatherDistance(a,b);
    int n=Mathf.Max(1,Mathf.CeilToInt(distance/.55f));
    for(int j=0;j<n;j++)TreasureQuad(Vector3.Lerp(a,b,(j+.5f)/n),b-a,Mathf.Min(.25f,distance/n*.7f),.12f);
   }
   TreasureQuad(treasureTarget,new Vector3(1,0,1),.88f,.19f);TreasureQuad(treasureTarget,new Vector3(1,0,-1),.88f,.19f);
   treasureRouteMesh.Clear();treasureRouteMesh.SetVertices(treasureVertices);treasureRouteMesh.SetTriangles(treasureIndices,0);treasureRouteMesh.RecalculateNormals();treasureRouteMesh.RecalculateBounds();
  }
  void DrawTreasureHUD(){
   if(!treasureActive||inventoryOpen||craftOpen||journalOpen||fishingState>0)return;
   var safe=Screen.safeArea;float k=UiScale;
   var p=new Rect(safe.center.x/k-122,(Screen.height-safe.yMax)/k+99,244,36);
   UiBox(p,UiPanelColor,10);GatherIcon("treasure_map",new Vector2(p.x+22,p.center.y),28);
   UiLabel(new Rect(p.x+42,p.y,p.width-48,p.height),GatherDistance(player.position,treasureTarget)<2f?"Use a pá no X":"Tesouro • "+Mathf.CeilToInt(GatherDistance(player.position,treasureTarget))+" m",uiSmall);
  }
  void RenderTreasureHole(TreasureHole h){
   h.visual=Pivot("Excavation hole",landscape,h.position);
   // Ground remains walkable: a recessed-looking dark centre and low loose-earth rim.
   GatherPrimitive(PrimitiveType.Cylinder,h.visual,new Vector3(0,.025f,0),new Vector3(.66f,.014f,.66f),Quaternion.identity,"49382b");
   for(int i=0;i<8;i++){
    float a=i*Mathf.PI/4f;
    GatherPrimitive(PrimitiveType.Sphere,h.visual,new Vector3(Mathf.Cos(a)*.32f,.028f,Mathf.Sin(a)*.32f),new Vector3(.24f,.12f,.19f),Quaternion.Euler(0,-i*45,0),"95714f");
   }
  }
  bool DigTreasureCell(Vector2Int cell){
   var p=CellPoint(cell);
   bool found=treasureActive&&cell==TreasureKey(treasureTarget);
   if(!TreasureGround(p)){NotifyGather("Escolha um solo livre para escavar.");return true;}
   if(found&&leaves>int.MaxValue-400){NotifyGather("Carteira cheia.");return true;}
   if(treasureHoles.Count>=128){NotifyGather("Aguarde os buracos desaparecerem.");return true;}
   var hole=new TreasureHole{position=p,dugDay=day,dugClock=dayClock};treasureHoles.Add(hole);RenderTreasureHole(hole);
   if(found){
    int reward=UnityEngine.Random.Range(180,401);
    leaves+=reward;treasureActive=false;SetCount(TreasureMapId,0);SyncBag();
    if(treasureRouteObject!=null)treasureRouteObject.SetActive(false);
    if(inventorySelected==TreasureMapId)inventorySelected=-1;
    NotifyGather("Tesouro encontrado! +"+reward+" folhas");PlayGather(pickupClip);
   }else NotifyGather("Buraco escavado");
   WearTool((int)GatherTool.Shovel);gatherCooldown=.38f;swingClock=.32f;SaveRoots();return true;
  }
  bool HoleExpired(TreasureHole h)=>((long)day-h.dugDay)*DaySeconds+dayClock-h.dugClock>=DaySeconds;
  void CleanTreasureHoles(){
   bool changed=false;
   for(int i=treasureHoles.Count-1;i>=0;i--)if(HoleExpired(treasureHoles[i])){
    var h=treasureHoles[i];if(h.visual!=null){h.visual.gameObject.SetActive(false);Destroy(h.visual.gameObject);}
    treasureHoles.RemoveAt(i);changed=true;
   }
   if(changed)SaveRoots();
  }
  void TickTreasure(){
   if(!rootsReady)return;
   float now=Time.unscaledTime;
   if(now>=treasureCleanupAt){treasureCleanupAt=now+1f;CleanTreasureHoles();}
   bool visible=treasureActive&&!titleOpen&&!demoFinished&&!HomeInside&&homeTransition==0&&!buildOpen&&pausePage==0;
   if(treasureRouteObject!=null)treasureRouteObject.SetActive(visible);
   if(!visible||fishingShopOpen||npcDialogue!=null||inventoryOpen||craftOpen||journalOpen||now<treasureRouteAt)return;
   if(treasureRouteObject!=null&&GatherDistance(player.position,treasureLastRoute)<2.5f&&now-treasureLastRefresh<5f)return;
   treasureRouteAt=now+1.5f;treasureLastRefresh=now;treasureLastRoute=player.position;
   if(!TreasureGround(treasureTarget)&&FindTreasureRoute(false,out var replacement,out var newRoute)){
    treasureTarget=replacement;DrawTreasureRoute(newRoute);SaveRoots();return;
   }
   if(FindTreasureRoute(true,out _,out var route))DrawTreasureRoute(route);
   else DrawTreasureRoute(null);
  }
  void ResetTreasure(){
   foreach(var h in treasureHoles)if(h.visual!=null){h.visual.gameObject.SetActive(false);Destroy(h.visual.gameObject);}
   treasureHoles.Clear();treasureActive=false;pirateShop=false;pirateMapSaleDay=0;treasureTarget=Vector3.zero;treasureRouteAt=treasureCleanupAt=treasureLastRefresh=0;
   if(treasureRouteObject!=null)treasureRouteObject.SetActive(false);
  }
  void RestoreTreasure(RootsSave s){
   pirateMapSaleDay=Mathf.Clamp(s.pirateMapSaleDay,0,day);
   treasureActive=s.treasureActive&&ValidSavedPoint(s.treasureTarget)&&ItemCount(TreasureMapId)>0;treasureTarget=s.treasureTarget;
   SetCount(TreasureMapId,treasureActive?1:0);
   if(s.treasureHoles!=null)foreach(var h in s.treasureHoles){
    if(h==null||!ValidSavedPoint(h.position)||h.dugDay<1||h.dugDay>day||!FiniteSaveValue(h.dugClock)||h.dugClock<0||h.dugClock>=DaySeconds||HoleExpired(h)||treasureHoles.Count>=128)continue;
    h.position=CellPoint(TreasureKey(h.position));treasureHoles.Add(h);RenderTreasureHole(h);
   }
  }
 }
}
