// CarFeel.cs
// Makes the cockpit move like a real car body. Sits on the "Body" object
// that holds the interior and the driver's camera:
//   idle rock, clutch judder while slipping at low rpm, shaking before a stall,
//   nose dip on braking, squat on acceleration, lean in turns,
// plus phone vibrations for stalls, judder, gear changes, grinds and knocks.

using DrivingTrainer.Vehicle;
using UnityEngine;

namespace DrivingTrainer.Feel
{
    public class CarFeel : MonoBehaviour
    {
        public CarController Car;
        public float PitchPerAccel = 0.35f;   // degrees per m/s²
        public float RollPerAccel = 0.30f;    // degrees per m/s²
        public float MaxPitch = 2.5f, MaxRoll = 3f;

        Vector3 basePos;
        Quaternion baseRot;
        float pitch, roll, shake, buzzTimer;

        void Start()
        {
            basePos = transform.localPosition;
            baseRot = transform.localRotation;
            Haptics.EnsurePermission();

            Car.Stalled += () => { shake = 1f; Haptics.Pulse(220); };
            Car.GearChanged += (a, b) => Haptics.Pulse(18, 120);
            Car.GearGrind += g => { Haptics.Pulse(90); Haptics.Pulse(90); shake = Mathf.Max(shake, 0.4f); };
            Car.Collided += s => { shake = Mathf.Max(shake, s); Haptics.Pulse(Mathf.RoundToInt(Mathf.Lerp(80f, 300f, s))); };
            Car.EngineStarted += () => { shake = Mathf.Max(shake, 0.35f); Haptics.Pulse(60, 140); };
        }

        void LateUpdate()
        {
            var d = Car.Drive;
            float dt = Time.deltaTime;
            float t = Time.time;
            float rpm = d.Rpm;

            // ---- Body pitch and roll (springy, a little behind the forces) ----
            float targetPitch = Mathf.Clamp(-Car.LongAccel * PitchPerAccel, -MaxPitch, MaxPitch);
            float targetRoll = Mathf.Clamp(Car.LateralAccel * RollPerAccel, -MaxRoll, MaxRoll);
            float k = 1f - Mathf.Exp(-dt * 6f);
            pitch = Mathf.Lerp(pitch, targetPitch, k);
            roll = Mathf.Lerp(roll, targetRoll, k);

            // ---- Vibrations ----
            float engaged = d.ClutchEngagement;
            bool inGear = d.Gear != 0;
            float judder = 0f;
            if (d.EngineOn && inGear && engaged > 0.05f && engaged < 0.97f && Mathf.Abs(d.ClutchSlip) > 15f && rpm < 1300f)
                judder = Mathf.InverseLerp(1300f, 800f, rpm) * Mathf.Clamp01(engaged * 2f);
            float preStall = 0f;
            if (d.EngineOn && inGear && engaged > 0.25f && rpm < 650f)
                preStall = Mathf.InverseLerp(650f, 380f, rpm);

            float idle = d.EngineOn ? 0.0012f : 0f;
            float amp = idle + judder * 0.006f + preStall * 0.012f + shake * 0.02f;
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.5f);

            Vector3 offset = new Vector3(
                (Mathf.PerlinNoise(t * 23f, 0.3f) - 0.5f) * amp,
                Mathf.Sin(t * Mathf.Max(rpm, 300f) / 60f * Mathf.PI) * idle + (Mathf.PerlinNoise(0.7f, t * 29f) - 0.5f) * amp * 1.4f,
                0f);

            transform.localPosition = basePos + offset;
            transform.localRotation = baseRot * Quaternion.Euler(pitch, 0f, roll);

            // ---- Haptic buzz for judder and a struggling engine ----
            float buzz = Mathf.Max(judder, preStall);
            if (buzz > 0.15f)
            {
                buzzTimer -= dt;
                if (buzzTimer <= 0f)
                {
                    Haptics.Pulse(Mathf.RoundToInt(Mathf.Lerp(12f, 35f, buzz)), Mathf.RoundToInt(Mathf.Lerp(60f, 230f, buzz)));
                    buzzTimer = Mathf.Lerp(0.18f, 0.08f, buzz);
                }
            }
        }
    }
}
