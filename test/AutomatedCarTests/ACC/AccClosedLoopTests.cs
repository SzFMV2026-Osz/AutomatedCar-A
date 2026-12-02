namespace AutomatedCarTests.ACC
{
    using System;
    using AutomatedCar.ACC;
    using AutomatedCar.SystemComponents;
    using Xunit;
    using static AutomatedCarTests.ACC.AccTestHelper;

    // the whole ACC chain on a straight road, the car does exactly the acceleration the ACC asks for
    public class AccClosedLoopTests
    {
        private const double Kmh = 1 / 3.6;

        private static double Steady(double kmh, double current, double accel = 2.5)
        {
            double target = kmh * Kmh;
            return current < target ? Math.Min(target, current + (accel * Dt)) : Math.Max(target, current - (accel * Dt));
        }

        [Fact]
        public void SlowerCarAhead_TakesOverItsSpeedAtTheTimeGap()
        {
            var result = Simulate(70, 40, 50, (t, vl) => Steady(50, vl), 60);

            Assert.InRange(result.EgoKmh, 49.5, 50.5);
            Assert.InRange(result.Gap, result.DesiredGap - 0.5, result.DesiredGap + 0.5);
            Assert.InRange(result.DesiredGap, 18.4, 19.4); // 5 m + 1.0 s * 13.9 m/s
            Assert.True(result.MinGap > 15);
        }

        [Fact]
        public void CarAheadStopsHard_NoCollision()
        {
            var result = Simulate(70, 40, 50, (t, vl) => t < 60 ? 50 * Kmh : Math.Max(0, vl - (9 * Dt)), 75);

            Assert.True(result.MinGap > 1, $"min gap {result.MinGap:F2} m");
            Assert.Equal(0, result.EgoKmh, 3);
        }

        private static SimResult Simulate(double egoKmh, double gapM, double leadKmh, Func<double, double, double> leadProfile, double seconds)
        {
            var inputs = new FakeAccInputSource();
            var commands = new FakeAccCommandSource();
            var acc = new AccComponent(new VirtualFunctionBus(), inputs, commands, _ => { });
            var leadSource = new object();

            double v = egoKmh * Kmh;
            double gap = gapM;
            double vl = leadKmh * Kmh;
            double minGap = double.MaxValue;
            double maxEgo = 0;


            commands.Press(new AccCommands(true, false, false, false));

            int ticks = (int)Math.Round(seconds / Dt);
            for (int tick = 0; tick < ticks; tick++)
            {
                double t = tick * Dt;
                inputs.Current = Inputs(v, CarAhead(gap, speedMps: vl, source: leadSource));
                acc.Step(Dt);

                v = Math.Max(0, v + (acc.Packet.AccelerationRequestMps2 * Dt));
                gap += (vl - v) * Dt;
                vl = leadProfile(t, vl);

                minGap = Math.Min(minGap, gap);
                maxEgo = Math.Max(maxEgo, v / Kmh);
            }

            return new SimResult(v / Kmh, gap, acc.Packet.DesiredGapM, minGap, maxEgo);
        }

        private sealed record SimResult(double EgoKmh, double Gap, double DesiredGap, double MinGap, double MaxEgoKmh);
    }
}
