namespace AutomatedCarTests.ACC
{
    using System;
    using System.Collections.Generic;
    using AutomatedCar.ACC;
    using AutomatedCar.Models;
    using AutomatedCar.SystemComponents.Movement;
    using Xunit;

    // the ACC drives a real car: pedals -> InputResolver -> motor, gearbox, brakes of the Hajtaslanc team
    public class AccPowertrainLoopTests
    {
        private const double Dt = 1.0 / 60;
        private const double Kmh = 3.6;
        private const int StartY = 100000;

        [Fact]
        public void FromStandstill_ReachesTheSetSpeed()
        {
            var sim = new Sim(leadGapM: null, leadKmh: 0);
            sim.SwitchOn();
            sim.PressPlus(2);

            sim.Run(40);

            Assert.Equal(50, sim.Acc.Packet.SetSpeedKmh);
            Assert.InRange(sim.EgoKmh, 48.5, 51.5);
            Assert.True(sim.MaxEgoKmh < 53);
        }

        [Fact]
        public void SlowerCarAhead_FollowsAtItsSpeed()
        {
            var sim = new Sim(leadGapM: 60, leadKmh: 30);
            sim.SwitchOn();
            sim.PressPlus(2);

            sim.Run(60);

            double desired = 5 + (1.0 * 30 / Kmh);
            Assert.InRange(sim.EgoKmh, 28.5, 31.5);
            Assert.InRange(sim.GapM, desired - 1.5, desired + 1.5);
            Assert.True(sim.MinGapM > 5);
        }

        [Fact]
        public void CarAheadStops_StopsBehindItAndHolds()
        {
            var sim = new Sim(leadGapM: 60, leadKmh: 30, leadStopsAfter: 40);
            sim.SwitchOn();
            sim.PressPlus(2);

            sim.Run(60);

            Assert.True(sim.MinGapM > 2, $"min gap {sim.MinGapM:F2} m");
            Assert.Equal(0, sim.EgoKmh, 1);
            Assert.True(sim.Acc.Packet.BrakeRequest > 0);
        }

        private sealed class Sim
        {
            private readonly AutomatedCar car = new AutomatedCar(1000, StartY, "car_1_white.png");
            private readonly Car lead;
            private readonly FakeAccCommandSource commands = new FakeAccCommandSource();
            private readonly List<WorldObject> world = new List<WorldObject>();
            private readonly double? leadStopsAfter;
            private double leadY;
            private double leadSpeedMps;
            private double time;

            public Sim(double? leadGapM, double leadKmh, double? leadStopsAfter = null)
            {
                this.car.RotationPoint = new System.Drawing.Point(54, 120);
                this.world.Add(this.car);
                this.leadStopsAfter = leadStopsAfter;

                if (leadGapM is double gap)
                {
                    // the lead has no polygon, its position is its rear bumper
                    this.leadY = StartY - 120 - (gap * 50);
                    this.leadSpeedMps = leadKmh / Kmh;
                    this.lead = new Car(1000, (int)this.leadY, "car_3_black.png") { Collideable = true, WorldObjectType = WorldObjectType.Car };
                    this.world.Add(this.lead);
                }

                var inputs = new WorldAccInputSource(this.car, () => this.world, () => false, () => null);
                this.Acc = new AccComponent(this.car.VirtualFunctionBus, inputs, this.commands, input => this.car.MovementController.SetAssistInput(InputSource.ACC, input));

                this.car.MovementController.SetHmiInput(new DriverInput { Gear = GearPosition.D });
                this.Tick(10);
            }

            public AccComponent Acc { get; }

            public double EgoKmh => this.car.MovementController.Speed * Kmh;

            public double MaxEgoKmh { get; private set; }

            public double GapM => (this.car.Y - 120 - this.leadY) / 50.0;

            public double MinGapM { get; private set; } = double.MaxValue;

            public void SwitchOn()
            {
                this.commands.Press(new AccCommands(true, false, false, false));
                this.Tick(1);
            }

            public void PressPlus(int times)
            {
                for (int i = 0; i < times; i++)
                {
                    this.commands.Press(new AccCommands(false, true, false, false));
                    this.Tick(1);
                }
            }

            public void Run(double seconds) => this.Tick((int)Math.Round(seconds / Dt));

            private void Tick(int ticks)
            {
                for (int i = 0; i < ticks; i++)
                {
                    // same order as in the game: the MovementController is registered before the ACC
                    this.car.MovementController.Process(Dt);
                    this.Acc.Step(Dt);
                    this.MoveLead();

                    this.time += Dt;
                    this.MaxEgoKmh = Math.Max(this.MaxEgoKmh, this.EgoKmh);
                    if (this.lead != null)
                    {
                        this.MinGapM = Math.Min(this.MinGapM, this.GapM);
                    }
                }
            }

            private void MoveLead()
            {
                if (this.lead == null)
                {
                    return;
                }

                if (this.leadStopsAfter is double stop && this.time >= stop)
                {
                    this.leadSpeedMps = Math.Max(0, this.leadSpeedMps - (6 * Dt));
                }

                this.leadY -= this.leadSpeedMps * 50 * Dt;
                this.lead.Y = (int)Math.Round(this.leadY);
                this.lead.Speed = (int)Math.Round(this.leadSpeedMps * 50);
            }
        }
    }
}
