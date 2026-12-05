using System.Globalization;

namespace Mobile.App.Converters;

// Convierte un texto "#RRGGBB" (el color de un hilo, que viene de Mobile.Client sin conocer MAUI) en un Color para la pantalla.
public class HexAColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string hex && !string.IsNullOrWhiteSpace(hex) ? Color.FromArgb(hex) : Colors.Transparent;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
