using System.Windows;

namespace Zidimi.UI.Wpf.Animations;

/// <summary>
/// Attached properties allowing declarative animation configuration directly in XAML.
/// </summary>
public static class ZidimiAnimation
{
    public static readonly DependencyProperty EffectProperty =
        DependencyProperty.RegisterAttached(
            "Effect",
            typeof(AnimationEffect),
            typeof(ZidimiAnimation),
            new PropertyMetadata(AnimationEffect.None, OnEffectChanged));

    public static readonly DependencyProperty DurationProperty =
        DependencyProperty.RegisterAttached(
            "Duration",
            typeof(int),
            typeof(ZidimiAnimation),
            new PropertyMetadata(240));

    public static readonly DependencyProperty AutoPlayOnLoadedProperty =
        DependencyProperty.RegisterAttached(
            "AutoPlayOnLoaded",
            typeof(bool),
            typeof(ZidimiAnimation),
            new PropertyMetadata(false, OnAutoPlayOnLoadedChanged));

    public static readonly DependencyProperty AutoPlayOnVisibilityProperty =
        DependencyProperty.RegisterAttached(
            "AutoPlayOnVisibility",
            typeof(bool),
            typeof(ZidimiAnimation),
            new PropertyMetadata(false, OnAutoPlayOnVisibilityChanged));

    public static readonly DependencyProperty TriggerProperty =
        DependencyProperty.RegisterAttached(
            "Trigger",
            typeof(object),
            typeof(ZidimiAnimation),
            new PropertyMetadata(null, OnTriggerChanged));

    public static AnimationEffect GetEffect(DependencyObject obj)
        => (AnimationEffect)obj.GetValue(EffectProperty);

    public static void SetEffect(DependencyObject obj, AnimationEffect value)
        => obj.SetValue(EffectProperty, value);

    public static int GetDuration(DependencyObject obj)
        => (int)obj.GetValue(DurationProperty);

    public static void SetDuration(DependencyObject obj, int value)
        => obj.SetValue(DurationProperty, value);

    public static bool GetAutoPlayOnLoaded(DependencyObject obj)
        => (bool)obj.GetValue(AutoPlayOnLoadedProperty);

    public static void SetAutoPlayOnLoaded(DependencyObject obj, bool value)
        => obj.SetValue(AutoPlayOnLoadedProperty, value);

    public static bool GetAutoPlayOnVisibility(DependencyObject obj)
        => (bool)obj.GetValue(AutoPlayOnVisibilityProperty);

    public static void SetAutoPlayOnVisibility(DependencyObject obj, bool value)
        => obj.SetValue(AutoPlayOnVisibilityProperty, value);

    public static object? GetTrigger(DependencyObject obj)
        => obj.GetValue(TriggerProperty);

    public static void SetTrigger(DependencyObject obj, object? value)
        => obj.SetValue(TriggerProperty, value);

    private static void OnEffectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element && GetAutoPlayOnLoaded(element) && element.IsLoaded)
        {
            PlayAnimation(element);
        }
    }

    private static void OnAutoPlayOnLoadedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
            return;

        element.Loaded -= OnElementLoaded;
        if ((bool)e.NewValue)
        {
            element.Loaded += OnElementLoaded;
            if (element.IsLoaded)
            {
                PlayAnimation(element);
            }
        }
    }

    private static void OnAutoPlayOnVisibilityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element)
            return;

        element.IsVisibleChanged -= OnElementIsVisibleChanged;
        if ((bool)e.NewValue)
        {
            element.IsVisibleChanged += OnElementIsVisibleChanged;
        }
    }

    private static void OnTriggerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FrameworkElement element)
        {
            PlayAnimation(element);
        }
    }

    private static void OnElementLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement element)
        {
            PlayAnimation(element);
        }
    }

    private static void OnElementIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is FrameworkElement element && element.IsVisible)
        {
            PlayAnimation(element);
        }
    }

    private static void PlayAnimation(FrameworkElement element)
    {
        var effect = GetEffect(element);
        if (effect == AnimationEffect.None)
            return;

        int duration = GetDuration(element);
        ZidimiAnimationEngine.Play(element, effect, duration);
    }
}
