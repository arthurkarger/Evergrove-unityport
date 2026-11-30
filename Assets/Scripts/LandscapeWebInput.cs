using UnityEngine;
using System.Runtime.InteropServices;
namespace Evergrove {
 public sealed partial class LandscapeDemo {
#if UNITY_WEBGL && !UNITY_EDITOR
  [DllImport("__Internal")] static extern int EvergroveTouchDevice();
  static int webTouchDevice=-1;
#endif
  static bool TouchControls {
   get {
#if UNITY_WEBGL && !UNITY_EDITOR
    if(webTouchDevice<0)webTouchDevice=EvergroveTouchDevice();
    return webTouchDevice!=0;
#else
    return Application.isMobilePlatform;
#endif
   }
  }
  // Web builds use the lightweight rendering path even on desktop browsers.
  static bool LightweightRendering=>WebDemo||Application.isMobilePlatform;
 }
}
