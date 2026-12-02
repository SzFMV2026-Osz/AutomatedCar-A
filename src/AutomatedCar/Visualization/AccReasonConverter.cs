using System;
using System.Globalization;
using AutomatedCar.ACC;
using Avalonia.Data.Converters;

namespace AutomatedCar.Visualization
{
    public class AccReasonConverter : IValueConverter
    {
        public static AccReasonConverter Instance { get; } = new AccReasonConverter();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                AccDeactivationReason.Driver => "switched off (C)",
                AccDeactivationReason.Brake => "switched off: brake",
                AccDeactivationReason.Aeb => "switched off: AEB",
                AccDeactivationReason.Gear => "switched off: not in D",
                _ => string.Empty,
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
