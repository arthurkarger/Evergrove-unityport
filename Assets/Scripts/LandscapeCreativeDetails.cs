using System.Collections.Generic;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  readonly Dictionary<PlacedCraft,TextMesh> gardenSigns=new Dictionary<PlacedCraft,TextMesh>();
  PlacedCraft editingSign;
  string signDraft;
  void MountSign(PlacedCraft craft,Transform root){
   var mount=Pivot("Hand lettering",root,new Vector3(0,1.06f,.095f));
   mount.localRotation=Quaternion.Euler(0,180,0);
   var text=mount.gameObject.AddComponent<TextMesh>();text.anchor=TextAnchor.MiddleCenter;
   text.alignment=TextAlignment.Center;text.fontSize=56;text.characterSize=.032f;text.color=C("453b31");
   gardenSigns[craft]=text;WriteSign(craft,craft.sign);
  }
  void WriteSign(PlacedCraft sign,string value){
   value=(value??"").Replace("\n"," ").Replace("\r"," ").Trim();
   sign.sign=value.Length<=24?value:value.Substring(0,24);
   var text=gardenSigns[sign];text.richText=false;text.text=sign.sign;text.transform.localScale=Vector3.one;
   var size=text.GetComponent<Renderer>().localBounds.size.x;
   if(size>.64f)text.transform.localScale=Vector3.one*(.64f/size);
  }
  PlacedCraft SelectedSign(){
   foreach(var pair in gardenSigns)if((pair.Key.position-CellPoint(buildCell)).sqrMagnitude<.65f)return pair.Key;
   return null;
  }
  void OnGUI(){
   if(editingSign==null||!buildOpen)return;
   float w=Mathf.Min(Screen.width*.83f,620),h=Mathf.Min(170,Screen.height*.55f);
   var r=new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h);
   GUI.Box(r,Localize("Texto da placa"));
   signDraft=GUI.TextField(new Rect(r.x+14,r.y+32,w-28,h*.32f),signDraft??"",24);
   if(GUI.Button(new Rect(r.x+14,r.yMax-52,w*.46f,42),Localize("Cancelar")))editingSign=null;
   else if(GUI.Button(new Rect(r.center.x,r.yMax-52,w*.46f,42),Localize("Aplicar"))){
    WriteSign(editingSign,signDraft);editingSign=null;SaveRoots();
   }
  }
  readonly Dictionary<Vector2Int,GameObject> cascades=new Dictionary<Vector2Int,GameObject>();
  void UpdateCascade(Vector2Int node){
   if(cascades.TryGetValue(node,out var old)){Destroy(old);cascades.Remove(node);}
   if(!waterways.Contains(node))return;
   Vector3 pool=new Vector3(node.x*2,WaterDatum(node.x*2,node.y*2),node.y*2),direction=Vector3.zero;
   float lip=pool.y+.55f;
   foreach(var axis in new[]{Vector3.forward,Vector3.right,Vector3.back,Vector3.left}){
    var q=pool+axis*2.45f;
    // A raised bank drains into the player-dug pool. Flat banks stay quiet.
    if(Relief(q.x,q.z)<.30f||CanalDistance(q.x,q.z)<.5f)continue;
    float y=Ground(q.x,q.z);if(y>lip){lip=y;direction=axis;}
   }
   if(direction==Vector3.zero)return;
   var mount=Pivot("Village cascade",landscape,pool);cascades[node]=mount.gameObject;
   var side=Vector3.Cross(Vector3.up,direction);
   for(int j=-1;j<=1;j++){
    var line=FountainLine(mount,"Water ribbon",14,.10f,false);
    line.startColor=new Color(.64f,.84f,.82f,.82f);line.endColor=new Color(.83f,.94f,.91f,.7f);
    for(int i=0;i<14;i++){
     float t=i/13f;var local=direction*Mathf.Lerp(2.45f,1.30f,t)+side*j*.082f;
     float bed=Ground(pool.x+local.x,pool.z+local.z)-pool.y;
     local.y=Mathf.Max(.035f,Mathf.Max(bed+.035f,(lip-pool.y)*(1-t*t)));
     line.SetPosition(i,local);
    }
   }
  }
  void CascadeNeighbours(Vector2Int node){
   for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++){var key=node+new Vector2Int(x,z);if(waterways.Contains(key)||cascades.ContainsKey(key))UpdateCascade(key);}
  }
 }
}
