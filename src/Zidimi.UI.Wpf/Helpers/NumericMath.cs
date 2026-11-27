namespace Zidimi.UI.Wpf.Helpers;

/// <summary>
/// Numeric primitives that keep identical semantics on every supported target framework.
/// </summary>
internal static class NumericMath
{
    public static int Clamp(int value, int min, int max)
    {
#if NETFRAMEWORK
        if (min > max)
            throw new ArgumentException("min must be less than or equal to max.", nameof(min));

        if (value < min) return min;
        if (value > max) return max;
        return value;
#else
        return Math.Clamp(value, min, max);
#endif
    }

    public static double Clamp(double value, double min, double max)
    {
#if NETFRAMEWORK
        if (min > max)
            throw new ArgumentException("min must be less than or equal to max.", nameof(min));

        if (value < min) return min;
        if (value > max) return max;
        return value;
#else
        return Math.Clamp(value, min, max);
#endif
    }

    public static bool IsFinite(double value)
    {
#if NETFRAMEWORK
        return !double.IsNaN(value) && !double.IsInfinity(value);
#else
        return double.IsFinite(value);
#endif
    }
}
