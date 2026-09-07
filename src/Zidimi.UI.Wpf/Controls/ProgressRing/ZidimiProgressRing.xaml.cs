using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.ProgressRing;

public enum ProgressRingType
{
    Arc,        // Single rotating & breathing smooth arc
    DualArc,    // Two concentric counter-rotating arcs
    Dots,       // Windows 10/11 fluid chasing dot ring
    Ring        // Continuous smooth dashed ring
}

/// <summary>
/// Circular indeterminate loading indicator supporting Windows 10/11 Dot Ring, Fluent Arc, and Track Ring.
/// </summary>
public class ZidimiProgressRing : Control
{
    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(ZidimiProgressRing),
            new PropertyMetadata(true));

    public static readonly DependencyProperty RingTypeProperty =
        DependencyProperty.Register(nameof(RingType), typeof(ProgressRingType), typeof(ZidimiProgressRing),
            new PropertyMetadata(ProgressRingType.Arc));

    public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(ZidimiProgressRing),
            new PropertyMetadata(3.0));

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public ProgressRingType RingType
    {
        get => (ProgressRingType)GetValue(RingTypeProperty);
        set => SetValue(RingTypeProperty, value);
    }

    public double StrokeThickness
    {
        get => (double)GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    static ZidimiProgressRing()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiProgressRing), new FrameworkPropertyMetadata(typeof(ZidimiProgressRing)));
    }
}
