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
   LandscapeSetup.Ensure();
   if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null){
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    new GameObject("Evergrove").AddComponent<LandscapeDemo>();
    if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new Exception("Cannot save prototype scene");
   }
   EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
   AssetDatabase.SaveAssets();
  }
  public static void Prepare(){
   CreateScene();
   var target=EditorUserBuildSettings.activeBuildTarget;
   PlayerSettings.productName="Evergrove";
   PlayerSettings.companyName="Evergrove";
   PlayerSettings.bundleVersion="0.2.0";
   ConfigureGameIcon(target);
   if(target==BuildTarget.Android){
    PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.evergrove.unity.prototype");
    var args=Environment.GetCommandLineArgs();
    int codeIndex=Array.IndexOf(args,"-evergroveBuildNumber");
    if(codeIndex>=0){
     if(codeIndex+1>=args.Length||!int.TryParse(args[codeIndex+1],out int buildNumber)||buildNumber<1||buildNumber>2000000000)throw new Exception("Invalid Android build number");
     PlayerSettings.Android.bundleVersionCode=100000+buildNumber;
    }

    EditorUserBuildSettings.buildAppBundle=false;
    PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
    PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
    PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
   }
   if(target==BuildTarget.WebGL){
    PlayerSettings.productName="Evergrove Web Demo";
    PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
    PlayerSettings.WebGL.decompressionFallback=true;
    PlayerSettings.WebGL.dataCaching=true;
    PlayerSettings.WebGL.template="PROJECT:Evergrove";
   }
   AssetDatabase.SaveAssets();
  }
  static Texture2D ImportGameIcon(string source,string name){
   if(!File.Exists(source))throw new Exception("Missing Evergrove icon: "+source+". Run python tools/prepare_game_icon.py");
   string path="Assets/Branding/"+name+".png";
   Directory.CreateDirectory("Assets/Branding");
   File.Copy(source,path,true);
   AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
   var importer=AssetImporter.GetAtPath(path) as TextureImporter;
   if(importer==null)throw new Exception("Cannot import "+path);
   importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
   importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=1024;
   importer.SaveAndReimport();
   var icon=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
   if(icon==null)throw new Exception("Cannot load "+path);
   return icon;
  }
  static void ConfigureGameIcon(BuildTarget target){
   if(target!=BuildTarget.Android&&target!=BuildTarget.StandaloneWindows64)return;
   var icon=ImportGameIcon("store-art/icon.png","EvergroveIcon");
   var group=BuildPipeline.GetBuildTargetGroup(target);
   var sizes=PlayerSettings.GetIconSizesForTargetGroup(group);
   var icons=new Texture2D[sizes.Length];
   for(int i=0;i<icons.Length;i++)icons[i]=icon;
   PlayerSettings.SetIconsForTargetGroup(group,icons);
#if UNITY_ANDROID
   if(target==BuildTarget.Android){
    var named=UnityEditor.Build.NamedBuildTarget.Android;
    var adaptive=ImportGameIcon("store-art/adaptive-background.png","EvergroveAdaptiveBackground");
    var transparent=ImportGameIcon("store-art/adaptive-foreground.png","EvergroveAdaptiveForeground");
    foreach(var kind in PlayerSettings.GetSupportedIconKinds(named)){
     var slots=PlayerSettings.GetPlatformIcons(named,kind);
     foreach(var slot in slots){
      if(kind.Equals(UnityEditor.Android.AndroidPlatformIconKind.Adaptive))
       slot.SetTextures(adaptive,transparent);
      else if(kind.Equals(UnityEditor.Android.AndroidPlatformIconKind.Round)||kind.Equals(UnityEditor.Android.AndroidPlatformIconKind.Legacy))
       slot.SetTextures(icon);
     }
     PlayerSettings.SetPlatformIcons(named,kind,slots);
    }
   }
#endif
   Debug.Log("Evergrove official app icon configured for "+target);
  }
  public static void Build(){
   Prepare();
   EvergroveAssetAudit.Run();
   var target=EditorUserBuildSettings.activeBuildTarget;
   if(target!=BuildTarget.Android&&target!=BuildTarget.StandaloneWindows64&&target!=BuildTarget.WebGL)throw new Exception("Unsupported target: "+target);
   string path=target==BuildTarget.Android?"build/Android/Evergrove.apk":target==BuildTarget.WebGL?"build/WebGL":"build/StandaloneWindows64/Evergrove.exe";
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   bool diagnostic=Array.IndexOf(Environment.GetCommandLineArgs(),"-evergroveDevelopment")>=0;
   Debug.Log("Evergrove build profile: "+(diagnostic?"Development":"Release"));
   LandscapeDemo.ValidateIntegratedPerformance();
   var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=path,target=target,options=diagnostic?BuildOptions.Development:BuildOptions.None,extraScriptingDefines=target==BuildTarget.WebGL?new[]{"EVERGROVE_WEB_DEMO"}:new string[0]});
   if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.result);
  }
 }
}
