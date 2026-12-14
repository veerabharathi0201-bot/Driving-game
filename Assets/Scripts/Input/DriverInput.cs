// DriverInput.cs
// Merges the touch controls and a keyboard into one set of driver inputs.
// Touch pedals and the touch wheel win while a finger is on them; otherwise
// the keyboard (for testing on a computer and in CI) ramps the pedals.
//
// Keyboard: W/Up gas, S/Down brake, C or Left Shift clutch, A/D or Left/Right steer,
//           E engine, Space handbrake, 1-5 gears, R reverse, N neutral,
//           Z/X left/right indicator, H horn.

using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DrivingTrainer.Controls
{
    public class DriverInput : MonoBehaviour
    {
        // Set by CockpitUI when it builds the screen controls.
        public TouchPedal ClutchPedal, BrakePedal, GasPedal;
        public TouchSteeringWheel Wheel;

        public float KeySteerDegPerSec = 360f;
        public float MaxSteerDeg = 450f;

        /// <summary>Gas 0..1.</summary>
        public float Throttle { get; private set; }
        /// <summary>Brake 0..1.</summary>
        public float Brake { get; private set; }
        /// <summary>Clutch 0..1, 1 = fully pressed.</summary>
        public float Clutch { get; private set; }
        /// <summary>Steering-wheel angle in degrees, + = right.</summary>
        public float SteerDeg { get; private set; }

        /// <summary>Car speed in m/s, set by CarController, so the wheel self-centres faster when moving.</summary>
        [NonSerialized] public float CarSpeed;

        public event Action EngineKey, HandbrakeKey, HornDown, HornUp;
        public event Action<int> GearKey;        // -1 = R, 0 = N, 1..5
        public event Action<int> IndicatorKey;   // -1 = left, +1 = right

        readonly PedalRamp ramp = new PedalRamp();

        void Update()
        {
            float dt = Time.deltaTime;
            bool gas = false, brake = false, clutch = false;
            float steerKey = 0f;

            var kb = Keyboard.current;
            if (kb != null)
            {
                gas = kb.wKey.isPressed || kb.upArrowKey.isPressed;
                brake = kb.sKey.isPressed || kb.downArrowKey.isPressed;
                clutch = kb.cKey.isPressed || kb.leftShiftKey.isPressed;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steerKey += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steerKey -= 1f;

                if (kb.eKey.wasPressedThisFrame) EngineKey?.Invoke();
                if (kb.spaceKey.wasPressedThisFrame) HandbrakeKey?.Invoke();
                if (kb.hKey.wasPressedThisFrame) HornDown?.Invoke();
                if (kb.hKey.wasReleasedThisFrame) HornUp?.Invoke();
                if (kb.zKey.wasPressedThisFrame) IndicatorKey?.Invoke(-1);
                if (kb.xKey.wasPressedThisFrame) IndicatorKey?.Invoke(1);
                if (kb.nKey.wasPressedThisFrame) GearKey?.Invoke(0);
                if (kb.rKey.wasPressedThisFrame) GearKey?.Invoke(-1);
                if (kb.digit1Key.wasPressedThisFrame) GearKey?.Invoke(1);
                if (kb.digit2Key.wasPressedThisFrame) GearKey?.Invoke(2);
                if (kb.digit3Key.wasPressedThisFrame) GearKey?.Invoke(3);
                if (kb.digit4Key.wasPressedThisFrame) GearKey?.Invoke(4);
                if (kb.digit5Key.wasPressedThisFrame) GearKey?.Invoke(5);
            }

            ramp.Step(dt, gas, brake, clutch);

            Throttle = Pick(GasPedal, ramp.Throttle, ref ramp.Throttle);
            Brake = Pick(BrakePedal, ramp.Brake, ref ramp.Brake);
            Clutch = Pick(ClutchPedal, ramp.Clutch, ref ramp.Clutch);

            // ---- Steering ----
            float steer = SteerDeg;
            if (Wheel != null && Wheel.Held)
            {
                steer = Wheel.Angle;
            }
            else if (steerKey != 0f)
            {
                steer += steerKey * KeySteerDegPerSec * dt;
            }
            else
            {
                // Self-centring: slow when parked, quicker when rolling (caster effect).
                float rate = 90f + 600f * Mathf.Clamp01(Mathf.Abs(CarSpeed) / 5f);
                steer = Mathf.MoveTowards(steer, 0f, rate * dt);
            }
            SteerDeg = Mathf.Clamp(steer, -MaxSteerDeg, MaxSteerDeg);
            if (Wheel != null && !Wheel.Held) Wheel.Angle = SteerDeg;
        }

        /// <summary>Touch value while a finger is on the pedal (and keep the keyboard ramp in step), else the ramp.</summary>
        static float Pick(TouchPedal pedal, float rampValue, ref float rampField)
        {
            float v = rampValue;
            if (pedal != null && pedal.Held)
            {
                v = pedal.Value;
                rampField = v;
            }
            if (pedal != null) pedal.Display = v;
            return v;
        }
    }
}
