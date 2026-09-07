using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Zidimi.UI.Wpf.Animations;

/// <summary>
/// Core animation and visual physics engine for Zidimi WPF controls and interfaces.
/// </summary>
public static class ZidimiAnimationEngine
{
    private const double SubtleOffset = 22.0;
    private const double FullOffset = 44.0;

    public static TimeSpan StandardDuration => ZidimiAnimationTiming.Standard;
    public static TimeSpan FastDuration => ZidimiAnimationTiming.Fast;
    public static TimeSpan EmphasisDuration => ZidimiAnimationTiming.Emphasis;

    /// <summary>
    /// Plays an animation effect on the specified UI element with millisecond duration.
    /// </summary>
    public static bool Play(
        FrameworkElement? element,
        AnimationEffect effect,
        int durationMs = 240,
        IEasingFunction? customEasing = null,
        Action? onCompleted = null)
    {
        return Play(
            element,
            effect,
            TimeSpan.FromMilliseconds(Math.Max(0, durationMs)),
            customEasing,
            onCompleted);
    }

    /// <summary>
    /// Plays an animation effect on the specified UI element with a TimeSpan duration.
    /// </summary>
    public static bool Play(
        FrameworkElement? element,
        AnimationEffect effect,
        TimeSpan duration,
        IEasingFunction? customEasing = null,
        Action? onCompleted = null)
    {
        if (element == null || effect == AnimationEffect.None)
        {
            onCompleted?.Invoke();
            return false;
        }

        if (duration <= TimeSpan.Zero)
        {
            ResetVisualState(element);
            onCompleted?.Invoke();
            return true;
        }

        var easing = customEasing ?? ZidimiAnimationEasing.GentleDecelerate;

        switch (effect)
        {
            case AnimationEffect.FadeIn:
                AnimateOpacity(element, 0.0, 1.0, duration, easing, onCompleted);
                return true;

            case AnimationEffect.FadeOut:
                AnimateOpacity(element, 1.0, 0.0, duration, customEasing ?? ZidimiAnimationEasing.SharpAccelerate, onCompleted);
                return true;

            case AnimationEffect.SlideUp:
                AnimateTranslate(element, 0, FullOffset, 0, 0, duration, easing, onCompleted);
                return true;

            case AnimationEffect.SlideDown:
                AnimateTranslate(element, 0, -FullOffset, 0, 0, duration, easing, onCompleted);
                return true;

            case AnimationEffect.SlideLeft:
                AnimateTranslate(element, FullOffset, 0, 0, 0, duration, easing, onCompleted);
                return true;

            case AnimationEffect.SlideRight:
                AnimateTranslate(element, -FullOffset, 0, 0, 0, duration, easing, onCompleted);
                return true;

            case AnimationEffect.SlideUpFade:
                AnimateTranslateAndFade(element, 0, SubtleOffset, 0, 0, 0.0, 1.0, duration, easing, onCompleted);
                return true;

            case AnimationEffect.SlideDownFade:
                AnimateTranslateAndFade(element, 0, -SubtleOffset, 0, 0, 0.0, 1.0, duration, easing, onCompleted);
                return true;

            case AnimationEffect.SlideLeftFade:
                AnimateTranslateAndFade(element, SubtleOffset, 0, 0, 0, 0.0, 1.0, duration, easing, onCompleted);
                return true;

            case AnimationEffect.SlideRightFade:
                AnimateTranslateAndFade(element, -SubtleOffset, 0, 0, 0, 0.0, 1.0, duration, easing, onCompleted);
                return true;

            case AnimationEffect.ZoomIn:
                AnimateScaleAndFade(element, 0.92, 1.0, 0.0, 1.0, duration, easing, onCompleted);
                return true;

            case AnimationEffect.ZoomOut:
                AnimateScaleAndFade(element, 1.08, 1.0, 0.0, 1.0, duration, easing, onCompleted);
                return true;

            case AnimationEffect.ScaleIn:
                AnimateScale(element, 0.0, 1.0, duration, customEasing ?? ZidimiAnimationEasing.SpringOvershoot, onCompleted);
                return true;

            case AnimationEffect.ScaleOut:
                AnimateScale(element, 1.0, 0.0, duration, customEasing ?? ZidimiAnimationEasing.SharpAccelerate, onCompleted);
                return true;

            case AnimationEffect.SpringPop:
                AnimateScale(element, 0.75, 1.0, duration, ZidimiAnimationEasing.SpringOvershoot, onCompleted);
                return true;

            case AnimationEffect.Pulse:
                AnimatePulse(element, duration, onCompleted);
                return true;

            default:
                onCompleted?.Invoke();
                return false;
        }
    }

    /// <summary>
    /// Asynchronously plays an animation effect on the element and awaits its completion.
    /// </summary>
    public static Task<bool> PlayAsync(
        FrameworkElement? element,
        AnimationEffect effect,
        int durationMs = 240,
        IEasingFunction? customEasing = null,
        CancellationToken cancellationToken = default)
    {
        return PlayAsync(
            element,
            effect,
            TimeSpan.FromMilliseconds(Math.Max(0, durationMs)),
            customEasing,
            cancellationToken);
    }

    /// <summary>
    /// Asynchronously plays an animation effect on the element with TimeSpan duration and awaits its completion.
    /// </summary>
    public static Task<bool> PlayAsync(
        FrameworkElement? element,
        AnimationEffect effect,
        TimeSpan duration,
        IEasingFunction? customEasing = null,
        CancellationToken cancellationToken = default)
    {
        if (element == null || effect == AnimationEffect.None)
            return Task.FromResult(false);

        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled<bool>(cancellationToken);

        var tcs = new TaskCompletionSource<bool>();

        if (cancellationToken.CanBeCanceled)
        {
            var registration = cancellationToken.Register(() => tcs.TrySetCanceled(cancellationToken));
            Play(element, effect, duration, customEasing, () =>
            {
                registration.Dispose();
                tcs.TrySetResult(true);
            });
        }
        else
        {
            Play(element, effect, duration, customEasing, () => tcs.TrySetResult(true));
        }

        return tcs.Task;
    }

    /// <summary>Animates a scale transform using the shared Zidimi motion tokens.</summary>
    public static bool PlayScale(FrameworkElement? element, double from, double to, TimeSpan? duration = null, IEasingFunction? easing = null, Action? onCompleted = null)
    {
        if (element == null)
        {
            onCompleted?.Invoke();
            return false;
        }

        var transform = GetOrCreateScaleTransform(element);
        if (duration is { } immediate && immediate <= TimeSpan.Zero)
        {
            transform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            transform.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            transform.ScaleX = to;
            transform.ScaleY = to;
            onCompleted?.Invoke();
            return true;
        }

        transform.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        transform.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        transform.ScaleX = from;
        transform.ScaleY = from;
        var animationX = new DoubleAnimation(from, to, duration ?? ZidimiAnimationTiming.Standard)
        { EasingFunction = easing ?? ZidimiAnimationTiming.EnterEasing };
        var animationY = new DoubleAnimation(from, to, duration ?? ZidimiAnimationTiming.Standard)
        { EasingFunction = easing ?? ZidimiAnimationTiming.EnterEasing };
        if (onCompleted != null) animationX.Completed += (_, _) => onCompleted();
        transform.BeginAnimation(ScaleTransform.ScaleXProperty, animationX);
        transform.BeginAnimation(ScaleTransform.ScaleYProperty, animationY);
        return true;
    }

    private static void AnimateOpacity(
        FrameworkElement element,
        double from,
        double to,
        TimeSpan duration,
        IEasingFunction easing,
        Action? onCompleted)
    {
        element.BeginAnimation(UIElement.OpacityProperty, null);
        element.Opacity = from;

        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = duration,
            EasingFunction = easing
        };

        if (onCompleted != null)
        {
            animation.Completed += (s, e) => onCompleted();
        }

        element.BeginAnimation(UIElement.OpacityProperty, animation);
    }

    private static void AnimateTranslate(
        FrameworkElement element,
        double fromX,
        double fromY,
        double toX,
        double toY,
        TimeSpan duration,
        IEasingFunction easing,
        Action? onCompleted)
    {
        var translate = GetOrCreateTranslateTransform(element);
        translate.BeginAnimation(TranslateTransform.XProperty, null);
        translate.BeginAnimation(TranslateTransform.YProperty, null);

        translate.X = fromX;
        translate.Y = fromY;

        var animX = new DoubleAnimation
        {
            From = fromX,
            To = toX,
            Duration = duration,
            EasingFunction = easing
        };

        var animY = new DoubleAnimation
        {
            From = fromY,
            To = toY,
            Duration = duration,
            EasingFunction = easing
        };

        if (onCompleted != null)
        {
            animY.Completed += (s, e) => onCompleted();
        }

        translate.BeginAnimation(TranslateTransform.XProperty, animX);
        translate.BeginAnimation(TranslateTransform.YProperty, animY);
    }

    private static void AnimateTranslateAndFade(
        FrameworkElement element,
        double fromX,
        double fromY,
        double toX,
        double toY,
        double fromOpacity,
        double toOpacity,
        TimeSpan duration,
        IEasingFunction easing,
        Action? onCompleted)
    {
        var translate = GetOrCreateTranslateTransform(element);
        translate.BeginAnimation(TranslateTransform.XProperty, null);
        translate.BeginAnimation(TranslateTransform.YProperty, null);
        element.BeginAnimation(UIElement.OpacityProperty, null);

        translate.X = fromX;
        translate.Y = fromY;
        element.Opacity = fromOpacity;

        var animX = new DoubleAnimation
        {
            From = fromX,
            To = toX,
            Duration = duration,
            EasingFunction = easing
        };

        var animY = new DoubleAnimation
        {
            From = fromY,
            To = toY,
            Duration = duration,
            EasingFunction = easing
        };

        var animOpacity = new DoubleAnimation
        {
            From = fromOpacity,
            To = toOpacity,
            Duration = duration,
            EasingFunction = easing
        };

        if (onCompleted != null)
        {
            animOpacity.Completed += (s, e) => onCompleted();
        }

        translate.BeginAnimation(TranslateTransform.XProperty, animX);
        translate.BeginAnimation(TranslateTransform.YProperty, animY);
        element.BeginAnimation(UIElement.OpacityProperty, animOpacity);
    }

    private static void AnimateScale(
        FrameworkElement element,
        double fromScale,
        double toScale,
        TimeSpan duration,
        IEasingFunction easing,
        Action? onCompleted)
    {
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        var scale = GetOrCreateScaleTransform(element);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

        scale.ScaleX = fromScale;
        scale.ScaleY = fromScale;

        var animX = new DoubleAnimation
        { From = fromScale, To = toScale, Duration = duration, EasingFunction = easing };
        var animY = new DoubleAnimation
        { From = fromScale, To = toScale, Duration = duration, EasingFunction = easing };

        if (onCompleted != null)
            animX.Completed += (s, e) => onCompleted();

        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animX);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animY);
    }

    private static void AnimateScaleAndFade(
        FrameworkElement element,
        double fromScale,
        double toScale,
        double fromOpacity,
        double toOpacity,
        TimeSpan duration,
        IEasingFunction easing,
        Action? onCompleted)
    {
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        var scale = GetOrCreateScaleTransform(element);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        element.BeginAnimation(UIElement.OpacityProperty, null);

        scale.ScaleX = fromScale;
        scale.ScaleY = fromScale;
        element.Opacity = fromOpacity;

        var animScale = new DoubleAnimation
        {
            From = fromScale,
            To = toScale,
            Duration = duration,
            EasingFunction = easing
        };

        var animOpacity = new DoubleAnimation
        {
            From = fromOpacity,
            To = toOpacity,
            Duration = duration,
            EasingFunction = easing
        };

        if (onCompleted != null)
        {
            animOpacity.Completed += (s, e) => onCompleted();
        }

        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animScale);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animScale);
        element.BeginAnimation(UIElement.OpacityProperty, animOpacity);
    }

    private static void AnimatePulse(
        FrameworkElement element,
        TimeSpan duration,
        Action? onCompleted)
    {
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        var scale = GetOrCreateScaleTransform(element);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

        static DoubleAnimationUsingKeyFrames CreatePulse(TimeSpan duration)
        {
            var animation = new DoubleAnimationUsingKeyFrames { Duration = duration };
            animation.KeyFrames.Add(new SplineDoubleKeyFrame(1.0, KeyTime.FromPercent(0.0)));
            animation.KeyFrames.Add(new SplineDoubleKeyFrame(1.07, KeyTime.FromPercent(0.38), new KeySpline(0.12, 0.9, 0.22, 1.0)));
            animation.KeyFrames.Add(new SplineDoubleKeyFrame(1.0, KeyTime.FromPercent(1.0), new KeySpline(0.12, 0.9, 0.22, 1.0)));
            return animation;
        }

        var keyframeX = CreatePulse(duration);
        var keyframeY = CreatePulse(duration);
        if (onCompleted != null) keyframeX.Completed += (s, e) => onCompleted();
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, keyframeX);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, keyframeY);
    }

    /// <summary>Gets the active mutable ScaleTransform for an element if present.</summary>
    public static ScaleTransform? GetScaleTransform(FrameworkElement? element)
    {
        if (element == null) return null;
        if (element.RenderTransform is ScaleTransform st && !st.IsFrozen)
            return st;
        if (element.RenderTransform is TransformGroup group)
            return group.Children.OfType<ScaleTransform>().FirstOrDefault(t => !t.IsFrozen);
        return null;
    }

    /// <summary>Gets the current horizontal scale value of an element, or fallback if none.</summary>
    public static double GetCurrentScale(FrameworkElement? element, double fallback = 1.0)
    {
        var st = GetScaleTransform(element);
        return st != null ? st.ScaleX : fallback;
    }

    private static TranslateTransform GetOrCreateTranslateTransform(FrameworkElement element)
    {
        if (element.RenderTransform is TranslateTransform tt && !tt.IsFrozen)
            return tt;

        if (element.RenderTransform is TransformGroup group && !group.IsFrozen)
        {
            var existing = group.Children.OfType<TranslateTransform>().FirstOrDefault(t => !t.IsFrozen);
            if (existing != null)
                return existing;

            var created = new TranslateTransform();
            group.Children.Add(created);
            return created;
        }

        var newTranslate = new TranslateTransform();
        if (element.RenderTransform == null || element.RenderTransform == Transform.Identity)
        {
            element.RenderTransform = newTranslate;
        }
        else
        {
            var newGroup = new TransformGroup();
            newGroup.Children.Add(element.RenderTransform);
            newGroup.Children.Add(newTranslate);
            element.RenderTransform = newGroup;
        }

        return newTranslate;
    }

    private static ScaleTransform GetOrCreateScaleTransform(FrameworkElement element)
    {
        if (element.RenderTransform is ScaleTransform st && !st.IsFrozen)
            return st;

        if (element.RenderTransform is TransformGroup group && !group.IsFrozen)
        {
            var existing = group.Children.OfType<ScaleTransform>().FirstOrDefault(t => !t.IsFrozen);
            if (existing != null)
                return existing;

            var created = new ScaleTransform();
            group.Children.Add(created);
            return created;
        }

        var newScale = new ScaleTransform();
        if (element.RenderTransform == null || element.RenderTransform == Transform.Identity)
        {
            element.RenderTransform = newScale;
        }
        else
        {
            var newGroup = new TransformGroup();
            newGroup.Children.Add(element.RenderTransform);
            newGroup.Children.Add(newScale);
            element.RenderTransform = newGroup;
        }

        return newScale;
    }

    private static void ResetVisualState(FrameworkElement element)
    {
        element.BeginAnimation(UIElement.OpacityProperty, null);
        element.Opacity = 1.0;

        if (element.RenderTransform is TranslateTransform tt && !tt.IsFrozen)
        {
            tt.BeginAnimation(TranslateTransform.XProperty, null);
            tt.BeginAnimation(TranslateTransform.YProperty, null);
            tt.X = 0;
            tt.Y = 0;
        }
        else if (element.RenderTransform is ScaleTransform st && !st.IsFrozen)
        {
            st.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            st.ScaleX = 1.0;
            st.ScaleY = 1.0;
        }
    }
}
