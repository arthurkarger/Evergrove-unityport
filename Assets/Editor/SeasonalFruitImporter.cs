#if UNITY_EDITOR
using UnityEditor;
namespace Evergrove {
 internal sealed class SeasonalFruitImporter : AssetPostprocessor {
  void OnPreprocessModel(){
   if(!assetPath.EndsWith("/fruit_tree.fbx",System.StringComparison.OrdinalIgnoreCase))return;
   if(assetImporter is ModelImporter importer)importer.isReadable=true;
  }
  public override uint GetVersion()=>1;
 }
}
#endif
