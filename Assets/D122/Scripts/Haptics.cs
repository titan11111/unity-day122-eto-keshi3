using UnityEngine;
namespace D122 {
 public static class Haptics {
#if UNITY_WEBGL && !UNITY_EDITOR
  [System.Runtime.InteropServices.DllImport("__Internal")] static extern void EtoPulse(int ms);
#endif
  public static void Clear(){
#if UNITY_WEBGL && !UNITY_EDITOR
   EtoPulse(16);
#elif (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
   Handheld.Vibrate();
#endif
  }
 }
}
