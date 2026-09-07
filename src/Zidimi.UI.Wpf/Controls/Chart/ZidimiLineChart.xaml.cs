using System.Windows.Threading;
using Zidimi.UI.Wpf.Animations;
using Zidimi.UI.Wpf.Controls.ToolTip;
using System.Collections;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace Zidimi.UI.Wpf.Controls.Chart;

/// <summary>
/// Native vector-rendered Line and Area chart control for WPF, ideal for real-time performance graphs and sparklines.
/// </summary>
[TemplatePart(Name = CanvasPartName, Type = typeof(Canvas))]
public class ZidimiLineChart : Control
{
    private const string CanvasPartName = "PART_Canvas";
    private Canvas? _canvas;
    private bool _rebuildQueued;

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(null, OnItemsSourceChanged));

    public static readonly DependencyProperty StrokeProperty =
        DependencyProperty.Register(nameof(Stroke), typeof(Brush), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(2.5, OnRenderPropertyChanged, CoercePositiveFinite));

    public static readonly DependencyProperty IsAreaFilledProperty =
        DependencyProperty.Register(nameof(IsAreaFilled), typeof(bool), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(true, OnRenderPropertyChanged));

    public static readonly DependencyProperty AreaBrushProperty =
        DependencyProperty.Register(nameof(AreaBrush), typeof(Brush), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty ShowDataPointsProperty =
        DependencyProperty.Register(nameof(ShowDataPoints), typeof(bool), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(false, OnRenderPropertyChanged));

    public static readonly DependencyProperty DataPointRadiusProperty =
        DependencyProperty.Register(nameof(DataPointRadius), typeof(double), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(3.5, OnRenderPropertyChanged, CoercePositiveFinite));

    public static readonly DependencyProperty IsCurvedProperty =
        DependencyProperty.Register(nameof(IsCurved), typeof(bool), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(true, OnRenderPropertyChanged));

    public static readonly DependencyProperty ShowGridLinesProperty =
        DependencyProperty.Register(nameof(ShowGridLines), typeof(bool), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(true, OnRenderPropertyChanged));

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(double?), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double?), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty MaximumRenderedPointsProperty =
        DependencyProperty.Register(nameof(MaximumRenderedPoints), typeof(int), typeof(ZidimiLineChart),
            new FrameworkPropertyMetadata(250, OnRenderPropertyChanged, CoerceMaximumRenderedPoints));

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public Brush? Stroke
    {
        get => (Brush?)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public bool IsAreaFilled
    {
        get => (bool)GetValue(IsAreaFilledProperty);
        set => SetValue(IsAreaFilledProperty, value);
    }

    public Brush? AreaBrush
    {
        get => (Brush?)GetValue(AreaBrushProperty);
        set => SetValue(AreaBrushProperty, value);
    }

    public bool ShowDataPoints
    {
        get => (bool)GetValue(ShowDataPointsProperty);
        set => SetValue(ShowDataPointsProperty, value);
    }

    public double DataPointRadius
    {
        get => (double)GetValue(DataPointRadiusProperty);
        set => SetValue(DataPointRadiusProperty, value);
    }

    public bool IsCurved
    {
        get => (bool)GetValue(IsCurvedProperty);
        set => SetValue(IsCurvedProperty, value);
    }

    public bool ShowGridLines
    {
        get => (bool)GetValue(ShowGridLinesProperty);
        set => SetValue(ShowGridLinesProperty, value);
    }

    public double? Minimum
    {
        get => (double?)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double? Maximum
    {
        get => (double?)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Maximum number of data points converted into WPF geometry/visuals per render.</summary>
    public int MaximumRenderedPoints
    {
        get => (int)GetValue(MaximumRenderedPointsProperty);
        set => SetValue(MaximumRenderedPointsProperty, value);
    }

    static ZidimiLineChart()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiLineChart), new FrameworkPropertyMetadata(typeof(ZidimiLineChart)));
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
        if (d is ZidimiLineChart chart)
        {
            if (e.OldValue is INotifyCollectionChanged oldColl)
                oldColl.CollectionChanged -= chart.OnCollectionChanged;

            if (e.NewValue is INotifyCollectionChanged newColl)
                newColl.CollectionChanged += chart.OnCollectionChanged;

            chart.RequestRebuild();
        }
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => RequestRebuild();

    private static object CoerceMaximumRenderedPoints(DependencyObject d, object baseValue)
        => Math.Clamp((int)baseValue, 16, 5000);

    private static object CoercePositiveFinite(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        return double.IsFinite(value) ? Math.Max(0.1, value) : 0.1;
    }

    private static void OnRenderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiLineChart chart)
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

        var rawList = (ItemsSource as IEnumerable)?.Cast<object>()?.ToList();
        if (rawList == null || rawList.Count < 2)
            return;

        var values = new List<double>();
        foreach (var item in rawList)
        {
            if (item is double d && ChartNumericGuard.IsFinite(d)) values.Add(d);
            else if (item is float f && ChartNumericGuard.IsFinite(f)) values.Add(f);
            else if (item is int i) values.Add(i);
            else if (item is long l) values.Add(l);
            else if (item is Point p && ChartNumericGuard.IsFinite(p.Y)) values.Add(p.Y);
        }

        if (values.Count < 2) return;

        var renderedValues = values.Count <= MaximumRenderedPoints
            ? values
            : ChartRenderHelper.SampleEvenly(values, MaximumRenderedPoints);

        double width = _canvas.ActualWidth;
        double height = _canvas.ActualHeight;

        double min = Minimum is double explicitMin && ChartNumericGuard.IsFinite(explicitMin) ? explicitMin : values.Min();
        double max = Maximum is double explicitMax && ChartNumericGuard.IsFinite(explicitMax) ? explicitMax : values.Max();
        if (!ChartNumericGuard.IsFinite(min) || !ChartNumericGuard.IsFinite(max)) return;
        if (max < min) (min, max) = (max, min);
        if (Math.Abs(max - min) < 0.0001)
        {
            max += 1.0;
            min = Math.Max(0, min - 1.0);
        }

        var strokeBrush = Stroke ?? (TryFindResource("AccentBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4));
        var gridBrush = (TryFindResource("BorderBrush") as Brush) ?? new SolidColorBrush(Color.FromArgb(30, 128, 128, 128));

        // Draw grid lines
        if (ShowGridLines)
        {
            int gridLines = 3;
            for (int i = 0; i <= gridLines; i++)
            {
                double y = (height / gridLines) * i;
                _canvas.Children.Add(new Line
                {
                    X1 = 0,
                    Y1 = y,
                    X2 = width,
                    Y2 = y,
                    Stroke = gridBrush,
                    StrokeThickness = 1,
                    StrokeDashArray = new DoubleCollection { 3, 3 }
                });
            }
        }

        // Map data points
        double padding = 6.0;
        double usableHeight = height - (padding * 2);
        double stepX = (width - padding * 2) / (renderedValues.Count - 1);

        var points = new List<Point>(renderedValues.Count);
        for (int i = 0; i < renderedValues.Count; i++)
        {
            double x = padding + i * stepX;
            double norm = (renderedValues[i] - min) / (max - min);
            double y = padding + (1.0 - norm) * usableHeight;
            points.Add(new Point(x, y));
        }

        // Create line figure
        var lineFigure = new PathFigure { StartPoint = points[0], IsClosed = false };
        var areaFigure = new PathFigure { StartPoint = points[0], IsClosed = true };

        if (IsCurved)
        {
            AddCurvedSegments(lineFigure, points);
            AddCurvedSegments(areaFigure, points);
        }
        else
        {
            for (int i = 1; i < points.Count; i++)
            {
                lineFigure.Segments.Add(new LineSegment(points[i], true));
                areaFigure.Segments.Add(new LineSegment(points[i], true));
            }
        }

        // Close area to bottom
        areaFigure.Segments.Add(new LineSegment(new Point(points[^1].X, height), true));
        areaFigure.Segments.Add(new LineSegment(new Point(points[0].X, height), true));

        // Clip geometry for left-to-right sweep reveal animation
        var clipRect = new RectangleGeometry(new Rect(0, 0, 0, height));
        var clipAnim = new System.Windows.Media.Animation.RectAnimation
        {
            From = new Rect(0, 0, 0, height),
            To = new Rect(0, 0, width + 20, height),
            Duration = ZidimiAnimationTiming.Slow,
            EasingFunction = ZidimiAnimationTiming.EnterEasing
        };
        clipRect.BeginAnimation(RectangleGeometry.RectProperty, clipAnim);

        // Render filled area
        if (IsAreaFilled)
        {
            var areaGeom = new PathGeometry();
            areaGeom.Figures.Add(areaFigure);

            Brush fillBrush = AreaBrush ?? CreateDefaultAreaBrush(strokeBrush);
            var areaPath = new Path
            {
                Data = areaGeom,
                Fill = fillBrush,
                Clip = clipRect,
                IsHitTestVisible = false,
                Opacity = 0.0
            };

            var areaOpacityAnim = new System.Windows.Media.Animation.DoubleAnimation
            {
                From = 0.0,
                To = 1.0,
                Duration = ZidimiAnimationTiming.Emphasis,
                EasingFunction = ZidimiAnimationTiming.EnterEasing
            };
            areaPath.BeginAnimation(UIElement.OpacityProperty, areaOpacityAnim);
            _canvas.Children.Add(areaPath);
        }

        // Render line
        var lineGeom = new PathGeometry();
        lineGeom.Figures.Add(lineFigure);
        var linePath = new Path
        {
            Data = lineGeom,
            Stroke = strokeBrush,
            StrokeThickness = StrokeThickness,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Clip = clipRect,
            IsHitTestVisible = false
        };
        _canvas.Children.Add(linePath);

        // Render data points
        if (ShowDataPoints)
        {
            bool renderInteractivePoints = points.Count <= 120;
            for (int i = 0; i < points.Count && renderInteractivePoints; i++)
            {
                var pt = points[i];
                double val = renderedValues[i];
                var dotScale = new ScaleTransform(0.0, 0.0);
                var dotShadow = new System.Windows.Media.Effects.DropShadowEffect
                {
                    BlurRadius = 12,
                    ShadowDepth = 2,
                    Direction = 270,
                    Opacity = 0.0,
                    Color = Colors.Black
                };

                var dot = new Ellipse
                {
                    Width = DataPointRadius * 3.5,
                    Height = DataPointRadius * 3.5,
                    Fill = strokeBrush,
                    Stroke = Brushes.White,
                    StrokeThickness = 1.5,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    RenderTransform = dotScale,
                    Effect = dotShadow,
                    Cursor = Cursors.Hand,
                    ToolTip = ZidimiToolTip.CreateChartBalloon(
                        $"Point #{i + 1}",
                        val.ToString("N1"),
                        strokeBrush,
                        $"Normalized: {(val - min) / (max - min):P0}")
                };

                // Hover animation
                dot.MouseEnter += (s, e) =>
                {
                    Canvas.SetZIndex(dot, 20);
                    var hoverScaleAnim = new System.Windows.Media.Animation.DoubleAnimation
                    {
                        To = 1.6,
                        Duration = ZidimiAnimationTiming.Fast,
                        EasingFunction = ZidimiAnimationTiming.EmphasisEasing
                    };
                    var hoverShadowAnim = new System.Windows.Media.Animation.DoubleAnimation
                    {
                        To = 0.45,
                        Duration = ZidimiAnimationTiming.Fast
                    };
                    dotScale.BeginAnimation(ScaleTransform.ScaleXProperty, hoverScaleAnim);
                    dotScale.BeginAnimation(ScaleTransform.ScaleYProperty, hoverScaleAnim);
                    dotShadow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty, hoverShadowAnim);
                };

                dot.MouseLeave += (s, e) =>
                {
                    Canvas.SetZIndex(dot, 1);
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
                    dotScale.BeginAnimation(ScaleTransform.ScaleXProperty, leaveScaleAnim);
                    dotScale.BeginAnimation(ScaleTransform.ScaleYProperty, leaveScaleAnim);
                    dotShadow.BeginAnimation(System.Windows.Media.Effects.DropShadowEffect.OpacityProperty, leaveShadowAnim);
                };

                Canvas.SetLeft(dot, pt.X - dot.Width / 2);
                Canvas.SetTop(dot, pt.Y - dot.Height / 2);

                // Pop-in entrance animation
                var dotPopAnimX = new System.Windows.Media.Animation.DoubleAnimation
                {
                    From = 0.0,
                    To = 1.0,
                    Duration = ZidimiAnimationTiming.Emphasis,
                    BeginTime = TimeSpan.FromMilliseconds(200 + i * 35),
                    EasingFunction = ZidimiAnimationTiming.EmphasisEasing
                };
                var dotPopAnimY = new System.Windows.Media.Animation.DoubleAnimation
                {
                    From = 0.0,
                    To = 1.0,
                    Duration = ZidimiAnimationTiming.Emphasis,
                    BeginTime = TimeSpan.FromMilliseconds(200 + i * 35),
                    EasingFunction = ZidimiAnimationTiming.EmphasisEasing
                };

                dotScale.BeginAnimation(ScaleTransform.ScaleXProperty, dotPopAnimX);
                dotScale.BeginAnimation(ScaleTransform.ScaleYProperty, dotPopAnimY);

                _canvas.Children.Add(dot);
            }
        }
    }

    private static void AddCurvedSegments(PathFigure figure, List<Point> points)
    {
        for (int i = 0; i < points.Count - 1; i++)
        {
            Point p0 = i > 0 ? points[i - 1] : points[i];
            Point p1 = points[i];
            Point p2 = points[i + 1];
            Point p3 = i + 2 < points.Count ? points[i + 2] : p2;

            double tension = 0.5;
            Point cp1 = new Point(p1.X + (p2.X - p0.X) * tension / 3.0, p1.Y + (p2.Y - p0.Y) * tension / 3.0);
            Point cp2 = new Point(p2.X - (p3.X - p1.X) * tension / 3.0, p2.Y - (p3.Y - p1.Y) * tension / 3.0);

            figure.Segments.Add(new BezierSegment(cp1, cp2, p2, true));
        }
    }

    private static Brush CreateDefaultAreaBrush(Brush strokeBrush)
    {
        Color baseColor = Colors.DodgerBlue;
        if (strokeBrush is SolidColorBrush scb)
            baseColor = scb.Color;

        return new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop(Color.FromArgb(90, baseColor.R, baseColor.G, baseColor.B), 0.0),
                new GradientStop(Color.FromArgb(5, baseColor.R, baseColor.G, baseColor.B), 1.0)
            }
        };
    }
}
