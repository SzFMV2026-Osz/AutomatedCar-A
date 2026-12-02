namespace AutomatedCar.SystemComponents.EmergencyBraking
{
    using AutomatedCar.Models;

    /// <summary>A predicted intersection between the controlled car and an obstacle.</summary>
    public sealed class CollisionThreat
    {
        public CollisionThreat(WorldObject worldObject, double timeToCollisionSeconds, double forwardGapMeters, double obstacleForwardSpeedMps)
        {
            this.WorldObject = worldObject;
            this.TimeToCollisionSeconds = timeToCollisionSeconds;
            this.ForwardGapMeters = forwardGapMeters;
            this.ObstacleForwardSpeedMps = obstacleForwardSpeedMps;
        }

        public WorldObject WorldObject { get; }

        public double TimeToCollisionSeconds { get; }

        /// <summary>Clearance between the front bumper and the obstacle's nearest edge.</summary>
        public double ForwardGapMeters { get; }

        /// <summary>Obstacle's velocity projected onto the controlled car's forward direction.</summary>
        public double ObstacleForwardSpeedMps { get; }
    }
}
