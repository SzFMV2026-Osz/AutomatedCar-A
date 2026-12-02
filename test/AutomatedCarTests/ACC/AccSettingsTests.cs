namespace AutomatedCarTests.ACC
{
    using AutomatedCar.ACC;
    using Xunit;

    public class AccSettingsTests
    {
        [Theory]
        [InlineData(0.0, 30)]
        [InlineData(47.6, 48)]
        [InlineData(200.0, 160)]
        public void InitFromCurrentSpeed_AtLeast30AtMost160(double current, int expected)
        {
            var settings = new AccSettings();

            settings.InitFromCurrentSpeed(current);

            Assert.Equal(expected, settings.SetSpeedKmh);
        }

        [Theory]
        [InlineData(47, true, 50)]
        [InlineData(50, true, 60)]
        [InlineData(160, true, 160)]
        [InlineData(47, false, 40)]
        [InlineData(50, false, 40)]
        [InlineData(30, false, 30)]
        public void PlusMinus_GoesToTheNextMultipleOfTen(int start, bool up, int expected)
        {
            var settings = new AccSettings();
            settings.InitFromCurrentSpeed(start);

            if (up)
            {
                settings.Increase();
            }
            else
            {
                settings.Decrease();
            }

            Assert.Equal(expected, settings.SetSpeedKmh);
        }

        [Fact]
        public void TimeGap_StartsAt1_AndGoesRound()
        {
            var settings = new AccSettings();
            Assert.Equal(1.0, settings.TimeGapSeconds);

            settings.CycleTimeGap();
            settings.CycleTimeGap();
            settings.CycleTimeGap();

            Assert.Equal(0.8, settings.TimeGapSeconds);
        }
    }
}
