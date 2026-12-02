namespace AutomatedCarTests.ACC
{
    using AutomatedCar.ACC;
    using Xunit;
    using static AutomatedCarTests.ACC.AccTestHelper;

    public class LeadTrackerTests
    {
        [Fact]
        public void ReportedSpeed_IsUsedDirectly()
        {
            var lead = new LeadTracker().Update(new LeadCandidate(CarAhead(20, speedMps: 8), 20), 10, Dt);

            Assert.Equal(8, lead.LeadSpeedMps, 9);
            Assert.Equal(-2, lead.RelativeSpeedMps, 9);
        }

        [Fact]
        public void UnknownSpeed_ComesFromDistanceChange()
        {
            var tracker = new LeadTracker();
            var source = new object();
            double distance = 30;
            LeadState lead = null;

            // we drive 10 m/s, the gap shrinks by 4 m/s -> the car ahead drives 6 m/s
            for (int i = 0; i < 300; i++)
            {
                lead = tracker.Update(new LeadCandidate(CarAhead(distance, source: source), distance), 10, Dt);
                distance -= 4 * Dt;
            }

            Assert.Equal(6, lead.LeadSpeedMps, 2);
        }
    }
}