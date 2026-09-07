using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Zidimi.UI.Wpf.Controls.Skeleton;

public enum SkeletonShape
{
    Rectangle,
    Circle,
    TextLine
}

public enum SkeletonShimmerType
{
    /// <summary>
    /// Horizontal is a loading animation that is used to indicate that a page or component is loading - Default.
    /// </summary>
    Horizontal,

    /// <summary>
    /// Diagonal is a loading animation that is used to indicate that a page or component is loading.
    /// </summary>
    Diagonal,

    /// <summary>
    /// Pulse is a loading animation that is used to indicate that a page or component is loading.
    /// </summary>
    Pulse
}

/// <summary>
/// Modern placeholder loading skeleton with animated shimmer effect.
/// </summary>
public class ZidimiSkeleton : Control
{
    public static readonly DependencyProperty IsLoadingProperty =
        DependencyProperty.Register(nameof(IsLoading), typeof(bool), typeof(ZidimiSkeleton),
            new PropertyMetadata(true));

    public static readonly DependencyProperty ShapeProperty =
        DependencyProperty.Register(nameof(Shape), typeof(SkeletonShape), typeof(ZidimiSkeleton),
            new PropertyMetadata(SkeletonShape.Rectangle));

    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(ZidimiSkeleton),
            new PropertyMetadata(new CornerRadius(6)));

    public static readonly DependencyProperty ShimmerTypeProperty =
        DependencyProperty.Register(nameof(ShimmerType), typeof(SkeletonShimmerType), typeof(ZidimiSkeleton),
            new PropertyMetadata(SkeletonShimmerType.Horizontal));

    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    public SkeletonShape Shape
    {
        get => (SkeletonShape)GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public SkeletonShimmerType ShimmerType
    {
        get => (SkeletonShimmerType)GetValue(ShimmerTypeProperty);
        set => SetValue(ShimmerTypeProperty, value);
    }

    static ZidimiSkeleton()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiSkeleton), new FrameworkPropertyMetadata(typeof(ZidimiSkeleton)));
    }
}
