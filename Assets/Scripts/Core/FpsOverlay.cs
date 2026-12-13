// FpsOverlay.cs
// Small text box in the top-left corner:
//   FPS now (averaged over 0.5 s), the lowest 0.5 s average in the last 10 s,
//   and the slowest single frame in the last 10 s.
// "Steady 30 fps" = FPS ~30 and the 10 s minimum stays above ~27.
// Tap the box to hide or show it.

using UnityEngine;

namespace DrivingTrainer.Core
{
    public class FpsOverlay : MonoBehaviour
    {
        const float SampleWindow = 0.5f;
        const int HistorySamples = 20;      // 20 × 0.5 s = 10 s

        float sampleTime;
        int sampleFrames;
        float worstFrameInSample;

        readonly float[] fpsHistory = new float[HistorySamples];
        readonly float[] worstHistory = new float[HistorySamples];
        int historyIndex;
        int historyCount;

        float currentFps;
        bool visible = true;
        GUIStyle style;
        Rect box;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            sampleTime += dt;
            sampleFrames++;
            if (dt > worstFrameInSample) worstFrameInSample = dt;

            if (sampleTime >= SampleWindow)
            {
                currentFps = sampleFrames / sampleTime;
                fpsHistory[historyIndex] = currentFps;
                worstHistory[historyIndex] = worstFrameInSample;
                historyIndex = (historyIndex + 1) % HistorySamples;
                if (historyCount < HistorySamples) historyCount++;

                sampleTime = 0f;
                sampleFrames = 0;
                worstFrameInSample = 0f;
            }

            // Tap on the box toggles it (works with any input backend via the touch count fallback below).
            if (TappedInsideBox()) visible = !visible;
        }

        bool TappedInsideBox()
        {
#if ENABLE_INPUT_SYSTEM
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
            {
                Vector2 p = ts.primaryTouch.position.ReadValue();
                return box.Contains(new Vector2(p.x, Screen.height - p.y));
            }
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began)
                    return box.Contains(new Vector2(t.position.x, Screen.height - t.position.y));
            }
            return false;
#else
            return false;
#endif
        }

        void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 540f);
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    richText = true,
                };
            }
            style.fontSize = Mathf.RoundToInt(14 * scale);

            box = new Rect(8 * scale, 8 * scale, (visible ? 230 : 60) * scale, (visible ? 76 : 26) * scale);
            if (!visible)
            {
                GUI.Box(box, "FPS", style);
                return;
            }

            float minFps = float.MaxValue, worst = 0f;
            for (int i = 0; i < historyCount; i++)
            {
                if (fpsHistory[i] < minFps) minFps = fpsHistory[i];
                if (worstHistory[i] > worst) worst = worstHistory[i];
            }
            if (historyCount == 0) minFps = 0f;

            string colour = minFps >= AppBootstrap.TargetFps - 3 ? "#7CFC00" : "#FF5050";
            GUI.Box(box,
                $"FPS <b>{currentFps:F0}</b> / {AppBootstrap.TargetFps}\n" +
                $"<color={colour}>Min 10 s: {minFps:F0}</color>\n" +
                $"Slowest frame: {worst * 1000f:F0} ms",
                style);
        }
    }
}
