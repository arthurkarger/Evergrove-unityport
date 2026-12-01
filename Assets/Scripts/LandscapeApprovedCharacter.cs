using System;
using System.IO;
using UnityEngine;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
  bool approvedCharacter;
  const float ApprovedScale=1.75f/3.69f;
  Transform ApprovedBone(string name,Transform parent,float x,float y,float z){
   return Pivot(name,parent,new Vector3(x,y,z)*ApprovedScale);
  }
  bool TryApprovedCharacter(){
   return LoadApprovedBody(avatar,"CharacterApproved/villager",null);
  }
  bool TryResidentModel(NpcActor actor){
   string id=actor.data.id;
   string role=id==TravelerId?"traveler":id==FisherId?"fisher":id==GardenerId?"gardener":id==CarpenterId?"carpenter":id==CookId?"cook":id==EntomologistId?"entomologist":id==PirateId?"pirate":null;
   if(role!=null&&LoadApprovedBody(actor.visual,"ResidentArtV2/"+role,actor))return true;
   if(id==PirateId)return LoadApprovedBody(actor.visual,"HousingArt/pirate",actor);
   if(!IsLivingResident(actor.data.id))return false;
   if(Specialist(actor.data.id))return LoadApprovedBody(actor.visual,"HousingArt/"+(actor.data.id==CarpenterId?"carpenter":actor.data.id==CookId?"cook":"entomologist"),actor);
   return LoadApprovedBody(actor.visual,"HousingArt/"+(actor.data.id==TravelerId?"traveler":"fisher"),actor);
  }
  bool LoadApprovedBody(Transform parent,string resource,NpcActor actor){
   var asset=Resources.Load<TextAsset>(resource);
   if(asset==null)return false;
   Mesh mesh=null;GameObject visual=null;
   try{
    using(var reader=new BinaryReader(new MemoryStream(asset.bytes))){
     if(reader.ReadUInt32()!=0x45564731)throw new InvalidDataException("Character format");
     int count=reader.ReadInt32();if(count<1||count>64)throw new InvalidDataException("Material count");
     var colors=new Color[count];
     for(int i=0;i<count;i++)colors[i]=new Color(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),1).gamma;
     int n=reader.ReadInt32();if(n<1||n>200000)throw new InvalidDataException("Vertex count");
     var verts=new Vector3[n];var normals=new Vector3[n];var weights=new BoneWeight[n];
     for(int i=0;i<n;i++){
      verts[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
      normals[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
      int a=reader.ReadByte(),b=reader.ReadByte();float w=reader.ReadSingle();
      if(a>7||b>7||w<0||w>1)throw new InvalidDataException("Bone weight");
      weights[i]=new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=w,weight1=1-w};
     }
     var tris=new int[count][];
     for(int i=0;i<count;i++){
      int k=reader.ReadInt32();if(k<0||k>3000000||k%3!=0)throw new InvalidDataException("Triangle count");
      tris[i]=new int[k];for(int j=0;j<k;j++){int v=reader.ReadInt32();if(v<0||v>=n)throw new InvalidDataException("Index");tris[i][j]=v;}
     }
     visual=new GameObject("Approved continuous villager");visual.transform.SetParent(parent,false);
     var root=ApprovedBone("Torso",visual.transform,0,0,0);
     var h=ApprovedBone("Head",root,0,2.02f,0);
     var la=ApprovedBone("Left shoulder",root,-.29f,1.77f,0);
     var ra=ApprovedBone("Right shoulder",root,.29f,1.77f,0);
     var ll=ApprovedBone("Left hip",root,-.18f,1.14f,0);
     var rl=ApprovedBone("Right hip",root,.18f,1.14f,0);
     var el=ApprovedBone("Left eyelid",h,-.275f,.64f,.516f);
     var er=ApprovedBone("Right eyelid",h,.275f,.64f,.516f);
     var bones=new[]{root,h,la,ra,ll,rl,el,er};
     var bind=new Matrix4x4[bones.Length];for(int i=0;i<bones.Length;i++)bind[i]=bones[i].worldToLocalMatrix*visual.transform.localToWorldMatrix;
     mesh=new Mesh{name="Evergrove approved skinned body",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
     mesh.vertices=verts;mesh.normals=normals;mesh.boneWeights=weights;mesh.bindposes=bind;mesh.subMeshCount=count;
     // EVG1 exporter maps Blender (x,y,z) to (x,z,-y), a proper rotation,
     // but also reverses the triangle winding. Restore outward-facing triangles
     // for all existing player and resident assets without regenerating them.
     for(int i=0;i<count;i++){
      var indices=tris[i];
      for(int j=0;j<indices.Length;j+=3){
       int b=indices[j+1];indices[j+1]=indices[j+2];indices[j+2]=b;
      }
      mesh.SetTriangles(indices,i,false);
     }
     mesh.RecalculateBounds();
     var mats=new Material[count];
     for(int i=0;i<count;i++){
      var m=Copy("LandscapeLit");
      m.SetColor("_BaseColor",colors[i]);m.SetFloat("_Smoothness",.18f);
      // Character skin, clothes and accessories are solid URP Lit surfaces.
      m.SetFloat("_Surface",0);m.SetFloat("_AlphaClip",0);
      m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.One);
      m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.Zero);
      m.SetFloat("_ZWrite",1);m.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Back);
      m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");m.DisableKeyword("_ALPHATEST_ON");
      m.DisableKeyword("_ALPHAPREMULTIPLY_ON");m.DisableKeyword("_ALPHAMODULATE_ON");
      m.SetOverrideTag("RenderType","Opaque");m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Geometry;
      m.SetShaderPassEnabled("ShadowCaster",true);
      mats[i]=m;
     }
     var skin=visual.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=mesh;skin.sharedMaterials=mats;skin.bones=bones;skin.rootBone=root;skin.quality=SkinQuality.Bone2;
     skin.localBounds=new Bounds(new Vector3(0,.85f,0),new Vector3(2.3f,2.6f,2.3f));
     owned.Add(mesh);
     if(actor!=null){actor.leftArm=la;actor.rightArm=ra;actor.leftLeg=ll;actor.rightLeg=rl;actor.head=h;actor.eyeL=el;actor.eyeR=er;return true;}
      headRig=h;leftArm=la;rightArm=ra;leftLeg=ll;rightLeg=rl;eyeLeft=el;eyeRight=er;
     eyeGlintLeft=Pivot("Glint control L",h,Vector3.zero);eyeGlintRight=Pivot("Glint control R",h,Vector3.zero);
     approvedCharacter=true;return true;
    }
   }catch(Exception e){Debug.LogWarning("Approved character unavailable: "+e.Message);if(visual!=null){visual.SetActive(false);Destroy(visual);}if(mesh!=null)Destroy(mesh);return false;}
  }
  void FitApprovedTools(){
   if(!approvedCharacter)return;
   foreach(Transform child in rightArm){
    if(child.name=="Equipped axe"||child.name=="Equipped pickaxe"||child.name=="Fishing rod"||child.name=="Bug net"||child.name.StartsWith("Equipped iron "))
     child.localPosition=new Vector3(.18f,-.32f,.055f);
   }
  }
 }
}
