// GearGate.cs
// Pure C# geometry of the H-pattern gear gate (Maruti layout), so it can be
// unit-tested without Unity. GearLeverUI uses it to move the on-screen knob.
//
//      1   3   5        y = +1 (top row)
//      |   |   |
//      +---N---+        y =  0 (neutral lane)
//      |   |   |
//      2   4   R        y = -1 (bottom row)
//   x=-1  x=0  x=+1
//
// The knob can slide sideways only inside the neutral lane, and up or down
// only inside a column, like a real gate.

using System;

namespace DrivingTrainer.Controls
{
    public static class GearGate
    {
        /// <summary>Returned by GearAt when the knob is between neutral and a gear.</summary>
        public const int NoChange = 99;

        /// <summary>|y| at or above this engages the gear of the column.</summary>
        public const float EngageY = 0.8f;
        /// <summary>|y| below this counts as neutral.</summary>
        public const float NeutralY = 0.6f;
        /// <summary>Half-height of the neutral lane where the knob may move sideways.</summary>
        public const float LaneHalfHeight = 0.15f;

        /// <summary>
        /// Move the knob from (kx, ky) toward the finger at (tx, ty), staying inside the gate.
        /// </summary>
        public static void Step(float kx, float ky, float tx, float ty, out float nx, out float ny)
        {
            tx = Clamp(tx, -1f, 1f);
            ty = Clamp(ty, -1f, 1f);

            bool knobInLane = Math.Abs(ky) <= LaneHalfHeight;
            if (knobInLane)
            {
                if (Math.Abs(ty) <= LaneHalfHeight)
                {
                    // Sliding along the neutral lane.
                    nx = tx;
                    ny = ty;
                }
                else
                {
                    // Leaving the lane: enter the column nearest to the finger.
                    nx = NearestColumn(tx);
                    ny = ty;
                }
            }
            else
            {
                // Inside a column: only up and down.
                nx = NearestColumn(kx);
                ny = ty;
                // Crossing the lane to the other row of the same column is allowed.
            }
        }

        /// <summary>The gear for a knob position, 0 for neutral, or NoChange in between.</summary>
        public static int GearAt(float x, float y)
        {
            if (Math.Abs(y) < NeutralY) return 0;
            if (Math.Abs(y) < EngageY) return NoChange;
            int col = ColumnIndex(x);
            if (y > 0f) return col == 0 ? 1 : (col == 1 ? 3 : 5);
            return col == 0 ? 2 : (col == 1 ? 4 : -1);
        }

        /// <summary>Where the knob rests for a gear (-1 = R, 0 = N, 1..5).</summary>
        public static void SlotOf(int gear, out float x, out float y)
        {
            switch (gear)
            {
                case 1: x = -1f; y = 1f; break;
                case 2: x = -1f; y = -1f; break;
                case 3: x = 0f; y = 1f; break;
                case 4: x = 0f; y = -1f; break;
                case 5: x = 1f; y = 1f; break;
                case -1: x = 1f; y = -1f; break;
                default: x = 0f; y = 0f; break;
            }
        }

        public static float NearestColumn(float x) => ColumnIndex(x) - 1f;

        static int ColumnIndex(float x) => x < -0.5f ? 0 : (x > 0.5f ? 2 : 1);

        static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
    }
}
