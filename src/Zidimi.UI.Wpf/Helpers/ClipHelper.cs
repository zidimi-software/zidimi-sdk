using System.Windows;
using System.Windows.Media;

namespace Zidimi.UI.Wpf.Helpers;

/// <summary>
/// Clips a FrameworkElement to a rounded rectangle.
/// Usage: helpers:ClipHelper.Enabled="True"
/// Radius priority: explicit CornerRadius > element Border > nearest Border ancestor.
/// Supports independent corner radii: CornerRadius="20,10,5,15".
/// </summary>
public static class ClipHelper
{
    public static readonly DependencyProperty EnabledProperty =
        DependencyProperty.RegisterAttached("Enabled", typeof(bool), typeof(ClipHelper),
            new PropertyMetadata(false, OnEnabledChanged));

    public static void SetEnabled(DependencyObject element, bool value) =>
        element.SetValue(EnabledProperty, value);

    public static bool GetEnabled(DependencyObject element) =>
        (bool)element.GetValue(EnabledProperty);

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.RegisterAttached("CornerRadius", typeof(CornerRadius), typeof(ClipHelper),
            new PropertyMetadata(default(CornerRadius), OnRadiusChanged));

    public static void SetCornerRadius(DependencyObject element, CornerRadius value) =>
        element.SetValue(CornerRadiusProperty, value);

    public static CornerRadius GetCornerRadius(DependencyObject element) =>
        (CornerRadius)element.GetValue(CornerRadiusProperty);

    private static void OnEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;

        element.Loaded -= OnLoaded;
        element.SizeChanged -= OnSizeChanged;

        if ((bool)e.NewValue)
        {
            element.Loaded += OnLoaded;
            element.SizeChanged += OnSizeChanged;
            Apply(element);
        }
        else
        {
            element.Clip = null;
        }
    }

    private static void OnRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element && GetEnabled(element))
            Apply(element);
    }

    private static void OnLoaded(object sender, RoutedEventArgs e) =>
        Apply((FrameworkElement)sender);

    private static void OnSizeChanged(object sender, SizeChangedEventArgs e) =>
        Apply((FrameworkElement)sender);

    public static void Apply(FrameworkElement element)
    {
        double width = element.ActualWidth;
        double height = element.ActualHeight;

        if (width <= 0 || height <= 0)
        {
            element.Clip = null;
            return;
        }

        CornerRadius radius = ResolveRadius(element);
        element.Clip = CreateGeometry(width, height, radius);
    }

    /// <summary>
    /// Generates a frozen Geometry matching the rounded rectangle dimensions and corner radii.
    /// Returns null if all corner radii are zero or size is non-positive.
    /// </summary>
    public static Geometry? CreateGeometry(double width, double height, CornerRadius radius)
    {
        if (width <= 0 || height <= 0) return null;

        double tl = Sanitize(radius.TopLeft);
        double tr = Sanitize(radius.TopRight);
        double br = Sanitize(radius.BottomRight);
        double bl = Sanitize(radius.BottomLeft);

        Fit(ref tl, ref tr, width);
        Fit(ref bl, ref br, width);
        Fit(ref tl, ref bl, height);
        Fit(ref tr, ref br, height);

        if (tl <= 0 && tr <= 0 && br <= 0 && bl <= 0)
            return null;

        if (Math.Abs(tl - tr) < 0.0001 && Math.Abs(tl - br) < 0.0001 && Math.Abs(tl - bl) < 0.0001)
        {
            var rectGeo = new RectangleGeometry(new Rect(0, 0, width, height), tl, tl);
            rectGeo.Freeze();
            return rectGeo;
        }

        var geometry = new StreamGeometry();

        using (StreamGeometryContext ctx = geometry.Open())
        {
            ctx.BeginFigure(new Point(tl, 0), true, true);

            LineArc(ctx, new Point(width - tr, 0), new Point(width, tr), tr);
            LineArc(ctx, new Point(width, height - br), new Point(width - br, height), br);
            LineArc(ctx, new Point(bl, height), new Point(0, height - bl), bl);
            LineArc(ctx, new Point(0, tl), new Point(tl, 0), tl);
        }

        geometry.Freeze();
        return geometry;
    }

    private static CornerRadius ResolveRadius(FrameworkElement element)
    {
        CornerRadius radius = GetCornerRadius(element);
        if (HasRadius(radius)) return radius;

        if (element is Border self && HasRadius(self.CornerRadius))
            return self.CornerRadius;

        for (DependencyObject? parent = VisualTreeHelper.GetParent(element);
             parent != null;
             parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is Border border && HasRadius(border.CornerRadius))
                return border.CornerRadius;
        }

        return default;
    }

    private static void LineArc(StreamGeometryContext ctx, Point lineEnd, Point arcEnd, double radius)
    {
        ctx.LineTo(lineEnd, false, false);

        if (radius > 0)
            ctx.ArcTo(arcEnd, new Size(radius, radius), 0, false,
                SweepDirection.Clockwise, false, false);
    }

    private static void Fit(ref double first, ref double second, double max)
    {
        double sum = first + second;
        if (sum > max && sum > 0)
        {
            double scale = max / sum;
            first *= scale;
            second *= scale;
        }
    }

    private static double Sanitize(double value) =>
        double.IsNaN(value) || double.IsInfinity(value) ? 0 : Math.Max(0, value);

    private static bool HasRadius(CornerRadius radius) =>
        radius.TopLeft > 0 || radius.TopRight > 0 ||
        radius.BottomRight > 0 || radius.BottomLeft > 0;
}
