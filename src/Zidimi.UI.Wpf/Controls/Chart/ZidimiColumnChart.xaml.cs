using System.Collections;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Zidimi.UI.Wpf.Animations;

namespace Zidimi.UI.Wpf.Controls.Chart;

/// <summary>
/// Biểu đồ cột đứng (Column) vẽ trên Canvas, kế hoạch dùng chung qua ZidimiChartBase.
/// </summary>
[TemplatePart(Name = ZidimiChartBase.CanvasPartName, Type = typeof(Canvas))]
public class ZidimiColumnChart : ZidimiChartBase
{
    private bool _rebuildQueued;

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(ZidimiColumnChart),
            new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(ZidimiColumnChart),
            new FrameworkPropertyMetadata(Orientation.Vertical, OnRenderPropertyChanged));

    public static readonly DependencyProperty BarBrushProperty =
        DependencyProperty.Register(nameof(BarBrush), typeof(Brush), typeof(ZidimiColumnChart),
            new PropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty BarCornerRadiusProperty =
        DependencyProperty.Register(nameof(BarCornerRadius), typeof(CornerRadius), typeof(ZidimiColumnChart),
            new PropertyMetadata(new CornerRadius(4), OnRenderPropertyChanged));

    public static readonly DependencyProperty ShowGridLinesProperty =
        DependencyProperty.Register(nameof(ShowGridLines), typeof(bool), typeof(ZidimiColumnChart),
            new FrameworkPropertyMetadata(true, OnRenderPropertyChanged));

    public static readonly DependencyProperty MaxBarThicknessProperty =
        DependencyProperty.Register(nameof(MaxBarThickness), typeof(double), typeof(ZidimiColumnChart),
            new PropertyMetadata(36.0, OnRenderPropertyChanged));

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public Brush? BarBrush
    {
        get => (Brush?)GetValue(BarBrushProperty);
        set => SetValue(BarBrushProperty, value);
    }

    public CornerRadius BarCornerRadius
    {
        get => (CornerRadius)GetValue(BarCornerRadiusProperty);
        set => SetValue(BarCornerRadiusProperty, value);
    }

    public bool ShowGridLines
    {
        get => (bool)GetValue(ShowGridLinesProperty);
        set => SetValue(ShowGridLinesProperty, value);
    }

    public double MaxBarThickness
    {
        get => (double)GetValue(MaxBarThicknessProperty);
        set => SetValue(MaxBarThicknessProperty, value);
    }

    static ZidimiColumnChart()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiColumnChart), new FrameworkPropertyMetadata(typeof(ZidimiColumnChart)));
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ZidimiColumnChart chart) return;
        if (e.OldValue is INotifyCollectionChanged oldColl)
            oldColl.CollectionChanged -= chart.OnCollectionChanged;
        if (e.NewValue is INotifyCollectionChanged newColl)
            newColl.CollectionChanged += chart.OnCollectionChanged;
        chart.RequestRebuild();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => RequestRebuild();

    private static void OnRenderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiColumnChart chart) chart.RequestRebuild();
    }

    private void RequestRebuild()
    {
        if (_canvas == null || !IsLoaded)
        {
            Rebuild();
            return;
        }
        if (_rebuildQueued) return;
        _rebuildQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
        {
            _rebuildQueued = false;
            Rebuild();
        }));
    }

    protected override void RenderCore()
    {
        if (_canvas == null || _canvas.ActualWidth <= 0 || _canvas.ActualHeight <= 0)
            return;

        var items = CollectItems();
        if (items.Count == 0) return;

        if (items.Count > MaximumRenderedItems)
            items = ChartRenderHelper.SampleEvenly(items, MaximumRenderedItems);

        double maxVal = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1.0;

        double width = _canvas.ActualWidth;
        double height = _canvas.ActualHeight;
        double bottomPadding = ShowAxisLabels ? 28 : 6;
        double topPadding = ShowValues ? 24 : 6;
        double leftPadding = ShowGridLines ? YAxisLabelWidth : 0;
        double plotWidth = width - leftPadding;
        double chartHeight = height - topPadding - bottomPadding;
        if (chartHeight <= 0 || plotWidth <= 0) return;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var valueInk = GetThemeBrush("TextPrimaryBrush", new SolidColorBrush(Color.FromRgb(0x17, 0x18, 0x1C)));
        var defaultBrush = BarBrush ?? (TryFindResource("AccentBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4));

        if (ShowGridLines)
            DrawCartesianGrid(leftPadding, topPadding, plotWidth, chartHeight, 0, maxVal, "0.#");

        int count = items.Count;
        double slotWidth = plotWidth / count;
        double barWidth = Math.Min(slotWidth * 0.65, MaxBarThickness);

        for (int i = 0; i < count; i++)
        {
            var item = items[i];
            double barHeight = Math.Max((item.Value / maxVal) * chartHeight, 2.0);
            double barX = leftPadding + i * slotWidth + (slotWidth - barWidth) / 2.0;
            double barY = topPadding + chartHeight - barHeight;

            var brush = item.Brush ?? defaultBrush;
            var rect = ChartGeometry.DrawRect(barX, barY, barWidth, barHeight, brush, BarCornerRadius);
            _canvas.Children.Add(rect);
            GrowIn(rect, topPadding + chartHeight, ChartAnimationType.Up, i);

            if (ShowValues)
            {
                var val = CreateLabel(item.Value.ToString("0.#"), barX + barWidth / 2, barY - 15, 10, valueInk);
                _canvas.Children.Add(val);
                FadeIn(val, i, 200);
            }

            if (ShowAxisLabels && !string.IsNullOrEmpty(item.Label))
            {
                var lbl = CreateLabel(item.Label, barX + barWidth / 2, height - bottomPadding + 6, 10, textBrush);
                _canvas.Children.Add(lbl);
                FadeIn(lbl, i, 100);
            }
        }
    }

    private List<(string Label, double Value, Brush? Brush)> CollectItems()
    {
        var result = new List<(string Label, double Value, Brush? Brush)>();
        foreach (var itm in ItemsSource ?? Enumerable.Empty<object>())
        {
            if (itm is ChartItem ci)
                result.Add((ci.Label, ci.Value, ci.Brush));
            else if (itm is double d)
                result.Add(($"Item {result.Count + 1}", d, null));
        }
        return result;
    }
}
