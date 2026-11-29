using UnityEngine;
namespace Evergrove {
 public partial class Prototype {
  GameObject LoadModel(string id,Transform parent,Vector3 pos,Vector3 scale,Material tint=null){
   var prefab=Resources.Load<GameObject>("Generated/"+id+"/"+id);
   if(prefab==null)return null;
   var instance=Instantiate(prefab,parent,false);instance.name=id;instance.transform.localPosition=pos;instance.transform.localRotation=Quaternion.identity;instance.transform.localScale=scale;
   if(tint!=null)foreach(var rend in instance.GetComponentsInChildren<Renderer>()){var materials=rend.sharedMaterials;for(int j=0;j<materials.Length;j++)materials[j]=tint;rend.sharedMaterials=materials;}
   foreach(var col in instance.GetComponentsInChildren<Collider>())col.enabled=false;
   return instance;
  }
  void SpawnTree(Vector2 p,int index,Material bark,Material leaf){
   string model=map==1&&index%3!=0?"pine":index%5==0?"fruit_tree":"tree";
   var root=Pivot(world.transform,new Vector3(p.x,0,p.y));
   var imported=LoadModel(model,root,Vector3.zero,Vector3.one);
   if(imported==null){
    Part(root,new Vector3(0,.85f,0),new Vector3(.42f,.85f,.42f),Hex("#87694b"),PrimitiveType.Cylinder);
    Color[] colors={Hex("#67983b"),Hex("#a3c95a"),Hex("#7ead4c")};
    Vector3[] positions={new Vector3(0,1.95f,0),new Vector3(-.42f,1.65f,.12f),new Vector3(.43f,1.85f,-.18f),new Vector3(.03f,2.49f,-.02f)};
    Vector3[] scales={new Vector3(1.8f,1.6f,1.56f),new Vector3(1.28f,1.16f,1.28f),new Vector3(1.34f,1.26f,1.12f),new Vector3(1.24f,1.28f,1.16f)};
    for(int i=0;i<positions.Length;i++)Part(root,positions[i],scales[i],colors[i%3]);
    if(model=="fruit_tree")for(int i=0;i<3;i++)Part(root,new Vector3(Mathf.Cos(i*2.1f)*.74f,1.75f,Mathf.Sin(i*2.1f)*.6f),Vector3.one*.26f,Hex("#c96b43"));
   }
   var col=root.gameObject.AddComponent<CapsuleCollider>();col.center=new Vector3(0,.75f,0);col.height=1.5f;col.radius=.24f;
  }
 }
}
