namespace AutomatedCar.ACC
{
    using System;

    public sealed class AccController
    {
        private readonly AccControllerGains gains;

        public AccController(AccControllerGains gains = null)
        {
            this.gains = gains ?? AccControllerGains.Default;
        }

        public AccControllerGains Gains => this.gains;

        public AccOutput Compute(double egoSpeedMps, double targetSpeedMps, LeadState lead, double timeGapSeconds)
        {
            double free = this.gains.SpeedGain * (targetSpeedMps - egoSpeedMps);
            double acceleration = free;
            double target = targetSpeedMps;
            double desiredGap = 0;
            bool following = false;

            if (lead != null)
            {
                desiredGap = this.gains.StandstillGapM + (timeGapSeconds * Math.Max(0, egoSpeedMps));
                double follow = (this.gains.GapGain * (lead.DistanceM - desiredGap))
                    + (this.gains.RelativeSpeedGain * (lead.LeadSpeedMps - egoSpeedMps));

                if (follow < free)
                {
                    acceleration = follow;
                    following = true;
                    target = Math.Min(targetSpeedMps, lead.LeadSpeedMps);
                }
            }

            acceleration = Math.Clamp(acceleration, -this.gains.MaxDecelerationMps2, this.gains.MaxAccelerationMps2);

            if (egoSpeedMps <= 0 && acceleration < 0)
            {
                acceleration = 0;
            }

            return new AccOutput(acceleration, target, following, desiredGap);
        }
    }
}
