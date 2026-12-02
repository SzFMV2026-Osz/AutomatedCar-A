namespace AutomatedCar.SystemComponents.EmergencyBraking.Interfaces
{
    /// <summary>Tells the emergency brake what is in front of the car (e.g. based on the radar).</summary>
    public interface IObstacleSensor
    {
        /// <summary>Gets the nearest object the car would collide with on its current path.
        /// Objects not on the collision path (e.g. an oncoming car in the other lane) are left out.</summary>
        /// <returns>The obstacle, or null if there is none.</returns>
        Obstacle GetNearestObstacle();
    }
}
