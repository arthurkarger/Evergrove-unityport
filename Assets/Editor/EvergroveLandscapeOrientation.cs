using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Evergrove.Editor {
 // Run before Unity generates the Android manifest, so the splash and the first scene
 // also start in landscape rather than rotating only after game startup.
 public sealed class EvergroveLandscapeOrientation : IPreprocessBuildWithReport {
  public int callbackOrder => -1000;
  public void OnPreprocessBuild(BuildReport report) {
   if(report.summary.platform!=BuildTarget.Android && report.summary.platform!=BuildTarget.iOS)return;
   PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
   PlayerSettings.allowedAutorotateToPortrait=false;
   PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
   PlayerSettings.allowedAutorotateToLandscapeLeft=true;
   PlayerSettings.allowedAutorotateToLandscapeRight=true;
  }
 }
}
