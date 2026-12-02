namespace AutomatedCar.SystemComponents.EmergencyBraking
{
    using AutomatedCar.SystemComponents.EmergencyBraking.Interfaces;
    using AutomatedCar.SystemComponents.Movement.Interfaces;
    using AutomatedCar.SystemComponents.Packets;

    public class CollisionWarningMonitor : SystemComponent
    {
        // Dashboardon megjelenítés küszöbei
        private const double WarningDeceleration = 3.0;
        private const double ClearDeceleration = 2.0;
        private const double WarningTimeToCollision = 3.0;
        private const double ClearTimeToCollision = 4.0;

        private readonly IObstacleSensor obstacleSensor;
        private readonly IMovementController movementController;
        private readonly EmergencyBrake emergencyBrake;
        private bool isWarningActive;

        public CollisionWarningPacket WarningPacket { get; private set; }

        public CollisionWarningMonitor(VirtualFunctionBus virtualFunctionBus, IObstacleSensor obstacleSensor, IMovementController movementController, EmergencyBrake emergencyBrake) : base(virtualFunctionBus)
        {
            this.obstacleSensor = obstacleSensor;
            this.movementController = movementController;
            this.emergencyBrake = emergencyBrake;
            this.WarningPacket = new CollisionWarningPacket();
            this.virtualFunctionBus.CollisionWarningPacket = this.WarningPacket;
        }

        public override void Process()
        {
            var obstacle = this.obstacleSensor.GetNearestObstacle();
            bool aebActive = this.emergencyBrake.IsBraking;

            if (obstacle is null || obstacle.ClosingSpeed <= 0 || this.movementController.Speed <= 0)
            {
                this.isWarningActive = false;
                this.Publish(false, aebActive, 0.0, 0.0);
                return;
            }

            double requiredDeceleration = EmergencyBrake.GetRequiredDeceleration(obstacle);
            double timeToCollision = obstacle.Distance / obstacle.ClosingSpeed;
            if (this.isWarningActive)
            {
                if (requiredDeceleration <= ClearDeceleration && timeToCollision >= ClearTimeToCollision)
                {
                    this.isWarningActive = false;
                }
            }
            else if (requiredDeceleration >= WarningDeceleration || timeToCollision <= WarningTimeToCollision)
            {
                this.isWarningActive = true;
            }

            this.Publish(this.isWarningActive, aebActive, obstacle.Distance, timeToCollision);
        }

        private void Publish(bool warningActive, bool aebActive, double distance, double timeToCollision)
        {
            this.WarningPacket.IsWarningActive = warningActive;
            this.WarningPacket.IsEmergencyBraking = aebActive;
            this.WarningPacket.IsWarningVisible = warningActive && !aebActive;
            this.WarningPacket.DistanceInMeters = distance;
            this.WarningPacket.TimeToCollisionInSeconds = timeToCollision;
        }
    }
}
