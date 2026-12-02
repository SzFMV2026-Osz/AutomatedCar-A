namespace AutomatedCar.ACC
{
    using AutomatedCar.Models;
    using AutomatedCar.NPC;
    using AutomatedCar.SystemComponents.Movement;
    using AutomatedCar.SystemComponents.Movement.Interfaces;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;

    public sealed class WorldAccInputSource : IAccInputSource
    {
        private const double PxPerMeter = 50.0;
        private const double RadarRangeM = 200.0;

        // same as the private gear ratios in the Hajtaslanc Transmission, a test checks that they match
        private static readonly double[] GearRatios = { 3.6, 2.2, 1.5, 1.1, 0.85 };

        private readonly AutomatedCar car;
        private readonly Func<IEnumerable<WorldObject>> worldObjects;
        private readonly Func<bool> aebActive;
        private readonly Func<double?> speedLimitKmh;

        public WorldAccInputSource(AutomatedCar car)
            : this(car, () => World.Instance.WorldObjects, () => false, () => null)
        {
        }

        public WorldAccInputSource(
            AutomatedCar car,
            Func<IEnumerable<WorldObject>> worldObjects,
            Func<bool> aebActive,
            Func<double?> speedLimitKmh)
        {
            this.car = car ?? throw new ArgumentNullException(nameof(car));
            this.worldObjects = worldObjects ?? throw new ArgumentNullException(nameof(worldObjects));
            this.aebActive = aebActive ?? throw new ArgumentNullException(nameof(aebActive));
            this.speedLimitKmh = speedLimitKmh ?? throw new ArgumentNullException(nameof(speedLimitKmh));
        }

        public static bool IsSelected(AutomatedCar car)
        {
            var world = World.Instance;
            return world.controlledCars.Count > 0 && ReferenceEquals(world.ControlledCar, car);
        }

        public static TrackedObject ToTracked(WorldObject worldObject)
        {
            ArgumentNullException.ThrowIfNull(worldObject);

            var position = new Vec2(worldObject.X, worldObject.Y);
            var rotationPoint = new Vec2(worldObject.RotationPoint.X, worldObject.RotationPoint.Y);
            var polygon = new List<Vec2>();
            foreach (var geometry in worldObject.RawGeometries)
            {
                foreach (var point in geometry.Points)
                {
                    polygon.Add(AccGeometry.ToWorld(new Vec2(point.X, point.Y), rotationPoint, position, worldObject.Rotation));
                }
            }

            double? speed = worldObject switch
            {
                IReadOnlyNpc npc => npc.SpeedMps,
                Car moving => moving.Speed / PxPerMeter,
                _ => null,
            };

            return new TrackedObject(worldObject, worldObject.WorldObjectType, worldObject.Collideable, polygon, position, speed);
        }

        // mass, resistance and brake force: the Hajtaslanc defaults (VehicleModel.Default)
        public static VehicleModel ReadVehicle(IMovementController movement)
        {
            ArgumentNullException.ThrowIfNull(movement);

            double maxDriveForce = 0;
            int gear = movement.InternalGear;
            if (movement.Gear == GearPosition.D && gear >= 1 && gear <= GearRatios.Length)
            {
                maxDriveForce = ElectricMotor.MaxTorque * GearRatios[gear - 1] * Transmission.FinalDriveRatio / PhysicsConstants.WheelRadius;
            }

            return VehicleModel.Default with { MaxDriveForceN = maxDriveForce };
        }

        public AccInputs Read()
        {
            var movement = this.car.MovementController;
            var powertrain = this.car.VirtualFunctionBus.PowertrainPacket;
            var ego = new EgoPose(this.car.X, this.car.Y, this.car.Rotation, this.car.RotationPoint.Y);
            double rangePx = RadarRangeM * PxPerMeter;

            // "ideal radar": every collideable object within 200 m, until the Szenzor radar packet has distances
            var objects = (this.worldObjects() ?? Enumerable.Empty<WorldObject>())
                .Where(o => o != null && !ReferenceEquals(o, this.car) && o.Collideable)
                .Where(o => Distance(o, ego) <= rangePx)
                .Select(ToTracked)
                .ToList();

            return new AccInputs(
                ego,
                movement.Speed,
                movement.Gear == GearPosition.D,
                powertrain != null && powertrain.DriverBrake > 0,
                powertrain != null && powertrain.DriverThrottle > 0,
                this.aebActive(),
                this.speedLimitKmh(),
                objects,
                ReadVehicle(movement));
        }

        private static double Distance(WorldObject o, EgoPose ego)
        {
            double dx = o.X - ego.X;
            double dy = o.Y - ego.Y;
            return Math.Sqrt((dx * dx) + (dy * dy));
        }
    }
}
