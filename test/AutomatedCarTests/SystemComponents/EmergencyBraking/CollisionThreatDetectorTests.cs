namespace AutomatedCarTests.SystemComponents.EmergencyBraking
{
    using System;
    using System.Collections.Generic;
    using AutomatedCar.Models;
    using AutomatedCar.NPC;
    using AutomatedCar.NPC.Routing;
    using AutomatedCar.SystemComponents.EmergencyBraking;
    using AutomatedCar.SystemComponents.Movement;
    using Avalonia;
    using Avalonia.Media;
    using Xunit;
    using EgoCar = global::AutomatedCar.Models.AutomatedCar;

    public class CollisionThreatDetectorTests
    {
        [Fact]
        public void ATreeOnOurPathIsDetected()
        {
            var car = CreateEgo();
            WorldObject tree = CreateObject(1000, 600, WorldObjectType.Tree);

            CollisionThreat threat = CollisionThreatDetector.Assess(car, tree, 12);

            Assert.NotNull(threat);
            Assert.Same(tree, threat.WorldObject);
            Assert.InRange(threat.TimeToCollisionSeconds, 0, 2);
        }

        [Fact]
        public void AStationaryPedestrianOnOurPathIsDetected()
        {
            var car = CreateEgo();
            var pedestrian = CreateObject(1000, 600, WorldObjectType.Pedestrian);

            Assert.NotNull(CollisionThreatDetector.Assess(car, pedestrian, 12));
        }

        [Fact]
        public void ATreetoTheSideIsIgnored()
        {
            var car = CreateEgo();
            var tree = CreateObject(1250, 600, WorldObjectType.Tree);

            Assert.Null(CollisionThreatDetector.Assess(car, tree, 12));
        }

        [Fact]
        public void OncomingCarInTheOtherLaneIsNotConsideredACollision()
        {
            var car = CreateEgo();
            Car oncoming = CreateMovingCar(1180, 500, heading: 180, speedMps: 10);

            Assert.Null(CollisionThreatDetector.Assess(car, oncoming, 12));
        }

        [Fact]
        public void OncomingCarOnOurCollisionCourseIsConsideredAThreat()
        {
            var car = CreateEgo();
            Car oncoming = CreateMovingCar(1000, 500, heading: 180, speedMps: 10);

            Assert.NotNull(CollisionThreatDetector.Assess(car, oncoming, 12));
        }

        [Fact]
        public void ACarThatWeHavePassedIsIgnored()
        {
            var car = CreateEgo();
            Car passedCar = CreateMovingCar(1000, 1500, heading: 0, speedMps: 5);

            Assert.Null(CollisionThreatDetector.Assess(car, passedCar, 12));
        }

        [Fact]
        public void PedestrianCrossingAtTheSameTimeAsOurArrivalIsDetected()
        {
            var car = CreateEgo();
            var pedestrian = CreateCrossingPedestrian(900, 200, 2);

            Assert.NotNull(CollisionThreatDetector.Assess(car, pedestrian, 12));
        }

        [Fact]
        public void PedestrianWhoWillBeAcrossBeforeOurArrivalIsIgnored()
        {
            var car = CreateEgo();
            var pedestrian = CreateCrossingPedestrian(900, 200, 8);

            Assert.Null(CollisionThreatDetector.Assess(car, pedestrian, 12));
        }

        [Fact]
        public void RadarAndExistingEmergencyBrakeIgnoreTheOtherLaneButSeeATree()
        {
            var car = CreateEgo();
            var world = World.Instance;
            var tree = CreateObject(100000, 99600, WorldObjectType.Tree);
            var oncoming = CreateMovingCar(100180, 99500, heading: 180, speedMps: 10);
            DriveToSpeed(car, 12);
            car.X = 100000;
            car.Y = 100000;

            world.WorldObjects.Add(car);
            world.WorldObjects.Add(oncoming);
            try
            {
                car.radar.Process();
                Assert.Contains(oncoming, car.radar.RadarPacket.RelevantObjects);
                Assert.DoesNotContain(oncoming, car.radar.RadarPacket.AebRelevantObjects);
                Assert.Null(car.ObstacleSensor.GetNearestObstacle());

                world.WorldObjects.Add(tree);
                car.radar.Process();
                Assert.Contains(tree, car.radar.RadarPacket.AebRelevantObjects);
                Assert.DoesNotContain(oncoming, car.radar.RadarPacket.AebRelevantObjects);
                Assert.NotNull(car.ObstacleSensor.GetNearestObstacle());
                car.EmergencyBrake.Process();
                Assert.True(car.EmergencyBrake.IsBraking);
            }
            finally
            {
                world.WorldObjects.Remove(tree);
                world.WorldObjects.Remove(oncoming);
                world.WorldObjects.Remove(car);
            }
        }

        [Theory]
        [InlineData(WorldObjectType.Tree)]
        [InlineData(WorldObjectType.Pedestrian)]
        public void EmergencyBrakingStopsBeforeAStaticObstacle(WorldObjectType kind)
        {
            var car = CreateEgo();
            DriveToSpeed(car, 12);
            car.X = 100000;
            car.Y = 100000;
            var obstacle = CreateObject(100000, 98500, kind);
            var world = World.Instance;
            world.WorldObjects.Add(car);
            world.WorldObjects.Add(obstacle);
            bool brakingOccurred = false;
            try
            {
                car.MovementController.SetHmiInput(new DriverInput { Gear = GearPosition.D });
                for (int tick = 0; tick < 420; tick++)
                {
                    car.MovementController.Process(1.0 / 60);
                    car.radar.Process();
                    car.EmergencyBrake.Process();
                    brakingOccurred |= car.EmergencyBrake.IsBraking;
                    Assert.True(car.Y > obstacle.Y + 140, "The car must not touch the obstacle");
                }

                Assert.True(brakingOccurred, "Emergency braking should activate");
                Assert.Equal(0, car.MovementController.Speed, 3);

                // A stopped car must not creep into the obstacle if the driver holds the gas.
                for (int tick = 0; tick < 60; tick++)
                {
                    car.MovementController.SetHmiInput(new DriverInput { Gear = GearPosition.D, Throttle = 100 });
                    car.MovementController.Process(1.0 / 60);
                    car.radar.Process();
                    car.EmergencyBrake.Process();
                    Assert.True(car.Y > obstacle.Y + 140, "AEB must prevent creeping into the obstacle");
                }

                Assert.Equal(0, car.MovementController.Speed, 3);
                Assert.True(car.EmergencyBrake.IsBraking);

                // After a full AEB stop, the driver must be able to reverse away.
                int stoppedY = car.Y;
                for (int tick = 0; tick < 60; tick++)
                {
                    car.MovementController.SetHmiInput(new DriverInput { Gear = GearPosition.R, Throttle = 100 });
                    car.MovementController.Process(1.0 / 60);
                    car.radar.Process();
                    car.EmergencyBrake.Process();
                }

                Assert.Equal(GearPosition.R, car.MovementController.Gear);
                Assert.False(car.EmergencyBrake.IsBraking);
                Assert.Equal(0, car.VirtualFunctionBus.PowertrainPacket.Brake);
                Assert.True(car.MovementController.Speed < 0, "The car must be able to reverse after an AEB stop");
                Assert.True(car.Y > stoppedY, "The car must move away from the obstacle");
            }
            finally
            {
                world.WorldObjects.Remove(obstacle);
                world.WorldObjects.Remove(car);
            }
        }

        private static EgoCar CreateEgo()
        {
            var ego = new EgoCar(1000, 1000, "car_1_white.png");
            AddRectangle(ego, 53, 120);
            return ego;
        }

        private static WorldObject CreateObject(int x, int y, WorldObjectType type)
        {
            var obj = new WorldObject(x, y, "test.png", collideable: true, worldObjectType: type);
            AddRectangle(obj, 20, 20);
            return obj;
        }

        private static Car CreateMovingCar(int x, int y, double heading, double speedMps)
        {
            var car = new Car(x, y, "car_1_red.png")
            {
                WorldObjectType = WorldObjectType.Car,
                Collideable = true,
                Rotation = heading,
                Speed = (int)Math.Round(speedMps * PhysicsConstants.PixelsPerMeter),
            };
            AddRectangle(car, 50, 115);
            return car;
        }

        private static NpcPedestrian CreateCrossingPedestrian(int x, int y, double speedMps)
        {
            var route = new NpcRoute(
                "crossing-pedestrian", NpcKind.Pedestrian, "man.png", false,
                new[]
                {
                    new Waypoint(x - 100, y, speedMps * 3.6),
                    new Waypoint(x + 1500, y, speedMps * 3.6),
                });
            var npc = new NpcPedestrian(
                route,
                Array.Empty<PolylineGeometry>(),
                new System.Drawing.Point(0, 0),
                new MotionLimits(DefaultAccelMps2: 10000));
            npc.Update(1.0 / 60);
            npc.X = x;
            npc.Y = y;
            AddRectangle(npc, 18, 18);
            return npc;
        }

        private static void DriveToSpeed(EgoCar car, double targetSpeed)
        {
            for (int tick = 0; tick < 1200 && car.MovementController.Speed < targetSpeed; tick++)
            {
                car.MovementController.SetHmiInput(new DriverInput { Gear = GearPosition.D, Throttle = 100 });
                car.MovementController.Process(1.0 / 60);
            }

            Assert.True(car.MovementController.Speed >= targetSpeed, "Could not reach test speed");
            car.MovementController.SetHmiInput(new DriverInput { Gear = GearPosition.D });
        }

        private static void AddRectangle(WorldObject obj, double halfWidth, double halfLength)
        {
            var corners = new List<Point>
            {
                new Point(-halfWidth, -halfLength),
                new Point(halfWidth, -halfLength),
                new Point(halfWidth, halfLength),
                new Point(-halfWidth, halfLength),
                new Point(-halfWidth, -halfLength),
            };
            var polygon = new PolylineGeometry(corners, false);
            obj.RawGeometries.Add(polygon);
            obj.Geometries.Add(polygon);
        }
    }
}
