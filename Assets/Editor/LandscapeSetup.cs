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
  public void OnPreprocessBuild(BuildReport report){EnsureForTarget(report.summary.platform);}
  public static void Ensure(){EnsureForTarget(EditorUserBuildSettings.activeBuildTarget);}
  static void EnsureForTarget(BuildTarget target){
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
   settings.ApplyModifiedPropertiesWithoutUndo();EnsureCinemaRenderer(renderer,pipeline);QualitySettings.shadows=UnityEngine.ShadowQuality.All;
   GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;
   ConfigureGpuOcclusion(target,renderer,pipeline);
   EditorUtility.SetDirty(pipeline);PlayerSettings.colorSpace=ColorSpace.Linear;
   EnsureMaterial("LandscapeLit","Universal Render Pipeline/Lit");
   EnsureMaterial("LandscapeTerrain","Evergrove/Terrain");
   EnsureMaterial("LandscapeWater","Evergrove/Water");
   EnsureMaterial("LandscapeFoliage","Evergrove/Foliage");
   EnsureMaterial("LandscapeMote","Evergrove/Mote");
   EnsureMaterial("LandscapeRain","Evergrove/Rain");
   AssetDatabase.SaveAssets();
  }
  // Unity 6 native depth-based occlusion for runtime-generated worlds.
  // Native builds enable GPU occlusion automatically when URP prerequisites pass.
  // WebGL keeps Forward; Android retains GLES3 as a fallback to Vulkan.
  static void ConfigureGpuOcclusion(BuildTarget target,UniversalRendererData renderer,UniversalRenderPipelineAsset pipeline){
   bool native=target==BuildTarget.Android||target==BuildTarget.StandaloneWindows||target==BuildTarget.StandaloneWindows64||target==BuildTarget.StandaloneLinux64||target==BuildTarget.StandaloneOSX;
   var data=new SerializedObject(pipeline);
   var resident=data.FindProperty("m_GPUResidentDrawerMode");
   var occlusion=data.FindProperty("m_GPUResidentDrawerEnableOcclusionCullingInCameras");
   var cinema=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Resources/EvergroveCinemaRenderer.asset");
   var rd=new SerializedObject(renderer);
   var mode=rd.FindProperty("m_RenderingMode");
   var cd=cinema!=null?new SerializedObject(cinema):null;
   var cm=cd?.FindProperty("m_RenderingMode");
   // No workflow flag: use the optimized path in every compatible native build.
   bool enabled=native&&resident!=null&&occlusion!=null&&mode!=null&&(cinema==null||cm!=null);
   if(enabled){
    // Render Graph is the default in Unity 6. Clear compatibility mode if
    // a migrated editor project enabled it. Use reflection for setter access.
    if(GraphicsSettings.TryGetRenderPipelineSettings<RenderGraphSettings>(out var graph)){
     var prop=typeof(RenderGraphSettings).GetProperty("enableRenderCompatibilityMode");
     try{
      if(graph.enableRenderCompatibilityMode&&prop!=null&&prop.GetSetMethod(true)!=null)
       prop.SetValue(graph,false);
      enabled=!graph.enableRenderCompatibilityMode;
     }catch(System.Exception e){Debug.LogWarning("GPU occlusion Render Graph setup: "+e.Message);enabled=false;}
    }else enabled=false;
   }
   if(enabled)enabled=TryKeepBatchRendererVariants();
   if(enabled&&target==BuildTarget.Android){
    // Unity selects a supported API at startup. GPU Resident Drawer is not
    // supported on GLES; URP falls back to conventional rendering on that API.
    PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
    PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan,GraphicsDeviceType.OpenGLES3});
   }
   if(resident!=null)resident.intValue=enabled?1:0;
   if(occlusion!=null)occlusion.boolValue=enabled;
   if(mode!=null)mode.intValue=enabled?2:0; // URP RenderingMode.ForwardPlus / Forward
   if(cm!=null)cm.intValue=enabled?2:0;
   data.ApplyModifiedPropertiesWithoutUndo();rd.ApplyModifiedPropertiesWithoutUndo();
   renderer.SetDirty();EditorUtility.SetDirty(renderer);
   if(cd!=null){cd.ApplyModifiedPropertiesWithoutUndo();cinema.SetDirty();EditorUtility.SetDirty(cinema);}

   EditorUtility.SetDirty(pipeline);
   if(native&&!enabled)Debug.LogWarning("Evergrove GPU occlusion unavailable; retaining Forward rendering.");
   else Debug.Log("Evergrove GPU occlusion configured: "+enabled+" ("+target+")");
  }
  // EditorGraphicsSettings exposes a read-only getter in Unity 6000.0.
  // Modify the same serialized setting used by the Graphics inspector instead.
  static bool TryKeepBatchRendererVariants(){
   var keep=UnityEditor.Rendering.BatchRendererGroupStrippingMode.KeepAll;
   if(UnityEditor.Rendering.EditorGraphicsSettings.batchRendererGroupShaderStrippingMode==keep)return true;
   try{
    var assets=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
    foreach(var asset in assets){
     if(asset==null)continue;
     var data=new SerializedObject(asset);
     var stripping=data.FindProperty("m_BrgStripping");
     if(stripping==null)continue;
     stripping.intValue=(int)keep;
     data.ApplyModifiedPropertiesWithoutUndo();
     EditorUtility.SetDirty(asset);
     AssetDatabase.SaveAssets();
     break;
    }
   }catch(System.Exception e){Debug.LogWarning("Evergrove BRG shader variants: "+e.Message);}
   // Never enable resident drawing if its required variants may be stripped.
   return UnityEditor.Rendering.EditorGraphicsSettings.batchRendererGroupShaderStrippingMode==keep;
  }
  // The second renderer is only selected by the cinematic camera. Keeping the
  // feature active in its own asset also preserves SSAO shader variants in builds.
  static void EnsureCinemaRenderer(UniversalRendererData original,UniversalRenderPipelineAsset pipeline){
   var type=typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
   if(type==null||!typeof(ScriptableRendererFeature).IsAssignableFrom(type)){Debug.LogWarning("Cinema SSAO not available in this URP package.");return;}
   const string path="Assets/Resources/EvergroveCinemaRenderer.asset";
   var cinema=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
   if(cinema==null){cinema=Object.Instantiate(original);cinema.name="Evergrove Cinema Renderer";AssetDatabase.CreateAsset(cinema,path);}
   ScriptableRendererFeature ao=null;
   foreach(var feature in cinema.rendererFeatures)if(feature!=null&&feature.GetType()==type){ao=feature;break;}
   if(ao==null){
    ao=ScriptableObject.CreateInstance(type) as ScriptableRendererFeature;
    if(ao==null)return;
    ao.name="Cinema SSAO";AssetDatabase.AddObjectToAsset(ao,cinema);
    cinema.rendererFeatures.Add(ao);
   }
   var data=new SerializedObject(ao);
   var config=data.FindProperty("m_Settings");
   if(config!=null){
    void Bool(string name,bool value){var prop=config.FindPropertyRelative(name);if(prop!=null)prop.boolValue=value;}
    void Float(string name,float value){var prop=config.FindPropertyRelative(name);if(prop!=null)prop.floatValue=value;}
    void EnumValue(string name,string value){var prop=config.FindPropertyRelative(name);if(prop==null||prop.propertyType!=SerializedPropertyType.Enum)return;int i=System.Array.IndexOf(prop.enumNames,value);if(i>=0)prop.enumValueIndex=i;}
    Bool("Downsample",true);Bool("AfterOpaque",true);EnumValue("Source","Depth");EnumValue("NormalSamples","Medium");EnumValue("Samples","Low");EnumValue("BlurQuality","Medium");
    Float("Intensity",.58f);Float("Radius",.32f);Float("DirectLightingStrength",.15f);Float("Falloff",65f);
   }
   data.ApplyModifiedPropertiesWithoutUndo();ao.SetActive(true);EditorUtility.SetDirty(ao);
   // Keep the renderer feature's local-ID map consistent with the inspector.
   var rd=new SerializedObject(cinema);var map=rd.FindProperty("m_RendererFeatureMap");var features=rd.FindProperty("m_RendererFeatures");
   if(map!=null&&features!=null){map.arraySize=features.arraySize;for(int i=0;i<features.arraySize;i++){
    var feature=features.GetArrayElementAtIndex(i).objectReferenceValue;
    if(feature!=null&&AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature,out string guid,out long id))map.GetArrayElementAtIndex(i).longValue=id;
   }}
   rd.ApplyModifiedPropertiesWithoutUndo();cinema.SetDirty();EditorUtility.SetDirty(cinema);
   var asset=new SerializedObject(pipeline);var list=asset.FindProperty("m_RendererDataList");
   if(list==null)return;
   list.arraySize=2;list.GetArrayElementAtIndex(0).objectReferenceValue=original;list.GetArrayElementAtIndex(1).objectReferenceValue=cinema;
   var defaultIndex=asset.FindProperty("m_DefaultRendererIndex");if(defaultIndex!=null)defaultIndex.intValue=0;
   asset.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pipeline);
  }
  static void EnsureMaterial(string name,string shaderName){
   var shader=Shader.Find(shaderName);if(shader==null)throw new System.Exception("Missing shader "+shaderName);
   var path="Assets/Resources/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}else if(m.shader!=shader){m.shader=shader;EditorUtility.SetDirty(m);}
  }
 }
}
