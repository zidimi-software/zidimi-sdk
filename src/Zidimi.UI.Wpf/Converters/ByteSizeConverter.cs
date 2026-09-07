using System.Globalization;
using Zidimi.Core.Formatting;

namespace Zidimi.UI.Wpf.Converters;

[ValueConversion(typeof(long), typeof(string))]
public sealed class ByteSizeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value switch
        {
            long bytes => ByteSizeFormatter.Format(bytes),
            ulong bytes when bytes <= long.MaxValue => ByteSizeFormatter.Format((long)bytes),
            int bytes => ByteSizeFormatter.Format(bytes),
            _ => "0 B"
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string text && ByteSizeFormatter.TryParse(text, out var bytes)
            ? bytes
            : 0L;
}
