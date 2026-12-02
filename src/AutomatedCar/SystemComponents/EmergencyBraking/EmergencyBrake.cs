namespace AutomatedCar.SystemComponents.EmergencyBraking
{
    using System;
    using AutomatedCar.SystemComponents.EmergencyBraking.Interfaces;
    using AutomatedCar.SystemComponents.Movement;
    using AutomatedCar.SystemComponents.Movement.Interfaces;

    /// <summary>Automatic emergency braking (AEB): brakes at the last moment when the collision can still be avoided,
    /// unless the driver brakes hard enough.</summary>
    public class EmergencyBrake : SystemComponent
    {
        /// <summary>The highest deceleration that is still safe for the passengers, in m/s^2.</summary>
        public const double MaxDeceleration = 9;

        /// <summary>The AEB starts to brake when stopping needs at least this deceleration (m/s^2), close to the maximum,
        /// so it brakes at the last moment, but leaves a margin for the reaction time of one cycle.</summary>
        public const double TriggerDeceleration = 8.5;

        /// <summary>The AEB works up to this speed in m/s (70 km/h).</summary>
        public const double MaxActiveSpeed = 70 / PhysicsConstants.MetersPerSecondToKmh;

        /// <summary>The car stops this far (m) from the obstacle.</summary>
        public const double StopMargin = 1;

        private readonly IMovementController movementController;
        private readonly IObstacleSensor obstacleSensor;

        public EmergencyBrake(VirtualFunctionBus virtualFunctionBus, IMovementController movementController, IObstacleSensor obstacleSensor)
            : base(virtualFunctionBus)
        {
            this.movementController = movementController;
            this.obstacleSensor = obstacleSensor;
        }

        public bool IsBraking { get; private set; }

        /// <summary>Gets the deceleration needed to stop StopMargin before the obstacle: v^2 / (2 * s).</summary>
        /// <param name="obstacle">The obstacle in front of the car.</param>
        /// <returns>Deceleration in m/s^2, infinity if the car is already within the margin.</returns>
        public static double GetRequiredDeceleration(Obstacle obstacle)
        {
            double brakingDistance = obstacle.Distance - StopMargin;
            if (brakingDistance <= 0)
            {
                return double.PositiveInfinity;
            }

            return obstacle.ClosingSpeed * obstacle.ClosingSpeed / (2 * brakingDistance);
        }

        public override void Process()
        {
            double speed = this.movementController.Speed;

            // Front AEB must not prevent the driver from reversing away from an obstacle.
            // If the car is still moving forwards, keep braking until it has stopped.
            if (speed < 0 || (this.movementController.Gear == GearPosition.R && speed <= 0.01))
            {
                this.Release();
                return;
            }

            Obstacle obstacle = this.obstacleSensor.GetNearestObstacle();

            // Keep the car stationary once an obstacle has caused a full AEB stop.
            // Without this, driver throttle would make it creep forward between cycles.
            if (this.IsBraking && obstacle != null && speed <= 0.01 &&
                obstacle.Distance <= StopMargin + 1)
            {
                this.movementController.SetAssistInput(InputSource.AEB, new DriverInput { Brake = DriverInput.PedalMax });
                return;
            }

            if (obstacle == null || obstacle.ClosingSpeed <= 0 || speed <= 0)
            {
                this.Release();
                return;
            }

            double requiredDeceleration = GetRequiredDeceleration(obstacle);
            if (!this.IsBraking && !this.ShouldStartBraking(requiredDeceleration))
            {
                return;
            }

            // the deceleration grows with the speed (v^2 / 2s), but never exceeds the safe maximum
            double deceleration = Math.Min(requiredDeceleration, MaxDeceleration);
            int brake = this.movementController.GetBrakePedalFor(deceleration);
            this.movementController.SetAssistInput(InputSource.AEB, new DriverInput { Brake = brake });
            this.IsBraking = true;
        }

        private bool ShouldStartBraking(double requiredDeceleration)
        {
            return this.movementController.Speed <= MaxActiveSpeed
                && requiredDeceleration >= TriggerDeceleration
                && !this.IsDriverBrakingEnough(requiredDeceleration);
        }

        // the driver intervened if their own brake pedal already gives the needed deceleration
        private bool IsDriverBrakingEnough(double requiredDeceleration)
        {
            int driverBrake = this.virtualFunctionBus.PowertrainPacket?.DriverBrake ?? 0;
            return driverBrake > 0 && driverBrake >= this.movementController.GetBrakePedalFor(requiredDeceleration);
        }

        private void Release()
        {
            if (this.IsBraking)
            {
                this.movementController.SetAssistInput(InputSource.AEB, null);
                this.IsBraking = false;
            }
        }
    }
}
