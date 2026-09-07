using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Zidimi.Gallery.Converters;

public sealed class ResourceBrushConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string key || string.IsNullOrWhiteSpace(key))
            return null;

        return Application.Current?.TryFindResource(key) as Brush;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
