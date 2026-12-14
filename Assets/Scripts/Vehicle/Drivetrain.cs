// Drivetrain.cs
// Pure C# model of a front-wheel-drive hatchback with a 5-speed manual gearbox.
// No UnityEngine references, so it can be unit-tested outside the editor
// (see Assets/Tests/EditMode/DrivetrainTests.cs and DotnetTests/).
//
// Units are SI: metres, seconds, kilograms, newtons, radians per second.
// Call Step(dt) from FixedUpdate. It splits dt into substeps because the
// clutch coupling is a stiff spring and needs small time steps.

using System;

namespace DrivingTrainer.Vehicle
{
    /// <summary>Every tunable number of the drivetrain in one place.</summary>
    [Serializable]
    public class DrivetrainSettings
    {
        // Car
        public float Mass = 1000f;              // kg
        public float WheelRadius = 0.30f;       // m
        public float FinalDrive = 4.1f;
        public float Efficiency = 0.9f;
        public float Wheelbase = 2.4f;          // m (used by the steering / bicycle model)

        // Gear ratios, index = gear + 1  (R, N, 1, 2, 3, 4, 5)
        public float[] GearRatios = { -3.5f, 0f, 3.6f, 2.1f, 1.4f, 1.0f, 0.8f };

        // Engine
        public float EngineInertia = 0.2f;      // kg·m²
        public float RevLimitRpm = 6400f;
        public float IdleTargetRpm = 850f;      // ECU idle control target
        public float IdleControlRange = 300f;   // rpm over which idle throttle fades in
        public float IdleMaxThrottle = 0.85f;
        public float StallOmega = 37f;          // rad/s (~350 rpm)
        public float StarterOmega = 85f;        // rad/s the engine has right after cranking (~810 rpm)

        // Clutch. Pedal: 1 = fully pressed, 0 = released.
        public float ClutchEngageStart = 0.72f; // pedal position where the plates start to touch
        public float ClutchEngageRange = 0.42f; // pedal travel from first touch to full engagement
        public float BitePoint = 0.55f;         // shown as the dashed line on the clutch pedal
        public float ClutchMaxTorque = 220f;    // Nm
        public float ClutchSlipScale = 3f;      // rad/s, softness of the tanh slip curve
        public float ClutchPressedForShift = 0.85f;

        // Resistances
        public float MaxBrakeForce = 9000f;     // N
        public float HandbrakeForce = 3200f;    // N
        public float RollingResistance = 160f;  // N
        public float DragCoefficient = 0.45f;   // N per (m/s)²
        public float StopSpeed = 0.03f;         // m/s, below this static friction can hold the car
        public float ReverseAllowedSpeed = 0.3f;// m/s, "stopped" for the reverse-gear rule

        public float Gravity = 9.81f;
        public int Substeps = 16;

        public float RatioFor(int gear) => GearRatios[gear + 1];
    }

    public enum ShiftResult
    {
        Ok,
        /// <summary>Clutch not pressed while the engine runs: grind sound, haptic, penalty.</summary>
        Grind,
        /// <summary>Reverse asked for while the car is still moving.</summary>
        ReverseWhileMoving,
        /// <summary>No such gear.</summary>
        Invalid,
    }

    public class Drivetrain
    {
        public const int Reverse = -1;
        public const int Neutral = 0;
        public const int TopGear = 5;

        const float RadPerSecToRpm = 60f / (2f * (float)Math.PI);

        public DrivetrainSettings Settings { get; }

        // ---------- Inputs (set every frame by CarController / DriverInput) ----------
        /// <summary>Gas pedal 0..1.</summary>
        public float Throttle;
        /// <summary>Brake pedal 0..1.</summary>
        public float Brake;
        /// <summary>Clutch pedal 0..1 (1 = fully pressed).</summary>
        public float ClutchPedal;
        /// <summary>Handbrake on/off (0..1 also accepted).</summary>
        public float Handbrake;
        /// <summary>Road grade along the car's forward direction (rise/run, 0.125 = 12.5% uphill).</summary>
        public float Grade;

        // ---------- State ----------
        public bool EngineOn { get; private set; }
        public int Gear { get; private set; }
        /// <summary>Engine speed, rad/s.</summary>
        public float EngineOmega { get; private set; }
        /// <summary>Car speed along its forward axis, m/s (negative = rolling backwards).</summary>
        public float Speed { get; private set; }
        /// <summary>Distance travelled along the forward axis, m (handy for tests and the hill start).</summary>
        public float Distance { get; private set; }

        // ---------- Outputs (last substep) ----------
        public float ClutchTorque { get; private set; }
        public float EngineTorque { get; private set; }
        /// <summary>Tractive force at the front wheels, N.</summary>
        public float DriveForce { get; private set; }
        /// <summary>Clutch slip, rad/s (engine side minus wheel side).</summary>
        public float ClutchSlip { get; private set; }
        public float Acceleration { get; private set; }

        public float Rpm => EngineOmega * RadPerSecToRpm;
        public float SpeedKmh => Speed * 3.6f;
        public float ClutchEngagement => Engagement(ClutchPedal);
        public float BrakeForceNow => Clamp01(Brake) * Settings.MaxBrakeForce;
        public float HandbrakeForceNow => Clamp01(Handbrake) * Settings.HandbrakeForce;

        // ---------- Events (the Unity side hooks sound, haptics and penalties to these) ----------
        public event Action Stalled;
        public event Action<int, int> GearChanged;   // from, to
        public event Action<int> GearGrind;          // attempted gear
        public event Action EngineStarted;

        public Drivetrain(DrivetrainSettings settings = null)
        {
            Settings = settings ?? new DrivetrainSettings();
            Gear = Neutral;
        }

        // ======================================================================
        // Driver actions
        // ======================================================================

        /// <summary>Turn the key. Needs the clutch pressed or neutral.</summary>
        public bool TryStartEngine()
        {
            if (EngineOn) return true;
            if (Gear != Neutral && ClutchPedal < Settings.ClutchPressedForShift) return false;
            EngineOn = true;
            if (EngineOmega < Settings.StarterOmega) EngineOmega = Settings.StarterOmega;
            EngineStarted?.Invoke();
            return true;
        }

        public void StopEngine() => EngineOn = false;

        /// <summary>Try to move the gear lever to <paramref name="target"/> (-1 = R, 0 = N, 1..5).</summary>
        public ShiftResult TryShift(int target)
        {
            if (target < Reverse || target > TopGear) return ShiftResult.Invalid;
            if (target == Gear) return ShiftResult.Ok;

            // Pulling the lever out to neutral works without the clutch, as in a real car.
            if (target != Neutral && EngineOn && ClutchPedal < Settings.ClutchPressedForShift)
            {
                GearGrind?.Invoke(target);
                return ShiftResult.Grind;
            }
            if (target == Reverse && Math.Abs(Speed) > Settings.ReverseAllowedSpeed)
                return ShiftResult.ReverseWhileMoving;

            int from = Gear;
            Gear = target;
            GearChanged?.Invoke(from, target);
            return ShiftResult.Ok;
        }

        /// <summary>Teleport / reset helper (scene start, tests).</summary>
        public void ResetState(float speed = 0f, int gear = Neutral, bool engineOn = false, float engineOmega = 0f)
        {
            Speed = speed;
            Gear = gear;
            EngineOn = engineOn;
            EngineOmega = engineOmega;
            Distance = 0f;
        }

        // ======================================================================
        // Simulation
        // ======================================================================

        /// <summary>Advance the model by dt seconds (normally Time.fixedDeltaTime).</summary>
        public void Step(float dt)
        {
            int n = Math.Max(1, Settings.Substeps);
            float h = dt / n;
            for (int i = 0; i < n; i++) Substep(h);
        }

        /// <summary>Clutch engagement 0..1 for a pedal position.</summary>
        public float Engagement(float pedal)
        {
            float x = Clamp01((Settings.ClutchEngageStart - pedal) / Settings.ClutchEngageRange);
            return x * x;
        }

        /// <summary>Full-throttle engine torque at this rpm, Nm.</summary>
        public static float MaxTorqueAt(float rpm)
        {
            float k = (rpm - 3500f) / 3000f;
            return Clamp(95f - k * k * 45f, 35f, 95f);
        }

        void Substep(float h)
        {
            var s = Settings;
            float ratio = s.RatioFor(Gear);
            float totalRatio = ratio * s.FinalDrive;
            float rpm = EngineOmega * RadPerSecToRpm;

            // ---- Engine torque ----
            float engineTorque;
            if (EngineOn)
            {
                float idleThrottle = Clamp01((s.IdleTargetRpm - rpm) / s.IdleControlRange) * s.IdleMaxThrottle;
                float throttle = Math.Max(Clamp01(Throttle), idleThrottle);
                if (rpm > s.RevLimitRpm) throttle = 0f;
                engineTorque = throttle * MaxTorqueAt(rpm) - (6f + rpm * 0.002f);
            }
            else
            {
                engineTorque = EngineOmega > 0f ? -(12f + rpm * 0.004f) : 0f;
            }

            // ---- Clutch torque ----
            float wheelSideOmega = Speed / s.WheelRadius * totalRatio;
            float slip = EngineOmega - wheelSideOmega;
            float clutchTorque = 0f;
            if (Gear != Neutral)
            {
                float e = Engagement(ClutchPedal);
                clutchTorque = e * s.ClutchMaxTorque * (float)Math.Tanh(slip / s.ClutchSlipScale);
            }

            // ---- Engine speed ----
            float omega = EngineOmega + (engineTorque - clutchTorque) / s.EngineInertia * h;
            if (!EngineOn && omega < 0f) omega = 0f;   // a stopped engine is not pushed backwards
            if (omega < 0f) omega = 0f;
            EngineOmega = omega;

            if (EngineOn && EngineOmega < s.StallOmega)
            {
                EngineOn = false;
                Stalled?.Invoke();
            }

            // ---- Car longitudinal forces ----
            float driveForce = clutchTorque * totalRatio * s.Efficiency / s.WheelRadius;
            float slopeAngle = (float)Math.Atan(Grade);
            float gravityForce = -s.Mass * s.Gravity * (float)Math.Sin(slopeAngle);
            float pushing = driveForce + gravityForce;

            float resist = BrakeForceNow + HandbrakeForceNow + s.RollingResistance;

            float v = Speed;
            float a;
            if (Math.Abs(v) < s.StopSpeed && Math.Abs(pushing) <= resist)
            {
                // Static friction: brakes, handbrake and tyres hold the car still.
                v = 0f;
                a = 0f;
            }
            else
            {
                float dir = Math.Abs(v) >= s.StopSpeed ? Math.Sign(v) : Math.Sign(pushing);
                float drag = s.DragCoefficient * v * Math.Abs(v);
                float net = pushing - dir * resist - drag;
                a = net / s.Mass;
                float vNew = v + a * h;
                // Resistances can stop the car but never push it the other way.
                if (dir != 0 && Math.Sign(vNew) != dir && Math.Sign(pushing) != Math.Sign(vNew))
                    vNew = 0f;
                v = vNew;
            }

            Speed = v;
            Distance += v * h;

            ClutchTorque = clutchTorque;
            EngineTorque = engineTorque;
            DriveForce = driveForce;
            ClutchSlip = slip;
            Acceleration = a;
        }

        static float Clamp01(float x) => x < 0f ? 0f : (x > 1f ? 1f : x);
        static float Clamp(float x, float lo, float hi) => x < lo ? lo : (x > hi ? hi : x);
    }
}
