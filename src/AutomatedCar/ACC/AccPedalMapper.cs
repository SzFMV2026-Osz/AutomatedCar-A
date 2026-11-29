namespace AutomatedCar.ACC
{
    using System;
    using AutomatedCar.SystemComponents.Movement;

    public static class AccPedalMapper
    {
        public const double StandstillSpeedMps = 0.1;

        public const int HoldBrake = 30;

        public static PedalRequest Map(double accelerationMps2, double speedMps, VehicleModel vehicle)
        {
            ArgumentNullException.ThrowIfNull(vehicle);

            if (speedMps < StandstillSpeedMps && accelerationMps2 <= 0)
            {
                return new PedalRequest(0, HoldBrake);
            }

            double v = Math.Max(0, speedMps);
            double force = (vehicle.MassKg * accelerationMps2) + vehicle.RollingResistanceN + (vehicle.AirDrag * v * v);

            if (force >= 0)
            {
                return vehicle.MaxDriveForceN > 0
                    ? new PedalRequest(ToPedal(force / vehicle.MaxDriveForceN), 0)
                    : new PedalRequest(0, 0);
            }

            return new PedalRequest(0, ToPedal(-force / vehicle.BrakeForceMaxN));
        }

        private static int ToPedal(double ratio) =>
            (int)Math.Round(Math.Clamp(ratio, 0, 1) * DriverInput.PedalMax);
    }
}
