using System.Windows.Media.Animation;

namespace Zidimi.UI.Wpf.Animations;

/// <summary>
/// Animation timing and easing matching the template specification exactly.
/// Template uses: cubic-bezier(.22,1,.36,1), 6s duration, infinite loop, 45ms stagger.
/// </summary>
public static class ZidimiAnimationTiming
{
    // Template uses 6s duration for continuous animations
    public static readonly TimeSpan Continuous = TimeSpan.FromSeconds(6);
    
    // Entrance animation durations
    public static readonly TimeSpan Fast = TimeSpan.FromMilliseconds(140);
    public static readonly TimeSpan Standard = TimeSpan.FromMilliseconds(240);
    public static readonly TimeSpan Emphasis = TimeSpan.FromMilliseconds(360);
    public static readonly TimeSpan Slow = TimeSpan.FromMilliseconds(520);
    
    // Stagger delay per element (template: 0.045s = 45ms)
    public static readonly TimeSpan StaggerDelay = TimeSpan.FromMilliseconds(45);
    
    // Max stagger delay (template: 1.1s max)
    public static readonly TimeSpan MaxStaggerDelay = TimeSpan.FromSeconds(1.1);

    /// <summary>
    /// Template easing: cubic-bezier(.22, 1, .36, 1)
    /// This is a custom "ease-out-back" feel - fast start, overshoot, settle.
    /// </summary>
    public static IEasingFunction TemplateEasing => _templateEasing.Value;

    /// <summary>
    /// Standard enter easing (cubic ease-out) - for general use
    /// </summary>
    public static IEasingFunction EnterEasing => ZidimiAnimationEasing.GentleDecelerate;

    /// <summary>
    /// Exit easing (cubic ease-in)
    /// </summary>
    public static IEasingFunction ExitEasing => ZidimiAnimationEasing.SharpAccelerate;

    /// <summary>
    /// Emphasis easing with overshoot (BackEase)
    /// </summary>
    public static IEasingFunction EmphasisEasing => ZidimiAnimationEasing.SpringOvershoot;

    private static readonly Lazy<IEasingFunction> _templateEasing = new(() =>
    {
        // cubic-bezier(.22, 1, .36, 1) - approximated with KeySpline
        var spline = new KeySpline(0.22, 1.0, 0.36, 1.0);
        var easing = new SplineEase { KeySpline = spline, EasingMode = EasingMode.EaseOut };
        if (easing.CanFreeze) easing.Freeze();
        return easing;
    });
}

/// <summary>
/// Custom easing function using KeySpline to match cubic-bezier(.22, 1, .36, 1)
/// </summary>
internal sealed class SplineEase : EasingFunctionBase
{
    public KeySpline KeySpline { get; set; } = new KeySpline(0.0, 0.0, 1.0, 1.0);

    protected override double EaseInCore(double normalizedTime)
    {
        // Use KeySpline to get the eased progress
        // KeySpline.GetSplineProgress returns the Y value for given X (normalizedTime)
        return KeySpline.GetSplineProgress(normalizedTime);
    }

    protected override Freezable CreateInstanceCore() => new SplineEase { KeySpline = KeySpline };
}

/// <summary>
/// Chart-specific animation types matching the template
/// </summary>
public enum ChartAnimationType
{
    /// <summary>Vertical grow from bottom (Column, StackedColumn, Histogram, Thermometer)</summary>
    Up,
    
    /// <summary>Horizontal grow from left (Bar, Bullet, ProgressBars, Battery)</summary>
    Right,
    
    /// <summary>Horizontal grow from right (DivergingBar left side, PopulationPyramid left)</summary>
    Left,
    
    /// <summary>Scale from center (dots, circles, segments, nodes)</summary>
    Pop,
    
    /// <summary>Spin from center (Pie, Donut, Sunburst, PolarArea, Radar, SemiDonut, Chord)</summary>
    Spin,
    
    /// <summary>Stroke draw (Line, Spline, StepLine, Sankey, ConnectedScatter, ArcDiagram, Dendrogram)</summary>
    Draw,
    
    /// <summary>Clip wipe reveal (Area, StackedArea, 100% Area, Streamgraph, RangeArea, Horizon)</summary>
    Wipe,
    
    /// <summary>Fade in (labels, grid lines, secondary elements)</summary>
    Fade,
    
    /// <summary>Wave motion (LiquidFill)</summary>
    Wave,
    
    /// <summary>Bounce (Equalizer/VU)</summary>
    Bounce,
    
    /// <summary>Needle rotation (Gauge, Speedometer)</summary>
    Needle,
    
    /// <summary>Float up/down (WordCloud, Spiral)</summary>
    Float,
    
    /// <summary>Pulse scale (NetworkGraph nodes)</summary>
    Pulse
}

/// <summary>
/// Transform origin types for hover animations
/// </summary>
public enum ChartHoverOrigin
{
    /// <summary>Bottom center (50%, 100%) - vertical bars</summary>
    BottomCenter,
    
    /// <summary>Left center (0%, 50%) - horizontal bars</summary>
    LeftCenter,
    
    /// <summary>Right center (100%, 50%) - diverging bars left side, population pyramid left</summary>
    RightCenter,
    
    /// <summary>Center (50%, 50%) - circles, dots, segments</summary>
    Center,
    
    /// <summary>Center with directional translate - pie slices</summary>
    PieSlice
}