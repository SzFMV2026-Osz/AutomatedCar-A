using AutomatedCar.ACC;
using AutomatedCar.Visualization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Tests.ACC
{
    public class AccDashboardConverterTests
    {
        [Theory]
        [InlineData(AccState.Off, "OFF")]
        [InlineData(AccState.Active, "ACTIVE")]
        [InlineData(AccState.Overridden, "OVERRIDE")]
        public void StateText(AccState state, string expected)
        {
            Assert.Equal(expected, AccStateTextConverter.Instance.Convert(state, typeof(string), null, null));
        }

        [Theory]
        [InlineData(0.8, 1)]
        [InlineData(1.4, 4)]
        public void TimeGap_LightsThatManyBars(double gap, int litBars)
        {
            var lit = AccTimeGapBarConverter.Instance.Convert(1.4, null, "1", null);

            for (int bar = 1; bar <= 4; bar++)
            {
                var brush = AccTimeGapBarConverter.Instance.Convert(gap, null, bar.ToString(), null);
                Assert.Equal(bar <= litBars, ReferenceEquals(brush, lit));
            }
        }
    }
}
