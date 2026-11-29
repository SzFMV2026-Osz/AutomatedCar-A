namespace AutomatedCarTests.ACC
{
    using AutomatedCar.ACC;
    using Xunit;

    public class AccSettingsTests
    {
        [Fact]
        public void Defaults()
        {
            var settings = new AccSettings();

            Assert.Equal(30, settings.SetSpeedKmh);
            Assert.Equal(1.0, settings.TimeGapSeconds);
        }

        [Theory]
        [InlineData(0.0, 30)]
        [InlineData(29.4, 30)]
        [InlineData(47.6, 48)]
        [InlineData(95.0, 95)]
        [InlineData(200.0, 160)]
        public void InitFromCurrentSpeed_AtLeast30AtMost160(double current, int expected)
        {
            var settings = new AccSettings();

            settings.InitFromCurrentSpeed(current);

            Assert.Equal(expected, settings.SetSpeedKmh);
        }

        [Theory]
        [InlineData(30, 40)]
        [InlineData(47, 50)]
        [InlineData(150, 160)]
        [InlineData(160, 160)]
        public void Increase_GoesToNextMultipleOfTen(int start, int expected)
        {
            var settings = new AccSettings();
            settings.InitFromCurrentSpeed(start);

            settings.Increase();

            Assert.Equal(expected, settings.SetSpeedKmh);
        }

        [Theory]
        [InlineData(50, 40)]
        [InlineData(47, 40)]
        [InlineData(40, 30)]
        [InlineData(30, 30)]
        [InlineData(35, 30)]
        public void Decrease_GoesToPreviousMultipleOfTen(int start, int expected)
        {
            var settings = new AccSettings();
            settings.InitFromCurrentSpeed(start);

            settings.Decrease();

            Assert.Equal(expected, settings.SetSpeedKmh);
        }

        [Fact]
        public void CycleTimeGap_GoesRound()
        {
            var settings = new AccSettings();

            settings.CycleTimeGap();
            Assert.Equal(1.2, settings.TimeGapSeconds);
            settings.CycleTimeGap();
            Assert.Equal(1.4, settings.TimeGapSeconds);
            settings.CycleTimeGap();
            Assert.Equal(0.8, settings.TimeGapSeconds);
            settings.CycleTimeGap();
            Assert.Equal(1.0, settings.TimeGapSeconds);
        }
    }
}
