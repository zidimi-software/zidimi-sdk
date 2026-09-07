using System.Windows.Media.Animation;

namespace Zidimi.UI.Wpf.Animations;

/// <summary>Shared motion tokens used by controls so animation timing and easing stay consistent.</summary>
public static class ZidimiAnimationTiming
{
    public static readonly TimeSpan Fast = TimeSpan.FromMilliseconds(140);
    public static readonly TimeSpan Standard = TimeSpan.FromMilliseconds(240);
    public static readonly TimeSpan Emphasis = TimeSpan.FromMilliseconds(360);
    public static readonly TimeSpan Slow = TimeSpan.FromMilliseconds(520);

    public static IEasingFunction EnterEasing => ZidimiAnimationEasing.GentleDecelerate;
    public static IEasingFunction ExitEasing => ZidimiAnimationEasing.SharpAccelerate;
    public static IEasingFunction EmphasisEasing => ZidimiAnimationEasing.SpringOvershoot;
}
