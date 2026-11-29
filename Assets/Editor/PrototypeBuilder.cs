using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Evergrove.Editor {
 public static class PrototypeBuilder {
  const string ScenePath="Assets/Scenes/Prototype.unity";
  const string MaterialPath="Assets/Resources/PrototypeMaterial.mat";
  [MenuItem("Evergrove/Create prototype scene")]
  public static void CreateScene(){
   Directory.CreateDirectory("Assets/Scenes");
   Directory.CreateDirectory("Assets/Resources");
   AssetDatabase.Refresh();
   if(AssetDatabase.LoadAssetAtPath<Material>(MaterialPath)==null){
    var shader=Shader.Find("Standard");
    if(shader==null)throw new Exception("Standard shader not found");
    AssetDatabase.CreateAsset(new Material(shader),MaterialPath);
   }
   if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null){
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    new GameObject("Evergrove").AddComponent<Prototype>();
    if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new Exception("Cannot save prototype scene");
   }
   EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
   AssetDatabase.SaveAssets();
  }
  public static void Prepare(){
   CreateScene();
   var target=EditorUserBuildSettings.activeBuildTarget;
   PlayerSettings.productName="Evergrove Unity Prototype";
   PlayerSettings.companyName="Evergrove";
   PlayerSettings.bundleVersion="0.0.1";
   if(target==BuildTarget.Android){
    PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.evergrove.unity.prototype");
    EditorUserBuildSettings.buildAppBundle=false;
    PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
    PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
    PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
   }
   AssetDatabase.SaveAssets();
  }
  public static void Build(){
   Prepare();
   var target=EditorUserBuildSettings.activeBuildTarget;
   if(target!=BuildTarget.Android&&target!=BuildTarget.StandaloneWindows64)throw new Exception("Unsupported target: "+target);
   string path=target==BuildTarget.Android?"build/Android/Evergrove.apk":"build/StandaloneWindows64/Evergrove.exe";
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=path,target=target,options=BuildOptions.None});
   if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.result);
  }
 }
}
