// PedalRamp.cs
// Keyboard pedals: keys are on/off, so the pedal values ramp up and down at
// the rates from CLAUDE.md. Touch pedals are analog and override these.
// Pure C#, unit-tested without Unity.

namespace DrivingTrainer.Controls
{
    public class PedalRamp
    {
        public float Throttle;
        public float Brake;
        /// <summary>1 = fully pressed.</summary>
        public float Clutch;

        public float GasUp = 0.9f, GasDown = 2.5f;
        public float BrakeUp = 1.8f, BrakeDown = 4f;
        public float ClutchPress = 3f;
        /// <summary>Slow release inside the bite zone so a key can still find the bite point.</summary>
        public float ClutchReleaseInBite = 0.3f;
        public float ClutchReleaseOutside = 2.2f;
        public float BiteZoneLow = 0.30f, BiteZoneHigh = 0.72f;

        public void Step(float dt, bool gas, bool brake, bool clutch)
        {
            Throttle = Move(Throttle, gas ? 1f : 0f, gas ? GasUp : GasDown, dt);
            Brake = Move(Brake, brake ? 1f : 0f, brake ? BrakeUp : BrakeDown, dt);
            if (clutch)
            {
                Clutch = Move(Clutch, 1f, ClutchPress, dt);
            }
            else
            {
                bool inBite = Clutch > BiteZoneLow && Clutch < BiteZoneHigh;
                Clutch = Move(Clutch, 0f, inBite ? ClutchReleaseInBite : ClutchReleaseOutside, dt);
            }
        }

        static float Move(float v, float target, float rate, float dt)
        {
            float step = rate * dt;
            if (v < target) return v + step > target ? target : v + step;
            return v - step < target ? target : v - step;
        }
    }
}
