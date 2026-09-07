using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Zidimi.UI.Wpf.Animations;

namespace Zidimi.UI.Wpf.Controls.Carousel;

/// <summary>Internal animation/state engine for <see cref="ZidimiCarousel"/>.</summary>
internal sealed class CarouselTransitionEngine
{
    private ContentPresenter? _presenterA;
    private ContentPresenter? _presenterB;
    private TranslateTransform? _transformA;
    private TranslateTransform? _transformB;
    private ScaleTransform? _scaleA;
    private ScaleTransform? _scaleB;
    private bool _isPresenterAActive = true;

    internal void AttachTemplate(Control owner)
    {
        _presenterA = owner.FindName("PART_PresenterA") as ContentPresenter ?? owner.Template?.FindName("PART_PresenterA", owner) as ContentPresenter;
        _presenterB = owner.FindName("PART_PresenterB") as ContentPresenter ?? owner.Template?.FindName("PART_PresenterB", owner) as ContentPresenter;
        _transformA = owner.FindName("PART_TransformA") as TranslateTransform ?? owner.Template?.FindName("PART_TransformA", owner) as TranslateTransform;
        _transformB = owner.FindName("PART_TransformB") as TranslateTransform ?? owner.Template?.FindName("PART_TransformB", owner) as TranslateTransform;
        _scaleA = owner.FindName("PART_ScaleA") as ScaleTransform ?? owner.Template?.FindName("PART_ScaleA", owner) as ScaleTransform;
        _scaleB = owner.FindName("PART_ScaleB") as ScaleTransform ?? owner.Template?.FindName("PART_ScaleB", owner) as ScaleTransform;
    }

    internal void Reset(ItemCollection items, int selectedIndex, ObservableCollection<CarouselIndicatorItem> indicators)
    {
        if (_presenterA is null)
            return;

        if (items.Count == 0)
        {
            _presenterA.Content = null;
            _presenterA.Opacity = 0;
            if (_presenterB is not null)
            {
                _presenterB.Content = null;
                _presenterB.Opacity = 0;
            }
            indicators.Clear();
            return;
        }

        int index = Math.Clamp(selectedIndex, 0, items.Count - 1);
        _presenterA.Content = items[index];
        _presenterA.Opacity = 1;
        ResetTransform(_transformA, _scaleA);

        if (_presenterB is not null) _presenterB.Opacity = 0;
        ResetTransform(_transformB, _scaleB);
        _isPresenterAActive = true;
        UpdateIndicators(indicators, index);
    }

    internal void Animate(
        ItemCollection items,
        int oldIndex,
        int newIndex,
        CarouselTransition transition,
        TimeSpan duration,
        double actualWidth,
        ObservableCollection<CarouselIndicatorItem> indicators)
    {
        if (_presenterA is null || _presenterB is null || _transformA is null || _transformB is null || items.Count == 0)
            return;

        int count = items.Count;
        int safeNew = Math.Clamp(newIndex, 0, count - 1);
        int safeOld = Math.Clamp(oldIndex, 0, count - 1);
        UpdateIndicators(indicators, safeNew);

        bool isForward = safeNew > safeOld;
        if (safeOld == count - 1 && safeNew == 0) isForward = true;
        else if (safeOld == 0 && safeNew == count - 1) isForward = false;

        var activePresenter = _isPresenterAActive ? _presenterA : _presenterB;
        var activeTransform = _isPresenterAActive ? _transformA : _transformB;
        var activeScale = _isPresenterAActive ? _scaleA : _scaleB;
        var nextPresenter = _isPresenterAActive ? _presenterB : _presenterA;
        var nextTransform = _isPresenterAActive ? _transformB : _transformA;
        var nextScale = _isPresenterAActive ? _scaleB : _scaleA;

        Panel.SetZIndex(nextPresenter, 2);
        Panel.SetZIndex(activePresenter, 1);
        nextPresenter.Content = items[safeNew];
        nextPresenter.Visibility = Visibility.Visible;

        ClearAnimations(nextPresenter, nextTransform, nextScale);
        ClearAnimations(activePresenter, activeTransform, activeScale);

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        double width = actualWidth > 50 ? actualWidth : 350;
        double slideOffset = Math.Min(width, 380);

        switch (transition)
        {
            case CarouselTransition.Slide:
                double enterSlideX = isForward ? slideOffset : -slideOffset;
                double exitSlideX = isForward ? -slideOffset : slideOffset;
                nextTransform.X = enterSlideX;
                nextTransform.Y = 0;
                nextPresenter.Opacity = 1;
                nextTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(enterSlideX, 0, duration) { EasingFunction = ease });
                activeTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, exitSlideX, duration) { EasingFunction = ease });
                break;

            case CarouselTransition.Fade:
                nextTransform.X = 0;
                nextTransform.Y = 0;
                nextPresenter.Opacity = 0;
                nextPresenter.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
                activePresenter.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0, duration) { EasingFunction = ease });
                break;

            case CarouselTransition.Fly:
                double enterFlyY = isForward ? 45 : -45;
                double exitFlyY = isForward ? -45 : 45;
                nextTransform.X = 0;
                nextTransform.Y = enterFlyY;
                nextPresenter.Opacity = 0;
                AnimateScale(nextScale, 0.92, 1, duration, ease);
                nextTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(enterFlyY, 0, duration) { EasingFunction = ease });
                nextPresenter.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
                activeTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, exitFlyY, duration) { EasingFunction = ease });
                activePresenter.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0, duration) { EasingFunction = ease });
                break;

            case CarouselTransition.Zoom:
                nextTransform.X = 0;
                nextTransform.Y = 0;
                nextPresenter.Opacity = 0;
                AnimateScale(nextScale, 0.82, 1, duration, ease);
                nextPresenter.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
                AnimateScale(activeScale, 1, 1.15, duration, ease);
                activePresenter.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0, duration) { EasingFunction = ease });
                break;

            default:
                double enterX = isForward ? slideOffset : -slideOffset;
                double exitX = isForward ? -slideOffset : slideOffset;
                nextTransform.X = enterX;
                nextTransform.Y = 0;
                nextPresenter.Opacity = 0;
                AnimateScale(nextScale, 0.95, 1, duration, ease);
                nextTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(enterX, 0, duration) { EasingFunction = ease });
                nextPresenter.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(duration.TotalMilliseconds * 0.85)) { EasingFunction = ease });
                activeTransform.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, exitX, duration) { EasingFunction = ease });
                activePresenter.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(duration.TotalMilliseconds * 0.75)) { EasingFunction = ease });
                break;
        }

        _isPresenterAActive = !_isPresenterAActive;
    }

    private static void ResetTransform(TranslateTransform? transform, ScaleTransform? scale)
    {
        if (transform is not null)
        {
            transform.BeginAnimation(TranslateTransform.XProperty, null);
            transform.BeginAnimation(TranslateTransform.YProperty, null);
            transform.X = 0;
            transform.Y = 0;
        }
        if (scale is not null)
        {
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            scale.ScaleX = 1;
            scale.ScaleY = 1;
        }
    }

    private static void ClearAnimations(ContentPresenter presenter, TranslateTransform transform, ScaleTransform? scale)
    {
        transform.BeginAnimation(TranslateTransform.XProperty, null);
        transform.BeginAnimation(TranslateTransform.YProperty, null);
        presenter.BeginAnimation(UIElement.OpacityProperty, null);
        ResetTransform(transform, scale);
    }

    private static void AnimateScale(ScaleTransform? scale, double from, double to, TimeSpan duration, IEasingFunction easing)
    {
        if (scale is null) return;
        scale.ScaleX = from;
        scale.ScaleY = from;
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(from, to, duration) { EasingFunction = easing });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(from, to, duration) { EasingFunction = easing });
    }

    private static void UpdateIndicators(ObservableCollection<CarouselIndicatorItem> indicators, int activeIndex)
    {
        foreach (var indicator in indicators)
            indicator.IsActive = indicator.Index == activeIndex;
    }
}
