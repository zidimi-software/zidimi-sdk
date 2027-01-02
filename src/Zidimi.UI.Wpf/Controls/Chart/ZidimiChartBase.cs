using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Zidimi.UI.Wpf.Animations;
using Zidimi.UI.Wpf.Helpers;

namespace Zidimi.UI.Wpf.Controls.Chart;

/// <summary>
/// Lớp cơ sở abstract cho các biểu đồ vẽ trên Canvas.
/// Gom phần boilerplate lặp lại: PART_Canvas, lấy màu theme,
/// chuẩn hóa giá trị sang tọa độ, vẽ axis/lưới/labels, hiệu ứng vào hình.
/// </summary>
public abstract class ZidimiChartBase : Control
{
    protected const string CanvasPartName = "PART_Canvas";
    protected Canvas? _canvas;

    /// <summary>Chiều rộng chừa cho nhãn tick trục Y bên trái plot (đơn vị thiết kế: nhãn phải nằm trong control).</summary>
    protected const double YAxisLabelWidth = 34;

    public static readonly DependencyProperty ShowValuesProperty =
        DependencyProperty.Register(nameof(ShowValues), typeof(bool), typeof(ZidimiChartBase),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowAxisLabelsProperty =
        DependencyProperty.Register(nameof(ShowAxisLabels), typeof(bool), typeof(ZidimiChartBase),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty MaximumRenderedItemsProperty =
        DependencyProperty.Register(nameof(MaximumRenderedItems), typeof(int), typeof(ZidimiChartBase),
            new FrameworkPropertyMetadata(200, FrameworkPropertyMetadataOptions.AffectsRender, null,
                (CoerceValueCallback)((d, v) => (object)NumericMath.Clamp((int)v, 8, 5000))));

    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.Register(nameof(AnimationDuration), typeof(int), typeof(ZidimiChartBase),
            new PropertyMetadata(360)); // Match template Emphasis duration

    public static readonly DependencyProperty EnableAnimationsProperty =
        DependencyProperty.Register(nameof(EnableAnimations), typeof(bool), typeof(ZidimiChartBase),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty EnableHoverAnimationsProperty =
        DependencyProperty.Register(nameof(EnableHoverAnimations), typeof(bool), typeof(ZidimiChartBase),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public bool ShowValues
    {
        get => (bool)GetValue(ShowValuesProperty);
        set => SetValue(ShowValuesProperty, value);
    }

    public bool ShowAxisLabels
    {
        get => (bool)GetValue(ShowAxisLabelsProperty);
        set => SetValue(ShowAxisLabelsProperty, value);
    }

    public int MaximumRenderedItems
    {
        get => (int)GetValue(MaximumRenderedItemsProperty);
        set => SetValue(MaximumRenderedItemsProperty, value);
    }

    public int AnimationDuration
    {
        get => (int)GetValue(AnimationDurationProperty);
        set => SetValue(AnimationDurationProperty, value);
    }

    public bool EnableAnimations
    {
        get => (bool)GetValue(EnableAnimationsProperty);
        set => SetValue(EnableAnimationsProperty, value);
    }

    public bool EnableHoverAnimations
    {
        get => (bool)GetValue(EnableHoverAnimationsProperty);
        set => SetValue(EnableHoverAnimationsProperty, value);
    }

    static ZidimiChartBase()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiChartBase), new FrameworkPropertyMetadata(typeof(ZidimiChartBase)));
    }

    public override void OnApplyTemplate()
    {
        if (_canvas != null)
            _canvas.SizeChanged -= OnCanvasSizeChanged;

        base.OnApplyTemplate();
        _canvas = GetTemplateChild(CanvasPartName) as Canvas;

        if (_canvas != null)
            _canvas.SizeChanged += OnCanvasSizeChanged;

        Rebuild();
    }

    private void OnCanvasSizeChanged(object? sender, SizeChangedEventArgs e) => Rebuild();

    protected virtual void Rebuild()
    {
        if (_canvas == null || _canvas.ActualWidth <= 0 || _canvas.ActualHeight <= 0)
            return;

        _canvas.Children.Clear();
        RenderCore();
    }

    protected abstract void RenderCore();

    protected void ClearCanvas() => _canvas?.Children.Clear();

    protected Brush GetThemeBrush(string resourceKey, Brush fallback)
    {
        if (TryFindResource(resourceKey) is Brush brush)
            return brush;
        return fallback;
    }

    /// <summary>Map giá trị dữ liệu sang tọa độ Y trên canvas (0 ở trên cùng).</summary>
    protected double MapY(double value, double min, double max, double topPadding, double bottomPadding, double height)
    {
        double range = max - min;
        if (!NumericMath.IsFinite(range) || range <= 0) return topPadding;
        double norm = NumericMath.Clamp((value - min) / range, 0.0, 1.0);
        return height - bottomPadding - norm * (height - topPadding - bottomPadding);
    }

    /// <summary>
    /// Tạo TextBlock định vị trên Canvas.
    /// <paramref name="alignment"/> xác định cách neo nhãn tại tọa độ <paramref name="x"/>:
    /// Left = mép trái nhãn tại x, Right = mép phải nhãn tại x, Center = giữa nhãn tại x.
    /// Nhãn được kẹp trong biên canvas để không bị ClipToBounds cắt mất.
    /// </summary>
    protected TextBlock CreateLabel(string text, double x, double y, double fontSize = 10,
        Brush? foreground = null, TextAlignment alignment = TextAlignment.Center)
    {
        foreground ??= GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        var block = new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            Foreground = foreground,
            TextAlignment = alignment,
            Opacity = 0.0
        };
        block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double width = block.DesiredSize.Width;

        double left = alignment switch
        {
            TextAlignment.Left => x,
            TextAlignment.Right => x - width,
            _ => x - width / 2.0
        };

        if (_canvas != null)
        {
            double canvasWidth = _canvas.ActualWidth;
            if (width >= canvasWidth) left = 0;
            else left = NumericMath.Clamp(left, 0, canvasWidth - width);
        }

        Canvas.SetLeft(block, left);
        Canvas.SetTop(block, y);
        return block;
    }

    /// <summary>
    /// Vẽ lưới ngang chuẩn (5 đường mảnh, liền nét — theo template) kèm nhãn tick trục Y bên trái.
    /// Thang tick chạy từ <paramref name="minVal"/> tới <paramref name="maxVal"/>.
    /// </summary>
    protected void DrawCartesianGrid(double left, double top, double plotWidth, double plotHeight,
        double minVal, double maxVal, string tickFormat = "0.#", bool percent = false)
    {
        if (_canvas == null) return;
        var gridBrush = GetThemeBrush("BorderBrush", new SolidColorBrush(Color.FromArgb(40, 128, 128, 128)));
        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);

        double right = left + plotWidth;
        for (int i = 0; i <= 4; i++)
        {
            double y = top + plotHeight / 4.0 * i;
            _canvas.Children.Add(ChartGeometry.DrawLine(left, y, right, y, gridBrush, 1));
        }

        for (int i = 0; i <= 4; i++)
        {
            double value = maxVal - (maxVal - minVal) * i / 4.0;
            string text = percent
                ? value.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "%"
                : value.ToString(tickFormat, System.Globalization.CultureInfo.InvariantCulture);
            var lbl = CreateLabel(text, left - 5, top + plotHeight / 4.0 * i - 6.5, 9, textBrush, TextAlignment.Right);
            _canvas.Children.Add(lbl);
        }
    }

    /// <summary>
    /// Vẽ chú giải (chấm màu + tên chuỗi) căn giữa phía trên plot.
    /// Trả về chiều cao đã chiếm dụng (0 nếu không có tên chuỗi nào).
    /// </summary>
    protected double DrawLegend(IReadOnlyList<ChartSeries> series, double canvasWidth)
    {
        if (_canvas == null) return 0;
        var entries = new List<(string, Brush)>();
        var paletteBrushes = DefaultPaletteBrushes();
        for (int i = 0; i < series.Count; i++)
        {
            var s = series[i];
            if (string.IsNullOrWhiteSpace(s.Name)) continue;
            entries.Add((s.Name, s.Brush ?? paletteBrushes[i % paletteBrushes.Length]));
        }
        if (entries.Count == 0) return 0;

        var textBrush = GetThemeBrush("TextSecondaryBrush", Brushes.Gray);
        const double dotSize = 7, gap = 4, itemGap = 14;

        double totalWidth = 0;
        var measured = new List<(TextBlock Block, Brush Brush, double Width)>();
        foreach (var (name, brush) in entries)
        {
            var block = new TextBlock { Text = name, FontSize = 10, Foreground = textBrush, Opacity = 0.0 };
            block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            measured.Add((block, brush, block.DesiredSize.Width));
            totalWidth += dotSize + gap + block.DesiredSize.Width + itemGap;
        }
        totalWidth -= itemGap;

        double x = Math.Max(0, (canvasWidth - totalWidth) / 2.0);
        for (int i = 0; i < measured.Count; i++)
        {
            var (block, brush, width) = measured[i];
            var dot = new Ellipse { Width = dotSize, Height = dotSize, Fill = brush };
            Canvas.SetLeft(dot, x);
            Canvas.SetTop(dot, 3);
            _canvas.Children.Add(dot);
            block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(block, x + dotSize + gap);
            Canvas.SetTop(block, 3 + dotSize / 2.0 - block.DesiredSize.Height / 2.0);
            _canvas.Children.Add(block);
            FadeIn(block, i);
            x += dotSize + gap + width + itemGap;
        }
        return 16;
    }

    protected static Brush[] DefaultPaletteBrushes() => ZidimiChart.DefaultPalette();

    // ==================== ANIMATION HELPERS (Template-compliant) ====================

    /// <summary>
    /// Fade-in một phần tử sau độ trễ tùy index (stagger).
    /// Template: 45ms per element, max 1.1s, 6s duration, cubic-bezier(.22,1,.36,1)
    /// </summary>
    protected void FadeIn(UIElement element, int index, double delayMs = 0)
    {
        if (!EnableAnimations || AnimationDuration <= 0) return;
        element.Opacity = 0.0;
        var anim = new DoubleAnimation
        {
            From = 0.0,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(AnimationDuration),
            BeginTime = TimeSpan.FromMilliseconds(delayMs + Math.Min(index * ZidimiAnimationTiming.StaggerDelay.TotalMilliseconds, ZidimiAnimationTiming.MaxStaggerDelay.TotalMilliseconds)),
            EasingFunction = ZidimiAnimationTiming.TemplateEasing
        };
        element.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    /// <summary>
    /// Hiệu ứng mọc lên theo trục (ScaleTransform).
    /// Template: Up = scaleY từ 0 (bottom-center), Right = scaleX từ 0 (left-center), Left = scaleX từ 0 (right-center)
    /// </summary>
    protected void GrowIn(UIElement element, double anchor, ChartAnimationType type, int index)
    {
        if (!EnableAnimations || AnimationDuration <= 0) return;

        ScaleTransform scale = type switch
        {
            ChartAnimationType.Up => new ScaleTransform(1, 0) { CenterY = anchor },
            ChartAnimationType.Right => new ScaleTransform(0, 1) { CenterX = anchor },
            ChartAnimationType.Left => new ScaleTransform(0, 1) { CenterX = anchor },
            ChartAnimationType.Pop => new ScaleTransform(0, 0) { CenterX = anchor, CenterY = anchor },
            _ => new ScaleTransform(1, 0) { CenterY = anchor }
        };

        element.RenderTransform = scale;
        element.RenderTransformOrigin = new Point(0.5, 0.5);

        var anim = new DoubleAnimation
        {
            From = 0.0,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(AnimationDuration),
            BeginTime = TimeSpan.FromMilliseconds(Math.Min(index * ZidimiAnimationTiming.StaggerDelay.TotalMilliseconds, ZidimiAnimationTiming.MaxStaggerDelay.TotalMilliseconds)),
            EasingFunction = ZidimiAnimationTiming.TemplateEasing
        };

        var property = type switch
        {
            ChartAnimationType.Up => ScaleTransform.ScaleYProperty,
            ChartAnimationType.Right => ScaleTransform.ScaleXProperty,
            ChartAnimationType.Left => ScaleTransform.ScaleXProperty,
            ChartAnimationType.Pop => ScaleTransform.ScaleXProperty, // Both X and Y
            _ => ScaleTransform.ScaleYProperty
        };

        scale.BeginAnimation(property, anim);

        // For Pop, also animate ScaleY
        if (type == ChartAnimationType.Pop)
        {
            var animY = new DoubleAnimation
            {
                From = 0.0,
                To = 1.0,
                Duration = TimeSpan.FromMilliseconds(AnimationDuration),
                BeginTime = TimeSpan.FromMilliseconds(Math.Min(index * ZidimiAnimationTiming.StaggerDelay.TotalMilliseconds, ZidimiAnimationTiming.MaxStaggerDelay.TotalMilliseconds)),
                EasingFunction = ZidimiAnimationTiming.TemplateEasing
            };
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, animY);
        }
    }

    /// <summary>
    /// Spin animation for pie/donut/sunburst/radar slices.
    /// Template: rotate(-120deg) scale(0) → rotate(0) scale(1)
    /// </summary>
    protected void SpinIn(UIElement element, Point center, double startAngleDeg, double sweepDeg, int index)
    {
        if (!EnableAnimations || AnimationDuration <= 0) return;

        var transformGroup = new TransformGroup();
        var rotate = new RotateTransform(startAngleDeg - 120, center.X, center.Y);
        var scale = new ScaleTransform(0, 0, center.X, center.Y);
        transformGroup.Children.Add(scale);
        transformGroup.Children.Add(rotate);
        element.RenderTransform = transformGroup;

        // Rotation animation
        var rotateAnim = new DoubleAnimation
        {
            From = startAngleDeg - 120,
            To = startAngleDeg,
            Duration = TimeSpan.FromMilliseconds(AnimationDuration),
            BeginTime = TimeSpan.FromMilliseconds(Math.Min(index * ZidimiAnimationTiming.StaggerDelay.TotalMilliseconds, ZidimiAnimationTiming.MaxStaggerDelay.TotalMilliseconds)),
            EasingFunction = ZidimiAnimationTiming.TemplateEasing
        };
        rotate.BeginAnimation(RotateTransform.AngleProperty, rotateAnim);

        // Scale animation
        var scaleAnim = new DoubleAnimation
        {
            From = 0.0,
            To = 1.0,
            Duration = TimeSpan.FromMilliseconds(AnimationDuration),
            BeginTime = TimeSpan.FromMilliseconds(Math.Min(index * ZidimiAnimationTiming.StaggerDelay.TotalMilliseconds, ZidimiAnimationTiming.MaxStaggerDelay.TotalMilliseconds)),
            EasingFunction = ZidimiAnimationTiming.TemplateEasing
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleAnim);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleAnim);
    }

    /// <summary>
    /// Stroke draw animation using StrokeDashOffset.
    /// Template: stroke-dashoffset: length → 0
    /// </summary>
    protected void DrawIn(Path path, int index)
    {
        if (!EnableAnimations || AnimationDuration <= 0) return;

        // Get path geometry length
        double pathLength = 0;
        if (path.Data is PathGeometry pg)
        {
            // Approximate length by flattening
            var flattened = pg.GetFlattenedPathGeometry();
            foreach (var figure in flattened.Figures)
            {
                Point prev = figure.StartPoint;
                foreach (var segment in figure.Segments)
                {
                    if (segment is PolyLineSegment pls)
                    {
                        foreach (var pt in pls.Points)
                        {
                            pathLength += Math.Sqrt(Math.Pow(pt.X - prev.X, 2) + Math.Pow(pt.Y - prev.Y, 2));
                            prev = pt;
                        }
                    }
                    else if (segment is LineSegment ls)
                    {
                        pathLength += Math.Sqrt(Math.Pow(ls.Point.X - prev.X, 2) + Math.Pow(ls.Point.Y - prev.Y, 2));
                        prev = ls.Point;
                    }
                    else if (segment is BezierSegment bs)
                    {
                        // Approximate bezier length
                        pathLength += Math.Sqrt(Math.Pow(bs.Point3.X - prev.X, 2) + Math.Pow(bs.Point3.Y - prev.Y, 2));
                        prev = bs.Point3;
                    }
                    else if (segment is ArcSegment arcs)
                    {
                        // Rough arc length approximation
                        double radius = Math.Max(arcs.Size.Width, arcs.Size.Height);
                        double angle = arcs.IsLargeArc ? Math.PI * 2 - Math.Abs(Math.Atan2(arcs.Point.Y - prev.Y, arcs.Point.X - prev.X)) : Math.Abs(Math.Atan2(arcs.Point.Y - prev.Y, arcs.Point.X - prev.X));
                        pathLength += radius * angle;
                        prev = arcs.Point;
                    }
                }
            }
        }

        if (pathLength <= 0) pathLength = 100; // Fallback

        // Set up dash array for drawing animation
        path.StrokeDashArray = new DoubleCollection { pathLength, pathLength };
        path.StrokeDashOffset = pathLength;

        var anim = new DoubleAnimation
        {
            From = pathLength,
            To = 0.0,
            Duration = TimeSpan.FromMilliseconds(AnimationDuration),
            BeginTime = TimeSpan.FromMilliseconds(Math.Min(index * ZidimiAnimationTiming.StaggerDelay.TotalMilliseconds, ZidimiAnimationTiming.MaxStaggerDelay.TotalMilliseconds)),
            EasingFunction = ZidimiAnimationTiming.TemplateEasing
        };
        path.BeginAnimation(Path.StrokeDashOffsetProperty, anim);
    }

    /// <summary>
    /// Clip wipe reveal animation (rectangle clip expanding).
    /// Template: clip-path inset(100%) → inset(0)
    /// </summary>
    protected void WipeIn(UIElement element, Rect fromRect, Rect toRect, int index)
    {
        if (!EnableAnimations || AnimationDuration <= 0) return;

        var clipRect = new RectangleGeometry(fromRect);
        element.Clip = clipRect;

        var anim = new RectAnimation
        {
            From = fromRect,
            To = toRect,
            Duration = TimeSpan.FromMilliseconds(AnimationDuration),
            BeginTime = TimeSpan.FromMilliseconds(Math.Min(index * ZidimiAnimationTiming.StaggerDelay.TotalMilliseconds, ZidimiAnimationTiming.MaxStaggerDelay.TotalMilliseconds)),
            EasingFunction = ZidimiAnimationTiming.TemplateEasing
        };
        clipRect.BeginAnimation(RectangleGeometry.RectProperty, anim);
    }

    /// <summary>
    /// Hover animation setup matching template transform origins.
    /// Call this on each interactive element after adding to canvas.
    /// </summary>
    protected void SetupHoverAnimation(UIElement element, ChartHoverOrigin origin, double centerX = 0, double centerY = 0)
    {
        if (!EnableHoverAnimations) return;

        // Set render transform origin based on chart type
        element.RenderTransformOrigin = origin switch
        {
            ChartHoverOrigin.BottomCenter => new Point(0.5, 1.0),
            ChartHoverOrigin.LeftCenter => new Point(0.0, 0.5),
            ChartHoverOrigin.RightCenter => new Point(1.0, 0.5),
            ChartHoverOrigin.Center => new Point(0.5, 0.5),
            ChartHoverOrigin.PieSlice => new Point(centerX / (_canvas?.ActualWidth ?? 1), centerY / (_canvas?.ActualHeight ?? 1)),
            _ => new Point(0.5, 0.5)
        };

        // Scale transform for hover
        var scale = new ScaleTransform(1, 1);
        element.RenderTransform = scale;

        element.MouseEnter += (s, e) =>
        {
            if (!EnableHoverAnimations) return;
            Canvas.SetZIndex(element, 20);

            var targetScale = origin switch
            {
                ChartHoverOrigin.BottomCenter => new { X = 1.14, Y = 1.04 },      // hbu
                ChartHoverOrigin.LeftCenter => new { X = 1.03, Y = 1.25 },         // hbr
                ChartHoverOrigin.RightCenter => new { X = 1.03, Y = 1.25 },        // hbl
                ChartHoverOrigin.Center => new { X = 1.6, Y = 1.6 },               // hpt (circles <=9px)
                ChartHoverOrigin.PieSlice => new { X = 1.07, Y = 1.07 },           // pie slices
                _ => new { X = 1.08, Y = 1.08 }                                    // hbx (rects/segments)
            };

            var hoverScaleX = new DoubleAnimation(targetScale.X, ZidimiAnimationTiming.Fast) { EasingFunction = ZidimiAnimationTiming.TemplateEasing };
            var hoverScaleY = new DoubleAnimation(targetScale.Y, ZidimiAnimationTiming.Fast) { EasingFunction = ZidimiAnimationTiming.TemplateEasing };
            
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, hoverScaleX);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, hoverScaleY);

            // Shadow effect for depth
            if (element.Effect is DropShadowEffect shadow)
            {
                var shadowAnim = new DoubleAnimation(0.35, ZidimiAnimationTiming.Fast);
                shadow.BeginAnimation(DropShadowEffect.OpacityProperty, shadowAnim);
            }
        };

        element.MouseLeave += (s, e) =>
        {
            if (!EnableHoverAnimations) return;
            Canvas.SetZIndex(element, 1);

            var leaveScaleX = new DoubleAnimation(1.0, ZidimiAnimationTiming.Fast) { EasingFunction = ZidimiAnimationTiming.TemplateEasing };
            var leaveScaleY = new DoubleAnimation(1.0, ZidimiAnimationTiming.Fast) { EasingFunction = ZidimiAnimationTiming.TemplateEasing };
            
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, leaveScaleX);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, leaveScaleY);

            if (element.Effect is DropShadowEffect shadow)
            {
                var shadowAnim = new DoubleAnimation(0.0, ZidimiAnimationTiming.Fast);
                shadow.BeginAnimation(DropShadowEffect.OpacityProperty, shadowAnim);
            }
        };
    }

    /// <summary>
    /// Dim other elements when one is hovered (template: opacity 0.35 for non-hovered)
    /// </summary>
    protected void DimOthers(IEnumerable<UIElement> allElements, UIElement? hovered)
    {
        if (!EnableHoverAnimations) return;

        foreach (var el in allElements)
        {
            if (el == hovered) continue;
            var targetOpacity = hovered != null ? 0.35 : 1.0;
            var anim = new DoubleAnimation(targetOpacity, ZidimiAnimationTiming.Fast) { EasingFunction = ZidimiAnimationTiming.TemplateEasing };
            el.BeginAnimation(UIElement.OpacityProperty, anim);
        }
    }

    /// <summary>
    /// Continuous animation for live charts (Equalizer, LiveMonitor).
    /// Template: 6s duration, infinite, cubic-bezier(.22,1,.36,1)
    /// </summary>
    protected void StartContinuousAnimation(UIElement element, ChartAnimationType type, int index = 0)
    {
        if (!EnableAnimations) return;

        var anim = new DoubleAnimation
        {
            From = 0.0,
            To = 1.0,
            Duration = ZidimiAnimationTiming.Continuous,
            RepeatBehavior = RepeatBehavior.Forever,
            AutoReverse = type == ChartAnimationType.Bounce || type == ChartAnimationType.Wave || type == ChartAnimationType.Float,
            BeginTime = TimeSpan.FromMilliseconds(index * ZidimiAnimationTiming.StaggerDelay.TotalMilliseconds),
            EasingFunction = ZidimiAnimationTiming.TemplateEasing
        };

        var property = type switch
        {
            ChartAnimationType.Bounce => ScaleTransform.ScaleYProperty,
            ChartAnimationType.Wave => TranslateTransform.XProperty,
            ChartAnimationType.Float => TranslateTransform.YProperty,
            ChartAnimationType.Pulse => ScaleTransform.ScaleXProperty,
            _ => ScaleTransform.ScaleYProperty
        };

        // Need a transform to animate
        if (element.RenderTransform is ScaleTransform scale && (type == ChartAnimationType.Bounce || type == ChartAnimationType.Pulse))
        {
            scale.BeginAnimation(property, anim);
        }
        else if (element.RenderTransform is TranslateTransform translate && (type == ChartAnimationType.Wave || type == ChartAnimationType.Float))
        {
            translate.BeginAnimation(property, anim);
        }
    }

    /// <summary>
    /// Gauge needle rotation animation.
    /// Template: aNeedle from -55deg to 22deg, 3s, ease-in-out, alternate
    /// </summary>
    protected void AnimateNeedle(RotateTransform needleTransform, double fromAngle, double toAngle)
    {
        if (!EnableAnimations) return;

        var anim = new DoubleAnimation
        {
            From = fromAngle,
            To = toAngle,
            Duration = TimeSpan.FromSeconds(3),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut },
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        needleTransform.BeginAnimation(RotateTransform.AngleProperty, anim);
    }

    /// <summary>
    /// Gauge sweep animation (progress arc).
    /// Template: smooth sweep with cubic-bezier easing
    /// </summary>
    protected void AnimateSweep(Animatable target, DependencyProperty dp, double toValue, TimeSpan? duration = null)
    {
        if (!EnableAnimations) return;

        var anim = new DoubleAnimation
        {
            To = toValue,
            Duration = duration ?? ZidimiAnimationTiming.Emphasis,
            EasingFunction = ZidimiAnimationTiming.TemplateEasing
        };
        target.BeginAnimation(dp, anim);
    }
}