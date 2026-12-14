// EngineAudio.cs
// All car sounds, made in code (no sound files):
//   engine hum pitched by rpm (4-cylinder firing frequency), louder with gas;
//   starter crank, stall thud, gear clunk, grind, indicator tick, horn.

using DrivingTrainer.Vehicle;
using UnityEngine;

namespace DrivingTrainer.Feel
{
    [RequireComponent(typeof(CarController))]
    public class EngineAudio : MonoBehaviour
    {
        public float MasterVolume = 0.8f;

        CarController car;
        AudioSource engineSource, fxSource, hornSource;
        AudioClip thud, clunk, grind, tick, crank;
        int sampleRate;

        // Written on the main thread, read on the audio thread.
        volatile float rpmNow, loadNow, onNow;
        double phase, phase2;
        float smoothRpm, smoothLoad, smoothOn;
        uint noiseSeed = 22222;

        void Start()
        {
            car = GetComponent<CarController>();
            sampleRate = AudioSettings.outputSampleRate;

            engineSource = MakeSource(true);
            engineSource.clip = AudioClip.Create("Engine", sampleRate, 1, sampleRate, true, FillEngine);
            engineSource.Play();

            fxSource = MakeSource(false);
            hornSource = MakeSource(true);
            hornSource.clip = MakeHorn();

            thud = MakeClip("Thud", 0.45f, (t, n) => (Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.9f + n * 0.4f) * Mathf.Exp(-t * 9f));
            clunk = MakeClip("Clunk", 0.09f, (t, n) => (Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.6f + n * 0.5f) * Mathf.Exp(-t * 60f));
            grind = MakeClip("Grind", 0.45f, (t, n) =>
                n * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 47f * t)) * Mathf.Sin(2f * Mathf.PI * 1300f * t + n) * 0.9f * Mathf.Min(1f, (0.45f - t) * 12f));
            tick = MakeClip("Tick", 0.03f, (t, n) => n * Mathf.Exp(-t * 250f) * 0.5f);
            crank = MakeClip("Crank", 0.55f, (t, n) =>
                (Mathf.Sin(2f * Mathf.PI * 14f * t) > 0f ? 0.5f : 0.2f) * (n * 0.5f + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.4f) * Mathf.Min(1f, (0.55f - t) * 8f));

            car.EngineStarted += () => fxSource.PlayOneShot(crank, 0.8f);
            car.Stalled += () => fxSource.PlayOneShot(thud, 1f);
            car.GearChanged += (a, b) => fxSource.PlayOneShot(clunk, 0.7f);
            car.GearGrind += g => fxSource.PlayOneShot(grind, 0.9f);
            car.IndicatorTick += () => fxSource.PlayOneShot(tick, 0.5f);
            car.Collided += s => fxSource.PlayOneShot(thud, Mathf.Lerp(0.4f, 1f, s));
            car.HornChanged += on => { if (on) hornSource.Play(); else hornSource.Stop(); };
        }

        void Update()
        {
            var d = car.Drive;
            rpmNow = d.Rpm;
            loadNow = d.EngineOn ? Mathf.Clamp01(d.Throttle * 0.8f + Mathf.Abs(d.ClutchTorque) / 300f) : 0f;
            onNow = d.EngineOn ? 1f : 0f;
        }

        AudioSource MakeSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;   // the driver sits inside the car: plain stereo
            s.volume = MasterVolume;
            return s;
        }

        // ---- Engine (audio thread) ----
        void FillEngine(float[] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                // Smooth the control values per sample to avoid clicks.
                smoothRpm += (rpmNow - smoothRpm) * 0.0015f;
                smoothLoad += (loadNow - smoothLoad) * 0.0008f;
                smoothOn += (onNow - smoothOn) * 0.0004f;

                float fire = Mathf.Max(smoothRpm, 0f) / 60f * 2f;   // 4-cylinder: 2 firings per revolution
                phase += fire / sampleRate;
                phase2 += fire * 0.5f / sampleRate;
                if (phase > 1.0) phase -= 1.0;
                if (phase2 > 1.0) phase2 -= 1.0;

                float p = (float)phase;
                float saw = 2f * p - 1f;
                float pulse = p < 0.18f ? 1f : -0.22f;
                float low = Mathf.Sin((float)phase2 * 2f * Mathf.PI);
                float n = Noise();

                float tone = 0.35f * saw + 0.35f * pulse + 0.45f * low + n * (0.08f + 0.25f * smoothLoad);
                float spinning = Mathf.Clamp01(smoothRpm / 300f);
                float vol = (0.10f + 0.22f * smoothLoad) * Mathf.Max(smoothOn, spinning * 0.5f) * spinning;
                data[i] = tone * vol;
            }
        }

        float Noise()
        {
            noiseSeed = noiseSeed * 1664525u + 1013904223u;
            return (noiseSeed >> 9) / 4194304f - 1f;   // -1..1
        }

        // ---- One-shot sounds ----
        delegate float Shape(float t, float noise);

        AudioClip MakeClip(string name, float seconds, Shape shape)
        {
            int n = Mathf.CeilToInt(seconds * sampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
                data[i] = Mathf.Clamp(shape(i / (float)sampleRate, Noise()), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip MakeHorn()
        {
            // Two-tone car horn, a whole number of cycles of both tones so it loops cleanly (0.5 s).
            int n = sampleRate / 2;
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sampleRate;
                float a = Mathf.Sin(2f * Mathf.PI * 420f * t), b = Mathf.Sin(2f * Mathf.PI * 520f * t);
                data[i] = Mathf.Clamp((a + b) * 0.9f, -0.6f, 0.6f);   // clipped = a bit buzzy, like a real horn
            }
            var clip = AudioClip.Create("Horn", n, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
