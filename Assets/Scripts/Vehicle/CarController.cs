// CarController.cs
// Moves the player's car. The pure C# Drivetrain decides the speed along the
// car (engine, clutch, gears, brakes); a kinematic bicycle model turns that
// speed into movement and turning from the steering-wheel angle. Stable at
// 30 fps on a phone and identical to the browser prototype.
//
// Driver actions (engine, gears, handbrake, indicators, horn) come from the
// touch screen (CockpitUI) or the keyboard (DriverInput); sound, haptics and
// messages listen to the events below.

using System;
using DrivingTrainer.Controls;
using UnityEngine;

namespace DrivingTrainer.Vehicle
{
    [RequireComponent(typeof(DriverInput))]
    public class CarController : MonoBehaviour
    {
        public DrivetrainSettings Settings = new DrivetrainSettings();
        /// <summary>Steering-wheel degrees per degree of front-wheel angle (450° → 30°).</summary>
        public float SteeringRatio = 15f;
        /// <summary>Tyre grip limit for the bicycle model, m/s² (about 0.85 g).</summary>
        public float MaxLateralAccel = 8.3f;
        /// <summary>The car stays inside ±this many metres from the world centre (edge of the practice ground).</summary>
        public float WorldHalfSize = 96f;
        /// <summary>The 3D steering wheel in the cockpit (rotated about its local Z axis).</summary>
        public Transform SteeringWheel3D;

        public Drivetrain Drive { get; private set; }
        public DriverInput Controls { get; private set; }
        public IndicatorLogic Indicators { get; } = new IndicatorLogic();

        public bool HandbrakeOn { get; private set; } = true;
        public bool HornOn { get; private set; }
        /// <summary>Heading in degrees (Unity Y rotation).</summary>
        public float Heading { get; private set; }
        /// <summary>m/s², + = speeding up.</summary>
        public float LongAccel { get; private set; }
        /// <summary>m/s², + = pushed to the left while turning right.</summary>
        public float LateralAccel { get; private set; }

        public event Action Stalled;
        public event Action EngineStarted;
        public event Action EngineStopped;
        public event Action<int, int> GearChanged;
        public event Action<int> GearGrind;
        public event Action<bool> HandbrakeChanged;
        public event Action<bool> HornChanged;
        public event Action IndicatorTick;
        /// <summary>Hit the edge of the practice ground (strength 0..1).</summary>
        public event Action<float> Collided;
        /// <summary>A short message for the driver.</summary>
        public event Action<string> Message;

        Quaternion wheelBaseRotation;
        float blinkTimer;
        bool blinkOn;

        void Awake()
        {
            Drive = new Drivetrain(Settings);
            Controls = GetComponent<DriverInput>();
            Heading = transform.eulerAngles.y;

            Drive.Stalled += () => Stalled?.Invoke();
            Drive.EngineStarted += () => EngineStarted?.Invoke();
            Drive.GearChanged += (a, b) => GearChanged?.Invoke(a, b);
            Drive.GearGrind += g => GearGrind?.Invoke(g);

            Controls.EngineKey += PressEngine;
            Controls.HandbrakeKey += ToggleHandbrake;
            Controls.GearKey += g => Shift(g);
            Controls.IndicatorKey += Indicate;
            Controls.HornDown += () => SetHorn(true);
            Controls.HornUp += () => SetHorn(false);

            if (SteeringWheel3D != null) wheelBaseRotation = SteeringWheel3D.localRotation;
        }

        // ==================================================================
        // Driver actions
        // ==================================================================

        public void PressEngine()
        {
            if (Drive.EngineOn)
            {
                Drive.StopEngine();
                EngineStopped?.Invoke();
                return;
            }
            Drive.ClutchPedal = Controls.Clutch;   // the latest pedal position decides
            if (!Drive.TryStartEngine())
                Message?.Invoke("Press the clutch fully down (or select N) to start the engine.");
        }

        public void ToggleHandbrake()
        {
            HandbrakeOn = !HandbrakeOn;
            HandbrakeChanged?.Invoke(HandbrakeOn);
        }

        public ShiftResult Shift(int gear)
        {
            Drive.ClutchPedal = Controls.Clutch;
            var r = Drive.TryShift(gear);
            if (r == ShiftResult.ReverseWhileMoving) Message?.Invoke("Stop the car completely before selecting reverse.");
            return r;
        }

        public void Indicate(int direction)
        {
            Indicators.Toggle(direction);
            blinkTimer = 0f;
            blinkOn = true;
            if (Indicators.State != 0) IndicatorTick?.Invoke();
        }

        public void SetHorn(bool on)
        {
            if (HornOn == on) return;
            HornOn = on;
            HornChanged?.Invoke(on);
        }

        /// <summary>True during the "on" half of the indicator blink.</summary>
        public bool IndicatorLampOn => Indicators.State != 0 && blinkOn;

        // ==================================================================
        // Simulation
        // ==================================================================

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            // ---- Drivetrain ----
            Drive.Throttle = Controls.Throttle;
            Drive.Brake = Controls.Brake;
            Drive.ClutchPedal = Controls.Clutch;
            Drive.Handbrake = HandbrakeOn ? 1f : 0f;
            Drive.Grade = 0f;   // flat practice ground; slopes arrive with the RTO hill in Phase 3

            float vBefore = Drive.Speed;
            Drive.Step(dt);
            float v = Drive.Speed;
            Controls.CarSpeed = v;

            // ---- Bicycle model ----
            float steerDeg = Controls.SteerDeg;
            float wheelAngle = steerDeg / SteeringRatio * Mathf.Deg2Rad;
            float yawRate = v / Settings.Wheelbase * Mathf.Tan(wheelAngle);       // rad/s
            float lateral = v * yawRate;
            if (Mathf.Abs(lateral) > MaxLateralAccel)                              // tyres slide wide
            {
                yawRate *= MaxLateralAccel / Mathf.Abs(lateral);
                lateral = Mathf.Sign(lateral) * MaxLateralAccel;
            }
            Heading = Mathf.Repeat(Heading + yawRate * Mathf.Rad2Deg * dt, 360f);
            var rot = Quaternion.Euler(0f, Heading, 0f);
            Vector3 pos = transform.position + rot * Vector3.forward * (v * dt);

            // ---- Edge of the ground: stop dead, like hitting a wall ----
            if (Mathf.Abs(pos.x) > WorldHalfSize || Mathf.Abs(pos.z) > WorldHalfSize)
            {
                pos.x = Mathf.Clamp(pos.x, -WorldHalfSize, WorldHalfSize);
                pos.z = Mathf.Clamp(pos.z, -WorldHalfSize, WorldHalfSize);
                float hit = Mathf.Clamp01(Mathf.Abs(v) / 8f);
                Drive.ResetState(0f, Drive.Gear, Drive.EngineOn, Drive.EngineOmega);
                v = 0f;
                if (hit > 0.05f)
                {
                    Collided?.Invoke(hit);
                    Message?.Invoke("You hit the edge of the practice ground. Reverse or turn around.");
                }
            }
            transform.SetPositionAndRotation(pos, rot);

            LongAccel = Mathf.Lerp(LongAccel, (v - vBefore) / dt, 0.3f);
            LateralAccel = Mathf.Lerp(LateralAccel, lateral, 0.3f);

            // ---- Steering wheel, indicators ----
            if (SteeringWheel3D != null)
                SteeringWheel3D.localRotation = wheelBaseRotation * Quaternion.AngleAxis(-steerDeg, Vector3.forward);

            if (Indicators.Update(steerDeg)) blinkOn = false;
            if (Indicators.State != 0)
            {
                blinkTimer += dt;
                if (blinkTimer >= 0.4f)
                {
                    blinkTimer -= 0.4f;
                    blinkOn = !blinkOn;
                    IndicatorTick?.Invoke();
                }
            }
        }
    }
}
