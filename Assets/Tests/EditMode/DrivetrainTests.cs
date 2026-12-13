// DrivetrainTests.cs
// EditMode tests for the pure C# drivetrain model.
// They run in Unity's Test Runner and also outside Unity with `dotnet test DotnetTests`.

using System;
using NUnit.Framework;
using DrivingTrainer.Vehicle;

namespace DrivingTrainer.Tests
{
    public class DrivetrainTests
    {
        const float Dt = 0.02f; // Unity's default fixed timestep (50 Hz)

        Drivetrain car;
        int stallCount;
        int grindCount;

        [SetUp]
        public void SetUp()
        {
            car = new Drivetrain();
            stallCount = 0;
            grindCount = 0;
            car.Stalled += () => stallCount++;
            car.GearGrind += _ => grindCount++;
        }

        /// <summary>Run the simulation for <paramref name="seconds"/>, calling <paramref name="each"/> with the elapsed time before every step.</summary>
        void Run(float seconds, Action<float> each = null)
        {
            int steps = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                each?.Invoke(i * Dt);
                car.Step(Dt);
            }
        }

        /// <summary>Engine running at idle in neutral, clutch released, car still.</summary>
        void StartAndIdle()
        {
            car.ClutchPedal = 0f;
            Assert.IsTrue(car.TryStartEngine(), "engine should start in neutral");
            Run(2f);
        }

        /// <summary>Clutch down and select a gear (asserts the shift worked).</summary>
        void ClutchDownAndSelect(int gear)
        {
            car.ClutchPedal = 1f;
            Run(0.3f);
            Assert.AreEqual(ShiftResult.Ok, car.TryShift(gear), $"shift to {gear} with clutch pressed");
        }

        /// <summary>Linear clutch release from fully pressed to released over <paramref name="duration"/> seconds.</summary>
        static float ReleaseCurve(float t, float duration) => Math.Max(0f, 1f - t / duration);

        // 1 --------------------------------------------------------------------
        [Test]
        public void T1_NeutralClutchReleased_EngineIdles750To850()
        {
            StartAndIdle();
            Run(3f);
            Assert.IsTrue(car.EngineOn, "engine should still be running");
            Assert.That(car.Rpm, Is.InRange(750f, 850f), $"idle rpm was {car.Rpm:F0}");
            Assert.AreEqual(0, stallCount);
        }

        // 2 --------------------------------------------------------------------
        [Test]
        public void T2_FirstGear_GasAndSlowRelease_MovesOffAbout15Kmh()
        {
            StartAndIdle();
            ClutchDownAndSelect(1);

            car.Throttle = 0.7f; // ~70% gas gives ~15 km/h after 3 s
            Run(3f, t => car.ClutchPedal = ReleaseCurve(t, 1.5f));

            Assert.IsTrue(car.EngineOn, "engine stalled while moving off");
            Assert.AreEqual(0, stallCount);
            Assert.That(car.SpeedKmh, Is.InRange(10f, 20f), $"speed after 3 s was {car.SpeedKmh:F1} km/h");
        }

        // 3 --------------------------------------------------------------------
        [Test]
        public void T3_FirstGear_NoGasFastRelease_Stalls()
        {
            StartAndIdle();
            ClutchDownAndSelect(1);

            car.Throttle = 0f;
            Run(2f, t => car.ClutchPedal = ReleaseCurve(t, 0.2f));

            Assert.IsFalse(car.EngineOn, "engine should have stalled");
            Assert.AreEqual(1, stallCount);
        }

        // 4 --------------------------------------------------------------------
        [Test]
        public void T4_ThirdGearFromStandstill_NoGas_Stalls()
        {
            StartAndIdle();
            ClutchDownAndSelect(3);

            car.Throttle = 0f;
            Run(3f, t => car.ClutchPedal = ReleaseCurve(t, 1.5f));

            Assert.IsFalse(car.EngineOn, "starting in 3rd with no gas should stall");
            Assert.AreEqual(1, stallCount);
        }

        // 5 --------------------------------------------------------------------
        [Test]
        public void T5_BrakeToStopInGearWithoutClutch_Stalls()
        {
            StartAndIdle();
            ClutchDownAndSelect(1);
            car.Throttle = 0.35f;
            Run(3f, t => car.ClutchPedal = ReleaseCurve(t, 1.5f));
            Assert.IsTrue(car.EngineOn);
            Assert.Greater(car.SpeedKmh, 5f);

            // Off the gas, full brake, clutch never touched.
            car.Throttle = 0f;
            car.Brake = 1f;
            Run(4f);

            Assert.AreEqual(0f, car.Speed, 0.01f, "car should be stopped");
            Assert.IsFalse(car.EngineOn, "engine should stall when stopping in gear without the clutch");
            Assert.AreEqual(1, stallCount);
        }

        // 6 --------------------------------------------------------------------
        [Test]
        public void T6_ShiftWithoutClutchWhileRunning_IsRefusedWithGrind()
        {
            StartAndIdle();
            car.ClutchPedal = 0f;

            var result = car.TryShift(1);

            Assert.AreEqual(ShiftResult.Grind, result);
            Assert.AreEqual(Drivetrain.Neutral, car.Gear, "gear must not change");
            Assert.AreEqual(1, grindCount, "grind event should fire once");
        }

        // 6b: extra rule checks from the spec -----------------------------------
        [Test]
        public void T6b_ReverseOnlyWhenStopped_AndStartNeedsClutchOrNeutral()
        {
            StartAndIdle();
            ClutchDownAndSelect(1);
            car.Throttle = 0.35f;
            Run(3f, t => car.ClutchPedal = ReleaseCurve(t, 1.5f));

            car.ClutchPedal = 1f;
            Run(0.2f);
            Assert.AreEqual(ShiftResult.ReverseWhileMoving, car.TryShift(Drivetrain.Reverse));
            Assert.AreEqual(1, car.Gear);

            // In gear, clutch released, engine off: the starter must refuse.
            car.StopEngine();
            car.ClutchPedal = 0f;
            Assert.IsFalse(car.TryStartEngine(), "start in gear without clutch should be refused");
            car.ClutchPedal = 1f;
            Assert.IsTrue(car.TryStartEngine(), "start in gear with clutch pressed should work");
        }

        // 7 --------------------------------------------------------------------
        [Test]
        public void T7_HillStart12Point5Percent_RollsBackLessThan30cm()
        {
            car.Grade = 0.125f;
            car.Handbrake = 1f;
            StartAndIdle();
            ClutchDownAndSelect(1);

            // Find the bite with gas while the handbrake holds the car.
            car.Throttle = 0.7f; // learners hold ~2000 rpm on a hill; 40% gas bogs and stalls
            Run(1.5f, t => car.ClutchPedal = Math.Max(car.Settings.BitePoint, 1f - t / 1.0f));
            Assert.AreEqual(0f, car.Distance, 1e-4f, "handbrake should hold the car");

            // Release the handbrake, hold at the bite, then let the clutch out slowly.
            car.Handbrake = 0f;
            float minDistance = 0f;
            Run(4f, t =>
            {
                car.ClutchPedal = t < 1f ? car.Settings.BitePoint
                                         : Math.Max(0f, car.Settings.BitePoint - (t - 1f) / 2f);
                if (car.Distance < minDistance) minDistance = car.Distance;
            });

            Assert.IsTrue(car.EngineOn, "engine stalled on the hill start");
            Assert.Greater(minDistance, -0.3f, $"rolled back {-minDistance:F2} m");
            Assert.Greater(car.Speed, 0f, "car should be moving up the hill");
        }

        // 8 --------------------------------------------------------------------
        [Test]
        public void T8_Shift1To2To3WithClutch_SpeedRises_RpmUnder6500()
        {
            float maxRpm = 0f;
            Action<float> track = _ => maxRpm = Math.Max(maxRpm, car.Rpm);

            StartAndIdle();
            ClutchDownAndSelect(1);
            car.Throttle = 0.5f;
            Run(3f, t => { car.ClutchPedal = ReleaseCurve(t, 1.5f); track(t); });
            float speedIn1 = car.SpeedKmh;

            float speedIn2 = ShiftUpAndDrive(2, track);
            float speedIn3 = ShiftUpAndDrive(3, track);

            Assert.IsTrue(car.EngineOn, "engine stalled during the up-shifts");
            Assert.AreEqual(0, grindCount);
            Assert.Greater(speedIn2, speedIn1, "speed should rise in 2nd");
            Assert.Greater(speedIn3, speedIn2, "speed should rise in 3rd");
            Assert.Less(maxRpm, 6500f, $"max rpm was {maxRpm:F0}");
        }

        float ShiftUpAndDrive(int gear, Action<float> track)
        {
            car.Throttle = 0f;
            car.ClutchPedal = 1f;
            Run(0.3f, track);
            Assert.AreEqual(ShiftResult.Ok, car.TryShift(gear));
            car.Throttle = 0.5f;
            Run(4f, t => { car.ClutchPedal = ReleaseCurve(t, 0.8f); track(t); });
            return car.SpeedKmh;
        }
    }
}
