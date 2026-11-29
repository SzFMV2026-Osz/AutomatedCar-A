namespace AutomatedCarTests.ACC
{
    using AutomatedCar.ACC;
    using Xunit;

    public class AccControllerTests
    {
        private readonly AccController controller = new AccController();

        [Fact]
        public void NoLead_AcceleratesTowardsTargetSpeed()
        {
            var output = this.controller.Compute(10, 20, null, 1.0);

            Assert.Equal(2.0, output.AccelerationMps2, 9);
            Assert.False(output.Following);
        }

        [Fact]
        public void NoLead_AtTargetSpeed_Holds()
        {
            Assert.Equal(0, this.controller.Compute(20, 20, null, 1.0).AccelerationMps2, 9);
        }

        [Fact]
        public void SlowerLeadAtDesiredGap_TakesOverItsSpeed()
        {
            var lead = new LeadState(new object(), 20, 10, -5);

            var output = this.controller.Compute(15, 25, lead, 1.0);

            Assert.True(output.Following);
            Assert.Equal(20, output.DesiredGapM, 9);
            Assert.Equal(-4.0, output.AccelerationMps2, 9);
            Assert.Equal(10, output.TargetSpeedMps, 9);
        }

        [Fact]
        public void FasterLeadFarAway_KeepsSetSpeed()
        {
            var lead = new LeadState(new object(), 80, 30, 10);

            var output = this.controller.Compute(20, 20, lead, 1.0);

            Assert.False(output.Following);
            Assert.Equal(0, output.AccelerationMps2, 9);
        }

        [Fact]
        public void Request_IsLimited()
        {
            var veryClose = new LeadState(new object(), 1, 0, -20);

            Assert.Equal(-5.0, this.controller.Compute(20, 20, veryClose, 1.0).AccelerationMps2, 9);
            Assert.Equal(2.0, this.controller.Compute(0, 40, null, 1.0).AccelerationMps2, 9);
        }

        [Fact]
        public void Standstill_NeverAsksForBraking()
        {
            var stoppedClose = new LeadState(new object(), 2, 0, 0);

            Assert.Equal(0, this.controller.Compute(0, 20, stoppedClose, 1.0).AccelerationMps2, 9);
        }

        [Fact]
        public void LongerTimeGap_LargerDesiredGap()
        {
            var lead = new LeadState(new object(), 30, 20, 0);

            var shortGap = this.controller.Compute(20, 30, lead, 0.8);
            var longGap = this.controller.Compute(20, 30, lead, 1.4);

            Assert.Equal(21, shortGap.DesiredGapM, 9);
            Assert.Equal(33, longGap.DesiredGapM, 9);
            Assert.True(longGap.AccelerationMps2 < shortGap.AccelerationMps2);
        }
    }
}
