namespace AutomatedCarTests.ACC
{
    using System;
    using AutomatedCar;
    using AutomatedCar.ACC;
    using Xunit;

    public class RouteSelectionTests
    {
        [Fact]
        public void NoArgument_UsesMapName()
        {
            Assert.Equal("oval", RouteSelection.Resolve(new[] { "--map", "oval" }, "oval"));
            Assert.Equal("oval", RouteSelection.Resolve(null, "oval"));
        }

        [Fact]
        public void RoutesArgument_SeparateOrWithEquals()
        {
            Assert.Equal("oval_straight", RouteSelection.Resolve(new[] { "--map", "oval", "--routes", "oval_straight" }, "oval"));
            Assert.Equal("oval_straight", RouteSelection.Resolve(new[] { "--Routes=OVAL_STRAIGHT" }, "oval"));
        }
    }
}
