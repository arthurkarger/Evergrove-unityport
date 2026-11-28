using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Evergrove.Editor {
 public static class PrototypeBuilder {
  const string ScenePath="Assets/Scenes/Prototype.unity";
  [MenuItem("Evergrove/Create prototype scene")]
  public static void CreateScene(){Directory.CreateDirectory("Assets/Scenes");Directory.CreateDirectory("Assets/Resources");AssetDatabase.Refresh();if(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/PrototypeMaterial.mat")==null)AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")),"Assets/Resources/PrototypeMaterial.mat");var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);new GameObject("Evergrove").AddComponent<Prototype>();EditorSceneManager.SaveScene(scene,ScenePath);EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};}
  public static void Build(){CreateScene();var target=EditorUserBuildSettings.activeBuildTarget;PlayerSettings.productName="Evergrove Unity Prototype";PlayerSettings.companyName="Evergrove";PlayerSettings.bundleVersion="0.0.1";string path=target==BuildTarget.Android?"build/Android/Evergrove.apk":"build/StandaloneWindows64/Evergrove.exe";if(target!=BuildTarget.Android&&target!=BuildTarget.StandaloneWindows64)throw new Exception("Unsupported target: "+target);if(target==BuildTarget.Android){PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.evergrove.unity.prototype");EditorUserBuildSettings.buildAppBundle=false;PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;}Directory.CreateDirectory(Path.GetDirectoryName(path));var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=path,target=target,options=BuildOptions.None});if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.result);}
 }
}
