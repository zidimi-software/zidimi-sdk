namespace Zidimi.UI.Wpf.Controls.Chart;

internal static class ChartRenderHelper
{
    internal static List<T> SampleEvenly<T>(IReadOnlyList<T> source, int maxCount)
    {
        if (source.Count <= maxCount)
            return source as List<T> ?? source.ToList();

        maxCount = Math.Max(2, maxCount);
        var result = new List<T>(maxCount);
        double step = (source.Count - 1d) / (maxCount - 1d);
        for (int i = 0; i < maxCount; i++)
            result.Add(source[(int)Math.Round(i * step)]);
        return result;
    }

    internal static List<T> TakeLargestWithOther<T>(
        IReadOnlyList<T> source,
        int maxCount,
        Func<T, double> valueSelector,
        Func<double, T> otherFactory)
    {
        if (source.Count <= maxCount)
            return source.ToList();

        maxCount = Math.Max(2, maxCount);
        int keepCount = maxCount - 1;
        var ordered = source
            .Select((item, index) => (item, index, value: valueSelector(item)))
            .OrderByDescending(x => x.value)
            .Take(keepCount)
            .OrderBy(x => x.index)
            .Select(x => x.item)
            .ToList();

        double keptTotal = ordered.Sum(valueSelector);
        double total = source.Sum(valueSelector);
        double otherValue = Math.Max(0, total - keptTotal);
        if (otherValue > 0)
            ordered.Add(otherFactory(otherValue));

        return ordered;
    }
}
