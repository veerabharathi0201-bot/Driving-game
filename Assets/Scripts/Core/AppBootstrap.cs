// AppBootstrap.cs
// Runs automatically when the game starts (no need to put it in a scene).
// - Locks the frame rate to 30 fps (phone battery and heat).
// - Keeps the phone in landscape and the screen awake.
// - Adds the FPS overlay used to check the Phase 1 gate ("steady 30 fps").

using UnityEngine;

namespace DrivingTrainer.Core
{
    public static class AppBootstrap
    {
        public const int TargetFps = 30;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            QualitySettings.vSyncCount = 0;          // let targetFrameRate decide
            Application.targetFrameRate = TargetFps;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;

            var overlay = new GameObject("FpsOverlay");
            Object.DontDestroyOnLoad(overlay);
            overlay.AddComponent<FpsOverlay>();
        }
    }
}
