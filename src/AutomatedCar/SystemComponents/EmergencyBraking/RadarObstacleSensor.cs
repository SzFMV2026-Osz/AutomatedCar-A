namespace AutomatedCar.SystemComponents.EmergencyBraking
{
    using System.Linq;
    using AutomatedCar.Models;
    using AutomatedCar.SystemComponents.EmergencyBraking.Interfaces;
    using AutomatedCar.SystemComponents.Movement.Interfaces;

    /// <summary>Provides collision-course obstacles to the team's existing brake and warning modules.</summary>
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
            // Prioritise the first predicted collision, not the closest object's centre.
            // In particular, oncoming cars in the opposite lane have no collision time.
            CollisionThreat nearest = this.radar.CollisionThreats
                .Where(t => this.movementController.Speed > t.ObstacleForwardSpeedMps ||
                    (this.movementController.Speed >= 0 && this.movementController.Speed < 0.01 &&
                     t.ObstacleForwardSpeedMps <= 0 && t.ForwardGapMeters <= EmergencyBrake.StopMargin + 1))
                .OrderBy(t => t.TimeToCollisionSeconds)
                .ThenBy(t => t.ForwardGapMeters)
                .FirstOrDefault();

            if (nearest == null)
            {
                return null;
            }

            double closingSpeed = this.movementController.Speed - nearest.ObstacleForwardSpeedMps;
            return new Obstacle(nearest.ForwardGapMeters, closingSpeed);
        }
    }
}
