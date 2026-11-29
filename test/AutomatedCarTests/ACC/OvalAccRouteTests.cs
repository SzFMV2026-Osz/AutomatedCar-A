namespace AutomatedCarTests.ACC
{
    using System.Linq;
    using AutomatedCar.Npc.Routing; // JsonNpcRouteRepository lives in this namespace in develop
    using Xunit;

    public class OvalAccRouteTests
    {
        [Fact]
        public void Loads_VanWithSpeedChanges()
        {
            var route = Assert.Single(new JsonNpcRouteRepository().Load("oval_acc"));
            var speeds = route.Waypoints.Select(w => w.SpeedKmh).Distinct().ToList();

            Assert.Equal("oval_black_van", route.NpcId);
            Assert.False(route.Loop);
            Assert.Contains(50.0, speeds);
            Assert.Contains(30.0, speeds);
            Assert.Contains(60.0, speeds);
        }

        [Fact]
        public void EndsWithTheSameStopAsTheOvalRoute()
        {
            var route = new JsonNpcRouteRepository().Load("oval_acc").Single();
            var brake = route.Waypoints[route.Waypoints.Count - 2];

            Assert.Equal(0, brake.SpeedKmh);
            Assert.Equal(9.0, brake.AccelMps2.Value, 9);
            Assert.Equal(50, route.Waypoints[route.Waypoints.Count - 3].SpeedKmh);
        }

        [Fact]
        public void SamePathAsTheOvalRoute()
        {
            var oval = new JsonNpcRouteRepository().Load("oval").Single();
            var acc = new JsonNpcRouteRepository().Load("oval_acc").Single();

            Assert.Equal(oval.Waypoints.Select(w => (w.X, w.Y)), acc.Waypoints.Select(w => (w.X, w.Y)));
        }
    }
}
