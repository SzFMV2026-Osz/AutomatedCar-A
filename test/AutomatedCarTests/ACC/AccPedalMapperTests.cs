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
        public void Decelerate_BrakeOnTopOfResistance()
        {
            
            Assert.Equal(new PedalRequest(0, 50), AccPedalMapper.Map(-5.0, 20, Vehicle));
        }

        [Fact]
        public void Standstill_HoldsTheCar()
        {
            Assert.Equal(new PedalRequest(0, AccPedalMapper.HoldBrake), AccPedalMapper.Map(0, 0, Vehicle));
        }
    }
}
