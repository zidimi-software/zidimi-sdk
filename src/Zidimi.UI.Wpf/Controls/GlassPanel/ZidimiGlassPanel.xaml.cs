using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.GlassPanel;

/// <summary>
/// Modern frosted glass (Acrylic / Glassmorphism) panel with translucent blur, border reflection, and soft elevation.
/// </summary>
public class ZidimiGlassPanel : ContentControl
{
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ZidimiGlassPanel),
            new PropertyMetadata(new CornerRadius(10)));

    public static readonly DependencyProperty GlassOpacityProperty =
        DependencyProperty.Register(nameof(GlassOpacity), typeof(double), typeof(ZidimiGlassPanel),
            new PropertyMetadata(0.85));

    public static readonly DependencyProperty HasBorderGlowProperty =
        DependencyProperty.Register(nameof(HasBorderGlow), typeof(bool), typeof(ZidimiGlassPanel),
            new PropertyMetadata(true));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public double GlassOpacity
    {
        get => (double)GetValue(GlassOpacityProperty);
        set => SetValue(GlassOpacityProperty, value);
    }

    public bool HasBorderGlow
    {
        get => (bool)GetValue(HasBorderGlowProperty);
        set => SetValue(HasBorderGlowProperty, value);
    }

    static ZidimiGlassPanel()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiGlassPanel), new FrameworkPropertyMetadata(typeof(ZidimiGlassPanel)));
    }
}
