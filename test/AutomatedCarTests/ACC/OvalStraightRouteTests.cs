namespace AutomatedCarTests.ACC
{
    using System.Linq;
    using AutomatedCar.Npc.Routing;
    using Xunit;

    public class OvalStraightRouteTests
    {
        [Fact]
        public void Loads_OneVanOnTheTopStraight()
        {
            var route = Assert.Single(new JsonNpcRouteRepository().Load("oval_straight"));

            Assert.False(route.Loop);
            Assert.All(route.Waypoints, w => Assert.Equal(760, w.Y));
            Assert.Equal(15, route.Waypoints[0].WaitSeconds);
        }

        [Fact]
        public void SlowsDown_SpeedsUp_Stops()
        {
            var speeds = new JsonNpcRouteRepository().Load("oval_straight").Single().Waypoints.Select(w => w.SpeedKmh).ToList();

            Assert.Equal(new[] { 50.0, 30.0, 60.0, 0.0, 0.0 }, speeds);
        }
    }
}
