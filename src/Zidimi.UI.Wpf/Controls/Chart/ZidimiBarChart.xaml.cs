using System.Windows.Threading;
using Zidimi.UI.Wpf.Animations;
using Zidimi.UI.Wpf.Controls.ToolTip;
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Zidimi.UI.Wpf.Controls.Chart;

public class BarChartItem : DependencyObject
{
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(BarChartItem), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(BarChartItem), new FrameworkPropertyMetadata(0.0, null, CoerceFinite));

    public static readonly DependencyProperty BrushProperty =
        DependencyProperty.Register(nameof(Brush), typeof(Brush), typeof(BarChartItem), new PropertyMetadata(null));

    public static readonly DependencyProperty DisplayValueProperty =
        DependencyProperty.Register(nameof(DisplayValue), typeof(string), typeof(BarChartItem), new PropertyMetadata(null));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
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

    public BarChartItem() { }

    public BarChartItem(string label, double value, Brush? brush = null, string? displayValue = null)
    {
        Label = label;
        Value = value;
        Brush = brush;
        DisplayValue = displayValue;
    }
}

/// <summary>
/// Native vector-rendered Column/Bar chart control for WPF.
/// </summary>
[TemplatePart(Name = CanvasPartName, Type = typeof(Canvas))]
public class ZidimiBarChart : Control
{
    private const string CanvasPartName = "PART_Canvas";
    private Canvas? _canvas;
    private bool _rebuildQueued;

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(ZidimiBarChart),
            new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(ZidimiBarChart),
            new FrameworkPropertyMetadata(Orientation.Vertical, OnRenderPropertyChanged));

    public static readonly DependencyProperty BarCornerRadiusProperty =
        DependencyProperty.Register(nameof(BarCornerRadius), typeof(CornerRadius), typeof(ZidimiBarChart),
            new FrameworkPropertyMetadata(new CornerRadius(4), OnRenderPropertyChanged));

    public static readonly DependencyProperty ShowGridLinesProperty =
        DependencyProperty.Register(nameof(ShowGridLines), typeof(bool), typeof(ZidimiBarChart),
            new FrameworkPropertyMetadata(true, OnRenderPropertyChanged));

    public static readonly DependencyProperty ShowAxisLabelsProperty =
        DependencyProperty.Register(nameof(ShowAxisLabels), typeof(bool), typeof(ZidimiBarChart),
            new FrameworkPropertyMetadata(true, OnRenderPropertyChanged));

    public static readonly DependencyProperty ShowValuesProperty =
        DependencyProperty.Register(nameof(ShowValues), typeof(bool), typeof(ZidimiBarChart),
            new FrameworkPropertyMetadata(true, OnRenderPropertyChanged));

    public static readonly DependencyProperty BarBrushProperty =
        DependencyProperty.Register(nameof(BarBrush), typeof(Brush), typeof(ZidimiBarChart),
            new FrameworkPropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty MaximumRenderedBarsProperty =
        DependencyProperty.Register(nameof(MaximumRenderedBars), typeof(int), typeof(ZidimiBarChart),
            new FrameworkPropertyMetadata(120, OnRenderPropertyChanged, CoerceMaximumRenderedBars));

    public static readonly DependencyProperty MaxBarThicknessProperty =
        DependencyProperty.Register(nameof(MaxBarThickness), typeof(double), typeof(ZidimiBarChart),
            new FrameworkPropertyMetadata(36.0, OnRenderPropertyChanged, CoercePositiveFinite));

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

    public bool ShowAxisLabels
    {
        get => (bool)GetValue(ShowAxisLabelsProperty);
        set => SetValue(ShowAxisLabelsProperty, value);
    }

    public bool ShowValues
    {
        get => (bool)GetValue(ShowValuesProperty);
        set => SetValue(ShowValuesProperty, value);
    }

    public Brush? BarBrush
    {
        get => (Brush?)GetValue(BarBrushProperty);
        set => SetValue(BarBrushProperty, value);
    }

    /// <summary>Maximum number of bars rendered as WPF elements in one pass.</summary>
    public int MaximumRenderedBars
    {
        get => (int)GetValue(MaximumRenderedBarsProperty);
        set => SetValue(MaximumRenderedBarsProperty, value);
    }

    public double MaxBarThickness
    {
        get => (double)GetValue(MaxBarThicknessProperty);
        set => SetValue(MaxBarThicknessProperty, value);
    }

    static ZidimiBarChart()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiBarChart), new FrameworkPropertyMetadata(typeof(ZidimiBarChart)));
    }

    public override void OnApplyTemplate()
    {
        if (_canvas != null)
            _canvas.SizeChanged -= OnCanvasSizeChanged;

        base.OnApplyTemplate();
        _canvas = GetTemplateChild(CanvasPartName) as Canvas;

        if (_canvas != null)
            _canvas.SizeChanged += OnCanvasSizeChanged;

        RebuildChart();
    }

    private void OnCanvasSizeChanged(object? sender, SizeChangedEventArgs e) => RequestRebuild();

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiBarChart chart)
        {
            if (e.OldValue is INotifyCollectionChanged oldColl)
                oldColl.CollectionChanged -= chart.OnCollectionChanged;

            if (e.NewValue is INotifyCollectionChanged newColl)
                newColl.CollectionChanged += chart.OnCollectionChanged;

            chart.RequestRebuild();
        }
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => RequestRebuild();

    private static object CoerceMaximumRenderedBars(DependencyObject d, object baseValue)
        => Math.Clamp((int)baseValue, 8, 2000);

    private static object CoercePositiveFinite(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        return double.IsFinite(value) ? Math.Max(0.1, value) : 0.1;
    }

    private static void OnRenderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiBarChart chart)
            chart.RequestRebuild();
    }

    private void RequestRebuild()
    {
        if (_canvas == null || !IsLoaded)
        {
            RebuildChart();
            return;
        }

        if (_rebuildQueued)
            return;

        _rebuildQueued = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
        {
            _rebuildQueued = false;
            RebuildChart();
        }));
    }

    private void RebuildChart()
    {
        if (_canvas == null || _canvas.ActualWidth <= 0 || _canvas.ActualHeight <= 0)
            return;

        _canvas.Children.Clear();

        var items = (ItemsSource as IEnumerable)?.Cast<object>()?.ToList();
        if (items == null || items.Count == 0)
            return;

        var barItems = new List<(string Label, double Value, Brush? Brush, string? Display)>();
        double maxVal = 0;

        foreach (var itm in items)
        {
            if (itm is BarChartItem bci && ChartNumericGuard.IsFinite(bci.Value))
            {
                var safeValue = Math.Max(0, bci.Value);
                barItems.Add((bci.Label, safeValue, bci.Brush, bci.DisplayValue));
                if (safeValue > maxVal) maxVal = safeValue;
            }
            else if (itm is double d && ChartNumericGuard.IsFinite(d))
            {
                var safeValue = Math.Max(0, d);
                barItems.Add(($"Item {barItems.Count + 1}", safeValue, null, null));
                if (safeValue > maxVal) maxVal = safeValue;
            }
        }

        if (barItems.Count == 0) return;
        if (barItems.Count > MaximumRenderedBars)
            barItems = ChartRenderHelper.SampleEvenly(barItems, MaximumRenderedBars);

        maxVal = barItems.Max(item => item.Value);
        if (maxVal <= 0) maxVal = 1.0;

        double width = _canvas.ActualWidth;
        double height = _canvas.ActualHeight;

        var textBrush = (TryFindResource("TextSecondaryBrush") as Brush) ?? Brushes.Gray;
        var gridBrush = (TryFindResource("BorderBrush") as Brush) ?? new SolidColorBrush(Color.FromArgb(40, 128, 128, 128));
        var defaultBarBrush = BarBrush ?? (TryFindResource("AccentBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4));

        double bottomPadding = ShowAxisLabels ? 24.0 : 4.0;
        double topPadding = ShowValues ? 22.0 : 4.0;
        double chartHeight = height - bottomPadding - topPadding;
        if (chartHeight <= 0) return;

        // Draw grid lines
        if (ShowGridLines)
        {
            int gridStepCount = 4;
            for (int i = 0; i <= gridStepCount; i++)
            {
                double y = topPadding + (chartHeight / gridStepCount) * i;
                var line = new Line
                {
                    X1 = 0,
                    Y1 = y,
                    X2 = width,
                    Y2 = y,
                    Stroke = gridBrush,
                    StrokeThickness = 1,
                    StrokeDashArray = i < gridStepCount ? new DoubleCollection { 3, 3 } : null
                };
                _canvas.Children.Add(line);
            }
        }

        // Draw bars
        double availableWidth = width;
        int count = barItems.Count;
        double slotWidth = availableWidth / count;
        double barWidth = Math.Min(slotWidth * 0.65, MaxBarThickness);

        bool enableInteractions = count <= 80;
        bool staggerAnimation = count <= 40;

        for (int i = 0; i < count; i++)
        {
            var item = barItems[i];
            double barHeight = Math.Max((item.Value / maxVal) * chartHeight, 2.0);
            double barX = i * slotWidth + (slotWidth - barWidth) / 2.0;
            double barY = topPadding + (chartHeight - barHeight);

            var barScale = new ScaleTransform(1.0, 1.0);
            var barShadow = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 14,
                ShadowDepth = 3,
                Direction = 270,
                Opacity = 0.0,
                Color = Colors.Black
            };

            // Bar shape (using border for CornerRadius and rich styling)
            var barBorder = new Border
            {
                Width = barWidth,
                Height = 0.0, // animated to barHeight
                Background = item.Brush ?? defaultBarBrush,
                CornerRadius = BarCornerRadius,
                RenderTransformOrigin = new Point(0.5, 1.0),
                RenderTransform = barScale,
                Effect = enableInteractions ? barShadow : null,
                ToolTip = enableInteractions ? ZidimiToolTip.CreateChartBalloon(
                    item.Label,
                    item.Display ?? item.Value.ToString("N1"),
                    item.Brush ?? defaultBarBrush,
                    $"{item.Value / maxVal:P1} of max") : null,
                Cursor = enableInteractions ? Cursors.Hand : Cursors.Arrow
            };

            // Hover interactions are disabled for dense charts to avoid per-bar handlers/effects.
            if (enableInteractions)
            {
                barBorder.MouseEnter += (s, e) =>
            {
                Canvas.SetZIndex(barBorder, 10);
                var hoverScaleAnim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    To = 1.06,
                    Duration = ZidimiAnimationTiming.Fast,
                    EasingFunction = new System.Windows.Media.Animation.BackEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut, Amplitude = 0.3 }
                };
                var hoverShadowAnim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    To = 0.35,
                    Duration = ZidimiAnimationTiming.Fast
                };

                barScale.BeginAnimation(ScaleTransform.ScaleXProperty, hoverScaleAnim);
                barScale.BeginAnimation(ScaleTransform.ScaleYProperty, hoverScaleAnim);
                barShadow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty, hoverShadowAnim);
            };

            barBorder.MouseLeave += (s, e) =>
            {
                Canvas.SetZIndex(barBorder, 1);
                var leaveScaleAnim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    To = 1.0,
                    Duration = ZidimiAnimationTiming.Fast,
                    EasingFunction = ZidimiAnimationTiming.EnterEasing
                };
                var leaveShadowAnim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    To = 0.0,
                    Duration = ZidimiAnimationTiming.Fast
                };

                barScale.BeginAnimation(ScaleTransform.ScaleXProperty, leaveScaleAnim);
                barScale.BeginAnimation(ScaleTransform.ScaleYProperty, leaveScaleAnim);
                barShadow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty, leaveShadowAnim);
            };

            }

            Canvas.SetLeft(barBorder, barX);
            Canvas.SetTop(barBorder, topPadding + chartHeight); // anchor at base, Height growth pushes upward via alignment or SetTop animation

            // Growth animation
            var heightAnim = new System.Windows.Media.Animation.DoubleAnimation
            {
                From = 0.0,
                To = barHeight,
                Duration = TimeSpan.FromMilliseconds(420),
                BeginTime = staggerAnimation ? TimeSpan.FromMilliseconds(i * 35) : TimeSpan.Zero,
                EasingFunction = new System.Windows.Media.Animation.BackEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut, Amplitude = 0.15 }
            };
            var topAnim = new System.Windows.Media.Animation.DoubleAnimation
            {
                From = topPadding + chartHeight,
                To = barY,
                Duration = TimeSpan.FromMilliseconds(420),
                BeginTime = staggerAnimation ? TimeSpan.FromMilliseconds(i * 35) : TimeSpan.Zero,
                EasingFunction = new System.Windows.Media.Animation.BackEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut, Amplitude = 0.15 }
            };

            barBorder.BeginAnimation(FrameworkElement.HeightProperty, heightAnim);
            barBorder.BeginAnimation(Canvas.TopProperty, topAnim);

            _canvas.Children.Add(barBorder);

            // Value text on top
            if (ShowValues)
            {
                var valBlock = new TextBlock
                {
                    Text = item.Display ?? item.Value.ToString("0.#", CultureInfo.InvariantCulture),
                    FontSize = 10,
                    Foreground = textBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    Opacity = 0.0
                };
                valBlock.Measure(new Size(slotWidth, topPadding));
                double textX = i * slotWidth + (slotWidth - valBlock.DesiredSize.Width) / 2.0;
                double textY = Math.Max(0, barY - valBlock.DesiredSize.Height - 2);

                Canvas.SetLeft(valBlock, textX);
                Canvas.SetTop(valBlock, textY);

                var valFadeAnim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    From = 0.0,
                    To = 1.0,
                    Duration = TimeSpan.FromMilliseconds(260),
                    BeginTime = staggerAnimation ? TimeSpan.FromMilliseconds(i * 35 + 220) : TimeSpan.FromMilliseconds(220),
                    EasingFunction = ZidimiAnimationTiming.EnterEasing
                };
                valBlock.BeginAnimation(UIElement.OpacityProperty, valFadeAnim);

                _canvas.Children.Add(valBlock);
            }

            // Axis Label underneath
            if (ShowAxisLabels)
            {
                var labelBlock = new TextBlock
                {
                    Text = item.Label,
                    FontSize = 11,
                    Foreground = textBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = slotWidth - 4,
                    Opacity = 0.0
                };
                labelBlock.Measure(new Size(slotWidth, bottomPadding));
                double textX = i * slotWidth + (slotWidth - labelBlock.DesiredSize.Width) / 2.0;
                double textY = height - bottomPadding + 4;

                Canvas.SetLeft(labelBlock, textX);
                Canvas.SetTop(labelBlock, textY);

                var labelFadeAnim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    From = 0.0,
                    To = 1.0,
                    Duration = TimeSpan.FromMilliseconds(260),
                    BeginTime = TimeSpan.FromMilliseconds(i * 35 + 100),
                    EasingFunction = ZidimiAnimationTiming.EnterEasing
                };
                labelBlock.BeginAnimation(UIElement.OpacityProperty, labelFadeAnim);

                _canvas.Children.Add(labelBlock);
            }
        }
    }

}
