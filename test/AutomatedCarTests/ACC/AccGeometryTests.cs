namespace AutomatedCarTests.ACC
{
    using AutomatedCar.ACC;
    using Xunit;

    public class AccGeometryTests
    {
        [Fact]
        public void ToCarFrame_FacingRight_PointBelowIsOnTheRight()
        {
            var ego = new EgoPose(0, 0, 90, 120);

            var local = AccGeometry.ToCarFrame(ego, new Vec2(200, 40));

            Assert.Equal(200, local.ForwardPx, 6);
            Assert.Equal(40, local.LateralPx, 6);
        }

        [Fact]
        public void ToWorld_And_ToCarFrame_Agree()
        {
            // the front middle of the car image is 120 px straight ahead of the rotation point
            var ego = new EgoPose(500, 500, 37, 120);
            var front = AccGeometry.ToWorld(new Vec2(54, 0), new Vec2(54, 120), new Vec2(500, 500), 37);

            var local = AccGeometry.ToCarFrame(ego, front);

            Assert.Equal(120, local.ForwardPx, 6);
            Assert.Equal(0, local.LateralPx, 6);
        }
    }
}