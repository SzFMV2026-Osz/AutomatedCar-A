using System;
using System.Globalization;
using AutomatedCar.ACC;
using Avalonia.Data.Converters;

namespace AutomatedCar.Visualization
{
    public class AccStateTextConverter : IValueConverter
    {
        public static AccStateTextConverter Instance { get; } = new AccStateTextConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                AccState.Active => "ACTIVE",
                AccState.Overridden => "OVERRIDE",
                _ => "OFF",
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
