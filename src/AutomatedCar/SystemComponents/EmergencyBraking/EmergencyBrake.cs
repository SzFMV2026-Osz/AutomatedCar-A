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

        /// <summary>The AEB starts to brake when stopping needs at least this deceleration (m/s^2),
        /// leaving a reserve below the maximum for the next simulation cycles.</summary>
        public const double TriggerDeceleration = 7.5;

        /// <summary>The AEB works up to this speed in m/s (70 km/h).</summary>
        public const double MaxActiveSpeed = 70 / PhysicsConstants.MetersPerSecondToKmh;

        /// <summary>The car stops this far (m) from the obstacle.</summary>
        public const double StopMargin = 1;

        // Keep an emergency stop stable even when the stronger braking stops the car early.
        internal const double StandstillHoldDistance = 5.0;

        private const double ReactionMarginSeconds = 0.10;
        private const double HighSpeedReactionMarginSeconds = 0.15;
        private const double HighSpeedThreshold = 50 / PhysicsConstants.MetersPerSecondToKmh;
        private const double DecelerationReserve = 1.5;
        private const double MinBrakingDeceleration = 5.5;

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
            return GetRequiredDeceleration(obstacle, 0);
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
                obstacle.Distance <= StandstillHoldDistance)
            {
                this.movementController.SetAssistInput(InputSource.AEB, new DriverInput { Brake = this.movementController.GetBrakePedalFor(MaxDeceleration) });
                return;
            }

            if (obstacle == null || obstacle.ClosingSpeed <= 0 || speed <= 0)
            {
                this.Release();
                return;
            }

            double requiredDeceleration = GetRequiredDeceleration(obstacle);
            // Allow more distance for the next movement cycle at higher speeds.
            double highSpeedRatio = Math.Clamp((speed - HighSpeedThreshold) / (MaxActiveSpeed - HighSpeedThreshold), 0, 1);
            double reactionMargin = ReactionMarginSeconds + ((HighSpeedReactionMarginSeconds - ReactionMarginSeconds) * highSpeedRatio);
            double plannedDeceleration = GetRequiredDeceleration(obstacle, reactionMargin);
            if (!this.IsBraking && !this.ShouldStartBraking(plannedDeceleration, requiredDeceleration))
            {
                return;
            }

            // Start with strong braking and keep a speed-dependent minimum until
            // the threat is gone or the vehicle stops. At the trigger threshold the
            // requested deceleration is 9 m/s^2; the physical limit is never exceeded.
            // Convert through the movement model so drag and rolling resistance count.
            double speedRatio = Math.Clamp(speed / MaxActiveSpeed, 0, 1);
            double speedBasedDeceleration = MinBrakingDeceleration + ((MaxDeceleration - MinBrakingDeceleration) * speedRatio);
            double deceleration = Math.Min(MaxDeceleration, Math.Max(speedBasedDeceleration, plannedDeceleration + DecelerationReserve));
            int brake = this.movementController.GetBrakePedalFor(deceleration);
            this.movementController.SetAssistInput(InputSource.AEB, new DriverInput { Brake = brake });
            this.IsBraking = true;
        }

        // Reserve a little distance for sensor updates and the next movement cycle.
        private static double GetRequiredDeceleration(Obstacle obstacle, double reactionTime)
        {
            double brakingDistance = obstacle.Distance - StopMargin - (obstacle.ClosingSpeed * reactionTime);
            if (brakingDistance <= 0)
            {
                return double.PositiveInfinity;
            }

            return obstacle.ClosingSpeed * obstacle.ClosingSpeed / (2 * brakingDistance);
        }

        private bool ShouldStartBraking(double plannedDeceleration, double requiredDeceleration)
        {
            return this.movementController.Speed <= MaxActiveSpeed
                && plannedDeceleration >= TriggerDeceleration
                && !this.IsDriverBrakingEnough(requiredDeceleration);
        }

        // the driver intervened if their own brake pedal already gives the needed deceleration
        private bool IsDriverBrakingEnough(double requiredDeceleration)
        {
            var powertrain = this.virtualFunctionBus.PowertrainPacket;
            int driverBrake = powertrain?.DriverBrake ?? 0;
            // A pressed brake is not sufficient if propulsion is still active.
            return (powertrain?.Throttle ?? 0) == 0
                && driverBrake > 0
                && driverBrake >= this.movementController.GetBrakePedalFor(requiredDeceleration);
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
