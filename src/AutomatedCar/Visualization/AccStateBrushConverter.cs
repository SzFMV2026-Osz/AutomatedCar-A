using System;
using System.Globalization;
using AutomatedCar.ACC;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace AutomatedCar.Visualization
{
    public class AccStateBrushConverter : IValueConverter
    {
        private static readonly IBrush OffBrush = new ImmutableSolidColorBrush(Color.Parse("#616161"));
        private static readonly IBrush ActiveBrush = new ImmutableSolidColorBrush(Color.Parse("#2E7D32"));
        private static readonly IBrush OverriddenBrush = new ImmutableSolidColorBrush(Color.Parse("#EF6C00"));

        public static AccStateBrushConverter Instance { get; } = new AccStateBrushConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                AccState.Active => ActiveBrush,
                AccState.Overridden => OverriddenBrush,
                _ => OffBrush,
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
