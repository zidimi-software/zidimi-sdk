using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Zidimi.UI.Wpf.Converters;

public sealed class ResourceGeometryConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not string key || string.IsNullOrWhiteSpace(key))
            return null;

        var resources = System.Windows.Application.Current;
        var geometry = resources?.TryFindResource(key) as Geometry;
        if (geometry is not null)
            return geometry;

        return parameter is string fallbackKey
            ? resources?.TryFindResource(fallbackKey) as Geometry
            : null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException("ResourceGeometryConverter supports one-way binding only.");
}
