// IndicatorLogic.cs
// Turn indicators with auto-cancel, like a real steering column:
// once the wheel has been turned well into the signalled direction
// (half a turn) and comes back near the centre, the indicator switches off.
// Pure C#, unit-tested without Unity.

namespace DrivingTrainer.Vehicle
{
    public class IndicatorLogic
    {
        /// <summary>-1 = left, 0 = off, +1 = right.</summary>
        public int State { get; private set; }

        /// <summary>Steering-wheel angle (degrees) the turn must reach before auto-cancel is armed.</summary>
        public float ArmAngle = 180f;
        /// <summary>Cancel when the wheel comes back below this angle.</summary>
        public float CancelAngle = 45f;

        float peak;

        /// <summary>Press the left (-1) or right (+1) stalk; pressing the same side again switches it off.</summary>
        public void Toggle(int direction)
        {
            State = State == direction ? 0 : direction;
            peak = 0f;
        }

        public void Off()
        {
            State = 0;
            peak = 0f;
        }

        /// <summary>Call every frame with the steering-wheel angle (+ = right). Returns true when it auto-cancels.</summary>
        public bool Update(float steerDeg)
        {
            if (State == 0) return false;
            float into = steerDeg * State;  // positive when turned toward the signalled side
            if (into > peak) peak = into;
            if (peak >= ArmAngle && into < CancelAngle)
            {
                Off();
                return true;
            }
            return false;
        }
    }
}
