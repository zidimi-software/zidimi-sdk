namespace Zidimi.UI.Wpf.Animations;

/// <summary>
/// Defines visual animation and transition effects supported by the Zidimi Animation Engine.
/// </summary>
public enum AnimationEffect
{
    /// <summary>
    /// No animation or transition applied.
    /// </summary>
    None = 0,

    /// <summary>
    /// Smooth opacity cross-fade from transparent to visible.
    /// </summary>
    FadeIn,

    /// <summary>
    /// Smooth opacity fade from visible to transparent.
    /// </summary>
    FadeOut,

    /// <summary>
    /// Pure upward slide translation without opacity fade.
    /// </summary>
    SlideUp,

    /// <summary>
    /// Pure downward slide translation without opacity fade.
    /// </summary>
    SlideDown,

    /// <summary>
    /// Pure leftward slide translation.
    /// </summary>
    SlideLeft,

    /// <summary>
    /// Pure rightward slide translation.
    /// </summary>
    SlideRight,

    /// <summary>
    /// Modern elevation motion: gentle upward glide combined with opacity fade-in.
    /// </summary>
    SlideUpFade,

    /// <summary>
    /// Gentle downward glide combined with opacity fade-in.
    /// </summary>
    SlideDownFade,

    /// <summary>
    /// Gentle leftward glide combined with opacity fade-in.
    /// </summary>
    SlideLeftFade,

    /// <summary>
    /// Gentle rightward glide combined with opacity fade-in.
    /// </summary>
    SlideRightFade,

    /// <summary>
    /// Subtle scale expansion (0.9x -> 1.0x) paired with opacity fade-in.
    /// </summary>
    ZoomIn,

    /// <summary>
    /// Subtle scale contraction (1.1x -> 1.0x) paired with opacity fade-in.
    /// </summary>
    ZoomOut,

    /// <summary>
    /// Origin-centered scaling from 0 to 1 with spring easing.
    /// </summary>
    ScaleIn,

    /// <summary>
    /// Origin-centered scaling from 1 to 0.
    /// </summary>
    ScaleOut,

    /// <summary>
    /// Elastic pop-in effect with overshoot bounce.
    /// </summary>
    SpringPop,

    /// <summary>
    /// Harmonic scale pulse for alerts or attention focal points.
    /// </summary>
    Pulse
}
