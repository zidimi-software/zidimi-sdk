namespace Zidimi.UI.Wpf.Controls.Chart;

internal static class ChartNumericGuard
{
    internal static bool IsFinitePositive(double value) => double.IsFinite(value) && value > 0;
    internal static bool IsFinite(double value) => double.IsFinite(value);
}
