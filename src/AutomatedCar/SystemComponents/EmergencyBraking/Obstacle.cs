namespace AutomatedCar.SystemComponents.EmergencyBraking
{
    /// <summary>The nearest object on the car's collision path, as seen by a sensor.</summary>
    public class Obstacle
    {
        public Obstacle(double distance, double closingSpeed)
        {
            this.Distance = distance;
            this.ClosingSpeed = closingSpeed;
        }

        /// <summary>Gets the distance between the front of the car and the obstacle in m.</summary>
        public double Distance { get; }

        /// <summary>Gets how fast the distance shrinks in m/s: the car's speed minus the obstacle's speed along the car's heading.
        /// Equals the car's speed for a static obstacle, 0 or negative when the obstacle does not get closer.</summary>
        public double ClosingSpeed { get; }
    }
}
