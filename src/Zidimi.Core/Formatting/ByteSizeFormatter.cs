using System.Globalization;

namespace Zidimi.Core.Formatting;

/// <summary>Formats and parses byte quantities using Zidimi's legacy 1024-based KB/MB/GB display convention.</summary>
public static class ByteSizeFormatter
{
    private static readonly string[] BinaryUnits = ["B", "KB", "MB", "GB", "TB", "PB", "EB"];
    private static readonly string[] NumberFormats = BuildNumberFormats();

    public static string Format(long bytes, int decimalPlaces = 2, IFormatProvider? formatProvider = null)
    {
        if (decimalPlaces is < 0 or > 15)
            throw new ArgumentOutOfRangeException(nameof(decimalPlaces), "Decimal places must be between 0 and 15.");

        if (bytes == 0) return "0 B";

        bool isNegative = bytes < 0;
        double value = Math.Abs((double)bytes); // Safe for long.MinValue.
        int order = 0;

        while (value >= 1024d && order < BinaryUnits.Length - 1)
        {
            value /= 1024d;
            order++;
        }

        string format = order == 0 ? "0" : NumberFormats[decimalPlaces];

        string number = value.ToString(format, formatProvider ?? CultureInfo.InvariantCulture);
        return $"{(isNegative ? "-" : string.Empty)}{number} {BinaryUnits[order]}";
    }

    private static string[] BuildNumberFormats()
    {
        var formats = new string[16];
        formats[0] = "0";
        for (int i = 1; i < formats.Length; i++)
            formats[i] = $"0.{new string('#', i)}";
        return formats;
    }

    /// <summary>
    /// Parses Zidimi's binary KB/MB/GB units. IEC KiB/MiB/... are also accepted.
    /// Lowercase <c>kB</c> is treated as the SI decimal kilobyte (1000 bytes).
    /// A unitless value is interpreted as bytes.
    /// </summary>
    public static bool TryParse(string input, out long bytes)
    {
        bytes = 0;
        if (string.IsNullOrWhiteSpace(input)) return false;

        string trimmed = input.Trim();
        if (!TryExtractMultiplier(trimmed, out string numericText, out double multiplier))
            return false;

        if (!double.TryParse(numericText, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) &&
            !double.TryParse(numericText, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
            return false;

        double scaled = value * multiplier;
        if (double.IsNaN(scaled) || double.IsInfinity(scaled) || scaled < long.MinValue || scaled > long.MaxValue)
            return false;

        bytes = checked((long)Math.Round(scaled, MidpointRounding.AwayFromZero));
        return true;
    }

    private static bool TryExtractMultiplier(string input, out string numericText, out double multiplier)
    {
        // Match longer unit suffixes before the bare "B" suffix. Case matters only for kB:
        // SI kB = 1000 bytes, while Zidimi's legacy KB = 1024 bytes.
        (string Unit, double Multiplier, StringComparison Comparison)[] units =
        [
            ("EiB", Math.Pow(1024d, 6), StringComparison.OrdinalIgnoreCase),
            ("PiB", Math.Pow(1024d, 5), StringComparison.OrdinalIgnoreCase),
            ("TiB", Math.Pow(1024d, 4), StringComparison.OrdinalIgnoreCase),
            ("GiB", Math.Pow(1024d, 3), StringComparison.OrdinalIgnoreCase),
            ("MiB", Math.Pow(1024d, 2), StringComparison.OrdinalIgnoreCase),
            ("KiB", 1024d, StringComparison.OrdinalIgnoreCase),
            ("EB", Math.Pow(1024d, 6), StringComparison.OrdinalIgnoreCase),
            ("PB", Math.Pow(1024d, 5), StringComparison.OrdinalIgnoreCase),
            ("TB", Math.Pow(1024d, 4), StringComparison.OrdinalIgnoreCase),
            ("GB", Math.Pow(1024d, 3), StringComparison.OrdinalIgnoreCase),
            ("MB", Math.Pow(1024d, 2), StringComparison.OrdinalIgnoreCase),
            ("kB", 1000d, StringComparison.Ordinal),
            ("KB", 1024d, StringComparison.Ordinal),
            ("B", 1d, StringComparison.OrdinalIgnoreCase),
        ];

        foreach ((string unit, double unitMultiplier, StringComparison comparison) in units)
        {
            if (!input.EndsWith(unit, comparison))
                continue;

            numericText = input[..^unit.Length].Trim();
            multiplier = unitMultiplier;
            return numericText.Length > 0;
        }

        numericText = input;
        multiplier = 1d;
        return true;
    }
}
