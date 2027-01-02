using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Zidimi.UI.Wpf.Animations;
using Zidimi.UI.Wpf.Helpers;

namespace Zidimi.UI.Wpf.Controls.Chart;

[TemplatePart(Name = ZidimiChartBase.CanvasPartName, Type = typeof(Canvas))]
public class ZidimiChart : ZidimiChartBase
{
    private bool _rebuildQueued;

    public static readonly DependencyProperty TypeProperty =
        DependencyProperty.Register(nameof(Type), typeof(ChartType), typeof(ZidimiChart),
            new FrameworkPropertyMetadata(ChartType.Column, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(ZidimiChart),
            new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    public static readonly DependencyProperty SeriesProperty =
        DependencyProperty.Register(nameof(Series), typeof(ChartSeriesCollection), typeof(ZidimiChart),
            new FrameworkPropertyMetadata(null, OnSeriesChanged));

    public static readonly DependencyProperty BarBrushProperty =
        DependencyProperty.Register(nameof(BarBrush), typeof(Brush), typeof(ZidimiChart),
            new PropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty StrokeBrushProperty =
        DependencyProperty.Register(nameof(StrokeBrush), typeof(Brush), typeof(ZidimiChart),
            new PropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty BarCornerRadiusProperty =
        DependencyProperty.Register(nameof(BarCornerRadius), typeof(CornerRadius), typeof(ZidimiChart),
            new PropertyMetadata(new CornerRadius(4), OnRenderPropertyChanged));

    public static readonly DependencyProperty ShowGridLinesProperty =
        DependencyProperty.Register(nameof(ShowGridLines), typeof(bool), typeof(ZidimiChart),
            new FrameworkPropertyMetadata(true, OnRenderPropertyChanged));

    public static readonly DependencyProperty MaxBarThicknessProperty =
        DependencyProperty.Register(nameof(MaxBarThickness), typeof(double), typeof(ZidimiChart),
            new PropertyMetadata(36.0, OnRenderPropertyChanged));

    public static readonly DependencyProperty StartAngleProperty =
        DependencyProperty.Register(nameof(StartAngle), typeof(double), typeof(ZidimiChart),
            new PropertyMetadata(-90.0, OnRenderPropertyChanged));

    public static readonly DependencyProperty InnerRadiusRatioProperty =
        DependencyProperty.Register(nameof(InnerRadiusRatio), typeof(double), typeof(ZidimiChart),
            new PropertyMetadata(0.0, OnRenderPropertyChanged));

    public static readonly DependencyProperty ValueStringFormatProperty =
        DependencyProperty.Register(nameof(ValueStringFormat), typeof(string), typeof(ZidimiChart),
            new PropertyMetadata("0.#"));

    public ChartType Type
    {
        get => (ChartType)GetValue(TypeProperty);
        set => SetValue(TypeProperty, value);
    }

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public ChartSeriesCollection? Series
    {
        get => (ChartSeriesCollection?)GetValue(SeriesProperty);
        set => SetValue(SeriesProperty, value);
    }

    public Brush? BarBrush
    {
        get => (Brush?)GetValue(BarBrushProperty);
        set => SetValue(BarBrushProperty, value);
    }

    public Brush? StrokeBrush
    {
        get => (Brush?)GetValue(StrokeBrushProperty);
        set => SetValue(StrokeBrushProperty, value);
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

    public double StartAngle
    {
        get => (double)GetValue(StartAngleProperty);
        set => SetValue(StartAngleProperty, value);
    }

    public double InnerRadiusRatio
    {
        get => (double)GetValue(InnerRadiusRatioProperty);
        set => SetValue(InnerRadiusRatioProperty, value);
    }

    public string ValueStringFormat
    {
        get => (string)GetValue(ValueStringFormatProperty);
        set => SetValue(ValueStringFormatProperty, value);
    }

    static ZidimiChart()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiChart), new FrameworkPropertyMetadata(typeof(ZidimiChart)));
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ZidimiChart chart) return;
        if (e.OldValue is INotifyCollectionChanged oldColl) oldColl.CollectionChanged -= chart.OnCollectionChanged;
        if (e.NewValue is INotifyCollectionChanged newColl) newColl.CollectionChanged += chart.OnCollectionChanged;
        chart.RequestRebuild();
    }

    private static void OnSeriesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ZidimiChart chart) return;
        if (e.OldValue is INotifyCollectionChanged oldColl) oldColl.CollectionChanged -= chart.OnCollectionChanged;
        if (e.NewValue is INotifyCollectionChanged newColl) newColl.CollectionChanged += chart.OnCollectionChanged;
        chart.RequestRebuild();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => RequestRebuild();

    private static void OnRenderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiChart chart) chart.RequestRebuild();
    }

    private void RequestRebuild()
    {
        if (_canvas == null || !IsLoaded) { Rebuild(); return; }
        if (_rebuildQueued) return;
        _rebuildQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() => { _rebuildQueued = false; Rebuild(); }));
    }

    protected override void RenderCore()
    {
        if (_canvas == null || _canvas.ActualWidth <= 0 || _canvas.ActualHeight <= 0) return;

        var palette = DefaultPalette();
        var stroke = StrokeBrush ?? (TryFindResource("AccentBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4));
        var defaultBar = BarBrush ?? stroke;

        switch (Type)
        {
            // Basic Column/Bar charts - use dedicated ZidimiBarChart / ZidimiColumnChart for better UX (hover, animations)
            case ChartType.Column: RenderColumn(palette, defaultBar); break;
            case ChartType.Bar: RenderBar(palette, defaultBar); break;
            
            // Advanced column/bar variants - keep in unified chart
            case ChartType.GroupedColumn: RenderGroupedColumn(palette); break;
            case ChartType.StackedColumn: RenderStackedColumn(palette, false); break;
            case ChartType.StackedColumn100: RenderStackedColumn(palette, true); break;
            case ChartType.StackedBar: RenderStackedBar(palette); break;
            case ChartType.Lollipop: RenderLollipop(palette, defaultBar); break;
            case ChartType.DotPlot: RenderDotPlot(palette, defaultBar); break;
            case ChartType.Dumbbell: RenderDumbbell(palette); break;
            case ChartType.Bullet: RenderBullet(palette); break;
            case ChartType.DivergingBar: RenderDivergingBar(palette); break;
            case ChartType.Waterfall: RenderWaterfall(palette); break;
            case ChartType.Pareto: RenderPareto(palette); break;
            case ChartType.RadialBar: RenderRadialBar(palette); break;
            case ChartType.PolarArea: RenderPolarArea(palette); break;
            case ChartType.Radar: RenderRadar(palette); break;
            case ChartType.ParallelCoordinates: RenderParallelCoordinates(palette); break;
            case ChartType.Pictogram: RenderPictogram(); break;
            case ChartType.Slope: RenderSlope(palette); break;

            // Line/Area charts - use dedicated ZidimiLineChart for better UX (curved lines, clip reveal, data points)
            case ChartType.Line: RenderLine(false, palette); break;
            case ChartType.Spline: RenderLine(true, palette); break;
            case ChartType.SplineArea: RenderSplineArea(palette); break;
            case ChartType.StepLine: RenderStepLine(palette); break;
            case ChartType.MultiLine: RenderMultiLine(palette); break;
            case ChartType.Area: RenderArea(palette, false); break;
            case ChartType.StackedArea: RenderStackedArea(palette, false); break;
            case ChartType.Area100: RenderStackedArea(palette, true); break;
            case ChartType.Streamgraph: RenderStreamgraph(palette); break;
            case ChartType.RangeArea: RenderRangeArea(palette); break;
            case ChartType.Sparkline: RenderSparkline(palette); break;
            case ChartType.Bump: RenderBump(palette); break;
            case ChartType.Horizon: RenderHorizon(palette); break;
            case ChartType.Candlestick: RenderCandlestick(palette); break;
            case ChartType.OHLC: RenderOHLC(palette); break;
            case ChartType.Renko: RenderRenko(palette); break;
            case ChartType.Gantt: RenderGantt(palette); break;
            case ChartType.Timeline: RenderTimeline(palette); break;

            // Pie/Donut charts - use dedicated ZidimiPieChart for better UX (legend, center content, hover, aggregation)
            case ChartType.Pie: RenderPie(false, 0); break;
            case ChartType.ExplodedPie: RenderPie(false, 10); break;
            case ChartType.Donut: RenderPie(true, 0); break;
            case ChartType.SemiDonut: RenderSemiDonut(); break;
            case ChartType.RoundedDonut: RenderRoundedDonut(); break;
            case ChartType.Sunburst: RenderSunburst(); break;
            case ChartType.Treemap: RenderTreemap(); break;
            case ChartType.Waffle: RenderWaffle(); break;
            case ChartType.Marimekko: RenderMarimekko(palette); break;
            case ChartType.Funnel: RenderFunnel(); break;
            case ChartType.Pyramid: RenderPyramid(); break;
            case ChartType.Icicle: RenderIcicle(); break;
            case ChartType.CirclePacking: RenderCirclePacking(); break;
            case ChartType.Venn: RenderVenn(); break;

            case ChartType.Histogram: RenderHistogram(palette); break;
            case ChartType.Density: RenderDensity(palette); break;
            case ChartType.Ridgeline: RenderRidgeline(palette); break;
            case ChartType.BoxPlot: RenderBoxPlot(palette); break;
            case ChartType.Violin: RenderViolin(palette); break;
            case ChartType.StripPlot: RenderStripPlot(false, palette); break;
            case ChartType.Beeswarm: RenderStripPlot(true, palette); break;
            case ChartType.PopulationPyramid: RenderPopulationPyramid(); break;
            case ChartType.Hexbin: RenderHexbin(palette); break;
            case ChartType.Contour: RenderContour(palette); break;

            case ChartType.Scatter: RenderScatter(false, palette); break;
            case ChartType.ScatterTrendline: RenderScatter(true, palette); break;
            case ChartType.Bubble: RenderBubble(palette); break;
            case ChartType.ConnectedScatter: RenderConnectedScatter(palette); break;
            case ChartType.Quadrant: RenderQuadrant(palette); break;
            case ChartType.Heatmap: RenderHeatmap(palette); break;
            case ChartType.CalendarHeatmap: RenderCalendarHeatmap(palette); break;
            case ChartType.CorrelationMatrix: RenderCorrelationMatrix(palette); break;
            case ChartType.RadialHeatmap: RenderRadialHeatmap(); break;
            case ChartType.ErrorBars: RenderErrorBars(palette); break;
            case ChartType.ControlChart: RenderControlChart(palette); break;

            case ChartType.Sankey: RenderSankey(); break;
            case ChartType.Alluvial: RenderAlluvial(); break;
            case ChartType.Chord: RenderChord(); break;
            case ChartType.NetworkGraph: RenderNetworkGraph(); break;
            case ChartType.ArcDiagram: RenderArcDiagram(); break;
            case ChartType.Tree: RenderTree(); break;
            case ChartType.Dendrogram: RenderDendrogram(); break;

            // Gauge charts - use dedicated ZidimiGauge for better UX (animated sweep, glow, center display)
            case ChartType.Gauge: RenderGauge(); break;
            case ChartType.Speedometer: RenderSpeedometer(); break;
            case ChartType.RingProgress: RenderRingProgress(); break;
            case ChartType.ActivityRings: RenderActivityRings(); break;
            case ChartType.ProgressBars: RenderProgressBars(); break;
            case ChartType.SegmentedProgress: RenderSegmentedProgress(); break;
            case ChartType.LiquidFill: RenderLiquidFill(); break;
            case ChartType.Thermometer: RenderThermometer(); break;
            case ChartType.Battery: RenderBattery(); break;
            case ChartType.StatCard: RenderStatCard(); break;
            case ChartType.EqualizerVU: RenderEqualizerVU(); break;
            case ChartType.LiveMonitor: RenderLiveMonitor(); break;
            case ChartType.TileMap: RenderTileMap(); break;
            case ChartType.WordCloud: RenderWordCloud(); break;
            case ChartType.Spiral: RenderSpiral(); break;
        }
    }

    internal static Brush[] DefaultPalette() => new[]
    {
        new SolidColorBrush(Color.FromRgb(0x25, 0x7d, 0xe0)),
        new SolidColorBrush(Color.FromRgb(0xf4, 0x72, 0x30)),
        new SolidColorBrush(Color.FromRgb(0x00, 0xb8, 0x94)),
        new SolidColorBrush(Color.FromRgb(0xf2, 0xa6, 0x00)),
        new SolidColorBrush(Color.FromRgb(0xee, 0x7f, 0xac)),
        new SolidColorBrush(Color.FromRgb(0x00, 0x8a, 0x17)),
        new SolidColorBrush(Color.FromRgb(0x6a, 0x4c, 0xe2)),
        new SolidColorBrush(Color.FromRgb(0xec, 0x46, 0x47))
    };

    /// <summary>Màu chữ của nhãn giá trị (mực đậm theo template), tách biệt màu nhãn trục.</summary>
    private Brush ValueInkBrush => GetThemeBrush("TextPrimaryBrush", new SolidColorBrush(Color.FromRgb(0x17, 0x18, 0x1C)));

    /// <summary>Màu tăng/giảm ngữ nghĩa theo template: lên #00b894, xuống #ec4647.</summary>
    private static Brush UpBrush => DefaultPalette()[2];
    private static Brush DownBrush => DefaultPalette()[7];

    private string FormatValue(double v) => v.ToString(ValueStringFormat, CultureInfo.InvariantCulture);

    /// <summary>Tìm [min, max] của dữ liệu; trả (0, 1) nếu rỗng/không hữu hạn.</summary>
    private static (double Min, double Max) SafeRange(IEnumerable<double> values)
    {
        double min = double.MaxValue, max = double.MinValue;
        foreach (var v in values)
        {
            if (!NumericMath.IsFinite(v)) continue;
            if (v < min) min = v;
            if (v > max) max = v;
        }
        if (min == double.MaxValue) return (0, 1);
        if (max <= min) max = min + 1;
        return (min, max);
    }

    

    private List<double> GetValues()
    {
        var result = new List<double>();
        foreach (var itm in ItemsSource ?? Enumerable.Empty<object>())
        {
            if (itm is ChartItem ci && NumericMath.IsFinite(ci.Value)) result.Add(ci.Value);
            else if (itm is double d && NumericMath.IsFinite(d)) result.Add(d);
        }
        return result;
    }

    private List<ChartItem> GetItems()
    {
        var result = new List<ChartItem>();
        foreach (var itm in ItemsSource ?? Enumerable.Empty<object>())
        {
            if (itm is ChartItem ci) result.Add(ci);
            else if (itm is double d) result.Add(new ChartItem($"Item {result.Count + 1}", d));
        }
        return result;
    }

    private List<ChartSeries> GetSeries()
    {
        if (Series != null) return Series.ToList();
        var result = new List<ChartSeries>();
        foreach (var itm in ItemsSource ?? Enumerable.Empty<object>())
        {
            if (itm is ChartSeries s) result.Add(s);
            else if (itm is IList<double> list) result.Add(new ChartSeries($"S{result.Count + 1}", list));
        }
        return result;
    }

    // ================== NHÓM 1: SO SÁNH ==================

    private void RenderColumn(Brush[] palette, Brush defaultBrush)
    {
        var items = GetItems();
        if (items.Count == 0) return;
        if (items.Count > MaximumRenderedItems) items = ChartRenderHelper.SampleEvenly(items, MaximumRenderedItems);

        double maxVal = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = ShowAxisLabels ? 28 : 6, top = ShowValues ? 24 : 6;
        double left = ShowGridLines ? YAxisLabelWidth : 0;
        double cw = w - left;
        double ch = h - top - bottom;
        if (ch <= 0 || cw <= 0) return;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        if (ShowGridLines)
            DrawCartesianGrid(left, top, cw, ch, 0, maxVal, ValueStringFormat);

        int cnt = items.Count;
        double slot = cw / cnt;
        double bw = Math.Min(slot * 0.65, MaxBarThickness);

        for (int i = 0; i < cnt; i++)
        {
            var it = items[i];
            double bh = Math.Max(it.Value / maxVal * ch, 2);
            double x = left + i * slot + (slot - bw) / 2;
            double y = top + ch - bh;

            var brush = it.Brush ?? defaultBrush ?? palette[i % palette.Length];
            var rect = ChartGeometry.DrawRect(x, y, bw, bh, brush, BarCornerRadius);
            _canvas!.Children.Add(rect);
            GrowIn(rect, top + ch, ChartAnimationType.Up, i);

            if (ShowValues)
            {
                var lbl = CreateLabel(FormatValue(it.Value), x + bw / 2, y - 15, 10, ValueInkBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
            if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
            {
                var lbl = CreateLabel(it.Label, x + bw / 2, h - bottom + 6, 10, textBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
        }
    }

    private void RenderBar(Brush[] palette, Brush defaultBrush)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double maxVal = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double left = ShowAxisLabels ? 80 : 30, right = 40;
        double cw = Math.Max(10, w - left - right);
        double slot = h / Math.Max(1, items.Count);
        double bh = Math.Min(slot * 0.65, MaxBarThickness);

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double bw = Math.Max(it.Value / maxVal * cw, 2);
            double x = left;
            double y = i * slot + (slot - bh) / 2;

            var brush = it.Brush ?? defaultBrush ?? palette[i % palette.Length];
            var rect = ChartGeometry.DrawRect(x, y, bw, bh, brush, BarCornerRadius);
            _canvas!.Children.Add(rect);
            GrowIn(rect, x, ChartAnimationType.Right, i);

            if (ShowValues)
            {
                var lbl = CreateLabel(FormatValue(it.Value), x + bw + 5, y + bh / 2 - 7, 10, ValueInkBrush, TextAlignment.Left);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
            if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
            {
                var lbl = CreateLabel(it.Label, left - 6, y + bh / 2 - 7, 10, textBrush, TextAlignment.Right);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
        }
    }

    private void RenderGroupedColumn(Brush[] palette)
    {
        var series = GetSeries();
        if (series.Count == 0) return;
        int cats = series[0].Values?.Count ?? 0;
        if (cats == 0) return;

        double maxVal = series.SelectMany(s => s.Values ?? Array.Empty<double>()).DefaultIfEmpty(1).Max();
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double legendH = DrawLegend(series, w);
        double bottom = ShowAxisLabels ? 28 : 6, top = (ShowValues ? 20 : 6) + legendH;
        double left = ShowGridLines ? YAxisLabelWidth : 0;
        double cw = w - left;
        double ch = h - top - bottom;
        if (ch <= 0 || cw <= 0) return;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        if (ShowGridLines)
            DrawCartesianGrid(left, top, cw, ch, 0, maxVal, ValueStringFormat);

        double slot = cw / cats;
        int nSer = series.Count;
        double bw = Math.Min(slot * 0.8 / nSer, MaxBarThickness);
        double gap = (slot - bw * nSer) / (nSer + 1);
        var rx = new CornerRadius(Math.Min(2, BarCornerRadius.TopLeft));

        var catLabels = series[0].Labels;
        var interactiveElements = new List<UIElement>();

        for (int si = 0; si < nSer; si++)
        {
            var s = series[si];
            var vals = s.Values ?? Array.Empty<double>();
            var brush = s.Brush ?? palette[si % palette.Length];

            for (int ci = 0; ci < cats && ci < vals.Count; ci++)
            {
                double v = vals[ci];
                double bh = Math.Max(v / maxVal * ch, 2);
                double x = left + ci * slot + gap + si * (bw + gap);
                double y = top + ch - bh;
                var rect = ChartGeometry.DrawRect(x, y, bw, bh, brush, rx);
                _canvas!.Children.Add(rect);
                interactiveElements.Add(rect);
                GrowIn(rect, top + ch, ChartAnimationType.Up, ci * nSer + si);

                if (ShowValues && bw >= 12)
                {
                    var lbl = CreateLabel(FormatValue(v), x + bw / 2, y - 13, 9, ValueInkBrush);
                    _canvas.Children.Add(lbl); FadeIn(lbl, ci * nSer + si, 200);
                }
            }
        }

        // Setup hover animations for bars (vertical bars: bottom-center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.BottomCenter);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }

        if (ShowAxisLabels && catLabels != null)
            for (int ci = 0; ci < cats && ci < catLabels.Count; ci++)
            {
                if (string.IsNullOrEmpty(catLabels[ci])) continue;
                var lbl = CreateLabel(catLabels[ci], left + ci * slot + slot / 2, h - bottom + 6, 10, textBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, ci, 100);
            }
    }

    private void RenderStackedColumn(Brush[] palette, bool hundredPercent)
    {
        var series = GetSeries();
        if (series.Count == 0) return;
        int cats = series[0].Values?.Count ?? 0;
        if (cats == 0) return;

        double maxTotal = 0;
        for (int ci = 0; ci < cats; ci++)
        {
            double t = 0;
            foreach (var s in series)
                if (s.Values != null && ci < s.Values.Count) t += Math.Max(0, s.Values[ci]);
            maxTotal = Math.Max(maxTotal, t);
        }
        if (!NumericMath.IsFinite(maxTotal) || maxTotal <= 0) maxTotal = 1;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double legendH = DrawLegend(series, w);
        double bottom = ShowAxisLabels ? 28 : 6, top = (ShowValues ? 20 : 6) + legendH;
        double left = ShowGridLines ? YAxisLabelWidth : 0;
        double cw = w - left;
        double ch = h - top - bottom;
        if (ch <= 0 || cw <= 0) return;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        if (ShowGridLines)
            DrawCartesianGrid(left, top, cw, ch, 0, maxTotal, ValueStringFormat, hundredPercent);

        double slot = cw / cats;
        double bw = Math.Min(slot * 0.7, MaxBarThickness);
        var rx = new CornerRadius(Math.Min(1, BarCornerRadius.TopLeft));
        var catLabels = series[0].Labels;
        var interactiveElements = new List<UIElement>();

        for (int ci = 0; ci < cats; ci++)
        {
            double total = 0;
            foreach (var s in series)
                if (s.Values != null && ci < s.Values.Count) total += Math.Max(0, s.Values[ci]);

            double scale = hundredPercent ? ch : total / maxTotal * ch;
            double yBase = top + ch;
            double x = left + ci * slot + (slot - bw) / 2;

            for (int si = 0; si < series.Count; si++)
            {
                var s = series[si];
                if (s.Values == null || ci >= s.Values.Count) continue;
                double v = Math.Max(0, s.Values[ci]);
                double hNorm = total > 0 ? v / total * scale : 0;
                if (hNorm <= 0) continue;

                double y = yBase - hNorm;
                var brush = s.Brush ?? palette[si % palette.Length];
                var rect = ChartGeometry.DrawRect(x, y, bw, hNorm, brush, rx);
                _canvas!.Children.Add(rect);
                interactiveElements.Add(rect);
                GrowIn(rect, top + ch, ChartAnimationType.Up, ci * series.Count + si);

                if (ShowValues && hNorm >= 13)
                {
                    var lbl = CreateLabel(FormatValue(v), x + bw / 2, y + hNorm / 2 - 6.5, 9, Brushes.White);
                    lbl.FontWeight = FontWeights.SemiBold;
                    _canvas.Children.Add(lbl); FadeIn(lbl, ci * series.Count + si, 200);
                }
                yBase = y;
            }

            if (ShowValues && !hundredPercent && total > 0)
            {
                var lbl = CreateLabel(FormatValue(total), x + bw / 2, top + ch - scale - 14, 9.5, ValueInkBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, ci, 200);
            }

            if (ShowAxisLabels && catLabels != null && ci < catLabels.Count && !string.IsNullOrEmpty(catLabels[ci]))
            {
                var lbl = CreateLabel(catLabels[ci], x + bw / 2, h - bottom + 6, 10, textBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, ci, 100);
            }
        }

        // Setup hover animations for stacked columns (vertical bars: bottom-center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.BottomCenter);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderStackedBar(Brush[] palette)
    {
        var series = GetSeries();
        if (series.Count == 0) return;
        int cats = series[0].Values?.Count ?? 0;
        if (cats == 0) return;

        double maxTotal = 0;
        for (int ci = 0; ci < cats; ci++)
        {
            double t = 0;
            foreach (var s in series)
                if (s.Values != null && ci < s.Values.Count) t += Math.Max(0, s.Values[ci]);
            maxTotal = Math.Max(maxTotal, t);
        }
        if (!NumericMath.IsFinite(maxTotal) || maxTotal <= 0) maxTotal = 1;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double left = ShowAxisLabels ? 80 : 30, right = 12;
        double cw = Math.Max(10, w - left - right);
        double slot = h / Math.Max(1, cats);
        double bh = Math.Min(slot * 0.7, MaxBarThickness);
        const double segGap = 2;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var catLabels = series[0].Labels;
        var interactiveElements = new List<UIElement>();

        for (int ci = 0; ci < cats; ci++)
        {
            double xBase = left;
            double y = ci * slot + (slot - bh) / 2;
            for (int si = 0; si < series.Count; si++)
            {
                var s = series[si];
                if (s.Values == null || ci >= s.Values.Count) continue;
                double v = Math.Max(0, s.Values[ci]);
                if (v <= 0) continue;
                double bw = Math.Max(v / maxTotal * cw - segGap, 2);
                var brush = s.Brush ?? palette[si % palette.Length];
                var rect = ChartGeometry.DrawRect(xBase, y, bw, bh, brush, new CornerRadius(2));
                _canvas!.Children.Add(rect);
                interactiveElements.Add(rect);
                GrowIn(rect, xBase, ChartAnimationType.Right, ci * series.Count + si);

                if (ShowValues && bw >= 26)
                {
                    var lbl = CreateLabel(FormatValue(v), xBase + bw / 2, y + bh / 2 - 6.5, 9, Brushes.White);
                    lbl.FontWeight = FontWeights.SemiBold;
                    _canvas.Children.Add(lbl); FadeIn(lbl, ci * series.Count + si, 200);
                }
                xBase += bw + segGap;
            }

            if (ShowAxisLabels && catLabels != null && ci < catLabels.Count && !string.IsNullOrEmpty(catLabels[ci]))
            {
                var lbl = CreateLabel(catLabels[ci], left - 6, y + bh / 2 - 7, 10, textBrush, TextAlignment.Right);
                _canvas.Children.Add(lbl); FadeIn(lbl, ci, 100);
            }
        }

        // Setup hover animations for stacked bars (horizontal bars: left-center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.LeftCenter);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderLollipop(Brush[] palette, Brush defaultBrush)
    {
        var items = GetItems();
        if (items.Count == 0) return;
        if (items.Count > MaximumRenderedItems) items = ChartRenderHelper.SampleEvenly(items, MaximumRenderedItems);

        double maxVal = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = ShowAxisLabels ? 28 : 6, top = ShowValues ? 24 : 6;
        double left = ShowGridLines ? YAxisLabelWidth : 0;
        double cw = w - left;
        double ch = h - top - bottom;
        if (ch <= 0 || cw <= 0) return;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        if (ShowGridLines)
            DrawCartesianGrid(left, top, cw, ch, 0, maxVal, ValueStringFormat);

        int cnt = items.Count;
        double slot = cw / cnt;
        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < cnt; i++)
        {
            var it = items[i];
            double bh = Math.Max(it.Value / maxVal * ch, 2);
            double x = left + i * slot + slot / 2;
            double y = top + ch - bh;

            var brush = it.Brush ?? defaultBrush ?? palette[i % palette.Length];
            var line = ChartGeometry.DrawLine(x, top + ch, x, y, brush, 2);
            _canvas!.Children.Add(line);
            var dot = new Ellipse { Width = 12, Height = 12, Fill = brush };
            Canvas.SetLeft(dot, x - 6); Canvas.SetTop(dot, y - 6);
            _canvas.Children.Add(dot);
            interactiveElements.Add(dot);
            FadeIn(line, i); FadeIn(dot, i);

            if (ShowValues)
            {
                var lbl = CreateLabel(FormatValue(it.Value), x, y - 18, 10, ValueInkBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
            if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
            {
                var lbl = CreateLabel(it.Label, x, h - bottom + 6, 10, textBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
        }

        // Setup hover animations for lollipop dots (circles <= 9px would use Center, but these are 12px so use Center with scale 1.08)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderDotPlot(Brush[] palette, Brush defaultBrush)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double maxVal = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double left = ShowAxisLabels ? 80 : 30, right = 40;
        double cw = Math.Max(10, w - left - right);
        double slot = h / Math.Max(1, items.Count);

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var gridBrush = GetThemeBrush("BorderBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));

        // Thang x theo [min, max] để giá trị âm vẫn nằm trong plot.
        var (minV, maxRangeV) = SafeRange(items.Select(i => i.Value));
        double range = maxRangeV - minV;

        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double y = i * slot + slot / 2;
            double x = left + (it.Value - minV) / range * cw;

            if (ShowGridLines)
                _canvas!.Children.Add(ChartGeometry.DrawLine(left, y, left + cw, y, gridBrush, 1));

            var brush = it.Brush ?? defaultBrush ?? palette[i % palette.Length];
            var dot = new Ellipse { Width = 12, Height = 12, Fill = brush };
            Canvas.SetLeft(dot, x - 6); Canvas.SetTop(dot, y - 6);
            _canvas.Children.Add(dot);
            interactiveElements.Add(dot);
            FadeIn(dot, i);

            if (ShowValues)
            {
                var lbl = CreateLabel(FormatValue(it.Value), x + 9, y - 7, 10, ValueInkBrush, TextAlignment.Left);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
            if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
            {
                var lbl = CreateLabel(it.Label, left - 6, y - 7, 10, textBrush, TextAlignment.Right);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
        }

        // Setup hover animations for dots (circles: Center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderDumbbell(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count < 2) return;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var gridBrush = GetThemeBrush("BorderBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double left = ShowAxisLabels ? 80 : 30, right = 44;
        double cw = Math.Max(10, w - left - right);
        int rows = (items.Count - 1) / 2;
        double slot = h / Math.Max(1, rows);

        double maxV = items.Max(i => Math.Abs(i.Value));
        if (!NumericMath.IsFinite(maxV) || maxV <= 0) maxV = 1;

        var interactiveElements = new List<UIElement>();

        for (int r = 0; r < rows; r++)
        {
            var a = items[r * 2]; var b = items[r * 2 + 1];
            double y = r * slot + slot / 2;
            double xa = left + a.Value / maxV * cw;
            double xb = left + b.Value / maxV * cw;
            double xMin = Math.Min(xa, xb), xMax = Math.Max(xa, xb);

            if (ShowGridLines)
                _canvas!.Children.Add(ChartGeometry.DrawLine(left, y, left + cw, y, gridBrush, 1));

            var line = ChartGeometry.DrawLine(xMin, y, xMax, y, gridBrush, 4);
            _canvas.Children.Add(line);
            var dotA = new Ellipse { Width = 12, Height = 12, Fill = a.Brush ?? palette[0] };
            Canvas.SetLeft(dotA, xa - 6); Canvas.SetTop(dotA, y - 6);
            _canvas.Children.Add(dotA);
            interactiveElements.Add(dotA);
            var dotB = new Ellipse { Width = 12, Height = 12, Fill = b.Brush ?? palette[1] };
            Canvas.SetLeft(dotB, xb - 6); Canvas.SetTop(dotB, y - 6);
            _canvas.Children.Add(dotB);
            interactiveElements.Add(dotB);
            FadeIn(line, r); FadeIn(dotA, r); FadeIn(dotB, r);

            if (ShowValues)
            {
                bool aFirst = xa <= xb;
                var lblA = CreateLabel(FormatValue(a.Value), aFirst ? xa - 10 : xa + 10, y - 7, 9.5, ValueInkBrush,
                    aFirst ? TextAlignment.Right : TextAlignment.Left);
                var lblB = CreateLabel(FormatValue(b.Value), aFirst ? xb + 10 : xb - 10, y - 7, 9.5, ValueInkBrush,
                    aFirst ? TextAlignment.Left : TextAlignment.Right);
                _canvas.Children.Add(lblA); _canvas.Children.Add(lblB);
                FadeIn(lblA, r, 200); FadeIn(lblB, r, 200);
            }
            if (ShowAxisLabels && !string.IsNullOrEmpty(a.Label))
            {
                var lbl = CreateLabel(a.Label, left - 6, y - 7, 10, textBrush, TextAlignment.Right);
                _canvas.Children.Add(lbl); FadeIn(lbl, r, 100);
            }
        }

        // Setup hover animations for dumbbell dots (circles: Center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderBullet(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double left = ShowAxisLabels ? 80 : 30, right = 12;
        double cw = Math.Max(10, w - left - right);
        double slot = h / Math.Max(1, items.Count);
        double bandH = Math.Min(slot * 0.6, 22);
        double barH = Math.Min(8, bandH);

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        double maxV = items.Max(i => Math.Abs(i.Value));
        if (!NumericMath.IsFinite(maxV) || maxV <= 0) maxV = 1;

        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double y = i * slot + (slot - bandH) / 2;

            var track = ChartGeometry.DrawRect(left, y, cw, bandH,
                new SolidColorBrush(Color.FromArgb(38, 0x68, 0x6c, 0x76)), new CornerRadius(2));
            _canvas!.Children.Add(track);

            double bw = Math.Max(Math.Abs(it.Value) / maxV * cw, 2);
            double by = i * slot + (slot - barH) / 2;
            var bar = ChartGeometry.DrawRect(left, by, bw, barH, it.Brush ?? palette[0], new CornerRadius(2));
            _canvas.Children.Add(bar);
            interactiveElements.Add(bar);
            GrowIn(bar, left, ChartAnimationType.Right, i);
            FadeIn(track, i);

            if (ShowValues)
            {
                var lbl = CreateLabel(FormatValue(it.Value), left + cw + 4, by + barH / 2 - 7, 9.5, ValueInkBrush, TextAlignment.Left);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
            if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
            {
                var lbl = CreateLabel(it.Label, left - 6, i * slot + slot / 2 - 7, 10, textBrush, TextAlignment.Right);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
        }

        // Setup hover animations for bullet bars (horizontal bars: left-center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.LeftCenter);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderDivergingBar(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double labelGutter = ShowAxisLabels ? 80 : 12;
        double midX = labelGutter + (w - labelGutter) / 2;
        double halfSpan = (w - labelGutter) / 2 - 30;
        double slot = h / Math.Max(1, items.Count);
        double bh = Math.Min(slot * 0.65, MaxBarThickness);

        var posBrush = palette[0]; var negBrush = palette[7];
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);

        double maxAbs = items.Max(i => Math.Abs(i.Value));
        if (!NumericMath.IsFinite(maxAbs) || maxAbs <= 0) maxAbs = 1;

        _canvas!.Children.Add(ChartGeometry.DrawLine(midX, 4, midX, h - 4, textBrush, 1));

        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double bw = Math.Abs(it.Value) / maxAbs * halfSpan;
            double y = i * slot + (slot - bh) / 2;
            bool positive = it.Value >= 0;
            var rect = ChartGeometry.DrawRect(positive ? midX : midX - bw, y, bw, bh,
                positive ? posBrush : negBrush, new CornerRadius(3));
            _canvas.Children.Add(rect);
            interactiveElements.Add(rect);
            GrowIn(rect, positive ? midX : midX - bw, positive ? ChartAnimationType.Right : ChartAnimationType.Left, i);

            if (ShowValues)
            {
                string text = (positive ? "+" : "") + FormatValue(it.Value);
                var lbl = CreateLabel(text, positive ? midX + bw + 5 : midX - bw - 5, y + bh / 2 - 7, 9.5,
                    ValueInkBrush, positive ? TextAlignment.Left : TextAlignment.Right);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
            if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
            {
                var lbl = CreateLabel(it.Label, labelGutter - 6, y + bh / 2 - 7, 10, textBrush, TextAlignment.Right);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
        }

        // Setup hover animations for diverging bars (horizontal bars: left-center for positive, right-center for negative)
        foreach (var el in interactiveElements)
        {
            // We can't easily determine positive/negative here, so use LeftCenter as default
            // The template uses hbr for right-origin and hbl for left-origin
            SetupHoverAnimation(el, ChartHoverOrigin.LeftCenter);
        }

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderWaterfall(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = ShowAxisLabels ? 28 : 6, top = ShowValues ? 24 : 6;
        double left = ShowGridLines ? YAxisLabelWidth : 0;
        double cw = w - left;
        double ch = h - top - bottom;
        if (ch <= 0 || cw <= 0) return;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);

        // Cumulative scale: chạy từ 0, nhận min/max của cả đường chạy cộng dồn.
        double running = 0, minRun = 0, maxRun = 0;
        var runs = new List<(double Start, double End)>(items.Count);
        foreach (var it in items)
        {
            double start = running;
            running += it.Value;
            runs.Add((start, running));
            minRun = Math.Min(minRun, Math.Min(start, running));
            maxRun = Math.Max(maxRun, Math.Max(start, running));
        }
        double range = maxRun - minRun;
        if (!NumericMath.IsFinite(range) || range <= 0) range = 1;

        if (ShowGridLines)
            DrawCartesianGrid(left, top, cw, ch, minRun, maxRun, ValueStringFormat);

        double YOf(double v) => top + ch - (v - minRun) / range * ch;

        int cnt = items.Count;
        double slot = cw / cnt;
        double bw = Math.Min(slot * 0.7, MaxBarThickness);

        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < cnt; i++)
        {
            var it = items[i];
            var (start, end) = runs[i];
            double yTop = YOf(Math.Max(start, end));
            double yBottom = YOf(Math.Min(start, end));
            double bh = Math.Max(yBottom - yTop, 2);
            double x = left + i * slot + (slot - bw) / 2;

            var brush = i == 0 || it.Value == 0 ? palette[0] : (it.Value > 0 ? UpBrush : DownBrush);
            var rect = ChartGeometry.DrawRect(x, yTop, bw, bh, brush, new CornerRadius(2));
            _canvas!.Children.Add(rect);
            interactiveElements.Add(rect);
            GrowIn(rect, YOf(minRun), ChartAnimationType.Up, i);

            if (ShowValues)
            {
                string text = i == 0 || it.Value == 0 ? FormatValue(end) : (it.Value > 0 ? "+" : "") + FormatValue(it.Value);
                var lbl = CreateLabel(text, x + bw / 2, yTop - 14, 9.5, ValueInkBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
            if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
            {
                var lbl = CreateLabel(it.Label, x + bw / 2, h - bottom + 6, 10, textBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
        }

        // Setup hover animations for waterfall bars (vertical bars: bottom-center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.BottomCenter);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderPareto(Brush[] palette)
    {
        var items = GetItems().OrderByDescending(x => x.Value).ToList();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = ShowAxisLabels ? 28 : 6, top = ShowValues ? 24 : 6;
        double left = ShowGridLines ? YAxisLabelWidth : 0;
        double cw = w - left;
        double ch = h - top - bottom;
        if (ch <= 0 || cw <= 0) return;

        var barBrush = palette[0]; var lineBrush = palette[1];
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);

        if (ShowGridLines)
            DrawCartesianGrid(left, top, cw, ch, 0, items.Max(i => i.Value), ValueStringFormat);

        double sum = items.Sum(x => x.Value);
        if (!NumericMath.IsFinite(sum) || sum <= 0) sum = 1;

        int cnt = items.Count;
        double slot = cw / cnt;
        double bw = Math.Min(slot * 0.6, MaxBarThickness);

        double cum = 0;
        var pts = new List<Point>();
        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < cnt; i++)
        {
            var it = items[i];
            double v = it.Value;
            double bh = Math.Max(v / items.Max(x => x.Value) * ch, 2);
            double x = left + i * slot + slot / 2;
            double y = top + ch - bh;
            var rect = ChartGeometry.DrawRect(x - bw / 2, y, bw, bh, barBrush, new CornerRadius(3));
            _canvas!.Children.Add(rect); 
            interactiveElements.Add(rect);
            GrowIn(rect, top + ch, ChartAnimationType.Up, i);
            cum += v;
            double cumRatio = NumericMath.Clamp(sum > 0 ? cum / sum : 0, 0, 1);
            double py = top + ch - cumRatio * ch;
            pts.Add(new Point(x, py));

            if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
            {
                var lbl = CreateLabel(it.Label, x, h - bottom + 6, 10, textBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
        }

        var geom = new PathGeometry();
        var fig = new PathFigure { StartPoint = pts[0], IsClosed = false, IsFilled = false };
        for (int i = 1; i < pts.Count; i++) fig.Segments.Add(new LineSegment(pts[i], true));
        geom.Figures.Add(fig);
        var path = new Path { Data = geom, Stroke = lineBrush, StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        _canvas.Children.Add(path); FadeIn(path, 0, 150);

        foreach (var pt in pts)
        {
            var marker = new Ellipse { Width = 6, Height = 6, Fill = lineBrush };
            Canvas.SetLeft(marker, pt.X - 3); Canvas.SetTop(marker, pt.Y - 3);
            _canvas.Children.Add(marker);
            interactiveElements.Add(marker);
        }

        // Setup hover animations for pareto bars (vertical bars: bottom-center origin) and markers (circles: center origin)
        foreach (var el in interactiveElements)
        {
            if (el is Rectangle)
                SetupHoverAnimation(el, ChartHoverOrigin.BottomCenter);
            else if (el is Ellipse)
                SetupHoverAnimation(el, ChartHoverOrigin.Center);
        }

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderRadialBar(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        if (w <= 0 || h <= 0) return;
        double cx = w / 2, cy = h / 2;
        double rOuter = Math.Min(w, h) / 2 - 12;
        if (rOuter <= 10) return;
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var trackBrush = GetThemeBrush("BorderBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));

        double maxVal = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        int rings = Math.Min(items.Count, 5);
        double ringThickness = Math.Min(12, (rOuter - 8) / rings - 4);
        if (ringThickness < 4) ringThickness = 4;

        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < rings; i++)
        {
            var it = items[i];
            double r = rOuter - i * (ringThickness + 5);
            if (r <= ringThickness) break;

            var track = ChartGeometry.DrawArc(new Point(cx, cy), r, -90, 360, trackBrush, ringThickness);
            _canvas!.Children.Add(track); FadeIn(track, i);

            double ratio = NumericMath.Clamp(it.Value / maxVal, 0, 1);
            var brush = it.Brush ?? palette[i % palette.Length];
            if (ratio > 0)
            {
                var prog = ChartGeometry.DrawArc(new Point(cx, cy), r, -90, ratio * 360, brush, ringThickness);
                _canvas.Children.Add(prog);
                interactiveElements.Add(prog);
                GrowArcIn(prog, cx, cy, i);
            }

            if (ShowValues)
            {
                var lbl = CreateLabel(FormatValue(it.Value), cx, cy - r - ringThickness / 2 - 6, 9, textBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
        }

        // Setup hover animations for radial bars (arcs: center origin with scale)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void GrowArcIn(Path path, double cx, double cy, int index)
    {
        if (AnimationDuration <= 0) return;
        var scale = new ScaleTransform(0, 0) { CenterX = cx, CenterY = cy };
        path.RenderTransform = scale;
        var animX = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(AnimationDuration))
        { BeginTime = TimeSpan.FromMilliseconds(index * 60), EasingFunction = ZidimiAnimationTiming.EnterEasing };
        var animY = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(AnimationDuration))
        { BeginTime = TimeSpan.FromMilliseconds(index * 60), EasingFunction = ZidimiAnimationTiming.EnterEasing };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animX);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animY);
    }

    private PathGeometry BuildArcSegment(double cx, double cy, double r0, double r1, double startDeg, double sweepDeg)
    {
        double sa = startDeg * Math.PI / 180;
        double ea = (startDeg + sweepDeg) * Math.PI / 180;
        bool large = sweepDeg > 180;

        Point p00 = new(cx + r0 * Math.Cos(sa), cy + r0 * Math.Sin(sa));
        Point p01 = new(cx + r0 * Math.Cos(ea), cy + r0 * Math.Sin(ea));
        Point p10 = new(cx + r1 * Math.Cos(sa), cy + r1 * Math.Sin(sa));
        Point p11 = new(cx + r1 * Math.Cos(ea), cy + r1 * Math.Sin(ea));

        var fig = new PathFigure { StartPoint = p10, IsClosed = true, IsFilled = true };
        fig.Segments.Add(new ArcSegment(p11, new Size(r1, r1), 0, large, SweepDirection.Clockwise, true));
        fig.Segments.Add(new LineSegment(p01, true));
        fig.Segments.Add(new ArcSegment(p00, new Size(r0, r0), 0, large, SweepDirection.Counterclockwise, true));
        fig.Segments.Add(new LineSegment(p10, true));
        var geom = new PathGeometry(); geom.Figures.Add(fig);
        return geom;
    }

    private void RenderPolarArea(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;
        double maxR = Math.Min(w, h) / 2 - 20;
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);

        double maxVal = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        double angleStep = 360.0 / items.Count;
        double start = StartAngle;

        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double r = Math.Max(0, it.Value) / maxVal * maxR;
            double sweep = angleStep;
            var geom = BuildArcSegment(cx, cy, 0, r, start, sweep);
            var path = new Path
            {
                Data = geom,
                Fill = (it.Brush ?? palette[i % palette.Length]) is SolidColorBrush sb ? WithOpacity(sb, 0.9) : it.Brush ?? palette[i % palette.Length],
                Stroke = Brushes.White,
                StrokeThickness = 1.5,
                StrokeLineJoin = PenLineJoin.Round
            };
            _canvas!.Children.Add(path); 
            interactiveElements.Add(path);
            FadeIn(path, i);
            start += sweep;
        }

        // Setup hover animations for polar area slices (pie-like: PieSlice origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.PieSlice, cx, cy);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private static SolidColorBrush WithOpacity(SolidColorBrush brush, double opacity)
    {
        var c = brush.Color;
        c.A = (byte)Math.Round(255 * opacity);
        var clone = new SolidColorBrush(c);
        clone.Freeze();
        return clone;
    }

    private void RenderRadar(Brush[] palette)
    {
        var series = GetSeries();
        if (series.Count == 0) return;
        int axes = series[0].Values?.Count ?? 0;
        if (axes == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;
        double r = Math.Min(w, h) / 2 - 40;
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var gridBrush = GetThemeBrush("BorderBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));

        double maxVal = series.SelectMany(s => s.Values ?? Array.Empty<double>()).DefaultIfEmpty(1).Max();
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        for (int level = 1; level <= 4; level++)
        {
            var pts = new List<Point>();
            double lvlR = r * level / 4.0;
            for (int a = 0; a < axes; a++)
            {
                double ang = (StartAngle + a * 360.0 / axes) * Math.PI / 180;
                pts.Add(new Point(cx + lvlR * Math.Cos(ang), cy + lvlR * Math.Sin(ang)));
            }
            var geom = new PathGeometry();
            var fig = new PathFigure { StartPoint = pts[0], IsClosed = true, IsFilled = false };
            for (int i = 1; i < pts.Count; i++) fig.Segments.Add(new LineSegment(pts[i], true));
            geom.Figures.Add(fig);
            var poly = new Path { Data = geom, Stroke = gridBrush, StrokeThickness = 1 };
            _canvas!.Children.Add(poly);
        }

        for (int a = 0; a < axes; a++)
        {
            double ang = (StartAngle + a * 360.0 / axes) * Math.PI / 180;
            var line = ChartGeometry.DrawLine(cx, cy, cx + r * Math.Cos(ang), cy + r * Math.Sin(ang), gridBrush, 1);
            _canvas.Children.Add(line);
        }

        var interactiveElements = new List<UIElement>();

        for (int si = 0; si < series.Count; si++)
        {
            var s = series[si];
            var vals = s.Values ?? Array.Empty<double>();
            var pts = new List<Point>();
            for (int a = 0; a < axes && a < vals.Count; a++)
            {
                double ang = (StartAngle + a * 360.0 / axes) * Math.PI / 180;
                double nr = vals[a] / maxVal * r;
                pts.Add(new Point(cx + nr * Math.Cos(ang), cy + nr * Math.Sin(ang)));
            }
            var geom = new PathGeometry();
            var fig = new PathFigure { StartPoint = pts[0], IsClosed = true, IsFilled = true };
            for (int i = 1; i < pts.Count; i++) fig.Segments.Add(new LineSegment(pts[i], true));
            geom.Figures.Add(fig);
            var path = new Path { Data = geom, Fill = (s.Brush ?? palette[si % palette.Length]).Clone(), Opacity = 0.2 };
            path.Fill?.Freeze();
            _canvas.Children.Add(path); 
            interactiveElements.Add(path);
            FadeIn(path, si);

            var geom2 = new PathGeometry();
            var fig2 = new PathFigure { StartPoint = pts[0], IsClosed = true, IsFilled = false };
            for (int i = 1; i < pts.Count; i++) fig2.Segments.Add(new LineSegment(pts[i], true));
            geom2.Figures.Add(fig2);
            var path2 = new Path { Data = geom2, Stroke = s.Brush ?? palette[si % palette.Length], StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round };
            _canvas.Children.Add(path2);
        }

        // Setup hover animations for radar areas (pie-like: PieSlice origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.PieSlice, cx, cy);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderParallelCoordinates(Brush[] palette)
    {
        var series = GetSeries();
        if (series.Count == 0) return;
        int dims = series[0].Values?.Count ?? 0;
        if (dims == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double left = 40, right = 40;
        double slot = (w - left - right) / Math.Max(1, dims - 1);
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var gridBrush = GetThemeBrush("BorderBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));

        for (int d = 0; d < dims; d++)
        {
            double x = left + d * slot;
            _canvas!.Children.Add(ChartGeometry.DrawLine(x, 20, x, h - 20, gridBrush, 1));
        }

        double[] mins = new double[dims], maxs = new double[dims];
        for (int d = 0; d < dims; d++)
        {
            mins[d] = series.Min(s => s.Values != null && d < s.Values.Count ? s.Values[d] : 0);
            maxs[d] = series.Max(s => s.Values != null && d < s.Values.Count ? s.Values[d] : 1);
            if (maxs[d] == mins[d]) maxs[d] = mins[d] + 1;
        }

        for (int si = 0; si < series.Count; si++)
        {
            var s = series[si];
            var vals = s.Values ?? Array.Empty<double>();
            var pts = new List<Point>();
            for (int d = 0; d < dims && d < vals.Count; d++)
            {
                double x = left + d * slot;
                double norm = (vals[d] - mins[d]) / (maxs[d] - mins[d]);
                double y = h - 20 - norm * (h - 40);
                pts.Add(new Point(x, y));
            }
            var geom = new PathGeometry();
            var fig = new PathFigure { StartPoint = pts[0], IsClosed = false, IsFilled = false };
            for (int i = 1; i < pts.Count; i++) fig.Segments.Add(new LineSegment(pts[i], true));
            geom.Figures.Add(fig);
            var path = new Path { Data = geom, Stroke = s.Brush ?? palette[si % palette.Length], StrokeThickness = 1.5 };
            _canvas.Children.Add(path); FadeIn(path, si);
        }
    }

    private void RenderPictogram()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double total = items.Sum(i => i.Value);
        if (!NumericMath.IsFinite(total) || total <= 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int cols = 10, rows = 10;
        double cw = w / cols, ch = h / rows;
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        int idx = 0;

        for (int i = 0; i < items.Count; i++)
        {
            int count = (int)Math.Round(items[i].Value / total * 100);
            var brush = items[i].Brush ?? DefaultPalette()[i % DefaultPalette().Length];
            for (int c = 0; c < count; c++)
            {
                int col = idx % cols;
                int row = idx / cols;
                if (row >= rows) break;
                var rect = new Rectangle { Width = cw * 0.6, Height = ch * 0.6, Fill = brush, RadiusX = 4, RadiusY = 4 };
                Canvas.SetLeft(rect, col * cw + cw * 0.2);
                Canvas.SetTop(rect, row * ch + ch * 0.2);
                _canvas!.Children.Add(rect); FadeIn(rect, idx);
                idx++;
            }
        }
    }

    private void RenderSlope(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double leftX = w * 0.25, rightX = w * 0.75;
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var gridBrush = GetThemeBrush("BorderBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));
        double maxVal = items.Max(i => Math.Abs(i.Value));
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        _canvas!.Children.Add(ChartGeometry.DrawLine(leftX, 10, leftX, h - 10, gridBrush, 1));
        _canvas.Children.Add(ChartGeometry.DrawLine(rightX, 10, rightX, h - 10, gridBrush, 1));

        int rows = (items.Count - 1) / 2;
        double slot = (h - 30) / Math.Max(1, rows);

        for (int r = 0; r < rows; r++)
        {
            var a = items[r * 2]; var b = items[r * 2 + 1];
            double ay = 25 + slot / 2 + r * slot + (0.5 - a.Value / maxVal * 0.5) * (slot * 0.9);
            double by = 25 + slot / 2 + r * slot + (0.5 - b.Value / maxVal * 0.5) * (slot * 0.9);
            var brush = a.Brush ?? palette[r % palette.Length];
            var line = ChartGeometry.DrawLine(leftX, ay, rightX, by, brush, 2.5);
            _canvas.Children.Add(line); FadeIn(line, r);

            foreach (var (x, y) in new[] { (leftX, ay), (rightX, by) })
            {
                var dot = new Ellipse { Width = 8, Height = 8, Fill = brush };
                Canvas.SetLeft(dot, x - 4); Canvas.SetTop(dot, y - 4);
                _canvas.Children.Add(dot); FadeIn(dot, r);
            }

            if (ShowValues)
            {
                var l1 = CreateLabel(FormatValue(a.Value), leftX - 8, ay - 7, 9.5, ValueInkBrush, TextAlignment.Right);
                var l2 = CreateLabel(FormatValue(b.Value), rightX + 8, by - 7, 9.5, ValueInkBrush, TextAlignment.Left);
                _canvas.Children.Add(l1); _canvas.Children.Add(l2);
                FadeIn(l1, r, 200); FadeIn(l2, r, 200);
            }
            if (ShowAxisLabels && !string.IsNullOrEmpty(a.Label))
            {
                var lbl = CreateLabel(a.Label, leftX - 8, ay + 8, 9.5, textBrush, TextAlignment.Right);
                _canvas.Children.Add(lbl); FadeIn(lbl, r, 100);
            }
        }
    }

    // ================== NHÓM 2: XU HƯỚNG & THỜI GIAN ==================

    private void RenderLine(bool spline, Brush[] palette)
    {
        var series = GetSeries();
        if (series.Count == 0) series.Add(new ChartSeries("S1", GetValues()));
        if (series[0].Values == null || series[0].Values.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = ShowAxisLabels ? 28 : 6, top = ShowValues ? 24 : 6;
        double left = ShowGridLines ? YAxisLabelWidth : 0;
        double right = 6; // chừa chỗ cho chấm cuối không tràn biên phải
        double cw = w - left - right;
        double ch = h - top - bottom;
        if (ch <= 0 || cw <= 0) return;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var (dataMin, dataMax) = SafeRange(series.SelectMany(s => s.Values ?? Array.Empty<double>()));
        double scaleMin = Math.Min(0, dataMin);
        double span = dataMax - scaleMin;
        if (!NumericMath.IsFinite(span) || span <= 0) span = 1;

        if (ShowGridLines)
            DrawCartesianGrid(left, top, cw, ch, scaleMin, dataMax, ValueStringFormat);

        int ptsCnt = series[0].Values!.Count;
        double slot = cw / Math.Max(1, ptsCnt - 1);

        var xLabels = series[0].Labels;
        bool showPointValues = ShowValues && ptsCnt <= 14;
        bool showPointDots = ptsCnt <= 40;

        for (int si = 0; si < series.Count; si++)
        {
            var s = series[si];
            var vals = s.Values ?? Array.Empty<double>();
            var brush = s.Brush ?? palette[si % palette.Length];

            var pts = new Point[vals.Count];
            for (int i = 0; i < vals.Count; i++)
                pts[i] = new Point(left + i * slot, top + ch - (vals[i] - scaleMin) / span * ch);

            var geom = new PathGeometry();
            var fig = new PathFigure { StartPoint = pts[0], IsClosed = false, IsFilled = false };
            if (spline) AddSplineSegments(fig, pts);
            else for (int i = 1; i < pts.Length; i++) fig.Segments.Add(new LineSegment(pts[i], true));
            geom.Figures.Add(fig);
            var path = new Path { Data = geom, Stroke = brush, StrokeThickness = spline ? 3 : 2, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            _canvas!.Children.Add(path); FadeIn(path, si);

            if (showPointDots)
                for (int i = 0; i < vals.Count; i++)
                {
                    double x = left + i * slot;
                    double y = pts[i].Y;
                    var dot = new Ellipse { Width = 6, Height = 6, Fill = brush };
                    Canvas.SetLeft(dot, x - 3); Canvas.SetTop(dot, y - 3);
                    _canvas.Children.Add(dot); FadeIn(dot, i);

                    if (showPointValues)
                    {
                        var lbl = CreateLabel(FormatValue(vals[i]), x, y - 16, 9.5, ValueInkBrush);
                        _canvas.Children.Add(lbl); FadeIn(lbl, i, 150);
                    }
                }
        }

        if (ShowAxisLabels && xLabels != null)
            for (int i = 0; i < ptsCnt && i < xLabels.Count; i++)
            {
                if (string.IsNullOrEmpty(xLabels[i])) continue;
                var lbl = CreateLabel(xLabels[i], left + i * slot, h - bottom + 6, 10, textBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
    }

    private void RenderSplineArea(Brush[] palette)
    {
        var series = GetSeries();
        if (series.Count == 0) series.Add(new ChartSeries("S1", GetValues()));
        if (series[0].Values == null || series[0].Values.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = ShowAxisLabels ? 28 : 6, top = ShowValues ? 24 : 6;
        double left = ShowGridLines ? YAxisLabelWidth : 0;
        double cw = w - left - 6;
        double ch = h - top - bottom;
        if (ch <= 0 || cw <= 0) return;

        var (dataMin, dataMax) = SafeRange(series.SelectMany(s => s.Values ?? Array.Empty<double>()));
        double scaleMin = Math.Min(0, dataMin);
        double span = dataMax - scaleMin;
        if (!NumericMath.IsFinite(span) || span <= 0) span = 1;

        if (ShowGridLines)
            DrawCartesianGrid(left, top, cw, ch, scaleMin, dataMax, ValueStringFormat);

        int ptsCnt = series[0].Values!.Count;
        double slot = cw / Math.Max(1, ptsCnt - 1);

        for (int si = 0; si < series.Count; si++)
        {
            var s = series[si];
            var vals = s.Values ?? Array.Empty<double>();
            var brush = s.Brush ?? palette[si % palette.Length];

            var pts = new Point[vals.Count];
            for (int i = 0; i < vals.Count; i++)
                pts[i] = new Point(left + i * slot, top + ch - (vals[i] - scaleMin) / span * ch);

            var fillBrush = brush.Clone(); fillBrush.Opacity = 0.35;

            var fillGeom = new PathGeometry();
            var fillFig = new PathFigure { StartPoint = new Point(pts[0].X, top + ch), IsClosed = true, IsFilled = true };
            fillFig.Segments.Add(new LineSegment(pts[0], true));
            AddSplineSegments(fillFig, pts);
            fillFig.Segments.Add(new LineSegment(new Point(pts[^1].X, top + ch), true));
            fillGeom.Figures.Add(fillFig);
            var fillPath = new Path { Data = fillGeom, Fill = fillBrush };
            _canvas!.Children.Add(fillPath); FadeIn(fillPath, si);

            var strokeGeom = new PathGeometry();
            var strokeFig = new PathFigure { StartPoint = pts[0], IsClosed = false, IsFilled = false };
            AddSplineSegments(strokeFig, pts);
            strokeGeom.Figures.Add(strokeFig);
            var strokePath = new Path { Data = strokeGeom, Stroke = brush, StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            _canvas.Children.Add(strokePath);
        }
    }

    /// <summary>
    /// Catmull-Rom → Bezier: đường cong đi qua TẤT CẢ các điểm dữ liệu
    /// (công thức theo Code.dc.html: BezierTo(b + (d-a)/6, d - (e-b)/6, d)).
    /// fig.StartPoint phải là pts[0].
    /// </summary>
    private static void AddSplineSegments(PathFigure fig, Point[] pts)
    {
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Point p0 = i > 0 ? pts[i - 1] : pts[0];
            Point p1 = pts[i];
            Point p2 = pts[i + 1];
            Point p3 = i + 2 < pts.Length ? pts[i + 2] : pts[i + 1];
            Point cp1 = new(p1.X + (p2.X - p0.X) / 6, p1.Y + (p2.Y - p0.Y) / 6);
            Point cp2 = new(p2.X - (p3.X - p1.X) / 6, p2.Y - (p3.Y - p1.Y) / 6);
            fig.Segments.Add(new BezierSegment(cp1, cp2, p2, true));
        }
    }

    private void RenderStepLine(Brush[] palette)
    {
        var series = GetSeries();
        if (series.Count == 0) series.Add(new ChartSeries("S1", GetValues()));
        if (series[0].Values == null || series[0].Values.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = ShowAxisLabels ? 28 : 6, top = ShowValues ? 24 : 6;
        double left = ShowGridLines ? YAxisLabelWidth : 0;
        double cw = w - left - 6;
        double ch = h - top - bottom;
        if (ch <= 0 || cw <= 0) return;

        var (dataMin, dataMax) = SafeRange(series.SelectMany(s => s.Values ?? Array.Empty<double>()));
        double scaleMin = Math.Min(0, dataMin);
        double span = dataMax - scaleMin;
        if (!NumericMath.IsFinite(span) || span <= 0) span = 1;

        if (ShowGridLines)
            DrawCartesianGrid(left, top, cw, ch, scaleMin, dataMax, ValueStringFormat);

        int ptsCnt = series[0].Values!.Count;
        double slot = cw / Math.Max(1, ptsCnt - 1);

        for (int si = 0; si < series.Count; si++)
        {
            var s = series[si];
            var vals = s.Values ?? Array.Empty<double>();
            var brush = s.Brush ?? palette[si % palette.Length];

            var geom = new PathGeometry();
            var fig = new PathFigure { StartPoint = new Point(left, top + ch - (vals[0] - scaleMin) / span * ch), IsClosed = false, IsFilled = false };
            for (int i = 1; i < vals.Count; i++)
            {
                double x = left + i * slot;
                double y = top + ch - (vals[i] - scaleMin) / span * ch;
                fig.Segments.Add(new LineSegment(new Point(x, fig.StartPoint.Y), true));
                fig.Segments.Add(new LineSegment(new Point(x, y), true));
            }
            geom.Figures.Add(fig);
            var path = new Path { Data = geom, Stroke = brush, StrokeThickness = 2.5, StrokeLineJoin = PenLineJoin.Round };
            _canvas!.Children.Add(path); FadeIn(path, si);
        }
    }

    private void RenderMultiLine(Brush[] palette) => RenderLine(false, palette);

    private void RenderArea(Brush[] palette, bool stacked)
    {
        var series = GetSeries();
        if (series.Count == 0) series.Add(new ChartSeries("S1", GetValues()));
        if (series[0].Values == null || series[0].Values.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = ShowAxisLabels ? 28 : 6, top = ShowValues ? 24 : 6;
        double ch = h - top - bottom;
        if (ch <= 0) return;

        int ptsCnt = series[0].Values!.Count;
        double slot = (w - 6) / Math.Max(1, ptsCnt - 1);

        if (stacked)
        {
            // Thang theo tổng tối đa các lớp tại cùng mốc thời gian.
            double maxStack = 0;
            for (int i = 0; i < ptsCnt; i++)
            {
                double t = 0;
                foreach (var s in series)
                    if (s.Values != null && i < s.Values.Count) t += Math.Max(0, s.Values[i]);
                maxStack = Math.Max(maxStack, t);
            }
            if (!NumericMath.IsFinite(maxStack) || maxStack <= 0) maxStack = 1;

            double[] baseY = new double[ptsCnt];
            for (int si = 0; si < series.Count; si++)
            {
                var s = series[si];
                var vals = s.Values ?? Array.Empty<double>();
                var brush = (s.Brush ?? palette[si % palette.Length]).Clone(); brush.Opacity = 0.6; brush.Freeze();

                var geom = new PathGeometry();
                var fig = new PathFigure { IsClosed = true, IsFilled = true };
                for (int i = ptsCnt - 1; i >= 0; i--)
                {
                    double x = i * slot;
                    double y = top + ch - baseY[i] / maxStack * ch;
                    if (i == ptsCnt - 1) fig.StartPoint = new Point(x, y);
                    else fig.Segments.Add(new LineSegment(new Point(x, y), true));
                }
                for (int i = 0; i < ptsCnt; i++)
                {
                    baseY[i] += Math.Max(0, i < vals.Count ? vals[i] : 0);
                    double x = i * slot;
                    double y = top + ch - baseY[i] / maxStack * ch;
                    fig.Segments.Add(new LineSegment(new Point(x, y), true));
                }
                geom.Figures.Add(fig);
                var path = new Path { Data = geom, Fill = brush };
                _canvas!.Children.Add(path); FadeIn(path, si);
            }
        }
        else
        {
            var s = series[0];
            var vals = s.Values ?? Array.Empty<double>();
            var lineBrush = s.Brush ?? palette[0];

            var (dataMin, dataMax) = SafeRange(vals);
            double scaleMin = Math.Min(0, dataMin);
            double span = dataMax - scaleMin;
            if (!NumericMath.IsFinite(span) || span <= 0) span = 1;

            // Gradient dọc theo template: màu chuỗi 0.6 → trong suốt 0.
            var gradient = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1)
            };
            var topColor = (lineBrush is SolidColorBrush sb ? sb.Color : Colors.DeepSkyBlue);
            gradient.GradientStops.Add(new GradientStop(Color.FromArgb(153, topColor.R, topColor.G, topColor.B), 0));
            gradient.GradientStops.Add(new GradientStop(Color.FromArgb(0, topColor.R, topColor.G, topColor.B), 1));
            gradient.Freeze();

            var geom = new PathGeometry();
            var fig = new PathFigure { IsClosed = true, IsFilled = true };
            fig.StartPoint = new Point(0, top + ch);
            for (int i = 0; i < vals.Count; i++)
            {
                double x = i * slot;
                double y = top + ch - (vals[i] - scaleMin) / span * ch;
                fig.Segments.Add(new LineSegment(new Point(x, y), true));
            }
            fig.Segments.Add(new LineSegment(new Point((ptsCnt - 1) * slot, top + ch), true));
            geom.Figures.Add(fig);
            var path = new Path { Data = geom, Fill = gradient };
            _canvas!.Children.Add(path); FadeIn(path, 0);

            var geom2 = new PathGeometry();
            var fig2 = new PathFigure { StartPoint = new Point(0, top + ch - (vals[0] - scaleMin) / span * ch), IsClosed = false, IsFilled = false };
            for (int i = 1; i < vals.Count; i++)
            {
                double x = i * slot;
                double y = top + ch - (vals[i] - scaleMin) / span * ch;
                fig2.Segments.Add(new LineSegment(new Point(x, y), true));
            }
            geom2.Figures.Add(fig2);
            var path2 = new Path { Data = geom2, Stroke = lineBrush, StrokeThickness = 2.5, StrokeLineJoin = PenLineJoin.Round };
            _canvas.Children.Add(path2);
        }
    }

    private void RenderStackedArea(Brush[] palette, bool hundredPercent) => RenderArea(palette, true);

    private void RenderStreamgraph(Brush[] palette) => RenderArea(palette, true);

    private void RenderRangeArea(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = ShowAxisLabels ? 28 : 6, top = ShowValues ? 24 : 6;
        double ch = h - top - bottom;
        if (ch <= 0) return;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var (dataMin, dataMax) = SafeRange(items.Select(i => i.Value));
        double span = dataMax - dataMin;
        if (!NumericMath.IsFinite(span) || span <= 0) span = 1;

        int pairs = items.Count / 2;
        double slot = (w - 6) / Math.Max(1, pairs - 1);

        var ptsLow = new List<Point>();
        var ptsHigh = new List<Point>();

        for (int p = 0; p < pairs; p++)
        {
            double x = p * slot;
            double low = items[p * 2].Value;
            double high = items[p * 2 + 1].Value;
            ptsLow.Add(new Point(x, top + ch - (low - dataMin) / span * ch));
            ptsHigh.Add(new Point(x, top + ch - (high - dataMin) / span * ch));
        }

        var geom = new PathGeometry();
        var fig = new PathFigure { StartPoint = ptsHigh[0], IsClosed = true, IsFilled = true };
        for (int i = 1; i < ptsHigh.Count; i++) fig.Segments.Add(new LineSegment(ptsHigh[i], true));
        for (int i = ptsLow.Count - 1; i >= 0; i--) fig.Segments.Add(new LineSegment(ptsLow[i], true));
        geom.Figures.Add(fig);

        var brush = (palette[0].Clone() as SolidColorBrush)!; brush.Opacity = 0.3; brush.Freeze();
        var path = new Path { Data = geom, Fill = brush };
        _canvas!.Children.Add(path); FadeIn(path, 0);
    }

    private void RenderSparkline(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double maxVal = items.Max(i => Math.Abs(i.Value));
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        int cnt = items.Count;
        double inset = 6;
        double slot = (w - inset * 2) / Math.Max(1, cnt - 1);

        var geom = new PathGeometry();
        var fig = new PathFigure { StartPoint = new Point(inset, h / 2 - items[0].Value / maxVal * h / 2), IsClosed = false, IsFilled = false };
        for (int i = 1; i < cnt; i++)
        {
            double x = inset + i * slot;
            double y = h / 2 - items[i].Value / maxVal * h / 2;
            fig.Segments.Add(new LineSegment(new Point(x, y), true));
        }
        geom.Figures.Add(fig);
        var path = new Path { Data = geom, Stroke = palette[0], StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Round };
        _canvas!.Children.Add(path); FadeIn(path, 0);

        double endX = inset + (cnt - 1) * slot;
        double endY = h / 2 - items[^1].Value / maxVal * h / 2;
        var endDot = new Ellipse { Width = 6, Height = 6, Fill = palette[0] };
        Canvas.SetLeft(endDot, endX - 3); Canvas.SetTop(endDot, endY - 3);
        _canvas.Children.Add(endDot);

        if (ShowValues)
        {
            var lbl = CreateLabel(FormatValue(items[^1].Value), Math.Min(endX + 6, w - 4), endY - 7, 9.5, ValueInkBrush, TextAlignment.Left);
            _canvas.Children.Add(lbl); FadeIn(lbl, 0, 150);
        }
    }

    private void RenderBump(Brush[] palette)
    {
        var series = GetSeries();
        if (series.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int periods = series[0].Values?.Count ?? 0;
        if (periods == 0 || series.Count < 2) return;

        double left = 8, right = 8, topPad = 12, bottomPad = 12;
        double cw = w - left - right;
        double ch = h - topPad - bottomPad;
        if (cw <= 0 || ch <= 0) return;

        double slot = cw / Math.Max(1, periods - 1);
        int n = series.Count;

        // Xếp hạng từng kỳ (giá trị cao = hạng 1) rồi trải đều trong khung.
        var ranks = new int[n, periods];
        for (int p = 0; p < periods; p++)
        {
            var order = Enumerable.Range(0, n)
                .OrderByDescending(si => si < series.Count && p < (series[si].Values?.Count ?? 0) ? series[si].Values![p] : double.MinValue)
                .ToList();
            for (int r = 0; r < order.Count; r++) ranks[order[r], p] = r + 1;
        }

        for (int si = 0; si < n; si++)
        {
            var s = series[si];
            var brush = s.Brush ?? palette[si % palette.Length];

            var geom = new PathGeometry();
            var fig = new PathFigure { IsClosed = false, IsFilled = false };
            for (int p = 0; p < periods; p++)
            {
                double x = left + p * slot;
                double y = topPad + (ranks[si, p] - 0.5) / n * ch;
                if (p == 0) fig.StartPoint = new Point(x, y);
                else fig.Segments.Add(new LineSegment(new Point(x, y), true));
            }
            geom.Figures.Add(fig);
            var path = new Path { Data = geom, Stroke = brush, StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round };
            _canvas!.Children.Add(path); FadeIn(path, si);

            for (int p = 0; p < periods; p++)
            {
                double x = left + p * slot;
                double y = topPad + (ranks[si, p] - 0.5) / n * ch;
                var dot = new Ellipse { Width = 8, Height = 8, Fill = brush };
                Canvas.SetLeft(dot, x - 4); Canvas.SetTop(dot, y - 4);
                _canvas.Children.Add(dot);
            }
        }
    }

    private void RenderHorizon(Brush[] palette)
    {
        var series = GetSeries();
        if (series.Count == 0) series.Add(new ChartSeries("S1", GetValues()));
        if (series[0].Values == null || series[0].Values.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int ptsCnt = series[0].Values!.Count;
        double slot = w / Math.Max(1, ptsCnt - 1);
        double maxVal = series.SelectMany(s => s.Values ?? Array.Empty<double>()).DefaultIfEmpty(1).Max();
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        int bands = 4;
        double bandH = (h - 40) / bands;

        for (int b = 0; b < bands; b++)
        {
            var s = series[0];
            var vals = s.Values ?? Array.Empty<double>();
            var brush = palette[b % palette.Length].Clone() as SolidColorBrush; brush!.Opacity = 0.4; brush.Freeze();

            var geom = new PathGeometry();
            var fig = new PathFigure { IsClosed = true, IsFilled = true };
            double yBase = h - 20 - b * bandH;
            fig.StartPoint = new Point(0, yBase);
            for (int i = 0; i < vals.Count; i++)
            {
                double x = i * slot;
                double y = yBase - vals[i] / maxVal * bandH;
                fig.Segments.Add(new LineSegment(new Point(x, y), true));
            }
            fig.Segments.Add(new LineSegment(new Point((ptsCnt - 1) * slot, yBase), true));
            geom.Figures.Add(fig);
            var path = new Path { Data = geom, Fill = brush };
            _canvas!.Children.Add(path); FadeIn(path, b);
        }
    }

    private void RenderCandlestick(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count < 4) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = 28, top = 24;
        double ch = h - top - bottom;
        if (ch <= 0) return;

        int cnt = items.Count / 4;
        double left = 6;
        double availW = w - left * 2;
        double slot = availW / Math.Max(1, cnt);
        double cw = Math.Min(slot * 0.6, 14);

        var (dataMin, dataMax) = SafeRange(items.Select(i => i.Value));
        double scaleMin = Math.Min(0, dataMin);
        double span = dataMax - scaleMin;
        if (!NumericMath.IsFinite(span) || span <= 0) span = 1;

        for (int i = 0; i < cnt; i++)
        {
            double o = items[i * 4].Value;
            double hVal = items[i * 4 + 1].Value;
            double l = items[i * 4 + 2].Value;
            double c = items[i * 4 + 3].Value;

            double x = left + i * slot + slot / 2;
            double yH = top + ch - (hVal - scaleMin) / span * ch;
            double yL = top + ch - (l - scaleMin) / span * ch;
            double yO = top + ch - (o - scaleMin) / span * ch;
            double yC = top + ch - (c - scaleMin) / span * ch;

            bool up = c >= o;
            var brush = up ? palette[2] : palette[7];

            var wick = ChartGeometry.DrawLine(x, yH, x, yL, brush, 1);
            _canvas!.Children.Add(wick);

            double bodyTop = Math.Min(yO, yC);
            double bodyH = Math.Max(2, Math.Abs(yO - yC));
            var body = ChartGeometry.DrawRect(x - cw / 2, bodyTop, cw, bodyH, brush, new CornerRadius(2));
            _canvas.Children.Add(body);

            FadeIn(wick, i); FadeIn(body, i);
        }
    }

    private void RenderOHLC(Brush[] palette) => RenderCandlestick(palette);

    private void RenderRenko(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double slot = w / Math.Max(1, items.Count);

        // Co gạch theo số bricks để cả dãy luôn nằm trong chiều cao control.
        int direction = 0;
        var levels = new List<int>(items.Count);
        foreach (var it in items)
        {
            direction += it.Value >= 0 ? 1 : -1;
            levels.Add(direction);
        }
        int minLevel = Math.Min(0, levels.DefaultIfEmpty(0).Min());
        int maxLevel = Math.Max(0, levels.DefaultIfEmpty(0).Max());
        int span = Math.Max(1, maxLevel - minLevel);
        double brickH = Math.Min(20, (h - 8) / (span + 1));
        if (brickH < 3) brickH = 3;

        var upBrush = UpBrush; var downBrush = DownBrush;
        double totalH = (span + 1) * (brickH + 2);
        double startY = (h - totalH) / 2;

        for (int i = 0; i < items.Count; i++)
        {
            bool up = items[i].Value >= 0;
            var brush = up ? upBrush : downBrush;
            double y = startY + (maxLevel - levels[i]) * (brickH + 2);
            var rect = ChartGeometry.DrawRect(i * slot + 2, y, Math.Max(2, slot - 4), brickH, brush, new CornerRadius(1));
            _canvas!.Children.Add(rect); FadeIn(rect, i);
        }
    }

    private void RenderGantt(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int cnt = items.Count;
        double left = ShowAxisLabels ? 80 : 12, right = 12;
        double cw = Math.Max(10, w - left - right);
        double slot = h / Math.Max(1, cnt);
        double bh = Math.Min(slot * 0.6, 16);

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var gridBrush = GetThemeBrush("BorderBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));
        double maxVal = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxVal) || maxVal <= 0) maxVal = 1;

        if (ShowGridLines)
            for (int g = 0; g <= 4; g++)
            {
                double gx = left + cw / 4.0 * g;
                _canvas!.Children.Add(ChartGeometry.DrawLine(gx, 4, gx, h - 4, gridBrush, 1));
            }

        for (int i = 0; i < cnt; i++)
        {
            var it = items[i];
            double bw = Math.Min(it.Value / maxVal * cw, cw);
            double y = i * slot + (slot - bh) / 2;
            var rect = ChartGeometry.DrawRect(left, y, bw, bh, it.Brush ?? palette[i % palette.Length], new CornerRadius(5));
            _canvas.Children.Add(rect);
            GrowIn(rect, left, ChartAnimationType.Right, i);

            if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
            {
                var lbl = CreateLabel(it.Label, left - 6, y + bh / 2 - 7, 10, textBrush, TextAlignment.Right);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
        }
    }

    private void RenderTimeline(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double y = h / 2;
        int cnt = items.Count;
        double slot = w / Math.Max(1, cnt + 1);

        var line = ChartGeometry.DrawLine(slot, y, w - slot, y, palette[0], 2);
        _canvas!.Children.Add(line);

        for (int i = 0; i < cnt; i++)
        {
            var it = items[i];
            double x = (i + 1) * slot;
            var dot = new Ellipse { Width = 14, Height = 14, Fill = it.Brush ?? palette[i % palette.Length] };
            Canvas.SetLeft(dot, x - 7); Canvas.SetTop(dot, y - 7);
            _canvas.Children.Add(dot); FadeIn(dot, i);

            if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
            {
                var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
                var lbl = CreateLabel(it.Label, x, y + 12, 10, textBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
        }
    }

    // ================== NHÓM 3: TỶ TRỌNG & PHÂN CẤP ==================

    private void RenderPie(bool donut, double explode)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double total = items.Sum(i => i.Value);
        if (!NumericMath.IsFinite(total) || total <= 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;
        // Trừ thêm explode để miếng tách ra không tràn ra ngoài biên control.
        double r = Math.Min(w, h) / 2 - 16 - explode;
        if (r <= 4) return;
        double innerRatio = donut && InnerRadiusRatio <= 0 ? 0.65 : NumericMath.Clamp(InnerRadiusRatio, 0, 0.9);
        double r0 = donut ? r * innerRatio : 0;
        double angle = StartAngle;

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double sweep = 360.0 * it.Value / total;
            if (!NumericMath.IsFinite(sweep) || sweep <= 0) continue;

            double cx1 = cx, cy1 = cy;
            if (explode > 0)
            {
                double mid = (angle + sweep / 2) * Math.PI / 180;
                cx1 += explode * Math.Cos(mid);
                cy1 += explode * Math.Sin(mid);
            }

            var geom = BuildPieSlice(cx1, cy1, r, r0, angle, sweep);
            var path = new Path
            {
                Data = geom,
                Fill = it.Brush ?? DefaultPalette()[i % DefaultPalette().Length],
                Stroke = Brushes.White,
                StrokeThickness = 1.5,
                StrokeLineJoin = PenLineJoin.Round
            };
            _canvas!.Children.Add(path); FadeIn(path, i);

            if (ShowValues && sweep >= 14)
            {
                double midRad = (angle + sweep / 2) * Math.PI / 180;
                double lr = donut ? (r + r0) / 2 : r * 0.62;
                double lx = cx1 + lr * Math.Cos(midRad);
                double ly = cy1 + lr * Math.Sin(midRad);
                string text = (360.0 * it.Value / total).ToString("0.#", CultureInfo.InvariantCulture) + "%";
                var lbl = CreateLabel(text, lx, ly - 6.5, 9.5, Brushes.White);
                lbl.FontWeight = FontWeights.SemiBold;
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
            angle += sweep;
        }

        if (donut && ShowValues && r0 > 0)
        {
            var totalLbl = CreateLabel(FormatValue(total), cx, cy - 10, 16, ValueInkBrush);
            totalLbl.FontWeight = FontWeights.Bold;
            _canvas.Children.Add(totalLbl);
        }
    }

    private PathGeometry BuildPieSlice(double cx, double cy, double r, double r0, double startDeg, double sweepDeg)
    {
        double sa = startDeg * Math.PI / 180;
        double ea = (startDeg + sweepDeg) * Math.PI / 180;
        bool large = sweepDeg > 180;

        Point p1 = new(cx + r * Math.Cos(sa), cy + r * Math.Sin(sa));
        Point p2 = new(cx + r * Math.Cos(ea), cy + r * Math.Sin(ea));
        Point p3 = new(cx + r0 * Math.Cos(ea), cy + r0 * Math.Sin(ea));
        Point p4 = new(cx + r0 * Math.Cos(sa), cy + r0 * Math.Sin(sa));

        var fig = new PathFigure { StartPoint = p1, IsClosed = true, IsFilled = true };
        fig.Segments.Add(new ArcSegment(p2, new Size(r, r), 0, large, SweepDirection.Clockwise, true));
        if (r0 > 0)
        {
            fig.Segments.Add(new LineSegment(p3, true));
            fig.Segments.Add(new ArcSegment(p4, new Size(r0, r0), 0, large, SweepDirection.Counterclockwise, true));
            fig.Segments.Add(new LineSegment(p1, true));
        }
        else fig.Segments.Add(new LineSegment(new Point(cx, cy), true));

        var geom = new PathGeometry(); geom.Figures.Add(fig);
        return geom;
    }

    private void RenderSemiDonut()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double total = items.Sum(i => i.Value);
        if (!NumericMath.IsFinite(total) || total <= 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h * 0.8;
        double r = Math.Min(w, h) / 2 - 20;
        double r0 = r * 0.6;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        double angle = -180;

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double sweep = 180.0 * it.Value / total;
            if (!NumericMath.IsFinite(sweep) || sweep <= 0) continue;

            var geom = BuildPieSlice(cx, cy, r, r0, angle, sweep);
            var path = new Path { Data = geom, Fill = it.Brush ?? DefaultPalette()[i % DefaultPalette().Length] };
            _canvas!.Children.Add(path); FadeIn(path, i);
            angle += sweep;
        }

        if (ShowValues)
        {
            var lbl = CreateLabel(FormatValue(total), cx, cy - 12, 16, ValueInkBrush);
            lbl.FontWeight = FontWeights.Bold;
            _canvas.Children.Add(lbl);
        }
    }

    private void RenderRoundedDonut()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double total = items.Sum(i => i.Value);
        if (!NumericMath.IsFinite(total) || total <= 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;
        double thick = Math.Min(13, Math.Min(w, h) / 8);
        double r = Math.Min(w, h) / 2 - 12 - thick / 2;
        if (r <= thick) return;
        double angle = StartAngle;

        // Bỏ trừ vài độ giữa các cung để thấy khoảng đứt đoạn (theo template).
        double gapDeg = items.Count > 1 ? Math.Min(6, 90.0 / items.Count) : 0;

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double sweep = 360.0 * it.Value / total;
            if (!NumericMath.IsFinite(sweep) || sweep <= 0) continue;

            double drawSweep = Math.Max(1, sweep - gapDeg);
            double start = angle * Math.PI / 180;
            double end = (angle + drawSweep) * Math.PI / 180;

            var geom = new PathGeometry();
            var fig = new PathFigure { StartPoint = new Point(cx + r * Math.Cos(start), cy + r * Math.Sin(start)), IsClosed = false, IsFilled = false };
            fig.Segments.Add(new ArcSegment(new Point(cx + r * Math.Cos(end), cy + r * Math.Sin(end)), new Size(r, r), 0, drawSweep > 180, SweepDirection.Clockwise, true));
            geom.Figures.Add(fig);

            var path = new Path { Data = geom, Stroke = it.Brush ?? DefaultPalette()[i % DefaultPalette().Length], StrokeThickness = thick, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            _canvas!.Children.Add(path);
            if (AnimationDuration > 0)
            {
                path.Opacity = 0;
                var anim = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(AnimationDuration))
                { BeginTime = TimeSpan.FromMilliseconds(i * 60), EasingFunction = ZidimiAnimationTiming.EnterEasing };
                path.BeginAnimation(UIElement.OpacityProperty, anim);
            }
            angle += sweep;
        }

        if (ShowValues)
        {
            var lbl = CreateLabel(FormatValue(total), cx, cy - 9, 14, ValueInkBrush);
            lbl.FontWeight = FontWeights.Bold;
            _canvas.Children.Add(lbl);
        }
    }

    private void RenderSunburst()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;
        double r1 = Math.Min(w, h) / 2 * 0.3;
        double r2 = Math.Min(w, h) / 2 * 0.6;

        double total1 = items.Sum(i => i.Value);
        if (!NumericMath.IsFinite(total1) || total1 <= 0) return;

        double angle = StartAngle;
        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double sweep = 360.0 * it.Value / total1;
            if (!NumericMath.IsFinite(sweep) || sweep <= 0) continue;

            var geom = BuildPieSlice(cx, cy, r1, 0, angle, sweep);
            var path = new Path { Data = geom, Fill = it.Brush ?? DefaultPalette()[i % DefaultPalette().Length] };
            _canvas!.Children.Add(path); 
            interactiveElements.Add(path);
            FadeIn(path, i);

            int subs = 3;
            double subSweep = sweep / subs;
            for (int j = 0; j < subs; j++)
            {
                var geom2 = BuildPieSlice(cx, cy, r2, r1, angle + j * subSweep, subSweep);
                var path2 = new Path { Data = geom2, Fill = (it.Brush ?? DefaultPalette()[i % DefaultPalette().Length]).Clone() };
                _canvas.Children.Add(path2); 
                interactiveElements.Add(path2);
                FadeIn(path2, i * 10 + j);
            }
            angle += sweep;
        }

        // Setup hover animations for sunburst slices (pie-like: PieSlice origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.PieSlice, cx, cy);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderTreemap()
    {
        // Treemap mã hóa diện tích theo giá trị nên chỉ dùng phần tử dương.
        var items = GetItems().Where(i => i.Value > 0 && NumericMath.IsFinite(i.Value)).ToList();
        if (items.Count == 0) return;

        double total = items.Sum(i => i.Value);
        if (!NumericMath.IsFinite(total) || total <= 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        if (w <= 0 || h <= 0) return;
        const double gap = 3;

        // Chia thành ~sqrt(n) hàng theo tổng giá trị; chiều cao hàng tỷ lệ với tổng của hàng.
        int rowCount = NumericMath.Clamp((int)Math.Ceiling(Math.Sqrt(items.Count)), 1, items.Count);
        var rows = new List<List<ChartItem>>();
        var rowSums = new List<double>();
        var current = new List<ChartItem>();
        double currentSum = 0;
        double targetPerRow = total / rowCount;

        foreach (var it in items)
        {
            if (current.Count > 0 && currentSum + it.Value > targetPerRow * 1.5 && rows.Count < rowCount - 1)
            {
                rows.Add(current); rowSums.Add(currentSum);
                current = new List<ChartItem>(); currentSum = 0;
            }
            current.Add(it);
            currentSum += it.Value;
        }
        if (current.Count > 0) { rows.Add(current); rowSums.Add(currentSum); }

        double sumAll = rowSums.Sum();
        double y = 0;
        int idx = 0;
        var interactiveElements = new List<UIElement>();

        for (int r = 0; r < rows.Count; r++)
        {
            double rowH = rowSums[r] / sumAll * h;
            double rowTotal = rowSums[r];
            double x = 0;
            foreach (var it in rows[r])
            {
                double rw = it.Value / rowTotal * w;
                double drawW = Math.Max(0, rw - gap);
                double drawH = Math.Max(0, rowH - gap);
                if (drawW > 0 && drawH > 0)
                {
                    var rect = ChartGeometry.DrawRect(x + gap / 2, y + gap / 2, drawW, drawH,
                        it.Brush ?? DefaultPalette()[idx % DefaultPalette().Length], new CornerRadius(4));
                    _canvas!.Children.Add(rect); 
                    interactiveElements.Add(rect);
                    FadeIn(rect, idx);

                    if (ShowValues && drawW >= 34 && drawH >= 18)
                    {
                        var lbl = CreateLabel(FormatValue(it.Value), x + rw / 2, y + rowH / 2 - 7, 10.5, Brushes.White);
                        lbl.FontWeight = FontWeights.SemiBold;
                        _canvas.Children.Add(lbl); FadeIn(lbl, idx, 150);
                    }
                }
                x += rw;
                idx++;
            }
            y += rowH;
        }

        // Setup hover animations for treemap rectangles (rects: Center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderWaffle()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double total = items.Sum(i => i.Value);
        if (!NumericMath.IsFinite(total) || total <= 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int gridSize = 10;
        double cw = w / gridSize, ch = h / gridSize;
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        int idx = 0;

        for (int i = 0; i < items.Count; i++)
        {
            int count = (int)Math.Round(items[i].Value / total * 100);
            var brush = items[i].Brush ?? DefaultPalette()[i % DefaultPalette().Length];

            for (int c = 0; c < count; c++)
            {
                int col = idx % gridSize;
                int row = idx / gridSize;
                if (row >= gridSize) break;
                var rect = ChartGeometry.DrawRect(col * cw + 2, row * ch + 2, cw - 4, ch - 4, brush, new CornerRadius(2));
                _canvas!.Children.Add(rect); FadeIn(rect, idx);
                idx++;
            }
        }
    }

    /// <summary>Marimekko: mỗi chuỗi là một cột; rộng tỷ lệ tổng cột,
    /// cao từng ô tỷ lệ giá trị trong cột (theo template TyTrong).</summary>
    private void RenderMarimekko(Brush[] palette)
    {
        var series = GetSeries();
        if (series.Count == 0) { RenderTreemap(); return; }

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        if (w <= 0 || h <= 0) return;

        var colSums = series.Select(s => s.Values?.Sum(v => Math.Max(0, v)) ?? 0).ToList();
        double totalW = colSums.Sum();
        if (!NumericMath.IsFinite(totalW) || totalW <= 0) { RenderTreemap(); return; }

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        double x = 0;
        for (int si = 0; si < series.Count; si++)
        {
            double colW = colSums[si] / totalW * w;
            double colSum = colSums[si];
            var vals = series[si].Values ?? Array.Empty<double>();
            double y = 0;
            for (int vi = 0; vi < vals.Count; vi++)
            {
                double v = Math.Max(0, vals[vi]);
                double segH = colSum > 0 ? v / colSum * h : 0;
                if (segH > 0 && colW > 2)
                {
                    var rect = ChartGeometry.DrawRect(x + 1, y + 1, colW - 2, segH - 2,
                        series[si].Brush ?? palette[si % palette.Length], new CornerRadius(1));
                    _canvas!.Children.Add(rect);
                    FadeIn(rect, si * vals.Count + vi);
                }
                y += segH;
            }
            x += colW;
        }
    }

    private void RenderFunnel()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int cnt = items.Count;
        double slotH = h / cnt;
        const double gap = 2;
        double maxV = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxV) || maxV <= 0) maxV = 1;

        //_width tại mép dưới = giá trị phần tử kế tiếp; tầng cuối thuôn 60%.
        double WidthAt(int i) => i >= cnt ? items[^1].Value / maxV * w * 0.6 : items[i].Value / maxV * w * 0.92;

        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < cnt; i++)
        {
            var it = items[i];
            double topW = WidthAt(i);
            double botW = WidthAt(i + 1);
            double y = i * slotH + gap / 2;
            double bandH = Math.Max(2, slotH - gap);

            var pts = new List<Point>
            {
                new Point((w - topW) / 2, y),
                new Point((w + topW) / 2, y),
                new Point((w + botW) / 2, y + bandH),
                new Point((w - botW) / 2, y + bandH)
            };

            var geom = new PathGeometry();
            var fig = new PathFigure { StartPoint = pts[0], IsClosed = true, IsFilled = true };
            for (int p = 1; p < pts.Count; p++) fig.Segments.Add(new LineSegment(pts[p], true));
            geom.Figures.Add(fig);

            var path = new Path { Data = geom, Fill = it.Brush ?? DefaultPalette()[i % DefaultPalette().Length] };
            _canvas!.Children.Add(path); 
            interactiveElements.Add(path);
            FadeIn(path, i);

            if (ShowValues && bandH >= 14)
            {
                var lbl = CreateLabel(it.Label + "  " + FormatValue(it.Value), w / 2, y + bandH / 2 - 7, 10.5, Brushes.White);
                lbl.FontWeight = FontWeights.SemiBold;
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
        }

        // Setup hover animations for funnel segments (trapezoids: Center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderPyramid() => RenderFunnel();

    private void RenderIcicle() => RenderTreemap();

    private void RenderCirclePacking()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        double maxV = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxV) || maxV <= 0) maxV = 1;

        var sorted = items.OrderByDescending(i => i.Value).ToList();
        double boundR = Math.Min(w, h) / 2 - 4;
        if (boundR <= 10) return;

        // Bán kính gốc tỷ lệ căn bậc hai giá trị (diện tích ~ giá trị), co lại
        // nếu tổng diện tích vượt khung chứa.
        double sumSqrt = sorted.Sum(i => Math.Sqrt(Math.Max(1, i.Value)));
        double scale = Math.Min(1.0, boundR * 1.6 / Math.Max(1, sumSqrt));
        var radii = sorted.Select(i => Math.Max(6, Math.Sqrt(Math.Max(1, i.Value)) * 4.5 * scale)).ToList();

        var placed = new List<(double X, double Y, double R)>();
        for (int i = 0; i < sorted.Count; i++)
        {
            double r = radii[i];
            double x = cx, y = cy;

            if (i > 0)
            {
                // Quét xoắn ốc tìm vị trí trống gần tâm nhất không chồng lấn.
                static double Dist(double ax, double ay, double bx, double by) => Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
                bool fits(double px, double py) =>
                    Dist(px, py, cx, cy) + r <= boundR &&
                    placed.All(p => Dist(px, py, p.X, p.Y) >= r + p.R + 1);

                double theta = 0, radius = 0, step = 0.35;
                bool found = false;
                for (int t = 0; t < 4000; t++)
                {
                    double px = cx + radius * Math.Cos(theta);
                    double py = cy + radius * Math.Sin(theta);
                    if (fits(px, py)) { x = px; y = py; found = true; break; }
                    theta += step;
                    radius += step * 0.35;
                }
                if (!found) continue;
            }

            placed.Add((x, y, r));
            var brush = sorted[i].Brush ?? DefaultPalette()[i % DefaultPalette().Length];
            var circle = new Ellipse { Width = r * 2, Height = r * 2, Fill = brush, Opacity = 0.9 };
            Canvas.SetLeft(circle, x - r); Canvas.SetTop(circle, y - r);
            _canvas!.Children.Add(circle); FadeIn(circle, i);

            if (ShowValues && r >= 14)
            {
                var lbl = CreateLabel(FormatValue(sorted[i].Value), x, y - 6.5, 9.5, Brushes.White);
                lbl.FontWeight = FontWeights.SemiBold;
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
        }
    }

    private void RenderVenn()
    {
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;
        double r = Math.Min(w, h) / 4;

        for (int i = 0; i < 3; i++)
        {
            double ang = i * 2 * Math.PI / 3 - Math.PI / 2;
            double ox = cx + r * 0.5 * Math.Cos(ang);
            double oy = cy + r * 0.5 * Math.Sin(ang);

            var circle = new Ellipse { Width = r * 2, Height = r * 2, Fill = WithOpacity(DefaultPalette()[i] is SolidColorBrush sb ? sb : new SolidColorBrush(Colors.SteelBlue), 0.45) };
            Canvas.SetLeft(circle, ox - r); Canvas.SetTop(circle, oy - r);
            _canvas!.Children.Add(circle); FadeIn(circle, i);
        }
    }

    // ================== NHÓM 4: PHÂN BỐ ==================

    private void RenderHistogram(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = ShowAxisLabels ? 28 : 6, top = ShowValues ? 24 : 6;
        double left = ShowGridLines ? YAxisLabelWidth : 0;
        double cw = w - left;
        double ch = h - top - bottom;
        if (ch <= 0 || cw <= 0) return;

        int bins = 10;
        double minV = items.Min(i => i.Value), maxV = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(minV) || !NumericMath.IsFinite(maxV) || maxV <= minV) maxV = minV + 1;

        double binW = (maxV - minV) / bins;
        int[] counts = new int[bins];
        foreach (var it in items)
        {
            int b = (int)Math.Floor((it.Value - minV) / binW);
            if (b >= bins) b = bins - 1;
            if (b < 0) b = 0;
            counts[b]++;
        }
        int maxC = counts.Max();
        if (maxC <= 0) maxC = 1;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        if (ShowGridLines)
            DrawCartesianGrid(left, top, cw, ch, 0, maxC, "0");

        double slot = cw / bins;
        double bw = slot - 1.5;

        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < bins; i++)
        {
            double bh = counts[i] / (double)maxC * ch;
            double x = left + i * slot + (slot - bw) / 2;
            double y = top + ch - bh;
            var rect = ChartGeometry.DrawRect(x, y, bw, bh, palette[0], new CornerRadius(1));
            _canvas!.Children.Add(rect); 
            interactiveElements.Add(rect);
            GrowIn(rect, top + ch, ChartAnimationType.Up, i);

            if (ShowAxisLabels)
            {
                double binStart = minV + i * binW;
                var lbl = CreateLabel(binStart.ToString("0.#", CultureInfo.InvariantCulture), left + i * slot + slot / 2, h - bottom + 6, 9, textBrush);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
        }

        // Setup hover animations for histogram bars (vertical bars: bottom-center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.BottomCenter);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderDensity(Brush[] palette) => RenderHistogram(palette);

    private void RenderRidgeline(Brush[] palette)
    {
        var series = GetSeries();
        if (series.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int n = series.Count;
        double bandH = h / Math.Max(1, n);

        for (int si = 0; si < series.Count; si++)
        {
            var s = series[si];
            var vals = s.Values ?? Array.Empty<double>();
            if (vals.Count < 2) continue;

            var brush = (s.Brush ?? palette[si % palette.Length]).Clone() as SolidColorBrush; brush!.Opacity = 0.5; brush.Freeze();

            double yBase = si * bandH + bandH;
            double maxV = vals.Max(); if (!NumericMath.IsFinite(maxV) || maxV <= 0) maxV = 1;

            var geom = new PathGeometry();
            var fig = new PathFigure { StartPoint = new Point(0, yBase), IsClosed = true, IsFilled = true };
            for (int i = 0; i < vals.Count; i++)
            {
                double x = i * w / Math.Max(1, vals.Count - 1);
                double y = yBase - vals[i] / maxV * bandH * 0.8;
                fig.Segments.Add(new LineSegment(new Point(x, y), true));
            }
            fig.Segments.Add(new LineSegment(new Point(w, yBase), true));
            geom.Figures.Add(fig);

            var path = new Path { Data = geom, Fill = brush };
            _canvas!.Children.Add(path); FadeIn(path, si);
        }
    }

    private void RenderBoxPlot(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count < 5) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = 28, top = 24;
        double ch = h - top - bottom;
        if (ch <= 0) return;

        var vals = items.Select(i => i.Value).OrderBy(v => v).ToList();
        double minV = vals[0], maxV = vals[^1];
        double q1 = vals[vals.Count / 4];
        double median = vals[vals.Count / 2];
        double q3 = vals[3 * vals.Count / 4];

        if (!NumericMath.IsFinite(maxV) || maxV <= minV) maxV = minV + 1;

        double cx = w / 2;
        var brush = palette[0];

        double yMin = top + ch - (minV - minV) / (maxV - minV) * ch;
        double yMax = top + ch - (maxV - minV) / (maxV - minV) * ch;
        double yQ1 = top + ch - (q1 - minV) / (maxV - minV) * ch;
        double yQ3 = top + ch - (q3 - minV) / (maxV - minV) * ch;
        double yMed = top + ch - (median - minV) / (maxV - minV) * ch;

        var whiskerBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var line = ChartGeometry.DrawLine(cx, yMin, cx, yMax, whiskerBrush, 1);
        _canvas!.Children.Add(line);
        var capTop = ChartGeometry.DrawLine(cx - 10, yMin, cx + 10, yMin, whiskerBrush, 1);
        var capBottom = ChartGeometry.DrawLine(cx - 10, yMax, cx + 10, yMax, whiskerBrush, 1);
        _canvas.Children.Add(capTop); _canvas.Children.Add(capBottom);
        var box = ChartGeometry.DrawRect(cx - 15, yQ3, 30, yQ1 - yQ3, brush, new CornerRadius(3));
        _canvas.Children.Add(box);
        var med = ChartGeometry.DrawLine(cx - 15, yMed, cx + 15, yMed, Brushes.White, 2.5);
        _canvas.Children.Add(med);

        var interactiveElements = new List<UIElement> { box, med };
        FadeIn(line, 0); FadeIn(box, 0); FadeIn(med, 0);

        // Setup hover animations for box plot (rect: Center origin, line: Center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderViolin(Brush[] palette) => RenderBoxPlot(palette);

    private void RenderStripPlot(bool beeswarm, Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = 28, top = 24;
        double ch = h - top - bottom;
        if (ch <= 0) return;

        var (dataMin, dataMax) = SafeRange(items.Select(i => i.Value));
        double span = dataMax - dataMin;
        if (!NumericMath.IsFinite(span) || span <= 0) span = 1;

        var rand = new Random(42);
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double x = w / 2 + (rand.NextDouble() - 0.5) * w * 0.8;
            if (beeswarm) x = w / 2;
            double y = top + ch - (it.Value - dataMin) / span * ch;

            var dot = new Ellipse { Width = 8, Height = 8, Fill = it.Brush ?? palette[i % palette.Length] };
            Canvas.SetLeft(dot, x - 4); Canvas.SetTop(dot, y - 4);
            _canvas!.Children.Add(dot); FadeIn(dot, i);
        }
    }

    private void RenderBeeswarm(Brush[] palette) => RenderStripPlot(true, palette);

    private void RenderPopulationPyramid() => RenderHistogram(DefaultPalette());

    private void RenderHexbin(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int grid = 15;
        double hexR = Math.Min(w, h) / grid;
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        int[,] counts = new int[grid, grid];

        var rand = new Random(42);
        for (int i = 0; i < items.Count; i++)
        {
            int cx = rand.Next(grid);
            int cy = rand.Next(grid);
            counts[cx, cy]++;
        }

        int maxC = counts.Cast<int>().Max();
        if (maxC <= 0) maxC = 1;

        for (int x = 0; x < grid; x++)
        {
            for (int y = 0; y < grid; y++)
            {
                if (counts[x, y] == 0) continue;
                double ratio = counts[x, y] / (double)maxC;
                double hx = x * hexR * 1.5 + (y % 2 == 0 ? 0 : hexR * 0.75);
                double hy = y * hexR * 0.866;

                var pts = new List<Point>();
                for (int k = 0; k < 6; k++)
                {
                    double a = k * Math.PI / 3;
                    pts.Add(new Point(hx + hexR * ratio * Math.Cos(a), hy + hexR * ratio * Math.Sin(a)));
                }
                var geom = new PathGeometry();
                var fig = new PathFigure { StartPoint = pts[0], IsClosed = true, IsFilled = true };
                for (int p = 1; p < pts.Count; p++) fig.Segments.Add(new LineSegment(pts[p], true));
                geom.Figures.Add(fig);

                var baseBrush = palette[0] as SolidColorBrush ?? new SolidColorBrush(Colors.Blue);
                var brush = new SolidColorBrush(Color.FromRgb(
                    (byte)(baseBrush.Color.R * ratio),
                    (byte)(baseBrush.Color.G * ratio),
                    (byte)(baseBrush.Color.B * ratio)));
                var path = new Path { Data = geom, Fill = brush };
                _canvas!.Children.Add(path);
            }
        }
    }

    private void RenderContour(Brush[] palette) => RenderHeatmap(palette);

    // ================== NHÓM 5: TƯƠNG QUAN & MA TRẬN ==================

    private void RenderScatter(bool trendline, Brush[] palette)
    {
        var items = GetItems();
        if (items.Count < 2) return;

        // Trích cặp (x, y): Label dạng "x,y" nếu có, ngược lại x = thứ tự, y = Value.
        var pts = new List<(double X, double Y)>();
        for (int i = 0; i < items.Count; i++)
        {
            double x = i, y = items[i].Value;
            var parts = items[i].Label?.Split(new[] { ',' });
            if (parts is { Length: 2 } &&
                double.TryParse(parts[0].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double px) &&
                double.TryParse(parts[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double py))
            {
                x = px; y = py;
            }
            if (NumericMath.IsFinite(x) && NumericMath.IsFinite(y)) pts.Add((x, y));
        }
        if (pts.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double left = ShowGridLines ? YAxisLabelWidth + 8 : 12, right = 16, top = 16, bottom = ShowAxisLabels ? 24 : 12;
        double cw = Math.Max(10, w - left - right), ch = Math.Max(10, h - top - bottom);

        double minX = pts.Min(p => p.X), maxX = pts.Max(p => p.X);
        double minY = pts.Min(p => p.Y), maxY = pts.Max(p => p.Y);
        if (maxX <= minX) maxX = minX + 1;
        if (maxY <= minY) maxY = minY + 1;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var gridBrush = GetThemeBrush("BorderBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));

        if (ShowGridLines)
        {
            for (int i = 0; i <= 4; i++)
            {
                double y = top + ch / 4.0 * i;
                _canvas!.Children.Add(ChartGeometry.DrawLine(left, y, left + cw, y, gridBrush, 1));
                double x = left + cw / 4.0 * i;
                _canvas.Children.Add(ChartGeometry.DrawLine(x, top, x, top + ch, gridBrush, 1));
            }
            for (int i = 0; i <= 4; i++)
            {
                double value = maxY - (maxY - minY) * i / 4.0;
                var lbl = CreateLabel(value.ToString("0.#", CultureInfo.InvariantCulture), left - 5, top + ch / 4.0 * i - 6.5, 9, textBrush, TextAlignment.Right);
                _canvas.Children.Add(lbl);
            }
        }

        double XOf(double v) => left + (v - minX) / (maxX - minX) * cw;
        double YOf(double v) => top + ch - (v - minY) / (maxY - minY) * ch;

        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < pts.Count; i++)
        {
            var dot = new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = WithOpacity(items[i].Brush as SolidColorBrush ?? palette[0] as SolidColorBrush ?? new SolidColorBrush(Color.FromRgb(0x25, 0x7d, 0xe0)), 0.75)
            };
            Canvas.SetLeft(dot, XOf(pts[i].X) - 4); Canvas.SetTop(dot, YOf(pts[i].Y) - 4);
            _canvas.Children.Add(dot); 
            interactiveElements.Add(dot);
            FadeIn(dot, i);
        }

        // Setup hover animations for scatter dots (circles: Center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }

        if (trendline)
        {
            // Hồi quy tuyến tính bình phương tối thiểu.
            double n = pts.Count;
            double mx = pts.Average(p => p.X), my = pts.Average(p => p.Y);
            double num = 0, den = 0;
            foreach (var p in pts) { num += (p.X - mx) * (p.Y - my); den += (p.X - mx) * (p.X - mx); }
            if (den > 0)
            {
                double slope = num / den;
                double intercept = my - slope * mx;
                double y1 = slope * minX + intercept, y2 = slope * maxX + intercept;
                var line = ChartGeometry.DrawLine(XOf(minX), YOf(y1), XOf(maxX), YOf(y2), ValueInkBrush, 2);
                _canvas.Children.Add(line); FadeIn(line, 0, 150);
            }
        }
    }

    private void RenderBubble(Brush[] palette) => RenderScatter(false, palette);

    private void RenderConnectedScatter(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double left = 60, right = 20, top = 20, bottom = 40;
        double cw = w - left - right, ch = h - top - bottom;

        var (dataMin, dataMax) = SafeRange(items.Select(i => i.Value));
        double scaleMin = Math.Min(0, dataMin);
        double span = dataMax - scaleMin;
        if (!NumericMath.IsFinite(span) || span <= 0) span = 1;

        var pts = new List<Point>();
        for (int i = 0; i < items.Count; i++)
        {
            double x = left + i * cw / Math.Max(1, items.Count - 1);
            double y = top + ch - (items[i].Value - scaleMin) / span * ch;
            pts.Add(new Point(x, y));
        }

        var geom = new PathGeometry();
        var fig = new PathFigure { StartPoint = pts[0], IsClosed = false, IsFilled = false };
        for (int i = 1; i < pts.Count; i++) fig.Segments.Add(new LineSegment(pts[i], true));
        geom.Figures.Add(fig);

        var path = new Path { Data = geom, Stroke = palette[0], StrokeThickness = 2 };
        _canvas!.Children.Add(path); FadeIn(path, 0);

        foreach (var pt in pts)
        {
            var dot = new Ellipse { Width = 8, Height = 8, Fill = palette[0] };
            Canvas.SetLeft(dot, pt.X - 4); Canvas.SetTop(dot, pt.Y - 4);
            _canvas.Children.Add(dot);
        }
    }

    private void RenderQuadrant(Brush[] palette)
    {
        var items = GetItems();
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var lineH = ChartGeometry.DrawLine(0, cy, w, cy, textBrush, 1);
        var lineV = ChartGeometry.DrawLine(cx, 0, cx, h, textBrush, 1);
        _canvas!.Children.Add(lineH); _canvas.Children.Add(lineV);

        var lbl1 = CreateLabel("Q1", w * 0.75, h * 0.25, 13, textBrush);
        var lbl2 = CreateLabel("Q2", w * 0.25, h * 0.25, 13, textBrush);
        var lbl3 = CreateLabel("Q3", w * 0.25, h * 0.75, 13, textBrush);
        var lbl4 = CreateLabel("Q4", w * 0.75, h * 0.75, 13, textBrush);
        _canvas.Children.Add(lbl1); _canvas.Children.Add(lbl2); _canvas.Children.Add(lbl3); _canvas.Children.Add(lbl4);

        if (items.Count == 0) return;

        // Bối cảnh: Label "x,y" nếu có, không thì dùng Value trải đều trên mỗi góc.
        double minX = double.MaxValue, maxX = double.MinValue, minY = double.MaxValue, maxY = double.MinValue;
        var parsed = new List<(double X, double Y)>();
        for (int i = 0; i < items.Count; i++)
        {
            double x = i, y = items[i].Value;
            var parts = items[i].Label?.Split(new[] { ',' });
            if (parts is { Length: 2 } &&
                double.TryParse(parts[0].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double px) &&
                double.TryParse(parts[1].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double py))
            { x = px; y = py; }
            parsed.Add((x, y));
            minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
            minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
        }
        if (maxX <= minX) maxX = minX + 1;
        if (maxY <= minY) maxY = minY + 1;

        for (int i = 0; i < parsed.Count; i++)
        {
            double nx = (parsed[i].X - minX) / (maxX - minX);
            double ny = (parsed[i].Y - minY) / (maxY - minY);
            int qi = (ny >= 0.5 ? 0 : 2) + (nx >= 0.5 ? 0 : 1);
            var brush = WithOpacity(palette[qi % palette.Length] as SolidColorBrush ?? new SolidColorBrush(Colors.SteelBlue), 0.9);
            var dot = new Ellipse { Width = 8, Height = 8, Fill = brush };
            double dx = 12 + nx * (w - 24), dy = 12 + (1 - ny) * (h - 24);
            Canvas.SetLeft(dot, dx - 4); Canvas.SetTop(dot, dy - 4);
            _canvas.Children.Add(dot); FadeIn(dot, i);
        }
    }

    private void RenderHeatmap(Brush[]? palette = null)
    {
        palette ??= DefaultPalette();
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        if (w <= 0 || h <= 0) return;
        int cols = 10, rows = 10;
        double cw = w / cols, ch = h / rows;
        const double gap = 2;

        double minV = items.Min(i => i.Value);
        double maxV = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxV) || maxV <= minV) maxV = minV + 1;

        // Ramp xanh theo template: color-mix(#257de0, #ffffff) với p từ 8% → 93%.
        var baseColor = (palette[0] as SolidColorBrush ?? new SolidColorBrush(Color.FromRgb(0x25, 0x7d, 0xe0))).Color;

        int idx = 0;
        var interactiveElements = new List<UIElement>();

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                if (idx >= items.Count) break;
                var it = items[idx++];
                double ratio = 0.08 + NumericMath.Clamp((it.Value - minV) / (maxV - minV), 0, 1) * 0.85;

                var brush = new SolidColorBrush(Color.FromRgb(
                    (byte)(baseColor.R * ratio + 255 * (1 - ratio)),
                    (byte)(baseColor.G * ratio + 255 * (1 - ratio)),
                    (byte)(baseColor.B * ratio + 255 * (1 - ratio))));
                brush.Freeze();

                var rect = ChartGeometry.DrawRect(x * cw + gap / 2, y * ch + gap / 2,
                    Math.Max(0, cw - gap), Math.Max(0, ch - gap), brush, new CornerRadius(3));
                _canvas!.Children.Add(rect); 
                interactiveElements.Add(rect);
                if (AnimationDuration > 0) FadeIn(rect, Math.Min(idx, 40));
            }
        }

        // Setup hover animations for heatmap cells (rects: Center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderCalendarHeatmap(Brush[] palette) => RenderHeatmap(palette);

    /// <summary>Ma trận tương quan kiểu lưới bong bóng theo template: bán kính ~ |giá trị|,
    /// dương xanh / âm đỏ, độ đậm theo |giá trị|.</summary>
    private void RenderCorrelationMatrix(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        int n = (int)Math.Floor(Math.Sqrt(items.Count));
        if (n < 2) { RenderHeatmap(palette); return; }

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        if (w <= 0 || h <= 0) return;
        double cell = Math.Min(w / n, h / n);
        double offsetX = (w - cell * n) / 2, offsetY = (h - cell * n) / 2;
        double maxR = cell / 2 - 1;

        var upColor = (UpBrush as SolidColorBrush)!.Color;
        var downColor = (DownBrush as SolidColorBrush)!.Color;

        int idx = 0;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                if (idx >= items.Count) break;
                var it = items[idx++];
                double v = NumericMath.Clamp(it.Value, -1, 1);
                double r = Math.Max(1.5, Math.Abs(v) * maxR);
                double opacity = 0.46 + Math.Abs(v) * 0.54;

                var color = v >= 0 ? upColor : downColor;
                var brush = new SolidColorBrush(Color.FromArgb((byte)(255 * opacity), color.R, color.G, color.B));
                brush.Freeze();

                double cx = offsetX + x * cell + cell / 2;
                double cy = offsetY + y * cell + cell / 2;
                var dot = new Ellipse { Width = r * 2, Height = r * 2, Fill = brush };
                Canvas.SetLeft(dot, cx - r); Canvas.SetTop(dot, cy - r);
                _canvas!.Children.Add(dot);
                FadeIn(dot, Math.Min(idx, 40));
            }
        }
    }

    private void RenderRadialHeatmap() => RenderPolarArea(DefaultPalette());

    private void RenderErrorBars(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = 28, top = 24;
        double ch = h - top - bottom;
        if (ch <= 0) return;

        int cnt = items.Count;
        double slot = w / cnt;

        var (dataMin, dataMax) = SafeRange(items.Select(i => i.Value));
        double scaleMin = Math.Min(0, dataMin);
        double span = dataMax - scaleMin;
        if (!NumericMath.IsFinite(span) || span <= 0) span = 1;
        double YOf(double v) => top + ch - NumericMath.Clamp((v - scaleMin) / span, 0, 1) * ch;

        for (int i = 0; i < cnt; i++)
        {
            var it = items[i];
            double x = i * slot + slot / 2;
            double y = YOf(it.Value);
            double err = Math.Abs(it.Value) * 0.1 + span * 0.03;
            double yErrTop = YOf(it.Value + err);
            double yErrBot = YOf(it.Value - err);

            var errBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
            var line = ChartGeometry.DrawLine(x, yErrTop, x, yErrBot, errBrush, 1.5);
            var cap1 = ChartGeometry.DrawLine(x - 4, yErrTop, x + 4, yErrTop, errBrush, 1.5);
            var cap2 = ChartGeometry.DrawLine(x - 4, yErrBot, x + 4, yErrBot, errBrush, 1.5);
            _canvas!.Children.Add(line); _canvas.Children.Add(cap1); _canvas.Children.Add(cap2);

            var dot = new Ellipse { Width = 8, Height = 8, Fill = palette[0] };
            Canvas.SetLeft(dot, x - 4); Canvas.SetTop(dot, y - 4);
            _canvas.Children.Add(dot);
            FadeIn(line, i); FadeIn(dot, i);
        }
    }

    private void RenderControlChart(Brush[] palette)
    {
        var items = GetItems();
        if (items.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bottom = 28, top = 24;
        double ch = h - top - bottom;
        if (ch <= 0) return;

        int cnt = items.Count;
        double edge = 5;
        double slot = (w - edge * 2) / Math.Max(1, cnt - 1);

        double mean = items.Average(i => i.Value);
        double std = Math.Sqrt(items.Average(i => Math.Pow(i.Value - mean, 2)));
        double ucl = mean + 3 * std;
        double lcl = mean - 3 * std;

        double maxV = Math.Max(ucl, items.Max(i => i.Value));
        double minV = Math.Min(lcl, items.Min(i => i.Value));
        if (!NumericMath.IsFinite(maxV) || maxV <= minV) maxV = minV + 1;

        double YOf(double v) => top + ch - (v - minV) / (maxV - minV) * ch;
        double yMean = YOf(mean), yUCL = YOf(ucl), yLCL = YOf(lcl);

        // Dải thông số #00b894 opacity 0.12 giữa LCL và UCL (theo template).
        var bandColor = (UpBrush as SolidColorBrush)!.Color;
        var band = ChartGeometry.DrawRect(0, yUCL, w, Math.Max(0, yLCL - yUCL),
            new SolidColorBrush(Color.FromArgb(31, bandColor.R, bandColor.G, bandColor.B)), new CornerRadius(0));
        _canvas!.Children.Add(band);

        _canvas.Children.Add(ChartGeometry.DrawLine(0, yMean, w, yMean, UpBrush, 1));
        _canvas.Children.Add(ChartGeometry.DrawLine(0, yUCL, w, yUCL, DownBrush, 1, new DoubleCollection { 5, 5 }));
        _canvas.Children.Add(ChartGeometry.DrawLine(0, yLCL, w, yLCL, DownBrush, 1, new DoubleCollection { 5, 5 }));

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var lblUcl = CreateLabel("UCL " + ucl.ToString("0.#", CultureInfo.InvariantCulture), w - 4, yUCL - 12, 9, textBrush, TextAlignment.Right);
        var lblMean = CreateLabel("TB " + mean.ToString("0.#", CultureInfo.InvariantCulture), w - 4, yMean - 12, 9, textBrush, TextAlignment.Right);
        var lblLcl = CreateLabel("LCL " + lcl.ToString("0.#", CultureInfo.InvariantCulture), w - 4, yLCL + 3, 9, textBrush, TextAlignment.Right);
        _canvas.Children.Add(lblUcl); _canvas.Children.Add(lblMean); _canvas.Children.Add(lblLcl);

        var pts = new List<Point>();
        for (int i = 0; i < cnt; i++)
        {
            double x = edge + i * slot;
            double y = YOf(items[i].Value);
            pts.Add(new Point(x, y));
        }
        var geom = new PathGeometry();
        var fig = new PathFigure { StartPoint = pts[0], IsClosed = false, IsFilled = false };
        for (int i = 1; i < pts.Count; i++) fig.Segments.Add(new LineSegment(pts[i], true));
        geom.Figures.Add(fig);
        var path = new Path { Data = geom, Stroke = palette[0], StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round };
        _canvas.Children.Add(path);

        foreach (var pt in pts)
        {
            bool outlier = pt.Y < yUCL || pt.Y > yLCL;
            var dot = new Ellipse { Width = 7, Height = 7, Fill = outlier ? DownBrush : palette[0] };
            Canvas.SetLeft(dot, pt.X - 3.5); Canvas.SetTop(dot, pt.Y - 3.5);
            _canvas.Children.Add(dot);
        }
    }

    // ================== NHÓM 6: LUỒNG & QUAN HỆ ==================

    private void RenderSankey()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        if (w <= 0 || h <= 0) return;

        double nodeW = 10, pad = 6;
        double leftX = 60, rightX = w - 70;
        double total = items.Sum(i => Math.Max(0, i.Value));
        if (!NumericMath.IsFinite(total) || total <= 0) return;

        double usableH = h - 16 - pad * (items.Count - 1);
        if (usableH <= 0) return;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);

        // Nút nguồn (trái) xếp dọc, mọi dòng chảy hội về một nút đích (phải).
        double srcY = 8;
        double dstY = 8;
        double dstUsable = usableH;

        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double v = Math.Max(0, it.Value);
            double thickness = v / total * usableH;
            if (thickness <= 0) continue;

            var brush = it.Brush ?? DefaultPalette()[i % DefaultPalette().Length];
            double y0 = srcY;
            double y1 = dstY;

            // Dải Bezier: mép trên rồi mép dưới, độ trong 0.45 theo template.
            var geom = new PathGeometry();
            var fig = new PathFigure
            {
                StartPoint = new Point(leftX + nodeW, y0),
                IsClosed = true,
                IsFilled = true
            };
            double midX = (leftX + nodeW + rightX) / 2;
            fig.Segments.Add(new BezierSegment(
                new Point(midX, y0), new Point(midX, y1), new Point(rightX, y1), true));
            fig.Segments.Add(new LineSegment(new Point(rightX, y1 + thickness), true));
            fig.Segments.Add(new BezierSegment(
                new Point(midX, y1 + thickness), new Point(midX, y0 + thickness), new Point(leftX + nodeW, y0 + thickness), true));
            geom.Figures.Add(fig);

            var ribbon = new Path { Data = geom, Fill = WithOpacity(brush as SolidColorBrush ?? new SolidColorBrush(Colors.SteelBlue), 0.45) };
            _canvas!.Children.Add(ribbon); 
            interactiveElements.Add(ribbon);
            FadeIn(ribbon, i);

            var srcNode = ChartGeometry.DrawRect(leftX, y0, nodeW, thickness, brush, new CornerRadius(2));
            _canvas.Children.Add(srcNode); FadeIn(srcNode, i);

            if (!string.IsNullOrEmpty(it.Label))
            {
                var lbl = CreateLabel(it.Label, leftX - 6, y0 + thickness / 2 - 7, 9.5, ValueInkBrush, TextAlignment.Right);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }

            srcY += thickness + pad;
            dstY += thickness;
        }

        var dstNode = ChartGeometry.DrawRect(rightX, 8, nodeW, dstUsable, DefaultPalette()[0], new CornerRadius(2));
        _canvas.Children.Add(dstNode);
        interactiveElements.Add(dstNode);

        // Setup hover animations for sankey ribbons and nodes (paths/rects: Center origin)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderAlluvial() => RenderSankey();
    private void RenderChord() => RenderRadar(DefaultPalette());

    private void RenderNetworkGraph()
    {
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int nodes = 8;
        double r = Math.Min(w, h) / 2 - 40;
        double cx = w / 2, cy = h / 2;

        var pts = new List<Point>();
        for (int i = 0; i < nodes; i++)
        {
            double a = i * 2 * Math.PI / nodes;
            pts.Add(new Point(cx + r * Math.Cos(a), cy + r * Math.Sin(a)));
        }

        var rand = new Random(42);
        for (int i = 0; i < nodes; i++)
            for (int j = i + 1; j < nodes; j++)
                if (rand.NextDouble() > 0.5)
                {
                    var line = ChartGeometry.DrawLine(pts[i].X, pts[i].Y, pts[j].X, pts[j].Y, Brushes.Gray, 1);
                    _canvas!.Children.Add(line);
                }

        var interactiveElements = new List<UIElement>();

        for (int i = 0; i < nodes; i++)
        {
            var dot = new Ellipse { Width = 20, Height = 20, Fill = DefaultPalette()[i % DefaultPalette().Length] };
            Canvas.SetLeft(dot, pts[i].X - 10); Canvas.SetTop(dot, pts[i].Y - 10);
            _canvas!.Children.Add(dot); 
            interactiveElements.Add(dot);
            FadeIn(dot, i);
        }

        // Setup hover animations for network nodes (circles: Center origin with pulse)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderArcDiagram()
    {
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int nodes = 10;
        double y = h / 2;
        double slot = w / (nodes + 1);

        for (int i = 0; i < nodes; i++)
        {
            double x = (i + 1) * slot;
            var dot = new Ellipse { Width = 12, Height = 12, Fill = DefaultPalette()[i % DefaultPalette().Length] };
            Canvas.SetLeft(dot, x - 6); Canvas.SetTop(dot, y - 6);
            _canvas!.Children.Add(dot);
        }

        var rand = new Random(42);
        for (int i = 0; i < nodes; i++)
            for (int j = i + 1; j < nodes; j++)
                if (rand.NextDouble() > 0.7)
                {
                    double x1 = (i + 1) * slot, x2 = (j + 1) * slot;
                    double cx = (x1 + x2) / 2, rad = Math.Abs(x2 - x1) / 2;
                    var geom = new PathGeometry();
                    var fig = new PathFigure { StartPoint = new Point(x1, y), IsClosed = false, IsFilled = false };
                    fig.Segments.Add(new ArcSegment(new Point(x2, y), new Size(rad, rad), 0, false, SweepDirection.Clockwise, true));
                    geom.Figures.Add(fig);
                    var path = new Path { Data = geom, Stroke = Brushes.Gray, StrokeThickness = 1 };
                    _canvas!.Children.Add(path);
                }
    }

    private void RenderTree()
    {
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int levels = 3;
        int[] perLevel = { 1, 3, 7 };

        double slotH = h / (levels + 1);

        var pts = new List<List<Point>>();
        for (int l = 0; l < levels; l++)
        {
            var levelPts = new List<Point>();
            double slotW = w / (perLevel[l] + 1);
            for (int i = 0; i < perLevel[l]; i++)
                levelPts.Add(new Point((i + 1) * slotW, (l + 1) * slotH));
            pts.Add(levelPts);
        }

        for (int l = 1; l < levels; l++)
        {
            for (int i = 0; i < pts[l].Count; i++)
            {
                int pi = i * pts[l - 1].Count / pts[l].Count;
                if (pi >= pts[l - 1].Count) pi = pts[l - 1].Count - 1;
                var line = ChartGeometry.DrawLine(pts[l - 1][pi].X, pts[l - 1][pi].Y, pts[l][i].X, pts[l][i].Y, Brushes.Gray, 1);
                _canvas!.Children.Add(line);
            }
        }

        var interactiveElements = new List<UIElement>();

        for (int l = 0; l < levels; l++)
        {
            for (int i = 0; i < pts[l].Count; i++)
            {
                var dot = new Ellipse { Width = 24, Height = 24, Fill = DefaultPalette()[l % DefaultPalette().Length] };
                Canvas.SetLeft(dot, pts[l][i].X - 12); Canvas.SetTop(dot, pts[l][i].Y - 12);
                _canvas!.Children.Add(dot); 
                interactiveElements.Add(dot);
            }
        }

        // Setup hover animations for tree nodes (circles: Center origin with pulse)
        foreach (var el in interactiveElements)
            SetupHoverAnimation(el, ChartHoverOrigin.Center);

        // Dim others on hover
        if (EnableHoverAnimations && interactiveElements.Count > 0)
        {
            foreach (var el in interactiveElements)
            {
                el.MouseEnter += (s, e) => DimOthers(interactiveElements, el);
                el.MouseLeave += (s, e) => DimOthers(interactiveElements, null);
            }
        }
    }

    private void RenderDendrogram() => RenderTree();

    // ================== NHÓM 7: KPI, ĐỒNG HỒ & WIDGET ==================

    private void RenderGauge()
    {
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h * 0.62;
        double thick = Math.Min(16, Math.Min(w, h) / 8);
        double r = Math.Min(w / 2, cy) - thick - 6;
        if (r <= thick) return;

        const double startDeg = -210, sweepDeg = 240;
        var trackBrush = GetThemeBrush("BorderBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));

        // Vòng cung nền + 3 vùng màu (xanh / vàng / đỏ) theo template.
        _canvas!.Children.Add(ChartGeometry.DrawArc(new Point(cx, cy), r, startDeg, 360, trackBrush, thick));
        _canvas.Children.Add(ChartGeometry.DrawArc(new Point(cx, cy), r, startDeg, sweepDeg * 0.6, WithOpacity(UpBrush as SolidColorBrush ?? new SolidColorBrush(Colors.SeaGreen), 0.25), thick));
        _canvas.Children.Add(ChartGeometry.DrawArc(new Point(cx, cy), r, startDeg + sweepDeg * 0.6, sweepDeg * 0.25, WithOpacity(DefaultPalette()[3] as SolidColorBrush ?? new SolidColorBrush(Colors.Goldenrod), 0.25), thick));
        _canvas.Children.Add(ChartGeometry.DrawArc(new Point(cx, cy), r, startDeg + sweepDeg * 0.85, sweepDeg * 0.15, WithOpacity(DownBrush as SolidColorBrush ?? new SolidColorBrush(Colors.IndianRed), 0.25), thick));

        var items = GetItems();
        if (items.Count == 0) return;

        double val = NumericMath.Clamp(items[0].Value, 0, 100);
        double angle = startDeg + sweepDeg * val / 100;

        // Kim vẽ tại đầu cung, sau đó quét tới vị trí hiện tại nếu có animation.
        double needleLen = r - thick;
        bool animate = AnimationDuration > 0;
        double drawDeg = animate ? startDeg : angle;
        var needleTip = new Point(cx + needleLen * Math.Cos(drawDeg * Math.PI / 180), cy + needleLen * Math.Sin(drawDeg * Math.PI / 180));
        var needle = ChartGeometry.DrawLine(cx, cy, needleTip.X, needleTip.Y, ValueInkBrush, 3.5);
        _canvas.Children.Add(needle);

        if (animate)
        {
            var rotate = new System.Windows.Media.RotateTransform(0) { CenterX = cx, CenterY = cy };
            needle.RenderTransform = rotate;
            rotate.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty,
                new DoubleAnimation(0, angle - startDeg, TimeSpan.FromMilliseconds(AnimationDuration))
                { EasingFunction = ZidimiAnimationTiming.EnterEasing });
        }

        var hub = new Ellipse { Width = 14, Height = 14, Fill = ValueInkBrush };
        Canvas.SetLeft(hub, cx - 7); Canvas.SetTop(hub, cy - 7);
        _canvas.Children.Add(hub);

        if (ShowValues)
        {
            var lbl = CreateLabel(val.ToString("0.#", CultureInfo.InvariantCulture) + "%", cx, cy + thick / 2 + 4, 17, ValueInkBrush);
            lbl.FontWeight = FontWeights.Bold;
            _canvas.Children.Add(lbl);

            var minLbl = CreateLabel("0", cx - r * 0.78, cy + r * 0.5, 9, GetThemeBrush("TextSecondaryBrush", Brushes.Gray));
            var maxLbl = CreateLabel("100", cx + r * 0.78, cy + r * 0.5, 9, GetThemeBrush("TextSecondaryBrush", Brushes.Gray));
            _canvas.Children.Add(minLbl); _canvas.Children.Add(maxLbl);
        }
    }

    private void RenderSpeedometer() => RenderGauge();

    private void RenderRingProgress()
    {
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;
        double r = Math.Min(w, h) / 2 - 15;
        double thick = 12;

        var track = BuildArcSegment(cx, cy, r - thick / 2, r + thick / 2, 0, 360);
        var trackPath = new Path { Data = track, Stroke = GetThemeBrush("BorderBrush", Brushes.Gray), StrokeThickness = thick };
        _canvas!.Children.Add(trackPath);

        var items = GetItems();
        if (items.Count > 0)
        {
            double val = items[0].Value;
            double sweep = 360 * val / 100;
            var prog = BuildArcSegment(cx, cy, r - thick / 2, r + thick / 2, -90, sweep);
            var progPath = new Path { Data = prog, Stroke = DefaultPalette()[0], StrokeThickness = thick, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            _canvas.Children.Add(progPath);

            if (ShowValues)
            {
                var lbl = CreateLabel(val.ToString("0", CultureInfo.InvariantCulture) + "%", cx, cy - 11, 20, ValueInkBrush);
                lbl.FontWeight = FontWeights.Bold;
                _canvas.Children.Add(lbl);
            }
        }
    }

    private void RenderActivityRings()
    {
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;
        int rings = 3;
        double maxR = Math.Min(w, h) / 2 - 10;

        var items = GetItems();
        for (int i = 0; i < rings && i < items.Count; i++)
        {
            double r = maxR - i * 30;
            double thick = 12;
            double val = items[i].Value;

            var track = BuildArcSegment(cx, cy, r - thick / 2, r + thick / 2, 0, 360);
            var trackPath = new Path { Data = track, Stroke = GetThemeBrush("BorderBrush", Brushes.Gray), StrokeThickness = thick };
            _canvas!.Children.Add(trackPath);

            double sweep = 360 * val / 100;
            var prog = BuildArcSegment(cx, cy, r - thick / 2, r + thick / 2, -90, sweep);
            var progPath = new Path { Data = prog, Stroke = DefaultPalette()[i % DefaultPalette().Length], StrokeThickness = thick, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            _canvas.Children.Add(progPath);
        }
    }

    private void RenderProgressBars()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        if (w <= 0 || h <= 0) return;
        int cnt = items.Count;
        double labelH = ShowValues || ShowAxisLabels ? 14 : 0;
        double slot = h / Math.Max(1, cnt);
        double bh = Math.Min(slot - labelH - 4, 10);
        if (bh < 4) bh = 4;

        var trackBrush = GetThemeBrush("BorderBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        double trackW = w - 8;

        for (int i = 0; i < cnt; i++)
        {
            var it = items[i];
            double rowY = i * slot;
            double y = rowY + labelH + (slot - labelH - bh) / 2;
            double pct = NumericMath.Clamp(it.Value, 0, 100);
            double bw = pct / 100.0 * trackW;

            var track = ChartGeometry.DrawRect(4, y, trackW, bh, trackBrush, new CornerRadius(bh / 2));
            _canvas!.Children.Add(track);

            if (bw > 0)
            {
                var bar = ChartGeometry.DrawRect(4, y, bw, bh, it.Brush ?? DefaultPalette()[i % DefaultPalette().Length], new CornerRadius(bh / 2));
                _canvas.Children.Add(bar);
                GrowIn(bar, 4, ChartAnimationType.Right, i);
            }

            if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
            {
                var lbl = CreateLabel(it.Label, 4, rowY, 9.5, textBrush, TextAlignment.Left);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 100);
            }
            if (ShowValues)
            {
                var lbl = CreateLabel(pct.ToString("0", CultureInfo.InvariantCulture) + "%", w - 4, rowY, 9.5, ValueInkBrush, TextAlignment.Right);
                _canvas.Children.Add(lbl); FadeIn(lbl, i, 200);
            }
        }
    }

    private void RenderSegmentedProgress()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double slotH = h / items.Count;
        double bh = slotH * 0.5;

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            int segments = 10;
            double segW = (w - 40) / segments;
            double filled = it.Value / 100.0 * segments;

            double y = i * slotH + (slotH - bh) / 2;
            var brush = it.Brush ?? DefaultPalette()[i % DefaultPalette().Length];

            for (int s = 0; s < segments; s++)
            {
                var segBrush = s < filled ? brush : GetThemeBrush("BorderBrush", Brushes.Gray);
                var rect = ChartGeometry.DrawRect(20 + s * segW + 2, y, segW - 4, bh, segBrush, new CornerRadius(4));
                _canvas!.Children.Add(rect); FadeIn(rect, i * segments + s);
            }
        }
    }

    private void RenderLiquidFill()
    {
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;
        double r = Math.Min(w, h) / 2 - 10;

        var items = GetItems();
        double val = items.Count > 0 ? items[0].Value : 50;

        var track = new Ellipse { Width = r * 2, Height = r * 2, Stroke = GetThemeBrush("BorderBrush", Brushes.Gray), StrokeThickness = 2 };
        Canvas.SetLeft(track, cx - r); Canvas.SetTop(track, cy - r);
        _canvas!.Children.Add(track);

        double fillH = r * 2 * NumericMath.Clamp(val, 0, 100) / 100;
        var water = new Rectangle { Width = r * 2, Height = fillH, Fill = WithOpacity(DefaultPalette()[0] as SolidColorBrush ?? new SolidColorBrush(Colors.SteelBlue), 0.9) };
        Canvas.SetLeft(water, cx - r); Canvas.SetTop(water, cy + r - fillH);
        // Kẹp nước trong hình tròn chứa để không tràn ra ngoài viền.
        water.Clip = new System.Windows.Media.EllipseGeometry(new Point(r, fillH - r), r, r);
        _canvas.Children.Add(water);

        if (ShowValues)
        {
            var lbl = CreateLabel(val.ToString("0", CultureInfo.InvariantCulture) + "%", cx, cy - 11, 18, ValueInkBrush);
            lbl.FontWeight = FontWeights.Bold;
            _canvas.Children.Add(lbl);
        }
    }

    private void RenderThermometer() => RenderGauge();

    private void RenderBattery()
    {
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double bw = w * 0.6, bh = h * 0.4;
        double x = (w - bw) / 2, y = (h - bh) / 2;
        double tipW = bw * 0.1, tipH = bh * 0.3;

        var body = new Rectangle { Width = bw, Height = bh, RadiusX = 8, RadiusY = 8, Stroke = Brushes.Gray, StrokeThickness = 2 };
        Canvas.SetLeft(body, x); Canvas.SetTop(body, y);
        _canvas!.Children.Add(body);

        var tip = new Rectangle { Width = tipW, Height = tipH, Fill = Brushes.Gray };
        Canvas.SetLeft(tip, x + bw); Canvas.SetTop(tip, y + (bh - tipH) / 2);
        _canvas.Children.Add(tip);

        var items = GetItems();
        if (items.Count > 0)
        {
            double val = items[0].Value;
            double fillW = (bw - 4) * val / 100;
            var fill = new Rectangle { Width = fillW, Height = bh - 4, RadiusX = 6, RadiusY = 6, Fill = DefaultPalette()[val > 50 ? 2 : (val > 20 ? 3 : 7)] };
            Canvas.SetLeft(fill, x + 2); Canvas.SetTop(fill, y + 2);
            _canvas.Children.Add(fill);

            if (ShowValues)
            {
                var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
                var lbl = CreateLabel(val.ToString(ValueStringFormat) + "%", w / 2, y + bh + 16, 14, textBrush);
                _canvas.Children.Add(lbl);
            }
        }
    }

    private void RenderStatCard()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        var it = items[0];
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);

        // Theo template: nhãn nhỏ phía trên, số lớn đậm màu mực chính.
        if (ShowAxisLabels && !string.IsNullOrEmpty(it.Label))
        {
            var nameLbl = CreateLabel(it.Label, w / 2, h * 0.22, 11, textBrush);
            _canvas!.Children.Add(nameLbl);
        }

        var lblValue = CreateLabel(FormatValue(it.Value), w / 2, h * 0.42, 30, ValueInkBrush);
        lblValue.FontWeight = FontWeights.Bold;
        _canvas.Children.Add(lblValue);
        FadeIn(lblValue, 0);
    }

    private void RenderEqualizerVU()
    {
        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int bars = 16;
        double bw = w / bars * 0.7;
        double gap = w / bars * 0.3;

        var rand = new Random(42);
        for (int i = 0; i < bars; i++)
        {
            double hgt = rand.NextDouble() * h * 0.8;
            double x = i * (bw + gap) + gap / 2;
            double y = h - hgt;

            var brush = DefaultPalette()[(int)(hgt / h * DefaultPalette().Length) % DefaultPalette().Length];
            var rect = ChartGeometry.DrawRect(x, y, bw, hgt, brush, new CornerRadius(2));
            _canvas!.Children.Add(rect); FadeIn(rect, i);
        }
    }

    private void RenderLiveMonitor()
    {
        var items = GetItems();
        if (items.Count < 2) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        int cnt = items.Count;
        double slot = w / Math.Max(1, cnt - 1);

        double maxV = items.Max(i => i.Value);
        double minV = items.Min(i => i.Value);
        if (!NumericMath.IsFinite(maxV) || maxV <= minV) maxV = minV + 1;

        var pts = new List<Point>();
        for (int i = 0; i < cnt; i++)
        {
            double x = i * slot;
            double y = h - 20 - (items[i].Value - minV) / (maxV - minV) * (h - 40);
            pts.Add(new Point(x, y));
        }

        var geom = new PathGeometry();
        var fig = new PathFigure { StartPoint = pts[0], IsClosed = false, IsFilled = false };
        for (int i = 1; i < pts.Count; i++) fig.Segments.Add(new LineSegment(pts[i], true));
        geom.Figures.Add(fig);

        var path = new Path { Data = geom, Stroke = DefaultPalette()[0], StrokeThickness = 2 };
        _canvas!.Children.Add(path);
    }

    private void RenderTileMap() => RenderTreemap();

    private void RenderWordCloud()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double maxV = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxV) || maxV <= 0) maxV = 1;

        var rand = new Random(42);
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double fs = 10 + NumericMath.Clamp(Math.Abs(it.Value) / maxV, 0, 1) * 24;
            double x = rand.NextDouble() * Math.Max(1, w - 160) + 20;
            double y = rand.NextDouble() * Math.Max(1, h - 60) + 20;

            var lbl = CreateLabel(it.Label, x, y, fs, it.Brush ?? DefaultPalette()[i % DefaultPalette().Length], TextAlignment.Left);
            lbl.FontWeight = FontWeights.Bold;
            _canvas!.Children.Add(lbl); FadeIn(lbl, i);
        }
    }

    private void RenderSpiral()
    {
        var items = GetItems();
        if (items.Count == 0) return;

        double w = _canvas?.ActualWidth ?? 0, h = _canvas?.ActualHeight ?? 0;
        double cx = w / 2, cy = h / 2;
        double maxV = items.Max(i => i.Value);
        if (!NumericMath.IsFinite(maxV) || maxV <= 0) maxV = 1;

        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            double angle = i * 0.5;
            double maxRadius = Math.Min(w, h) / 2 - 8;
            double radius = Math.Min(angle * 10 + it.Value / maxV * 60, maxRadius);

            double x = cx + radius * Math.Cos(angle);
            double y = cy + radius * Math.Sin(angle);

            // Dải độ đậm dần dọc xoắn ốc 0.35 → 1.0 (theo template).
            double t = items.Count > 1 ? (double)i / (items.Count - 1) : 1;
            var brush = WithOpacity(it.Brush as SolidColorBrush ?? DefaultPalette()[0] as SolidColorBrush ?? new SolidColorBrush(Colors.SteelBlue), 0.35 + 0.65 * t);
            var dot = new Ellipse { Width = 10, Height = 10, Fill = brush };
            Canvas.SetLeft(dot, x - 5); Canvas.SetTop(dot, y - 5);
            _canvas!.Children.Add(dot); FadeIn(dot, i);
        }
    }
}