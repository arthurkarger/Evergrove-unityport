using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace Evergrove.Editor {
 public static class EvergroveAssetAudit {
  [Serializable] sealed class PoseFrame { public float time; public Vector3 position,body,head,leftArm,rightArm,leftLeg,rightLeg; public float eyes; }
  [Serializable] sealed class PoseData { public PoseFrame[] sleep,wake; }
  static readonly string[] trees={"isle_golden_oak","isle_golden_birch","isle_swamp_willow","isle_swamp_twisted"};
  static Mesh CheckMesh(string path,List<string> errors){
   var prefab=Resources.Load<GameObject>(path);
   if(prefab==null){errors.Add("Missing model "+path);return null;}
   var filters=prefab.GetComponentsInChildren<MeshFilter>(true);
   if(filters.Length==0){errors.Add("No mesh in "+path);return null;}
   foreach(var f in filters){
    var mesh=f.sharedMesh;
    if(mesh==null||mesh.vertexCount<3||mesh.subMeshCount==0){errors.Add("Empty mesh "+path);continue;}
    var renderer=f.GetComponent<MeshRenderer>();
    if(renderer==null||renderer.sharedMaterials.Length!=mesh.subMeshCount)errors.Add("Material/submesh mismatch "+path);
    else foreach(var mat in renderer.sharedMaterials)if(mat==null)errors.Add("Missing material "+path);
    if(mesh.bounds.size.sqrMagnitude<.000001f||float.IsNaN(mesh.bounds.size.sqrMagnitude)||float.IsInfinity(mesh.bounds.size.sqrMagnitude))errors.Add("Invalid bounds "+path);
   }
   return filters[0].sharedMesh;
  }
  static bool ValidPose(PoseFrame[] frames){
   if(frames==null||frames.Length<2||frames[0]==null||Mathf.Abs(frames[0].time)>.0001f)return false;
   float previous=-1;
   foreach(var frame in frames){if(frame==null||float.IsNaN(frame.time)||float.IsInfinity(frame.time)||frame.time<=previous||float.IsNaN(frame.eyes)||frame.eyes<0||frame.eyes>1.001f)return false;previous=frame.time;}
   return previous>0;
  }
  [MenuItem("Evergrove/Audit required assets")]
  public static void Run(){
   var errors=new List<string>();
   foreach(string id in trees){
    var hi=CheckMesh("BeyondArt/"+id,errors);var mid=CheckMesh("BeyondArt/LOD/medium/"+id,errors);var far=CheckMesh("BeyondArt/LOD/far/"+id,errors);
    if(hi!=null&&mid!=null&&far!=null){
     if(!(hi.vertexCount>mid.vertexCount&&mid.vertexCount>far.vertexCount))Debug.LogWarning("Evergrove audit: tree vertex counts need review: "+id);
     if(hi.subMeshCount!=mid.subMeshCount||hi.subMeshCount!=far.subMeshCount)Debug.LogWarning("Evergrove audit: tree LOD material layout differs: "+id);
    }
   }
   foreach(string id in new[]{"rock_copper_0","rock_copper_1","rock_copper_2","rock_copper_drop","rock_iron_0","rock_iron_1","rock_iron_2","rock_boulder_0","rock_boulder_1","rock_boulder_2","rock_pebbles_0","rock_pebbles_1","rock_pebbles_2","rock_stone_drop","rock_ore_drop","rock_coastal","rock_wood","rock_river","rock_moss","rock_biome"})CheckMesh("VisualRocks/"+id,errors);
   foreach(string id in new[]{"canoe","canoe_paddle"})CheckMesh("BoatArt/"+id,errors);
   var motion=Resources.Load<TextAsset>("HousingArt/traveler_sleep_motion");
   try{var poses=motion!=null?JsonUtility.FromJson<PoseData>(motion.text):null;if(poses==null||!ValidPose(poses.sleep)||!ValidPose(poses.wake))errors.Add("Traveler sleep/wake animation is missing or invalid");}
   catch(Exception ex){errors.Add("Traveler pose data: "+ex.Message);}
   if(errors.Count>0)throw new Exception("Evergrove required asset audit failed:\n"+string.Join("\n",errors));
   Debug.Log("Evergrove asset audit: required boat, rock, tree LOD and traveler motion assets passed.");
  }
 }
}
