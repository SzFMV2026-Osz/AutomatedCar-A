using AutomatedCar.SystemComponents.EmergencyBraking;
using AutomatedCar.SystemComponents.EmergencyBraking.Interfaces;
using AutomatedCar.SystemComponents.Movement;
using AutomatedCar.SystemComponents.Movement.Interfaces;
using Xunit;

namespace AutomatedCarTests.SystemComponents.EmergencyBraking
{
    public class EmergencyBrakeTests
    {
        private const double Dt = 1.0 / 60;
        private const double Kmh = 1 / 3.6;

        [Fact]
        public void StopsAtTheLastMomentBeforeAStaticObstacle()
        {
            var sim = new Simulation(50 * Kmh, obstacleDistance: 40);

            sim.RunUntilStopped();

            Assert.True(sim.AebBraked);
            Assert.Equal(0, sim.Controller.Speed);
            Assert.InRange(sim.Sensor.Distance, 0.1, 3);
        }

        [Fact]
        public void NeverDeceleratesMoreThanTheMaximum()
        {
            var sim = new Simulation(70 * Kmh, obstacleDistance: 60);

            sim.RunUntilStopped();

            Assert.True(sim.AebBraked);
            Assert.True(sim.MaxDecelerationSeen <= EmergencyBrake.MaxDeceleration + 1e-9, $"max: {sim.MaxDecelerationSeen}");
            Assert.True(sim.MaxDecelerationSeen > 8, $"max: {sim.MaxDecelerationSeen}");
        }

        [Fact]
        public void DoesNotBrakeWhileTheObstacleIsFarAway()
        {
            var sim = new Simulation(50 * Kmh, obstacleDistance: 100);

            sim.Step();

            Assert.False(sim.Aeb.IsBraking);
            Assert.Equal(0, sim.Packet.Brake);
        }

        [Fact]
        public void RequiredDecelerationGrowsWithTheSpeed()
        {
            double slow = EmergencyBrake.GetRequiredDeceleration(new Obstacle(20, 30 * Kmh));
            double fast = EmergencyBrake.GetRequiredDeceleration(new Obstacle(20, 50 * Kmh));

            Assert.True(fast > slow);
        }

        [Fact]
        public void DoesNotInterveneWhenTheDriverBrakesInTime()
        {
            var sim = new Simulation(50 * Kmh, obstacleDistance: 40);

            sim.RunUntil(() => sim.Sensor.Distance <= 14);

            // the driver holds the brake pedal down
            while (sim.Controller.Speed > 0)
            {
                sim.Controller.SetHmiInput(new DriverInput { Gear = GearPosition.D, Brake = 100 });
                sim.Step();
            }

            Assert.False(sim.AebBraked);
            Assert.True(sim.Sensor.Distance > 0);
        }

        [Fact]
        public void DoesNotBrakeAbove70Kmh()
        {
            var sim = new Simulation(90 * Kmh, obstacleDistance: 60);

            sim.RunUntil(() => sim.Sensor.Distance <= 0);

            Assert.False(sim.AebBraked);
        }

        [Fact]
        public void ReleasesTheBrakeWhenTheObstacleIsGone()
        {
            var sim = new Simulation(50 * Kmh, obstacleDistance: 40);
            sim.RunUntil(() => sim.Aeb.IsBraking);

            sim.Sensor.Present = false;
            sim.Step();
            sim.Step();

            Assert.False(sim.Aeb.IsBraking);
            Assert.Equal(0, sim.Packet.Brake);
        }

        private class Simulation
        {
            private const int MaxTicks = 60 * 120;

            public Simulation(double speed, double obstacleDistance)
            {
                this.Car = new AutomatedCar.Models.AutomatedCar(1000, 100000, "car_1_white.png");
                this.Controller = this.Car.MovementController;
                this.Sensor = new StaticObstacleSensor(this.Car, this.Controller);
                this.Aeb = new EmergencyBrake(this.Car.VirtualFunctionBus, this.Controller, this.Sensor);

                this.AccelerateTo(speed);
                this.Sensor.PlaceAhead(obstacleDistance);
            }

            public AutomatedCar.Models.AutomatedCar Car { get; }

            public IMovementController Controller { get; }

            public StaticObstacleSensor Sensor { get; }

            public EmergencyBrake Aeb { get; }

            public bool AebBraked { get; private set; }

            public double MaxDecelerationSeen { get; private set; }

            public AutomatedCar.SystemComponents.Packets.IReadOnlyPowertrainPacket Packet => this.Car.VirtualFunctionBus.PowertrainPacket;

            public void Step()
            {
                double before = this.Controller.Speed;
                this.Controller.Process(Dt);
                this.Aeb.Process();

                this.AebBraked |= this.Aeb.IsBraking;
                double deceleration = (before - this.Controller.Speed) / Dt;
                if (deceleration > this.MaxDecelerationSeen)
                {
                    this.MaxDecelerationSeen = deceleration;
                }
            }

            public void RunUntilStopped()
            {
                this.RunUntil(() => this.Controller.Speed == 0);
            }

            public void RunUntil(System.Func<bool> condition)
            {
                for (int i = 0; i < MaxTicks && !condition(); i++)
                {
                    this.Step();
                }
            }

            private void AccelerateTo(double speed)
            {
                for (int i = 0; i < MaxTicks && this.Controller.Speed < speed; i++)
                {
                    this.Controller.SetHmiInput(new DriverInput { Gear = GearPosition.D, Throttle = 100 });
                    this.Controller.Process(Dt);
                }

                this.Controller.SetHmiInput(new DriverInput { Gear = GearPosition.D });
            }
        }

        private class StaticObstacleSensor : IObstacleSensor
        {
            private readonly AutomatedCar.Models.AutomatedCar car;
            private readonly IMovementController controller;
            private int obstacleY;

            public StaticObstacleSensor(AutomatedCar.Models.AutomatedCar car, IMovementController controller)
            {
                this.car = car;
                this.controller = controller;
            }

            public bool Present { get; set; } = true;

            // the car drives up (towards smaller Y), the obstacle is straight ahead
            public double Distance => (this.car.Y - this.obstacleY) / PhysicsConstants.PixelsPerMeter;

            public void PlaceAhead(double distance)
            {
                this.obstacleY = this.car.Y - (int)(distance * PhysicsConstants.PixelsPerMeter);
            }

            public Obstacle GetNearestObstacle()
            {
                return this.Present ? new Obstacle(this.Distance, this.controller.Speed) : null;
            }
        }
    }
}
