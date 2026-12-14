// Haptics.cs
// Short, precise phone vibrations through Android's Vibrator service
// (Handheld.Vibrate is one long fixed buzz, too coarse for clutch judder).
// Does nothing in the editor or on other platforms.

using UnityEngine;

namespace DrivingTrainer.Feel
{
    public static class Haptics
    {
        public static bool Enabled = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static AndroidJavaClass effectClass;
        static bool initDone;

        static void Init()
        {
            initDone = true;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                effectClass = new AndroidJavaClass("android.os.VibrationEffect");   // API 26+, our minimum
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Haptics] Vibrator not available: " + e.Message);
                vibrator = null;
            }
        }
#endif

        /// <summary>One pulse: length in milliseconds, strength 1..255.</summary>
        public static void Pulse(int milliseconds, int strength = 255)
        {
            if (!Enabled || milliseconds <= 0) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!initDone) Init();
            if (vibrator == null) return;
            try
            {
                using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, Mathf.Clamp(strength, 1, 255)))
                    vibrator.Call("vibrate", effect);
            }
            catch (System.Exception)
            {
                vibrator = null;   // stop trying if the device refuses
            }
#endif
        }

        /// <summary>
        /// Never vibrates (the condition is always false), but referencing Handheld.Vibrate
        /// makes Unity add the VIBRATE permission to the Android manifest.
        /// </summary>
        public static void EnsurePermission()
        {
            if (Time.frameCount < 0) Handheld.Vibrate();
        }
    }
}
