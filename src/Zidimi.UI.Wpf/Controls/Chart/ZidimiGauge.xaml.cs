using Zidimi.UI.Wpf.Animations;
using Zidimi.UI.Wpf.Controls.ToolTip;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace Zidimi.UI.Wpf.Controls.Chart;

/// <summary>
/// Circular radial gauge / speedometer meter control for metrics like CPU, RAM, Disk or Network usage.
/// </summary>
[TemplatePart(Name = CanvasPartName, Type = typeof(Canvas))]
[TemplatePart(Name = ValueTextBlockPartName, Type = typeof(TextBlock))]
public class ZidimiGauge : Control
{
    private const string CanvasPartName = "PART_Canvas";
    private const string ValueTextBlockPartName = "PART_ValueText";

    private Canvas? _canvas;
    private Path? _trackPath;
    private Path? _progressPath;

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(ZidimiGauge),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, OnRenderPropertyChanged, CoerceValue));

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(ZidimiGauge),
            new FrameworkPropertyMetadata(0.0, OnRangePropertyChanged, CoerceMinimum));

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(ZidimiGauge),
            new FrameworkPropertyMetadata(100.0, OnRangePropertyChanged, CoerceMaximum));

    public static readonly DependencyProperty UnitProperty =
        DependencyProperty.Register(nameof(Unit), typeof(string), typeof(ZidimiGauge),
            new PropertyMetadata("%"));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(ZidimiGauge),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ThicknessProperty =
        DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(ZidimiGauge),
            new FrameworkPropertyMetadata(14.0, OnRenderPropertyChanged, CoercePositiveFinite));

    public static readonly DependencyProperty StartAngleProperty =
        DependencyProperty.Register(nameof(StartAngle), typeof(double), typeof(ZidimiGauge),
            new FrameworkPropertyMetadata(-210.0, OnRenderPropertyChanged, CoerceFinite));

    public static readonly DependencyProperty SweepAngleProperty =
        DependencyProperty.Register(nameof(SweepAngle), typeof(double), typeof(ZidimiGauge),
            new FrameworkPropertyMetadata(240.0, OnRenderPropertyChanged, CoerceSweep));

    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(nameof(TrackBrush), typeof(Brush), typeof(ZidimiGauge),
            new PropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty ProgressBrushProperty =
        DependencyProperty.Register(nameof(ProgressBrush), typeof(Brush), typeof(ZidimiGauge),
            new PropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty ValueStringFormatProperty =
        DependencyProperty.Register(nameof(ValueStringFormat), typeof(string), typeof(ZidimiGauge),
            new PropertyMetadata("{0:0.#}"));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    public double StartAngle
    {
        get => (double)GetValue(StartAngleProperty);
        set => SetValue(StartAngleProperty, value);
    }

    public double SweepAngle
    {
        get => (double)GetValue(SweepAngleProperty);
        set => SetValue(SweepAngleProperty, value);
    }

    public Brush? TrackBrush
    {
        get => (Brush?)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    public Brush? ProgressBrush
    {
        get => (Brush?)GetValue(ProgressBrushProperty);
        set => SetValue(ProgressBrushProperty, value);
    }

    public string ValueStringFormat
    {
        get => (string)GetValue(ValueStringFormatProperty);
        set => SetValue(ValueStringFormatProperty, value);
    }

    static ZidimiGauge()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiGauge), new FrameworkPropertyMetadata(typeof(ZidimiGauge)));
    }

    public override void OnApplyTemplate()
    {
        if (_canvas != null)
            _canvas.SizeChanged -= OnCanvasSizeChanged;

        base.OnApplyTemplate();
        _canvas = GetTemplateChild(CanvasPartName) as Canvas;

        if (_canvas != null)
            _canvas.SizeChanged += OnCanvasSizeChanged;

        RebuildGauge();
    }

    private void OnCanvasSizeChanged(object? sender, SizeChangedEventArgs e) => RebuildGauge();

    private static readonly DependencyProperty AnimatedSweepProperty =
        DependencyProperty.Register(nameof(AnimatedSweep), typeof(double), typeof(ZidimiGauge),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender, OnAnimatedSweepChanged));

    private double AnimatedSweep
    {
        get => (double)GetValue(AnimatedSweepProperty);
        set => SetValue(AnimatedSweepProperty, value);
    }

    private static void OnAnimatedSweepChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiGauge gauge)
            gauge.UpdateProgressArcOnly();
    }

    private static void OnRangePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ZidimiGauge gauge) return;
        gauge.CoerceValue(MinimumProperty);
        gauge.CoerceValue(MaximumProperty);
        gauge.CoerceValue(ValueProperty);
        gauge.RebuildGauge();
    }

    private static object CoerceFinite(DependencyObject d, object baseValue)
        => double.IsFinite((double)baseValue) ? baseValue : 0.0;

    private static object CoercePositiveFinite(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        return double.IsFinite(value) ? Math.Max(0.1, value) : 0.1;
    }

    private static object CoerceSweep(DependencyObject d, object baseValue)
    {
        var value = (double)baseValue;
        if (double.IsPositiveInfinity(value)) return 360.0;
        return double.IsFinite(value) ? Math.Clamp(value, 0.0, 360.0) : 0.0;
    }

    private static object CoerceMinimum(DependencyObject d, object baseValue)
    {
        var value = double.IsFinite((double)baseValue) ? (double)baseValue : 0.0;
        if (d is ZidimiGauge gauge && double.IsFinite(gauge.Maximum))
            return Math.Min(value, gauge.Maximum);
        return value;
    }

    private static object CoerceMaximum(DependencyObject d, object baseValue)
    {
        var value = double.IsFinite((double)baseValue) ? (double)baseValue : 100.0;
        if (d is ZidimiGauge gauge && double.IsFinite(gauge.Minimum))
            return Math.Max(value, gauge.Minimum);
        return value;
    }

    private static object CoerceValue(DependencyObject d, object baseValue)
    {
        var value = double.IsFinite((double)baseValue) ? (double)baseValue : 0.0;
        if (d is ZidimiGauge gauge)
            return Math.Clamp(value, gauge.Minimum, gauge.Maximum);
        return value;
    }

    private static void OnRenderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiGauge gauge)
        {
            if (e.Property == ValueProperty || e.Property == MinimumProperty || e.Property == MaximumProperty)
            {
                gauge.TriggerSweepAnimation((double)e.NewValue);
            }
            else
            {
                gauge.RebuildGauge();
            }
        }
    }

    private void TriggerSweepAnimation(double targetValue)
    {
        double range = Maximum - Minimum;
        double safeTarget = double.IsFinite(targetValue) ? targetValue : Minimum;
        double norm = double.IsFinite(range) && range > 0 ? Math.Clamp((safeTarget - Minimum) / range, 0.0, 1.0) : 0.0;
        double targetSweep = norm * SweepAngle;

        var anim = new System.Windows.Media.Animation.DoubleAnimation
        {
            To = targetSweep,
            Duration = ZidimiAnimationTiming.Emphasis,
            EasingFunction = ZidimiAnimationTiming.EnterEasing
        };

        BeginAnimation(AnimatedSweepProperty, anim);
        UpdateTooltip();
    }

    private void UpdateTooltip()
    {
        double range = Maximum - Minimum;
        double norm = range > 0 ? Math.Clamp((Value - Minimum) / range, 0.0, 1.0) : 0.0;
        var progColor = ProgressBrush ?? (TryFindResource("AccentBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4));

        ToolTip = ZidimiToolTip.CreateChartBalloon(
            string.IsNullOrEmpty(Title) ? "Gauge Metric" : Title,
            $"{Value:0.#} {Unit}",
            progColor,
            $"Range: {Minimum:0.#} - {Maximum:0.#} {Unit} ({norm:P0})");
    }

    private void RebuildGauge()
    {
        if (_canvas == null || _canvas.ActualWidth <= 0 || _canvas.ActualHeight <= 0)
            return;

        _canvas.Children.Clear();

        double width = _canvas.ActualWidth;
        double height = _canvas.ActualHeight;
        double strokeW = Thickness;
        double radius = Math.Min(width, height) / 2.0 - strokeW;
        if (radius <= 0) return;

        Point center = new Point(width / 2.0, height / 2.0);

        var trackColor = TrackBrush ?? (TryFindResource("BorderBrush") as Brush) ?? new SolidColorBrush(Color.FromArgb(40, 128, 128, 128));
        var progColor = ProgressBrush ?? (TryFindResource("AccentBrush") as Brush) ?? new SolidColorBrush(Color.FromRgb(0x00, 0x78, 0xD4));

        // Background track
        var trackGeom = CreateArcGeometry(center, radius, StartAngle, SweepAngle);
        _trackPath = new Path
        {
            Data = trackGeom,
            Stroke = trackColor,
            StrokeThickness = strokeW,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            IsHitTestVisible = false
        };
        _canvas.Children.Add(_trackPath);

        // Progress arc with glow effect
        var glowShadow = new System.Windows.Media.Effects.DropShadowEffect
        {
            BlurRadius = 10,
            ShadowDepth = 0,
            Opacity = 0.35,
            Color = (progColor as SolidColorBrush)?.Color ?? Color.FromRgb(0x00, 0x78, 0xD4)
        };

        _progressPath = new Path
        {
            Stroke = progColor,
            StrokeThickness = strokeW,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Effect = glowShadow,
            IsHitTestVisible = false
        };
        _canvas.Children.Add(_progressPath);

        TriggerSweepAnimation(Value);
    }

    private void UpdateProgressArcOnly()
    {
        if (_progressPath == null || _canvas == null || _canvas.ActualWidth <= 0 || _canvas.ActualHeight <= 0)
            return;

        double width = _canvas.ActualWidth;
        double height = _canvas.ActualHeight;
        double strokeW = Thickness;
        double radius = Math.Min(width, height) / 2.0 - strokeW;
        if (radius <= 0) return;

        Point center = new Point(width / 2.0, height / 2.0);

        if (AnimatedSweep > 0.1)
        {
            _progressPath.Data = CreateArcGeometry(center, radius, StartAngle, AnimatedSweep);
            _progressPath.Visibility = Visibility.Visible;
        }
        else
        {
            _progressPath.Visibility = Visibility.Collapsed;
        }
    }

    private static PathGeometry CreateArcGeometry(Point center, double radius, double startAngleDeg, double sweepAngleDeg)
    {
        double startAngleRad = startAngleDeg * Math.PI / 180.0;
        double endAngleRad = (startAngleDeg + sweepAngleDeg) * Math.PI / 180.0;

        Point pStart = new Point(center.X + radius * Math.Cos(startAngleRad), center.Y + radius * Math.Sin(startAngleRad));
        Point pEnd = new Point(center.X + radius * Math.Cos(endAngleRad), center.Y + radius * Math.Sin(endAngleRad));

        bool isLargeArc = Math.Abs(sweepAngleDeg) > 180.0;

        var figure = new PathFigure
        {
            StartPoint = pStart,
            IsClosed = false,
            IsFilled = false
        };
        figure.Segments.Add(new ArcSegment(pEnd, new Size(radius, radius), 0, isLargeArc, SweepDirection.Clockwise, true));

        var geom = new PathGeometry();
        geom.Figures.Add(figure);
        return geom;
    }
}
