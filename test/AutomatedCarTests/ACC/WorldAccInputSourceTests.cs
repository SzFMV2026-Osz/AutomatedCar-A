namespace AutomatedCarTests.ACC
{
    using System.Collections.Generic;
    using AutomatedCar.ACC;
    using AutomatedCar.Models;
    using AutomatedCar.NPC;
    using AutomatedCar.SystemComponents.Movement;
    using AutomatedCar.SystemComponents.Movement.Interfaces;
    using Xunit;

    public class WorldAccInputSourceTests
    {
        private const double Dt = 1.0 / 60;

        private static AutomatedCar Ego()
        {
            return new AutomatedCar(1000, 5000, "car_1_white.png")
            {
                RotationPoint = new System.Drawing.Point(54, 120),
                Rotation = 0,
            };
        }

        private static void Hold(AutomatedCar car, GearPosition gear, int throttle, int brake, int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                car.MovementController.SetHmiInput(new DriverInput { Gear = gear, Throttle = throttle, Brake = brake });
                car.MovementController.Process(Dt);
            }
        }

        private static WorldAccInputSource Create(AutomatedCar car, List<WorldObject> objects, bool aeb = false, double? limit = null) =>
            new WorldAccInputSource(car, () => objects, () => aeb, () => limit);

        [Fact]
        public void ReadsPose()
        {
            var car = Ego();

            var input = Create(car, new List<WorldObject> { car }).Read();

            Assert.Equal(1000.0, input.Ego.X, 9);
            Assert.Equal(5000.0, input.Ego.Y, 9);
            Assert.Equal(120.0, input.Ego.FrontOffsetPx, 9);
            Assert.Empty(input.Objects);
        }

        [Fact]
        public void ReadsSpeedFromThePowertrain()
        {
            var car = Ego();
            Hold(car, GearPosition.D, 50, 0, 60);

            var input = Create(car, new List<WorldObject>()).Read();

            Assert.True(input.EgoSpeedMps > 0);
            Assert.Equal(car.MovementController.Speed, input.EgoSpeedMps, 9);
        }

        [Fact]
        public void InPark_NotInDrive_NoDriveForce()
        {
            var input = Create(Ego(), new List<WorldObject>()).Read();

            Assert.False(input.InDrive);
            Assert.Equal(0, input.Vehicle.MaxDriveForceN, 9);
        }

        [Fact]
        public void InDrive_FirstGearDriveForce()
        {
            var car = Ego();
            Hold(car, GearPosition.D, 0, 0, 5);

            var input = Create(car, new List<WorldObject>()).Read();

            Assert.True(input.InDrive);
            Assert.Equal(1, car.MovementController.InternalGear);
            Assert.Equal(ElectricMotor.MaxTorque * 3.6 * 4.1 / PhysicsConstants.WheelRadius, input.Vehicle.MaxDriveForceN, 6);
        }

        [Fact]
        public void DriverPedals_FromThePowertrainPacket()
        {
            var car = Ego();
            var source = Create(car, new List<WorldObject>());

            Hold(car, GearPosition.P, 0, 0, 1);
            var none = source.Read();
            Hold(car, GearPosition.P, 50, 40, 1);
            var both = source.Read();

            Assert.False(none.DriverBrake || none.DriverThrottle);
            Assert.True(both.DriverBrake && both.DriverThrottle);
        }

        [Fact]
        public void PassesAebAndSpeedLimit()
        {
            var input = Create(Ego(), new List<WorldObject>(), aeb: true, limit: 50).Read();

            Assert.True(input.AebActive);
            Assert.Equal(50.0, input.SpeedLimitKmh.Value, 9);
        }

        [Fact]
        public void Objects_CollideableAndInRangeOnly()
        {
            var car = Ego();
            var near = new Car(1000, 4000, "car_3_black.png") { Collideable = true, WorldObjectType = WorldObjectType.Car, Speed = 250 };
            var road = new WorldObject(1000, 4500, "road_2lane_straight.png", 1, false, WorldObjectType.Road);
            var far = new WorldObject(1000, -6000, "tree.png", 1, true, WorldObjectType.Tree);

            var input = Create(car, new List<WorldObject> { car, near, road, far }).Read();

            var tracked = Assert.Single(input.Objects);
            Assert.Same(near, tracked.Source);
            Assert.Equal(5.0, tracked.SpeedMps.Value, 9);
            Assert.Equal(new Vec2(1000, 4000), tracked.Position);
        }

        [Fact]
        public void NpcCar_ExactSpeedIsUsed()
        {
            var npc = new FakeNpcCar(1000, 4000) { SpeedMps = 7.25, Speed = 362 };

            var tracked = WorldAccInputSource.ToTracked(npc);

            Assert.Equal(7.25, tracked.SpeedMps.Value, 9);
        }

        // if the Hajtaslanc team changes their numbers, these fail and our copies must be updated
        [Fact]
        public void VehicleModel_MatchesTheHajtaslancDefaults()
        {
            var dynamics = new VehicleDynamics();
            var model = VehicleModel.Default;

            Assert.Equal(dynamics.Mass, model.MassKg, 9);
            Assert.Equal(dynamics.RollingResistance, model.RollingResistanceN, 9);
            Assert.Equal(dynamics.AirDrag, model.AirDrag, 9);
            Assert.Equal(dynamics.BrakeForceMax, model.BrakeForceMaxN, 9);
        }

        [Fact]
        public void GearRatios_MatchTheHajtaslancTransmission()
        {
            var transmission = new Transmission();
            for (int i = 0; i < 3; i++)
            {
                transmission.SelectNextPosition();
            }

            // standing: 1st gear, then high rpm: next gear
            transmission.UpdateGear(0, 0);
            for (int gear = 1; gear <= transmission.GearCount; gear++)
            {
                double expected = ElectricMotor.MaxTorque * transmission.GetRatio() / PhysicsConstants.WheelRadius;
                Assert.Equal(expected, WorldAccInputSource.ReadVehicle(new FakeMovement(gear)).MaxDriveForceN, 6);
                transmission.UpdateGear(10000, 10);
            }
        }

        private sealed class FakeMovement : IMovementController
        {
            public FakeMovement(int gear)
            {
                this.InternalGear = gear;
            }

            public double Speed => 0;

            public GearPosition Gear => GearPosition.D;

            public int InternalGear { get; }

            public void Process(double dt)
            {
            }

            public void SetHmiInput(DriverInput input)
            {
            }

            public void SetAssistInput(InputSource source, DriverInput input)
            {
            }

            public int GetBrakePedalFor(double deceleration) => 0;

            public void ShiftUp()
            {
            }

            public void ShiftDown()
            {
            }
        }

        private sealed class FakeNpcCar : Car, IReadOnlyNpc
        {
            public FakeNpcCar(int x, int y)
                : base(x, y, "car_2_blue.png")
            {
                this.Collideable = true;
                this.WorldObjectType = WorldObjectType.Car;
            }

            public string Id => "fake";

            public NpcKind Kind => NpcKind.Car;

            public NpcState State => default;

            public double SpeedMps { get; set; }

            public double HeadingDeg => this.Rotation;
        }
    }
}
