using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Zidimi.UI.Wpf.Controls.Clock;

/// <summary>
/// Modern Fluent analog clock with customizable hands, ticks, numbers, and live timer.
/// </summary>
[TemplatePart(Name = CanvasPartName, Type = typeof(Canvas))]
public class ZidimiAnalogClock : Control
{
    private const string CanvasPartName = "PART_Canvas";
    private Canvas? _canvas;
    private DispatcherTimer? _timer;

    public static readonly DependencyProperty DateTimeProperty =
        DependencyProperty.Register(nameof(DateTime), typeof(DateTime?), typeof(ZidimiAnalogClock),
            new FrameworkPropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty IsLiveProperty =
        DependencyProperty.Register(nameof(IsLive), typeof(bool), typeof(ZidimiAnalogClock),
            new FrameworkPropertyMetadata(true, OnIsLiveChanged));

    public static readonly DependencyProperty ShowSecondsProperty =
        DependencyProperty.Register(nameof(ShowSeconds), typeof(bool), typeof(ZidimiAnalogClock),
            new FrameworkPropertyMetadata(true, OnRenderPropertyChanged));

    public static readonly DependencyProperty ShowTicksProperty =
        DependencyProperty.Register(nameof(ShowTicks), typeof(bool), typeof(ZidimiAnalogClock),
            new FrameworkPropertyMetadata(true, OnRenderPropertyChanged));

    public static readonly DependencyProperty ShowNumbersProperty =
        DependencyProperty.Register(nameof(ShowNumbers), typeof(bool), typeof(ZidimiAnalogClock),
            new FrameworkPropertyMetadata(false, OnRenderPropertyChanged));

    public static readonly DependencyProperty FaceBrushProperty =
        DependencyProperty.Register(nameof(FaceBrush), typeof(Brush), typeof(ZidimiAnalogClock),
            new PropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty RimBrushProperty =
        DependencyProperty.Register(nameof(RimBrush), typeof(Brush), typeof(ZidimiAnalogClock),
            new PropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty HourHandBrushProperty =
        DependencyProperty.Register(nameof(HourHandBrush), typeof(Brush), typeof(ZidimiAnalogClock),
            new PropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty MinuteHandBrushProperty =
        DependencyProperty.Register(nameof(MinuteHandBrush), typeof(Brush), typeof(ZidimiAnalogClock),
            new PropertyMetadata(null, OnRenderPropertyChanged));

    public static readonly DependencyProperty SecondHandBrushProperty =
        DependencyProperty.Register(nameof(SecondHandBrush), typeof(Brush), typeof(ZidimiAnalogClock),
            new PropertyMetadata(null, OnRenderPropertyChanged));

    public DateTime? DateTime
    {
        get => (DateTime?)GetValue(DateTimeProperty);
        set => SetValue(DateTimeProperty, value);
    }

    public bool IsLive
    {
        get => (bool)GetValue(IsLiveProperty);
        set => SetValue(IsLiveProperty, value);
    }

    public bool ShowSeconds
    {
        get => (bool)GetValue(ShowSecondsProperty);
        set => SetValue(ShowSecondsProperty, value);
    }

    public bool ShowTicks
    {
        get => (bool)GetValue(ShowTicksProperty);
        set => SetValue(ShowTicksProperty, value);
    }

    public bool ShowNumbers
    {
        get => (bool)GetValue(ShowNumbersProperty);
        set => SetValue(ShowNumbersProperty, value);
    }

    public Brush? FaceBrush
    {
        get => (Brush?)GetValue(FaceBrushProperty);
        set => SetValue(FaceBrushProperty, value);
    }

    public Brush? RimBrush
    {
        get => (Brush?)GetValue(RimBrushProperty);
        set => SetValue(RimBrushProperty, value);
    }

    public Brush? HourHandBrush
    {
        get => (Brush?)GetValue(HourHandBrushProperty);
        set => SetValue(HourHandBrushProperty, value);
    }

    public Brush? MinuteHandBrush
    {
        get => (Brush?)GetValue(MinuteHandBrushProperty);
        set => SetValue(MinuteHandBrushProperty, value);
    }

    public Brush? SecondHandBrush
    {
        get => (Brush?)GetValue(SecondHandBrushProperty);
        set => SetValue(SecondHandBrushProperty, value);
    }

    static ZidimiAnalogClock()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiAnalogClock), new FrameworkPropertyMetadata(typeof(ZidimiAnalogClock)));
    }

    public ZidimiAnalogClock()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (IsLive) StartTimer();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        StopTimer();
    }

    public override void OnApplyTemplate()
    {
        if (_canvas != null)
            _canvas.SizeChanged -= OnCanvasSizeChanged;

        base.OnApplyTemplate();
        _canvas = GetTemplateChild(CanvasPartName) as Canvas;

        if (_canvas != null)
            _canvas.SizeChanged += OnCanvasSizeChanged;

        RenderClock();
    }

    private void OnCanvasSizeChanged(object? sender, SizeChangedEventArgs e) => RenderClock();

    private static void OnIsLiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiAnalogClock clock)
        {
            if ((bool)e.NewValue) clock.StartTimer();
            else clock.StopTimer();
            clock.RenderClock();
        }
    }

    private static void OnRenderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ZidimiAnalogClock clock)
            clock.RenderClock();
    }

    private void StartTimer()
    {
        if (_timer == null)
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (s, e) => RenderClock();
        }
        if (!_timer.IsEnabled) _timer.Start();
    }

    private void StopTimer()
    {
        _timer?.Stop();
    }

    private void RenderClock()
    {
        if (_canvas == null || _canvas.ActualWidth <= 0 || _canvas.ActualHeight <= 0)
            return;

        _canvas.Children.Clear();

        double w = _canvas.ActualWidth;
        double h = _canvas.ActualHeight;
        double radius = Math.Min(w, h) / 2.0 - 4.0;
        if (radius <= 10) return;

        Point center = new Point(w / 2.0, h / 2.0);

        var face = FaceBrush ?? (TryFindResource("SurfaceBrush") as Brush) ?? Brushes.White;
        var rim = RimBrush ?? (TryFindResource("BorderBrush") as Brush) ?? Brushes.LightGray;
        var hourBrush = HourHandBrush ?? (TryFindResource("TextPrimaryBrush") as Brush) ?? Brushes.Black;
        var minBrush = MinuteHandBrush ?? (TryFindResource("TextPrimaryBrush") as Brush) ?? Brushes.Black;
        var secBrush = SecondHandBrush ?? (TryFindResource("AccentBrush") as Brush) ?? Brushes.Red;
        var textBrush = (TryFindResource("TextSecondaryBrush") as Brush) ?? Brushes.Gray;

        // Clock face
        var faceCircle = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Fill = face,
            Stroke = rim,
            StrokeThickness = 2
        };
        Canvas.SetLeft(faceCircle, center.X - radius);
        Canvas.SetTop(faceCircle, center.Y - radius);
        _canvas.Children.Add(faceCircle);

        // Ticks
        if (ShowTicks)
        {
            for (int i = 0; i < 60; i++)
            {
                bool isHour = i % 5 == 0;
                double tickLen = isHour ? 8.0 : 4.0;
                double tickThick = isHour ? 2.0 : 1.0;
                double angleDeg = i * 6.0;
                double angleRad = angleDeg * Math.PI / 180.0;

                double rInner = radius - tickLen - 2.0;
                double rOuter = radius - 2.0;

                Point p1 = new Point(center.X + rInner * Math.Sin(angleRad), center.Y - rInner * Math.Cos(angleRad));
                Point p2 = new Point(center.X + rOuter * Math.Sin(angleRad), center.Y - rOuter * Math.Cos(angleRad));

                _canvas.Children.Add(new Line
                {
                    X1 = p1.X,
                    Y1 = p1.Y,
                    X2 = p2.X,
                    Y2 = p2.Y,
                    Stroke = isHour ? hourBrush : textBrush,
                    StrokeThickness = tickThick,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });
            }
        }

        // Numbers (12, 3, 6, 9)
        if (ShowNumbers)
        {
            string[] cardinalNumbers = ["12", "3", "6", "9"];
            double[] angles = [0, 90, 180, 270];

            for (int k = 0; k < 4; k++)
            {
                double rad = angles[k] * Math.PI / 180.0;
                double rNum = radius - 18.0;
                Point numCenter = new Point(center.X + rNum * Math.Sin(rad), center.Y - rNum * Math.Cos(rad));

                var tb = new TextBlock
                {
                    Text = cardinalNumbers[k],
                    FontSize = 10,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = textBrush
                };
                tb.Measure(new Size(radius, radius));
                Canvas.SetLeft(tb, numCenter.X - tb.DesiredSize.Width / 2.0);
                Canvas.SetTop(tb, numCenter.Y - tb.DesiredSize.Height / 2.0);
                _canvas.Children.Add(tb);
            }
        }

        // Time calculations
        DateTime time = DateTime ?? (IsLive ? System.DateTime.Now : System.DateTime.Today);
        double sec = time.Second + (time.Millisecond / 1000.0);
        double min = time.Minute + (sec / 60.0);
        double hour = (time.Hour % 12) + (min / 60.0);

        // Hour hand
        double hourAngleRad = hour * 30.0 * Math.PI / 180.0;
        double hourLen = radius * 0.52;
        _canvas.Children.Add(CreateHandLine(center, hourAngleRad, hourLen, 3.5, hourBrush));

        // Minute hand
        double minAngleRad = min * 6.0 * Math.PI / 180.0;
        double minLen = radius * 0.74;
        _canvas.Children.Add(CreateHandLine(center, minAngleRad, minLen, 2.2, minBrush));

        // Second hand
        if (ShowSeconds)
        {
            double secAngleRad = sec * 6.0 * Math.PI / 180.0;
            double secLen = radius * 0.85;

            // Tail behind center
            double tailLen = radius * 0.15;
            Point tail = new Point(center.X - tailLen * Math.Sin(secAngleRad), center.Y + tailLen * Math.Cos(secAngleRad));
            Point tip = new Point(center.X + secLen * Math.Sin(secAngleRad), center.Y - secLen * Math.Cos(secAngleRad));

            _canvas.Children.Add(new Line
            {
                X1 = tail.X,
                Y1 = tail.Y,
                X2 = tip.X,
                Y2 = tip.Y,
                Stroke = secBrush,
                StrokeThickness = 1.5,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });
        }

        // Center cap
        double capRadius = 4.0;
        var centerCap = new Ellipse
        {
            Width = capRadius * 2,
            Height = capRadius * 2,
            Fill = secBrush,
            Stroke = face,
            StrokeThickness = 1.0
        };
        Canvas.SetLeft(centerCap, center.X - capRadius);
        Canvas.SetTop(centerCap, center.Y - capRadius);
        _canvas.Children.Add(centerCap);
    }

    private static Line CreateHandLine(Point center, double angleRad, double length, double thickness, Brush brush)
    {
        Point tip = new Point(center.X + length * Math.Sin(angleRad), center.Y - length * Math.Cos(angleRad));
        return new Line
        {
            X1 = center.X,
            Y1 = center.Y,
            X2 = tip.X,
            Y2 = tip.Y,
            Stroke = brush,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
    }
}
