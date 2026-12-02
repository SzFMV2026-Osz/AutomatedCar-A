using System;
using System.Globalization;
using AutomatedCar.ACC;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace AutomatedCar.Visualization
{
    public class AccTimeGapBarConverter : IValueConverter
    {
        private static readonly IBrush LitBrush = new ImmutableSolidColorBrush(Color.Parse("#EEEEEE"));
        private static readonly IBrush DarkBrush = new ImmutableSolidColorBrush(Color.Parse("#555555"));

        public static AccTimeGapBarConverter Instance { get; } = new AccTimeGapBarConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not double gap || !int.TryParse(parameter?.ToString(), out int bar) || bar < 1 || bar > AccSettings.TimeGaps.Count)
            {
                return DarkBrush;
            }

            // 0.8 s -> 1 bar, 1.0 s -> 2 bars, 1.2 s -> 3 bars, 1.4 s -> 4 bars
            return gap >= AccSettings.TimeGaps[bar - 1] - 0.001 ? LitBrush : DarkBrush;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
