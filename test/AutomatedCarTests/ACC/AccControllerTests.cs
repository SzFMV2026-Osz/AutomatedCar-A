namespace AutomatedCarTests.ACC
{
    using AutomatedCar.ACC;
    using Xunit;

    public class AccControllerTests
    {
        private readonly AccController controller = new AccController();

        [Fact]
        public void NoLead_AcceleratesTowardsTargetSpeed_Limited()
        {
            var output = this.controller.Compute(10, 20, null, 1.0);

            Assert.Equal(2.0, output.AccelerationMps2, 9);
            Assert.False(output.Following);
        }

        [Fact]
        public void SlowerLeadAtDesiredGap_TakesOverItsSpeed()
        {
            // desired gap at 15 m/s with 1 s: 5 + 15 = 20 m
            var lead = new LeadState(new object(), 20, 10, -5);

            var output = this.controller.Compute(15, 25, lead, 1.0);

            Assert.True(output.Following);
            Assert.Equal(20, output.DesiredGapM, 9);
            Assert.Equal(-4.0, output.AccelerationMps2, 9);
        }

        [Fact]
        public void FasterLeadFarAway_KeepsSetSpeed()
        {
            var lead = new LeadState(new object(), 80, 30, 10);

            var output = this.controller.Compute(20, 20, lead, 1.0);

            Assert.False(output.Following);
            Assert.Equal(0, output.AccelerationMps2, 9);
        }
    }
}
