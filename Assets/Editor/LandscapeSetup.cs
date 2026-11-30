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
   if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder("Assets","Settings");if(!AssetDatabase.IsValidFolder("Assets/Resources"))AssetDatabase.CreateFolder("Assets","Resources");
   var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Dir+"/EvergroveRenderer.asset");
   if(renderer==null){renderer=ScriptableObject.CreateInstance<UniversalRendererData>();AssetDatabase.CreateAsset(renderer,Dir+"/EvergroveRenderer.asset");}
   var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Dir+"/EvergroveURP.asset");
   if(pipeline==null){pipeline=UniversalRenderPipelineAsset.Create(renderer);AssetDatabase.CreateAsset(pipeline,Dir+"/EvergroveURP.asset");}
   pipeline.renderScale=1;pipeline.msaaSampleCount=2;pipeline.shadowDistance=36;pipeline.supportsHDR=false;pipeline.supportsCameraDepthTexture=true;
   // Set serialized URP options without relying on version-specific public setters.
   var settings=new SerializedObject(pipeline);
   var mainShadows=settings.FindProperty("m_MainLightShadowsSupported");if(mainShadows!=null)mainShadows.boolValue=true;
   var soft=settings.FindProperty("m_SoftShadowsSupported");if(soft!=null)soft.boolValue=true;
   var resolution=settings.FindProperty("m_MainLightShadowmapResolution");if(resolution!=null)resolution.intValue=2048;
   var cascades=settings.FindProperty("m_ShadowCascadeCount");if(cascades!=null)cascades.intValue=2;
   settings.ApplyModifiedPropertiesWithoutUndo();QualitySettings.shadows=UnityEngine.ShadowQuality.All;
   GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;
   EditorUtility.SetDirty(pipeline);PlayerSettings.colorSpace=ColorSpace.Linear;
   EnsureMaterial("LandscapeLit","Universal Render Pipeline/Lit");
   EnsureMaterial("LandscapeTerrain","Evergrove/Terrain");
   EnsureMaterial("LandscapeWater","Evergrove/Water");
   EnsureMaterial("LandscapeFoliage","Evergrove/Foliage");
   EnsureMaterial("LandscapeMote","Evergrove/Mote");
   EnsureMaterial("LandscapeRain","Evergrove/Rain");
   EnsureHunyuanTree();
   AssetDatabase.SaveAssets();
  }
  static void EnsureHunyuanTree(){
   const string dir="Assets/Resources/VisualHunyuan/";
   if(AssetDatabase.LoadAssetAtPath<GameObject>(dir+"hunyuan_tree.fbx")==null)return;
   var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>(dir+"tree_base.png");
   if(albedo==null)return;
   string normalPath=dir+"tree_normal.png";
   var importer=AssetImporter.GetAtPath(normalPath) as TextureImporter;
   if(importer!=null&&importer.textureType!=TextureImporterType.NormalMap){importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();}
   var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
   var shader=Shader.Find("Universal Render Pipeline/Lit");
   if(shader==null)throw new System.Exception("Missing URP Lit shader");
   string path=dir+"TreeMaterial.mat";
   var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
   m.shader=shader;m.SetColor("_BaseColor",Color.white);m.SetTexture("_BaseMap",albedo);
   m.SetFloat("_Cull",0);m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",.22f);
   if(normal!=null){m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",1);m.EnableKeyword("_NORMALMAP");}
   m.enableInstancing=true;EditorUtility.SetDirty(m);
  }
  static void EnsureMaterial(string name,string shaderName){
   var shader=Shader.Find(shaderName);if(shader==null)throw new System.Exception("Missing shader "+shaderName);
   var path="Assets/Resources/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}else if(m.shader!=shader){m.shader=shader;EditorUtility.SetDirty(m);}
  }
 }
}
