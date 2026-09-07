using System.Windows.Threading;
using Zidimi.UI.Wpf.Animations;
using Zidimi.UI.Wpf.Controls.ToolTip;
using System.Collections;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace Zidimi.UI.Wpf.Controls.Chart;

public class PieChartItem : DependencyObject
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(PieChartItem), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(PieChartItem), new FrameworkPropertyMetadata(0.0, null, CoerceFinite));

    public static readonly DependencyProperty BrushProperty =
        DependencyProperty.Register(nameof(Brush), typeof(Brush), typeof(PieChartItem), new PropertyMetadata(null));

    public static readonly DependencyProperty DisplayValueProperty =
        DependencyProperty.Register(nameof(DisplayValue), typeof(string), typeof(PieChartItem), new PropertyMetadata(null));

    public static readonly DependencyProperty PercentageProperty =
        DependencyProperty.Register(nameof(Percentage), typeof(double), typeof(PieChartItem), new PropertyMetadata(0.0));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    private static object CoerceFinite(DependencyObject d, object baseValue) => double.IsFinite((double)baseValue) ? baseValue : 0.0;

    public Brush? Brush
    {
        get => (Brush?)GetValue(BrushProperty);
        set => SetValue(BrushProperty, value);
    }

    public string? DisplayValue
    {
        get => (string?)GetValue(DisplayValueProperty);
        set => SetValue(DisplayValueProperty, value);
    }

    public double Percentage
    {
        get => (double)GetValue(PercentageProperty);
        internal set => SetValue(PercentageProperty, value);
    }

    public PieChartItem() { }

    public PieChartItem(string title, double value, Brush? brush = null, string? displayValue = null)
    {
        Title = title;
        Value = value;
        Brush = brush;
        DisplayValue = displayValue;
    }
}

/// <summary>
/// Native vector-rendered Pie and Donut chart control for WPF.
/// </summary>
[TemplatePart(Name = CanvasPartName, Type = typeof(Canvas))]
public class ZidimiPieChart : Control
{
    private const string CanvasPartName = "PART_Canvas";
    private Canvas? _canvas;
    private bool _rebuildQueued;
    private bool _animateNextRender = true;
    private double _lastRenderWidth = -1;
    private double _lastRenderHeight = -1;
    private readonly List<(object Item, string Title, double Value, Brush Brush)> _numericItems = [];
    private double _totalValue;
    private readonly List<Path> _slicePaths = [];

    private static readonly Brush[] DefaultPalette =
    [
        new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4)), // Fluent Blue
        new SolidColorBrush(Color.FromRgb(0x10, 0x7C, 0x41)), // Green
        new SolidColorBrush(Color.FromRgb(0xD8, 0x3B, 0x01)), // Orange
        new SolidColorBrush(Color.FromRgb(0x87, 0x64, 0xB8)), // Purple
        new SolidColorBrush(Color.FromRgb(0x00, 0xB7, 0xC3)), // Teal
        new SolidColorBrush(Color.FromRgb(0xFF, 0xB9, 0x00)), // Yellow
        new SolidColorBrush(Color.FromRgb(0xE8, 0x11, 0x23)), // Red
        new SolidColorBrush(Color.FromRgb(0x76, 0x76, 0x76))  // Gray
    ];

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(ZidimiPieChart),
            new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    public static readonly DependencyProperty LegendItemsProperty =
        DependencyProperty.Register(nameof(LegendItems), typeof(IReadOnlyList<PieChartItem>), typeof(ZidimiPieChart),
            new PropertyMetadata(Array.Empty<PieChartItem>()));

    public static readonly DependencyProperty HoleRatioProperty =
        DependencyProperty.Register(nameof(HoleRatio), typeof(double), typeof(ZidimiPieChart),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, OnRenderPropertyChanged, CoerceUnit));

    public static readonly DependencyProperty CenterContentProperty =
        DependencyProperty.Register(nameof(CenterContent), typeof(object), typeof(ZidimiPieChart),
            new PropertyMetadata(null));

    public static readonly DependencyProperty CenterContentTemplateProperty =
        DependencyProperty.Register(nameof(CenterContentTemplate), typeof(DataTemplate), typeof(ZidimiPieChart),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ShowLegendProperty =
        DependencyProperty.Register(nameof(ShowLegend), typeof(bool), typeof(ZidimiPieChart),
            new PropertyMetadata(true));

    public static readonly DependencyProperty LegendPlacementProperty =
        DependencyProperty.Register(nameof(LegendPlacement), typeof(Dock), typeof(ZidimiPieChart),
            new PropertyMetadata(Dock.Right));

    public static readonly DependencyProperty HoveredIndexProperty =
        DependencyProperty.Register(nameof(HoveredIndex), typeof(int), typeof(ZidimiPieChart),
            new PropertyMetadata(-1, OnHoveredIndexChanged));

    public static readonly DependencyProperty SliceStrokeProperty =
        DependencyProperty.Register(nameof(SliceStroke), typeof(Brush), typeof(ZidimiPieChart),
            new PropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty SliceStrokeThicknessProperty =
        DependencyProperty.Register(nameof(SliceStrokeThickness), typeof(double), typeof(ZidimiPieChart),
            new FrameworkPropertyMetadata(1.5, OnRenderPropertyChanged, CoercePositiveFinite));

    public static readonly DependencyProperty MaximumRenderedSlicesProperty =
        DependencyProperty.Register(nameof(MaximumRenderedSlices), typeof(int), typeof(ZidimiPieChart),
            new FrameworkPropertyMetadata(24, OnRenderPropertyChanged, CoerceMaximumRenderedSlices));

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public IReadOnlyList<PieChartItem> LegendItems
    {
        get => (IReadOnlyList<PieChartItem>)GetValue(LegendItemsProperty);
        private set => SetValue(LegendItemsProperty, value);
    }

    public double HoleRatio
    {
        get => (double)GetValue(HoleRatioProperty);
        set => SetValue(HoleRatioProperty, value);
    }

    public object? CenterContent
    {
        get => GetValue(CenterContentProperty);
        set => SetValue(CenterContentProperty, value);
    }

    public DataTemplate? CenterContentTemplate
    {
        get => (DataTemplate?)GetValue(CenterContentTemplateProperty);
        set => SetValue(CenterContentTemplateProperty, value);
    }

    public bool ShowLegend
    {
        get => (bool)GetValue(ShowLegendProperty);
        set => SetValue(ShowLegendProperty, value);
    }

    public Dock LegendPlacement
    {
        get => (Dock)GetValue(LegendPlacementProperty);
        set => SetValue(LegendPlacementProperty, value);
    }

    public int HoveredIndex
    {
        get => (int)GetValue(HoveredIndexProperty);
        set => SetValue(HoveredIndexProperty, value);
    }

    public Brush? SliceStroke
    {
        get => (Brush?)GetValue(SliceStrokeProperty);
        set => SetValue(SliceStrokeProperty, value);
    }

    public double SliceStrokeThickness
    {
        get => (double)GetValue(SliceStrokeThicknessProperty);
        set => SetValue(SliceStrokeThicknessProperty, value);
    }

    /// <summary>Maximum number of WPF slice visuals. Smaller slices are aggregated into an Other slice.</summary>
    public int MaximumRenderedSlices
    {
        get => (int)GetValue(MaximumRenderedSlicesProperty);
        set => SetValue(MaximumRenderedSlicesProperty, value);
    }

    static ZidimiPieChart()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiPieChart), new FrameworkPropertyMetadata(typeof(ZidimiPieChart)));
    }

    public override void OnApplyTemplate()
    {
        if (_canvas != null)
            _canvas.SizeChanged -= OnCanvasSizeChanged;

        base.OnApplyTemplate();
        _canvas = GetTemplateChild(CanvasPartName) as Canvas;

        if (_canvas != null)
            _canvas.SizeChanged += OnCanvasSizeChanged;

        UpdateDataAndLegend();
        RequestRebuild(animate: true);
    }

    private void OnCanvasSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (Math.Abs(e.NewSize.Width - _lastRenderWidth) < 1.0 &&
            Math.Abs(e.NewSize.Height - _lastRenderHeight) < 1.0)
        {
            return;
        }

        RequestRebuild(animate: false);
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiPieChart chart)
        {
            if (e.OldValue is INotifyCollectionChanged oldColl)
                oldColl.CollectionChanged -= chart.OnCollectionChanged;

            if (e.NewValue is INotifyCollectionChanged newColl)
                newColl.CollectionChanged += chart.OnCollectionChanged;

            chart.UpdateDataAndLegend();
            chart.RequestRebuild(animate: true);
        }
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdateDataAndLegend();
        RequestRebuild(animate: true);
    }

    private static object CoerceUnit(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        return double.IsFinite(value) ? Math.Clamp(value, 0, 0.9) : 0.0;
    }

    private static object CoerceMaximumRenderedSlices(DependencyObject d, object baseValue)
        => Math.Clamp((int)baseValue, 4, 100);

    private static object CoercePositiveFinite(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        return double.IsFinite(value) ? Math.Max(0.1, value) : 0.1;
    }

    private static void OnRenderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiPieChart chart)
        {
            if (e.Property == MaximumRenderedSlicesProperty)
                chart.UpdateDataAndLegend();

            chart.RequestRebuild(animate: false);
        }
    }

    private static void OnHoveredIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiPieChart chart)
            chart.UpdateSliceHighlight();
    }

    protected override Size MeasureOverride(Size constraint)
    {
        Size desired = base.MeasureOverride(constraint);

        // Canvas inside the template measures to (0, 0).
        // Ensure adequate space is measured for the circular pie area.
        double chartDimension = 120.0;
        if (double.IsFinite(Height) && Height > 0)
            chartDimension = Math.Max(chartDimension, Height);
        else if (double.IsFinite(constraint.Height) && constraint.Height > 0 && !double.IsPositiveInfinity(constraint.Height))
            chartDimension = Math.Max(chartDimension, constraint.Height);

        if (LegendPlacement == Dock.Left || LegendPlacement == Dock.Right)
        {
            double minWidth = chartDimension + (ShowLegend ? 140.0 : 0.0);
            if (double.IsPositiveInfinity(constraint.Width))
                desired.Width = Math.Max(desired.Width, minWidth);
            else if (double.IsFinite(constraint.Width))
                desired.Width = Math.Min(constraint.Width, Math.Max(desired.Width, minWidth));

            if (double.IsPositiveInfinity(constraint.Height))
                desired.Height = Math.Max(desired.Height, chartDimension);
        }
        else
        {
            double minHeight = chartDimension + (ShowLegend ? 60.0 : 0.0);
            if (double.IsPositiveInfinity(constraint.Height))
                desired.Height = Math.Max(desired.Height, minHeight);
            if (double.IsPositiveInfinity(constraint.Width))
                desired.Width = Math.Max(desired.Width, chartDimension);
        }

        return desired;
    }

    private void UpdateDataAndLegend()
    {
        _numericItems.Clear();
        _totalValue = 0;

        var items = (ItemsSource as IEnumerable)?.Cast<object>()?.ToList();
        if (items == null || items.Count == 0)
        {
            if (LegendItems.Count > 0)
                LegendItems = Array.Empty<PieChartItem>();
            return;
        }

        double total = 0;
        int colorIdx = 0;

        foreach (var item in items)
        {
            if (item is PieChartItem pci)
            {
                if (ChartNumericGuard.IsFinitePositive(pci.Value))
                {
                    total += pci.Value;
                    var brush = pci.Brush ?? DefaultPalette[colorIdx % DefaultPalette.Length];
                    _numericItems.Add((pci, pci.Title, pci.Value, brush));
                    colorIdx++;
                }
            }
            else if (item is double val && ChartNumericGuard.IsFinitePositive(val))
            {
                total += val;
                _numericItems.Add((item, $"Item {colorIdx + 1}", val, DefaultPalette[colorIdx % DefaultPalette.Length]));
                colorIdx++;
            }
        }

        if (!ChartNumericGuard.IsFinitePositive(total))
        {
            if (LegendItems.Count > 0)
                LegendItems = Array.Empty<PieChartItem>();
            return;
        }

        if (_numericItems.Count > MaximumRenderedSlices)
        {
            int otherPaletteIndex = (_numericItems.Count - 1) % DefaultPalette.Length;
            var aggregated = ChartRenderHelper.TakeLargestWithOther(
                _numericItems,
                MaximumRenderedSlices,
                static item => item.Value,
                otherValue => (new PieChartItem("Other", otherValue, DefaultPalette[otherPaletteIndex]), "Other", otherValue, DefaultPalette[otherPaletteIndex]));
            _numericItems.Clear();
            _numericItems.AddRange(aggregated);
            total = _numericItems.Sum(static item => item.Value);
        }

        _totalValue = total;

        for (int i = 0; i < _numericItems.Count; i++)
        {
            var data = _numericItems[i];
            double pct = data.Value / total;
            if (data.Item is PieChartItem pci)
                pci.Percentage = pct;
        }

        var newLegend = _numericItems
            .Where(static item => item.Item is PieChartItem)
            .Select(static item => (PieChartItem)item.Item)
            .ToArray();

        if (!IsSameLegend(LegendItems, newLegend))
        {
            LegendItems = newLegend;
        }
    }

    private static bool IsSameLegend(IReadOnlyList<PieChartItem>? a, IReadOnlyList<PieChartItem>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a == null || b == null) return false;
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!ReferenceEquals(a[i], b[i])) return false;
        }
        return true;
    }

    private void RequestRebuild(bool animate = false)
    {
        if (animate)
            _animateNextRender = true;

        if (_canvas == null || !IsLoaded)
        {
            RebuildChart(_animateNextRender);
            _animateNextRender = false;
            return;
        }

        if (_rebuildQueued)
            return;

        _rebuildQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
        {
            _rebuildQueued = false;
            bool shouldAnimate = _animateNextRender;
            _animateNextRender = false;
            RebuildChart(shouldAnimate);
        }));
    }

    private void RebuildChart(bool animate = false)
    {
        if (_canvas == null || _canvas.ActualWidth <= 0 || _canvas.ActualHeight <= 0)
            return;

        _lastRenderWidth = _canvas.ActualWidth;
        _lastRenderHeight = _canvas.ActualHeight;

        _canvas.Children.Clear();
        _slicePaths.Clear();

        if (_numericItems.Count == 0 || !ChartNumericGuard.IsFinitePositive(_totalValue))
            return;

        double width = _canvas.ActualWidth;
        double height = _canvas.ActualHeight;
        double radius = Math.Min(width, height) / 2.0 - 6.0; // padding
        if (radius <= 0) return;

        Point center = new Point(width / 2.0, height / 2.0);
        double holeRatio = Math.Clamp(HoleRatio, 0.0, 0.9);
        double innerRadius = radius * holeRatio;

        bool enableInteractions = _numericItems.Count <= 16;
        bool animateSlices = animate && _numericItems.Count <= 12;

        // Calculate percentages & angles
        double startAngle = -90.0; // Top
        for (int i = 0; i < _numericItems.Count; i++)
        {
            var data = _numericItems[i];
            double pct = data.Value / _totalValue;

            double sweepAngle = pct * 360.0;
            if (sweepAngle >= 360.0) sweepAngle = 359.9999; // Prevent complete loop singularity in PathGeometry

            var geom = CreateSliceGeometry(center, innerRadius, radius, startAngle, sweepAngle);
            var scaleTransform = new ScaleTransform(1.0, 1.0, center.X, center.Y);
            var shadowEffect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 14,
                ShadowDepth = 3,
                Direction = 270,
                Opacity = 0.0,
                Color = Colors.Black
            };

            var path = new Path
            {
                Data = geom,
                Fill = data.Brush,
                Stroke = SliceStroke,
                StrokeThickness = SliceStrokeThickness,
                Tag = i,
                Opacity = animateSlices ? 0.0 : 1.0,
                RenderTransform = scaleTransform,
                Effect = enableInteractions ? shadowEffect : null,
                Cursor = enableInteractions ? Cursors.Hand : Cursors.Arrow,
                ToolTip = enableInteractions ? ZidimiToolTip.CreateChartBalloon(
                    data.Title,
                    (data.Item as PieChartItem)?.DisplayValue ?? data.Value.ToString("N1"),
                    data.Brush,
                    $"{pct:P1} of total") : null
            };

            if (enableInteractions)
            {
                int sliceIndex = i;
                path.MouseEnter += (s, e) => HoveredIndex = sliceIndex;
                path.MouseLeave += (s, e) => { if (HoveredIndex == sliceIndex) HoveredIndex = -1; };
            }

            _slicePaths.Add(path);
            _canvas.Children.Add(path);

            // Staggered slice entrance animation
            if (animateSlices)
            {
                scaleTransform.ScaleX = 0.85;
                scaleTransform.ScaleY = 0.85;
                var opacityAnim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    From = 0.0,
                    To = 1.0,
                    Duration = ZidimiAnimationTiming.Emphasis,
                    BeginTime = TimeSpan.FromMilliseconds(i * 35),
                    EasingFunction = ZidimiAnimationTiming.EnterEasing
                };
                var scaleAnimX = new System.Windows.Media.Animation.DoubleAnimation
                {
                    From = 0.85,
                    To = 1.0,
                    Duration = TimeSpan.FromMilliseconds(380),
                    BeginTime = TimeSpan.FromMilliseconds(i * 35),
                    EasingFunction = new System.Windows.Media.Animation.BackEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut, Amplitude = 0.25 }
                };
                var scaleAnimY = new System.Windows.Media.Animation.DoubleAnimation
                {
                    From = 0.85,
                    To = 1.0,
                    Duration = TimeSpan.FromMilliseconds(380),
                    BeginTime = TimeSpan.FromMilliseconds(i * 35),
                    EasingFunction = new System.Windows.Media.Animation.BackEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut, Amplitude = 0.25 }
                };

                path.BeginAnimation(UIElement.OpacityProperty, opacityAnim);
                scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnimX);
                scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnimY);
            }

            startAngle += sweepAngle;
        }

        UpdateSliceHighlight();
    }

    private static PathGeometry CreateSliceGeometry(Point center, double innerRadius, double outerRadius, double startAngleDeg, double sweepAngleDeg)
    {
        double startAngleRad = startAngleDeg * Math.PI / 180.0;
        double endAngleRad = (startAngleDeg + sweepAngleDeg) * Math.PI / 180.0;

        Point pOuterStart = new Point(center.X + outerRadius * Math.Cos(startAngleRad), center.Y + outerRadius * Math.Sin(startAngleRad));
        Point pOuterEnd = new Point(center.X + outerRadius * Math.Cos(endAngleRad), center.Y + outerRadius * Math.Sin(endAngleRad));

        bool isLargeArc = sweepAngleDeg > 180.0;
        var figure = new PathFigure { StartPoint = pOuterStart, IsClosed = true, IsFilled = true };

        figure.Segments.Add(new ArcSegment(pOuterEnd, new Size(outerRadius, outerRadius), 0, isLargeArc, SweepDirection.Clockwise, true));

        if (innerRadius > 0)
        {
            Point pInnerEnd = new Point(center.X + innerRadius * Math.Cos(endAngleRad), center.Y + innerRadius * Math.Sin(endAngleRad));
            Point pInnerStart = new Point(center.X + innerRadius * Math.Cos(startAngleRad), center.Y + innerRadius * Math.Sin(startAngleRad));

            figure.Segments.Add(new LineSegment(pInnerEnd, true));
            figure.Segments.Add(new ArcSegment(pInnerStart, new Size(innerRadius, innerRadius), 0, isLargeArc, SweepDirection.Counterclockwise, true));
        }
        else
        {
            figure.Segments.Add(new LineSegment(center, true));
        }

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    private void UpdateSliceHighlight()
    {
        if (_canvas == null) return;
        Point center = new Point(_canvas.ActualWidth / 2.0, _canvas.ActualHeight / 2.0);

        for (int i = 0; i < _slicePaths.Count; i++)
        {
            var path = _slicePaths[i];
            var scale = path.RenderTransform as ScaleTransform;
            if (scale == null)
            {
                scale = new ScaleTransform(1.0, 1.0, center.X, center.Y);
                path.RenderTransform = scale;
            }

            var shadow = path.Effect as System.Windows.Media.Effects.DropShadowEffect;

            if (i == HoveredIndex)
            {
                Canvas.SetZIndex(path, 20);

                var scaleAnim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    To = 1.07,
                    Duration = TimeSpan.FromMilliseconds(220),
                    EasingFunction = new System.Windows.Media.Animation.BackEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut, Amplitude = 0.3 }
                };
                var opAnim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    To = 1.0,
                    Duration = ZidimiAnimationTiming.Fast
                };

                scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
                path.BeginAnimation(UIElement.OpacityProperty, opAnim);

                if (shadow != null)
                {
                    var shadowAnim = new System.Windows.Media.Animation.DoubleAnimation
                    {
                        To = 0.35,
                        Duration = TimeSpan.FromMilliseconds(200)
                    };
                    shadow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty, shadowAnim);
                }
            }
            else
            {
                Canvas.SetZIndex(path, 1);
                double targetOpacity = HoveredIndex >= 0 ? 0.70 : 1.0;

                var scaleAnim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    To = 1.0,
                    Duration = TimeSpan.FromMilliseconds(200),
                    EasingFunction = ZidimiAnimationTiming.EnterEasing
                };
                var opAnim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    To = targetOpacity,
                    Duration = ZidimiAnimationTiming.Fast
                };

                scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
                path.BeginAnimation(UIElement.OpacityProperty, opAnim);

                if (shadow != null)
                {
                    var shadowAnim = new System.Windows.Media.Animation.DoubleAnimation
                    {
                        To = 0.0,
                        Duration = ZidimiAnimationTiming.Fast
                    };
                    shadow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty, shadowAnim);
                }
            }
        }
    }
}
