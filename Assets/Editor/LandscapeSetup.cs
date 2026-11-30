using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Evergrove.Editor {
 [InitializeOnLoad] public sealed class LandscapeSetup : IPreprocessBuildWithReport {
  const string Dir="Assets/Settings";
  static LandscapeSetup(){EditorApplication.delayCall+=Ensure;}
  public int callbackOrder=>-10000;
  public void OnPreprocessBuild(BuildReport report){Ensure();}
  public static void Ensure(){
   if(EditorApplication.isCompiling)return;
   // Unity 6: disable the engine splash for Android and PC builds.
   PlayerSettings.SplashScreen.showUnityLogo=false;
   PlayerSettings.SplashScreen.show=false;
   PlayerSettings.enableFrameTimingStats=true;
   PlayerSettings.Android.optimizedFramePacing=true;
   if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder("Assets","Settings");if(!AssetDatabase.IsValidFolder("Assets/Resources"))AssetDatabase.CreateFolder("Assets","Resources");
   var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Dir+"/EvergroveRenderer.asset");
   if(renderer==null){renderer=ScriptableObject.CreateInstance<UniversalRendererData>();AssetDatabase.CreateAsset(renderer,Dir+"/EvergroveRenderer.asset");}
   var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Dir+"/EvergroveURP.asset");
   if(pipeline==null){pipeline=UniversalRenderPipelineAsset.Create(renderer);AssetDatabase.CreateAsset(pipeline,Dir+"/EvergroveURP.asset");}
   pipeline.renderScale=1;pipeline.msaaSampleCount=2;pipeline.shadowDistance=36;pipeline.supportsHDR=false;pipeline.supportsCameraDepthTexture=true;
   // Set serialized URP options without relying on version-specific public setters.
   var settings=new SerializedObject(pipeline);
   var batcher=settings.FindProperty("m_UseSRPBatcher");if(batcher!=null)batcher.boolValue=true;
   var mainShadows=settings.FindProperty("m_MainLightShadowsSupported");if(mainShadows!=null)mainShadows.boolValue=true;
   var soft=settings.FindProperty("m_SoftShadowsSupported");if(soft!=null)soft.boolValue=true;
   var resolution=settings.FindProperty("m_MainLightShadowmapResolution");if(resolution!=null)resolution.intValue=2048;
   var cascades=settings.FindProperty("m_ShadowCascadeCount");if(cascades!=null)cascades.intValue=2;
   // Forward additional point lights for bioluminescent organisms, no extra shadow maps.
   var extraLights=settings.FindProperty("m_AdditionalLightsRenderingMode");if(extraLights!=null)extraLights.intValue=1;
   var extraLimit=settings.FindProperty("m_AdditionalLightsPerObjectLimit");if(extraLimit!=null)extraLimit.intValue=4;
   var extraShadows=settings.FindProperty("m_AdditionalLightShadowsSupported");if(extraShadows!=null)extraShadows.boolValue=false;
   settings.ApplyModifiedPropertiesWithoutUndo();QualitySettings.shadows=UnityEngine.ShadowQuality.All;
   GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;
   EditorUtility.SetDirty(pipeline);PlayerSettings.colorSpace=ColorSpace.Linear;
   EnsureMaterial("LandscapeLit","Universal Render Pipeline/Lit");
   EnsureMaterial("LandscapeTerrain","Evergrove/Terrain");
   EnsureMaterial("LandscapeWater","Evergrove/Water");
   EnsureMaterial("LandscapeFoliage","Evergrove/Foliage");
   EnsureMaterial("LandscapeMote","Evergrove/Mote");
   EnsureMaterial("LandscapeRain","Evergrove/Rain");
   AssetDatabase.SaveAssets();
  }
  static void EnsureMaterial(string name,string shaderName){
   var shader=Shader.Find(shaderName);if(shader==null)throw new System.Exception("Missing shader "+shaderName);
   var path="Assets/Resources/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}else if(m.shader!=shader){m.shader=shader;EditorUtility.SetDirty(m);}
  }
 }
}
