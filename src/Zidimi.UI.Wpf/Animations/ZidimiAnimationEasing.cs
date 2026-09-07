using System.Windows;
using System.Windows.Media.Animation;

namespace Zidimi.UI.Wpf.Animations;

/// <summary>
/// Pre-calculated, thread-safe easing functions optimized for high-refresh desktop interfaces.
/// </summary>
public static class ZidimiAnimationEasing
{
    /// <summary>
    /// Fast-start with smooth cubic deceleration. Ideal for entering components and dialogs.
    /// </summary>
    public static readonly IEasingFunction GentleDecelerate = Freeze(new CubicEase
    {
        EasingMode = EasingMode.EaseOut
    });

    /// <summary>
    /// Gentle start with accelerating exit. Ideal for dismissed elements.
    /// </summary>
    public static readonly IEasingFunction SharpAccelerate = Freeze(new CubicEase
    {
        EasingMode = EasingMode.EaseIn
    });

    /// <summary>
    /// Balanced standard ease for continuous position and layout transitions.
    /// </summary>
    public static readonly IEasingFunction Standard = Freeze(new CubicEase
    {
        EasingMode = EasingMode.EaseInOut
    });

    /// <summary>
    /// Circular ease-out with gradual velocity falloff.
    /// </summary>
    public static readonly IEasingFunction Circular = Freeze(new CircleEase
    {
        EasingMode = EasingMode.EaseOut
    });

    /// <summary>
    /// Snappy spring curve with natural overshoot physics.
    /// </summary>
    public static readonly IEasingFunction SpringOvershoot = Freeze(new BackEase
    {
        EasingMode = EasingMode.EaseOut,
        Amplitude = 0.38
    });

    /// <summary>
    /// Exponential decay curve for instantaneous snap responses.
    /// </summary>
    public static readonly IEasingFunction SnapDecay = Freeze(new ExponentialEase
    {
        EasingMode = EasingMode.EaseOut,
        Exponent = 4.5
    });

    private static T Freeze<T>(T freezable) where T : Freezable
    {
        if (freezable.CanFreeze)
        {
            freezable.Freeze();
        }
        return freezable;
    }
}
