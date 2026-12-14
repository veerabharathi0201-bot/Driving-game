// ControlsTests.cs
// Tests for the pure C# control logic (no Unity needed):
// the H-pattern gear gate, keyboard pedal ramps, indicator auto-cancel,
// and pulling the lever to neutral without the clutch.

using DrivingTrainer.Controls;
using DrivingTrainer.Vehicle;
using NUnit.Framework;

namespace DrivingTrainer.Tests
{
    public class ControlsTests
    {
        // ---------------- Gear gate ----------------

        [TestCase(-1f, 1f, 1)]
        [TestCase(-1f, -1f, 2)]
        [TestCase(0f, 1f, 3)]
        [TestCase(0f, -1f, 4)]
        [TestCase(1f, 1f, 5)]
        [TestCase(1f, -1f, -1)]
        [TestCase(0f, 0f, 0)]
        [TestCase(-1f, 0.3f, 0)]
        public void Gate_SlotsMatchMarutiLayout(float x, float y, int gear)
        {
            Assert.AreEqual(gear, GearGate.GearAt(x, y));
            GearGate.SlotOf(gear, out float sx, out float sy);
            if (gear != 0)
            {
                Assert.AreEqual(x, sx);
                Assert.AreEqual(y, sy);
            }
        }

        [Test]
        public void Gate_BetweenNeutralAndGear_IsNoChange()
        {
            Assert.AreEqual(GearGate.NoChange, GearGate.GearAt(-1f, 0.7f));
        }

        [Test]
        public void Gate_SlidesSidewaysOnlyInTheNeutralLane()
        {
            // In 1st's column, the finger moves right: the knob stays in its column.
            GearGate.Step(-1f, 1f, 1f, 1f, out float x, out float y);
            Assert.AreEqual(-1f, x);
            Assert.AreEqual(1f, y);

            // In the neutral lane the knob follows sideways.
            GearGate.Step(0f, 0f, 0.8f, 0.05f, out x, out y);
            Assert.AreEqual(0.8f, x, 1e-5);
        }

        [Test]
        public void Gate_LeavingTheLane_EntersNearestColumn()
        {
            GearGate.Step(-0.3f, 0f, -0.7f, 0.9f, out float x, out float y);
            Assert.AreEqual(-1f, x);
            Assert.AreEqual(0.9f, y, 1e-5);
            Assert.AreEqual(1, GearGate.GearAt(x, y));
        }

        [Test]
        public void Gate_FirstToSecond_StraightDown()
        {
            float x = -1f, y = 1f;
            foreach (float ty in new[] { 0.5f, 0f, -0.5f, -1f })
                GearGate.Step(x, y, x, ty, out x, out y);
            Assert.AreEqual(2, GearGate.GearAt(x, y));
        }

        // ---------------- Keyboard pedals ----------------

        [Test]
        public void Ramp_GasRisesSlowly_FallsFast()
        {
            var r = new PedalRamp();
            for (int i = 0; i < 10; i++) r.Step(0.1f, true, false, false);   // 1 s
            Assert.AreEqual(0.9f, r.Throttle, 1e-4);
            for (int i = 0; i < 4; i++) r.Step(0.1f, false, false, false);   // 0.4 s
            Assert.AreEqual(0f, r.Throttle, 1e-4);
        }

        [Test]
        public void Ramp_ClutchReleasesSlowlyThroughTheBiteZone()
        {
            var r = new PedalRamp();
            for (int i = 0; i < 10; i++) r.Step(0.1f, false, false, true);
            Assert.AreEqual(1f, r.Clutch, 1e-4);

            // Above the bite zone it lets go quickly ...
            r.Step(0.1f, false, false, false);
            Assert.AreEqual(0.78f, r.Clutch, 1e-4);

            // ... and inside it slowly (0.3 per second), so a key can find the bite point.
            r.Clutch = 0.6f;
            r.Step(0.1f, false, false, false);
            Assert.AreEqual(0.57f, r.Clutch, 1e-4);
        }

        // ---------------- Indicators ----------------

        [Test]
        public void Indicator_CancelsAfterTheTurnStraightens()
        {
            var ind = new IndicatorLogic();
            ind.Toggle(-1);   // left
            Assert.IsFalse(ind.Update(-100f));
            Assert.IsFalse(ind.Update(-300f));   // turning left
            Assert.AreEqual(-1, ind.State);
            Assert.IsTrue(ind.Update(-20f));     // wheel back to centre
            Assert.AreEqual(0, ind.State);
        }

        [Test]
        public void Indicator_StaysOnForSmallWheelMovements()
        {
            var ind = new IndicatorLogic();
            ind.Toggle(1);
            ind.Update(90f);
            ind.Update(0f);
            ind.Update(-200f);   // turning the other way does not cancel it
            ind.Update(0f);
            Assert.AreEqual(1, ind.State);
        }

        [Test]
        public void Indicator_SameSideTwiceSwitchesOff()
        {
            var ind = new IndicatorLogic();
            ind.Toggle(1);
            ind.Toggle(1);
            Assert.AreEqual(0, ind.State);
            ind.Toggle(1);
            ind.Toggle(-1);
            Assert.AreEqual(-1, ind.State);
        }

        // ---------------- Neutral without clutch ----------------

        [Test]
        public void Shift_ToNeutralWithoutClutch_IsAllowed()
        {
            var car = new Drivetrain();
            car.ClutchPedal = 1f;
            Assert.IsTrue(car.TryStartEngine());
            Assert.AreEqual(ShiftResult.Ok, car.TryShift(1));
            car.ClutchPedal = 0f;
            Assert.AreEqual(ShiftResult.Ok, car.TryShift(Drivetrain.Neutral));
            Assert.AreEqual(Drivetrain.Neutral, car.Gear);
            Assert.AreEqual(ShiftResult.Grind, car.TryShift(2), "into a gear still needs the clutch");
        }
    }
}
