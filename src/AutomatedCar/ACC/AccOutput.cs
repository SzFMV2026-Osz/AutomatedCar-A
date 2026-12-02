namespace AutomatedCar.ACC
{
    public sealed record AccOutput(double AccelerationMps2, double TargetSpeedMps, bool Following, double DesiredGapM)
    {
        public static AccOutput None { get; } = new AccOutput(0, 0, false, 0);
    }
}
