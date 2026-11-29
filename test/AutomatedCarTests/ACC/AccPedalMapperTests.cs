namespace AutomatedCarTests.ACC
{
    using AutomatedCar.ACC;
    using Xunit;

    public class AccPedalMapperTests
    {
        private static readonly VehicleModel Vehicle = new VehicleModel(1500, 600, 0.4, 13500, 5000);

        [Fact]
        public void Accelerate_ThrottleCoversMassAndResistance()
        {
            Assert.Equal(new PedalRequest(43, 0), AccPedalMapper.Map(1.0, 10, Vehicle));
        }

        [Fact]
        public void HoldSpeed_StillNeedsSomeThrottle()
        {
            Assert.Equal(new PedalRequest(15, 0), AccPedalMapper.Map(0, 20, Vehicle));
        }

        [Fact]
        public void SlowDownLikeCoasting_NoPedal()
        {
            double coasting = -(600 + (0.4 * 100)) / 1500.0;

            Assert.Equal(new PedalRequest(0, 0), AccPedalMapper.Map(coasting, 10, Vehicle));
        }

        [Fact]
        public void Decelerate_BrakeOnTopOfResistance()
        {
            Assert.Equal(new PedalRequest(0, 50), AccPedalMapper.Map(-5.0, 20, Vehicle));
        }

        [Fact]
        public void Pedals_AreLimitedTo100()
        {
            Assert.Equal(new PedalRequest(100, 0), AccPedalMapper.Map(10, 10, Vehicle));
            Assert.Equal(new PedalRequest(0, 100), AccPedalMapper.Map(-20, 10, Vehicle));
        }

        [Fact]
        public void Standstill_HoldsTheCar()
        {
            Assert.Equal(new PedalRequest(0, AccPedalMapper.HoldBrake), AccPedalMapper.Map(0, 0, Vehicle));
        }

        [Fact]
        public void NoDriveForce_NoThrottle()
        {
            var notInDrive = Vehicle with { MaxDriveForceN = 0 };

            Assert.Equal(new PedalRequest(0, 0), AccPedalMapper.Map(1.0, 10, notInDrive));
        }
    }
}
