namespace AutomatedCar.ACC
{
    public sealed record AccControllerGains(
        double SpeedGain = 0.4,
        double GapGain = 0.25,
        double RelativeSpeedGain = 0.8,
        double StandstillGapM = 5.0,
        double MaxAccelerationMps2 = 2.0,
        double MaxDecelerationMps2 = 5.0)
    {
        public static AccControllerGains Default { get; } = new AccControllerGains();
    }
}
