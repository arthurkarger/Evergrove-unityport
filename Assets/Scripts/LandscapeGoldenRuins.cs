using UnityEngine;

namespace Evergrove {
 public sealed partial class LandscapeDemo {
  const int BoatSailId=96,GoldenRuinLeaves=750;
  bool goldenRuinPlaced,goldenRuinClaimed,goldenRuinPreReserved;
  Vector3 goldenRuinPoint;
  float goldenRuinScale=1f;
  int goldenRuinTurn;
  Transform goldenRuinRoot,goldenRuinChest,closedRuinChest,openRuinChest;
  bool GoldenRuinReserved(Vector3 p,float margin=0f)=>goldenRuinPlaced&&GatherDistance(p,goldenRuinPoint)<3.65f*goldenRuinScale+margin;
  bool GoldenRuinTerrain(Vector3 p,float scale){
   float radius=3.2f*scale,center=Ground(p.x,p.z);
   if(BiomeAt(p.x,p.z)!=Biome.Golden||Bank(p.x,p.z)<3.6f||Path(p.x,p.z))return false;
   for(int i=0;i<8;i++){
    float a=i*Mathf.PI/4;var q=p+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
    if(BiomeAt(q.x,q.z)!=Biome.Golden||Bank(q.x,q.z)<3.3f||Path(q.x,q.z)||Mathf.Abs(Ground(q.x,q.z)-center)>.52f*scale)return false;
   }
   return true;
  }
  bool GoldenRuinClear(Vector3 p,float scale){
   if(!GoldenRuinTerrain(p,scale)||blockers.IntersectsCircle(p,3.45f*scale))return false;
   foreach(var f in farm.Values)if(GatherDistance(p,new Vector3(f.x,0,f.z))<3.65f*scale+.7f)return false;
   foreach(var d in gatherDrops)if(d.root!=null&&GatherDistance(p,d.point)<3.65f*scale+.2f)return false;
   foreach(var q in occupied)if(Vector2.Distance(q,new Vector2(p.x,p.z))<3.3f*scale)return false;
   if(player!=null&&GatherDistance(p,player.position)<3.7f*scale)return false;
   return true;
  }
  bool FindGoldenRuin(bool terrainOnly){
   if(!BeyondIsland||WebDemo)return false;
   // Stable seed and nearest accessible gold woodland clearing, not a daily random event.
   for(int pass=0;pass<3;pass++){
    float scale=1f-pass*.12f,best=float.PositiveInfinity;Vector3 winner=Vector3.zero;
    float extent=45*IslandSizeScale;
    for(float z=-extent;z<=extent;z+=1.25f)for(float x=-extent;x<=extent;x+=1.25f){
     if(BiomeAt(x,z)!=Biome.Golden||Bank(x,z)<3.6f)continue;
     var p=new Vector3(x,Ground(x,z),z);
     float score=(new Vector2(x+3,z+1)).sqrMagnitude;
     if(score>=best)continue;
     if(!(terrainOnly?GoldenRuinTerrain(p,scale):GoldenRuinClear(p,scale)))continue;
     best=score;winner=p;
    }
    if(float.IsPositiveInfinity(best))continue;
    goldenRuinPlaced=true;goldenRuinPoint=winner;goldenRuinScale=scale;
    goldenRuinTurn=Mathf.Abs(worldMap%2)*2;
    return true;
   }
   return false;
  }
  void PrepareGoldenRuin(int slot){
   if(!BeyondIsland||WebDemo||slot<0)return;
   bool fresh=!PlayerPrefs.HasKey(SlotKey(slot))&&!PlayerPrefs.HasKey(AlphaBackupKey(slot));
   if(fresh){goldenRuinPreReserved=FindGoldenRuin(true);return;}
   try{
    var s=ReadAlphaSave(slot);
    if(s!=null&&s.goldenRuinPreReserved&&s.goldenRuinPlaced&&ValidSavedPoint(s.goldenRuinPoint)){
     goldenRuinScale=Mathf.Clamp(s.goldenRuinScale,.70f,1.2f);
     if(GoldenRuinTerrain(s.goldenRuinPoint,goldenRuinScale)){
      goldenRuinPreReserved=true;goldenRuinPlaced=true;goldenRuinPoint=s.goldenRuinPoint;goldenRuinTurn=((s.goldenRuinTurn%4)+4)%4;
     }
    }
   }catch(System.Exception ex){Debug.LogWarning("Ruin reservation: "+ex.Message);}
  }
  void RestoreGoldenRuin(RootsSave s){
   goldenRuinClaimed=s.goldenRuinClaimed;
   if(goldenRuinPlaced||!s.goldenRuinPlaced||!BeyondIsland||!ValidSavedPoint(s.goldenRuinPoint))return;
   float scale=FiniteSaveValue(s.goldenRuinScale)?Mathf.Clamp(s.goldenRuinScale,.70f,1.2f):1f;
   if(!GoldenRuinTerrain(s.goldenRuinPoint,scale))return;
   goldenRuinPlaced=true;goldenRuinPoint=s.goldenRuinPoint;goldenRuinScale=scale;goldenRuinTurn=((s.goldenRuinTurn%4)+4)%4;
  }
  Transform GoldenRuinModel(string id,Transform parent,Vector3 local,float yaw,float scale=1){
   var asset=Resources.Load<GameObject>("RuinArt/"+id);
   if(asset==null)return null;
   var root=Pivot(id,parent,local);root.localRotation=Quaternion.Euler(0,yaw,0);root.localScale=Vector3.one*scale;
   var fit=Pivot("Blender ground alignment",root,Vector3.zero);
   var model=Instantiate(asset,fit,false);
   var rs=model.GetComponentsInChildren<MeshRenderer>(true);
   if(rs.Length==0){Destroy(root.gameObject);return null;}
   var b=BiomeMeshBounds(fit,rs);
   if(b.size.sqrMagnitude<=.0001f||float.IsNaN(b.size.sqrMagnitude)||float.IsInfinity(b.size.sqrMagnitude)){Destroy(root.gameObject);return null;}
   fit.localPosition=new Vector3(-b.center.x,-b.min.y,-b.center.z);
   foreach(var rr in rs){
    var ms=rr.sharedMaterials;
    for(int i=0;i<ms.Length;i++){string raw=ms[i]!=null?ms[i].name:"";ms[i]=AvatarMaterial(raw.Length>=7&&raw[0]=='C'?raw.Substring(1,6):"a39c89");}
    rr.sharedMaterials=ms;
   }
   foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;
   return root;
  }
  void RuinBlock(Vector3 local,Vector3 size){
   var p=goldenRuinRoot.TransformPoint(local);
   var rotated=goldenRuinRoot.TransformVector(size);
   blockers.Add(new Bounds(p,new Vector3(Mathf.Abs(rotated.x),Mathf.Abs(rotated.y),Mathf.Abs(rotated.z))));
  }
  void SpawnGoldenRuin(){
   if(goldenRuinRoot!=null||!BeyondIsland||WebDemo)return;
   foreach(string model in new[]{"ruin_arch_wall","ruin_side_wall","ruin_steps","ruin_rubble","ruin_white_flowers","ruin_chest_closed","ruin_chest_open"})
    if(Resources.Load<GameObject>("RuinArt/"+model)==null)return;
   if(!goldenRuinPlaced&&!FindGoldenRuin(false))return;
   goldenRuinRoot=Pivot("Ancient golden woodland sanctuary",landscape,goldenRuinPoint);
   goldenRuinRoot.localRotation=Quaternion.Euler(0,goldenRuinTurn*90,0);
   goldenRuinRoot.localScale=Vector3.one*goldenRuinScale;
   GoldenRuinModel("ruin_arch_wall",goldenRuinRoot,new Vector3(0,0,1.65f),180);
   GoldenRuinModel("ruin_side_wall",goldenRuinRoot,new Vector3(-2.15f,0,.30f),90);
   GoldenRuinModel("ruin_steps",goldenRuinRoot,new Vector3(1.25f,0,.65f),180);
   GoldenRuinModel("ruin_rubble",goldenRuinRoot,new Vector3(-1.75f,0,-1.32f),28);
   GoldenRuinModel("ruin_rubble",goldenRuinRoot,new Vector3(2.02f,0,-.97f),150,.82f);
   RuinBlock(new Vector3(0,1.2f,1.65f),new Vector3(4.9f,2.4f,.85f));
   RuinBlock(new Vector3(-2.15f,.65f,.3f),new Vector3(.75f,1.3f,2.15f));
   RuinBlock(new Vector3(1.25f,.35f,.65f),new Vector3(1.65f,.70f,1.6f));
   RuinBlock(new Vector3(-1.75f,.15f,-1.32f),new Vector3(1.25f,.3f,.8f));
   RuinBlock(new Vector3(2.02f,.15f,-.97f),new Vector3(1.1f,.3f,.7f));
   var rng=new System.Random(unchecked(worldMap*113+92819));
   for(int i=0;i<14;i++){
    float a=(i+.2f)*Mathf.PI*2/14f,rad=2.65f+(float)rng.NextDouble()*.46f;
    var q=new Vector3(Mathf.Cos(a)*rad,0,Mathf.Sin(a)*rad);
    // Leave the entrance and approach clear.
    if(q.z< -1.5f&&Mathf.Abs(q.x)<1.15f)continue;
    Vector3 w=goldenRuinRoot.TransformPoint(q);q.y=(Ground(w.x,w.z)-goldenRuinPoint.y)/goldenRuinScale;
    GoldenRuinModel("ruin_white_flowers",goldenRuinRoot,q,rng.Next(360),.75f+(float)rng.NextDouble()*.35f);
   }
   goldenRuinChest=Pivot("Ancient treasure",goldenRuinRoot,new Vector3(-.32f,0,.05f));
   closedRuinChest=GoldenRuinModel("ruin_chest_closed",goldenRuinChest,Vector3.zero,180);
   openRuinChest=GoldenRuinModel("ruin_chest_open",goldenRuinChest,Vector3.zero,180);
   RuinBlock(new Vector3(-.32f,.32f,.05f),new Vector3(.95f,.64f,.60f));
   UpdateGoldenRuinChest();
   if(player!=null&&GoldenRuinReserved(player.position)&&!Walkable(player.position)){
    for(int i=0;i<16;i++){float a=i*Mathf.PI/8;var p=goldenRuinPoint+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*3.75f*goldenRuinScale;if(!Walkable(p))continue;p.y=WalkingGround(p)+.025f;player.position=p;break;}
   }
  }
  void UpdateGoldenRuinChest(){
   if(closedRuinChest!=null)closedRuinChest.gameObject.SetActive(!goldenRuinClaimed);
   if(openRuinChest!=null)openRuinChest.gameObject.SetActive(goldenRuinClaimed);
  }
  void InitBoatSailIcon(){
   ItemArt("boat_sail",p=>{
    p.Poly("887d67",14,23,77,15,87,75,24,87);
    p.Poly("eee2c7",14,17,75,12,85,69,22,82);
    p.Poly("d7c6a5",22,82,31,63,85,69,75,79);
    p.Line(23,24,34,62,3,"c2af8b");p.Line(72,21,78,57,3,"c2af8b");
    p.Line(22,75,78,64,2,"b6a17e");
   });
  }
  bool NearGoldenRuinChest(){
   if(goldenRuinChest==null||goldenRuinClaimed||!rootsReady||player==null||HomeInside||CanoeActive||inventoryOpen||craftOpen||journalOpen||buildOpen||fishingState>0||treasureReceiptOpen)return false;
   return GatherDistance(player.position,goldenRuinChest.position)<1.85f;
  }
  bool OpenGoldenRuinChest(){
   if(!NearGoldenRuinChest())return false;
   if(leaves>int.MaxValue-GoldenRuinLeaves){NotifyGather("Carteira cheia.");return true;}
   if(!AddItem(BoatSailId,1)){NotifyGather("Mochila cheia");return true;}
   leaves+=GoldenRuinLeaves;goldenRuinClaimed=true;UpdateGoldenRuinChest();
   treasureReceiptLabels.Clear();treasureReceiptIcons.Clear();
   treasureReceiptIcons.Add("treasure_map");treasureReceiptLabels.Add("+"+GoldenRuinLeaves+" folhas");
   treasureReceiptIcons.Add("boat_sail");treasureReceiptLabels.Add("+1 "+Localize("Vela de barco"));
   treasureReceiptOpen=true;treasureReceiptReady=Time.unscaledTime+.35f;
   moveFinger=runFinger=-1;stick=Vector2.zero;running=false;actionQueued=false;CancelBagDrag();
   PlayGather(pickupClip);SaveRoots();return true;
  }
  Rect GoldenRuinPrompt()=>RequestPrompt(goldenRuinChest.position-Vector3.up*.8f);
  bool GoldenRuinPointer(Vector2 screen)=>NearGoldenRuinChest()&&GoldenRuinPrompt().Contains(GatherGuiPoint(screen))&&OpenGoldenRuinChest();
  void DrawGoldenRuinPrompt(){
   if(!NearGoldenRuinChest()||NearbyNpc()!=null)return;
   var r=GoldenRuinPrompt();if(r.width<=0)return;
   UiBox(r,UiPanelColor,10);UiLabel(r,TouchControls?"Abrir baú antigo":"E • Abrir baú antigo",uiSmall);
  }
 }
}
