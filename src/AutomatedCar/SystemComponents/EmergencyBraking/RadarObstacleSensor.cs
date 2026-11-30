namespace AutomatedCar.SystemComponents.EmergencyBraking
{
    using AutomatedCar.Models;
    using AutomatedCar.NPC;
    using AutomatedCar.SystemComponents.EmergencyBraking.Interfaces;
    using AutomatedCar.SystemComponents.Movement;
    using AutomatedCar.SystemComponents.Movement.Interfaces;
    using System;

    // Az EmergencyBrake és a CollisionWarningMonitor által használt obstacle szenzor műkődését biztosítja
    public class RadarObstacleSensor : IObstacleSensor
    {
        private readonly AutomatedCar car;
        private readonly Radar radar;

        private readonly IMovementController movementController;

        public RadarObstacleSensor(AutomatedCar car, Radar radar, IMovementController movementController)
        {
            this.car = car;
            this.radar = radar;
            this.movementController = movementController;
        }

        public Obstacle GetNearestObstacle()
        {
            WorldObject target = this.radar.RadarPacket.NearestInLane;
            if (target is null)
            {
                return null;
            }

            double heading = PhysicsConstants.ToRadians(this.car.Rotation);
            double dx = target.X - this.radar.triangle.MainPoint.X;
            double dy = target.Y - this.radar.triangle.MainPoint.Y;
            double distanceInPixels = (dx * Math.Sin(heading)) - (dy * Math.Cos(heading));

            if (distanceInPixels <= 0)
            {
                return null;
            }

            double distanceInMeters = distanceInPixels / PhysicsConstants.PixelsPerMeter;
            double speedOfTarget = this.GetTargetSpeedAlongHeading(target, heading);
            double closingSpeed = this.movementController.Speed - speedOfTarget;
            return new Obstacle(distanceInMeters, closingSpeed);
        }

        private double GetTargetSpeedAlongHeading(WorldObject target, double carHeading)
        {
            double speed;
            double targetHeading;
            if (target is IReadOnlyNpc npc)
            {
                speed = npc.SpeedMps;
                targetHeading = npc.HeadingDeg;
            }
            else if (target is Car car)
            {
                speed = car.Speed / PhysicsConstants.PixelsPerMeter;
                targetHeading = car.Rotation;
            }
            else
            {
                return 0;
            }

            double headingDiff = PhysicsConstants.ToRadians(targetHeading) - carHeading;
            return speed * Math.Cos(headingDiff);
        }
    }
}
