namespace AutomatedCarTests.ACC
{
    using AutomatedCar.ACC;
    using AutomatedCar.Models;
    using Xunit;
    using static AutomatedCarTests.ACC.AccTestHelper;

    public class LeadVehicleSelectorTests
    {
        private readonly LeadVehicleSelector selector = new LeadVehicleSelector();

        [Fact]
        public void CarAheadInLane_IsSelectedWithBumperDistance()
        {
            var lead = this.selector.Select(Ego, new[] { CarAhead(20) });

            Assert.Equal(20, lead.DistanceM, 6);
        }

        [Fact]
        public void NearestCarWins()
        {
            var near = CarAhead(15);
            var far = CarAhead(40);

            Assert.Same(near, this.selector.Select(Ego, new[] { far, near }).Object);
        }

        [Fact]
        public void OnlyCarsInOurLane_AheadOfUs_WithinRange()
        {
            // centre 2 m to the right: its edge reaches into our lane; 3.5 m: neighbour lane
            Assert.NotNull(this.selector.Select(Ego, new[] { CarAhead(20, lateralM: 2.0) }));
            Assert.Null(this.selector.Select(Ego, new[] { CarAhead(20, lateralM: 3.5) }));
            Assert.Null(this.selector.Select(Ego, new[] { CarAhead(-10) }));
            Assert.Null(this.selector.Select(Ego, new[] { CarAhead(250) }));
        }

        [Fact]
        public void NonCarOrNonCollideable_IsIgnored()
        {
            var tree = CarAhead(10, type: WorldObjectType.Tree);
            var ghost = CarAhead(10, collideable: false);

            Assert.Null(this.selector.Select(Ego, new[] { tree, ghost }));
        }
    }
}