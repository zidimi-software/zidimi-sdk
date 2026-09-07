using System.Windows.Media.Animation;
using Zidimi.UI.Wpf.Animations;

namespace Zidimi.UI.Wpf.Controls.TransitionHost;

/// <summary>
/// A high-performance ContentControl host that applies smooth physics and animation effects
/// whenever its active Content changes.
/// </summary>
[TemplatePart(Name = PresenterAPartName, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PresenterBPartName, Type = typeof(ContentPresenter))]
public class ZidimiTransitionHost : ContentControl
{
    private const string PresenterAPartName = "PART_PresenterA";
    private const string PresenterBPartName = "PART_PresenterB";

    private ContentPresenter? _presenterA;
    private ContentPresenter? _presenterB;
    private bool _isPresenterAActive = true;
    private long _transitionVersion;

    public static readonly DependencyProperty TransitionEffectProperty =
        DependencyProperty.Register(
            nameof(TransitionEffect),
            typeof(AnimationEffect),
            typeof(ZidimiTransitionHost),
            new PropertyMetadata(AnimationEffect.SlideUpFade));

    public static readonly DependencyProperty DurationProperty =
        DependencyProperty.Register(
            nameof(Duration),
            typeof(TimeSpan),
            typeof(ZidimiTransitionHost),
            new PropertyMetadata(TimeSpan.FromMilliseconds(240)));

    public static readonly DependencyProperty EasingFunctionProperty =
        DependencyProperty.Register(
            nameof(EasingFunction),
            typeof(IEasingFunction),
            typeof(ZidimiTransitionHost),
            new PropertyMetadata(null));

    private static readonly DependencyPropertyKey IsTransitioningPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsTransitioning),
            typeof(bool),
            typeof(ZidimiTransitionHost),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsTransitioningProperty =
        IsTransitioningPropertyKey.DependencyProperty;

    public AnimationEffect TransitionEffect
    {
        get => (AnimationEffect)GetValue(TransitionEffectProperty);
        set => SetValue(TransitionEffectProperty, value);
    }

    public TimeSpan Duration
    {
        get => (TimeSpan)GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    public bool IsTransitioning
    {
        get => (bool)GetValue(IsTransitioningProperty);
        private set => SetValue(IsTransitioningPropertyKey, value);
    }

    static ZidimiTransitionHost()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ZidimiTransitionHost),
            new FrameworkPropertyMetadata(typeof(ZidimiTransitionHost)));
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _presenterA = GetTemplateChild(PresenterAPartName) as ContentPresenter;
        _presenterB = GetTemplateChild(PresenterBPartName) as ContentPresenter;

        if (_presenterA != null)
        {
            _presenterA.Content = Content;
            _presenterA.ContentTemplate = ContentTemplate;
            _presenterA.ContentTemplateSelector = ContentTemplateSelector;
            _presenterA.ContentStringFormat = ContentStringFormat;
            _presenterA.Opacity = 1.0;
            _presenterA.Visibility = Visibility.Visible;
        }

        if (_presenterB != null)
        {
            _presenterB.Content = null;
            _presenterB.Opacity = 0.0;
            _presenterB.Visibility = Visibility.Collapsed;
        }

        _isPresenterAActive = true;
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);

        if (!IsLoaded || _presenterA == null || _presenterB == null || TransitionEffect == AnimationEffect.None || Duration <= TimeSpan.Zero)
        {
            var target = _isPresenterAActive ? _presenterA : _presenterB;
            if (target != null)
            {
                target.Content = newContent;
                target.ContentTemplate = ContentTemplate;
                target.ContentTemplateSelector = ContentTemplateSelector;
                target.ContentStringFormat = ContentStringFormat;
                target.Opacity = 1.0;
                target.Visibility = Visibility.Visible;
            }
            return;
        }

        var activePresenter = _isPresenterAActive ? _presenterA : _presenterB;
        var nextPresenter = _isPresenterAActive ? _presenterB : _presenterA;
        var transitionVersion = ++_transitionVersion;

        // A new navigation request can arrive before the previous animation completes.
        // Cancel the old timelines first and guard completion callbacks by generation so a
        // stale callback can never hide the presenter currently displaying the newest page.
        StopAnimations(activePresenter);
        StopAnimations(nextPresenter);

        IsTransitioning = true;

        nextPresenter.Content = newContent;
        nextPresenter.ContentTemplate = ContentTemplate;
        nextPresenter.ContentTemplateSelector = ContentTemplateSelector;
        nextPresenter.ContentStringFormat = ContentStringFormat;
        nextPresenter.Visibility = Visibility.Visible;
        Panel.SetZIndex(nextPresenter, 2);
        Panel.SetZIndex(activePresenter, 1);

        var easing = EasingFunction ?? ZidimiAnimationEasing.GentleDecelerate;

        // Animate exit of previous content
        ZidimiAnimationEngine.Play(
            activePresenter,
            AnimationEffect.FadeOut,
            TimeSpan.FromMilliseconds(Duration.TotalMilliseconds * 0.7),
            ZidimiAnimationEasing.SharpAccelerate);

        // Animate entrance of new content
        ZidimiAnimationEngine.Play(
            nextPresenter,
            TransitionEffect,
            Duration,
            easing,
            () =>
            {
                if (transitionVersion != _transitionVersion)
                    return;

                activePresenter.Visibility = Visibility.Collapsed;
                activePresenter.Content = null;
                IsTransitioning = false;
            });

        _isPresenterAActive = !_isPresenterAActive;
    }

    private static void StopAnimations(FrameworkElement element)
    {
        element.BeginAnimation(UIElement.OpacityProperty, null);

        switch (element.RenderTransform)
        {
            case TranslateTransform translate:
                translate.BeginAnimation(TranslateTransform.XProperty, null);
                translate.BeginAnimation(TranslateTransform.YProperty, null);
                break;
            case ScaleTransform scale:
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                break;
            case TransformGroup group:
                foreach (var transform in group.Children)
                {
                    switch (transform)
                    {
                        case TranslateTransform translate:
                            translate.BeginAnimation(TranslateTransform.XProperty, null);
                            translate.BeginAnimation(TranslateTransform.YProperty, null);
                            break;
                        case ScaleTransform scale:
                            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                            break;
                    }
                }
                break;
        }
    }
}
