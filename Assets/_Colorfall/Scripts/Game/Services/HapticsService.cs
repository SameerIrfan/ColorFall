using UnityEngine;

namespace Colorfall.Services
{
    /// <summary>Short, light vibrations (toggle in Settings). Uses VibrationEffect on Android 8+.</summary>
    public sealed class HapticsService
    {
        readonly SaveService save;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject vibrator;
        bool init;
        int sdk = 26;
#endif

        public HapticsService(SaveService save) { this.save = save; }

        public void Light() => Pulse(12, 60);
        public void Medium() => Pulse(22, 140);
        public void Success() => Pulse(40, 200);

        void Pulse(long ms, int amplitude)
        {
            if (!save.Data.haptics) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (!init)
                {
                    init = true;
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
                    using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = up.GetStatic<AndroidJavaObject>("currentActivity"))
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                if (vibrator == null)
                {
                    // Last resort. Referencing Handheld.Vibrate also makes Unity add the VIBRATE permission, without
                    // which every call below fails silently on a phone.
                    if (ms >= 30) Handheld.Vibrate();
                    return;
                }
                if (sdk >= 26)
                {
                    using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var e = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude))
                        vibrator.Call("vibrate", e);
                }
                else vibrator.Call("vibrate", ms); // Android 7.1 (API 25) has no VibrationEffect
            }
            catch (System.Exception) { /* haptics are optional */ }
#endif
        }
    }
}
