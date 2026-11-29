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
        public void SeparateValue()
        {
            Assert.Equal("oval_acc", RouteSelection.Resolve(new[] { "--map", "oval", "--routes", "oval_acc" }, "oval"));
        }

        [Fact]
        public void EqualsSign_AndCase()
        {
            Assert.Equal("oval_acc", RouteSelection.Resolve(new[] { "--Routes=OVAL_ACC" }, "oval"));
        }

        [Fact]
        public void MissingOrEmptyValue_Throws()
        {
            Assert.Throws<ArgumentException>(() => RouteSelection.Resolve(new[] { "--routes" }, "oval"));
            Assert.Throws<ArgumentException>(() => RouteSelection.Resolve(new[] { "--routes=" }, "oval"));
        }
    }
}
