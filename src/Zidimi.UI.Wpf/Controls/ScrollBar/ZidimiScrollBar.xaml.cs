using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Zidimi.UI.Wpf.Controls.ScrollBar;

/// <summary>
/// Modern custom ScrollBar control with pill thumb styling, fluent hover transitions, and dark/light theme integration.
/// Supports both vertical and horizontal orientations, standalone use, and integration inside ZidimiScrollViewer.
/// </summary>
public class ZidimiScrollBar : System.Windows.Controls.Primitives.ScrollBar
{
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ZidimiScrollBar),
            new PropertyMetadata(new CornerRadius(3)));

    public static readonly DependencyProperty ThumbBrushProperty =
        DependencyProperty.Register(nameof(ThumbBrush), typeof(Brush), typeof(ZidimiScrollBar),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ThumbHoverBrushProperty =
        DependencyProperty.Register(nameof(ThumbHoverBrush), typeof(Brush), typeof(ZidimiScrollBar),
            new PropertyMetadata(null));

    public static readonly DependencyProperty ThumbDraggingBrushProperty =
        DependencyProperty.Register(nameof(ThumbDraggingBrush), typeof(Brush), typeof(ZidimiScrollBar),
            new PropertyMetadata(null));

    public static readonly DependencyProperty TrackBackgroundProperty =
        DependencyProperty.Register(nameof(TrackBackground), typeof(Brush), typeof(ZidimiScrollBar),
            new PropertyMetadata(null));

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public Brush? ThumbBrush
    {
        get => (Brush?)GetValue(ThumbBrushProperty);
        set => SetValue(ThumbBrushProperty, value);
    }

    public Brush? ThumbHoverBrush
    {
        get => (Brush?)GetValue(ThumbHoverBrushProperty);
        set => SetValue(ThumbHoverBrushProperty, value);
    }

    public Brush? ThumbDraggingBrush
    {
        get => (Brush?)GetValue(ThumbDraggingBrushProperty);
        set => SetValue(ThumbDraggingBrushProperty, value);
    }

    public Brush? TrackBackground
    {
        get => (Brush?)GetValue(TrackBackgroundProperty);
        set => SetValue(TrackBackgroundProperty, value);
    }

    static ZidimiScrollBar()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiScrollBar), new FrameworkPropertyMetadata(typeof(ZidimiScrollBar)));
    }
}
