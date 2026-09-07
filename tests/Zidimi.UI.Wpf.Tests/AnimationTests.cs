using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Zidimi.UI.Wpf.Animations;
using Zidimi.UI.Wpf.Controls.TransitionHost;

namespace Zidimi.UI.Wpf.Tests;

public sealed class AnimationEngineTests
{
    [Fact]
    public async Task ZidimiAnimationEngine_PlaysAllAnimationEffectsWithoutThrowing()
    {
        await StaTestHost.RunAsync(() =>
        {
            var element = new Border
            {
                Width = 200,
                Height = 100,
                Background = Brushes.Blue
            };

            foreach (AnimationEffect effect in Enum.GetValues<AnimationEffect>())
            {
                bool played = ZidimiAnimationEngine.Play(element, effect, 50);
                if (effect == AnimationEffect.None)
                {
                    Assert.False(played);
                }
                else
                {
                    Assert.True(played);
                }
            }
        });
    }

    [Fact]
    public async Task ZidimiAnimationEngine_ZeroDuration_ResetsAndCompletesImmediately()
    {
        await StaTestHost.RunAsync(() =>
        {
            var element = new Border
            {
                Width = 200,
                Height = 100,
                Opacity = 0.5
            };

            bool callbackInvoked = false;
            bool result = ZidimiAnimationEngine.Play(
                element,
                AnimationEffect.FadeIn,
                duration: TimeSpan.Zero,
                onCompleted: () => callbackInvoked = true);

            Assert.True(result);
            Assert.True(callbackInvoked);
            Assert.Equal(1.0, element.Opacity);
        });
    }

    [Fact]
    public async Task ZidimiAnimationEngine_PlayScale_UsesStableTransformAndCompletes()
    {
        await StaTestHost.RunAsync(() =>
        {
            var element = new Border();
            bool completed = false;

            Assert.True(ZidimiAnimationEngine.PlayScale(
                element, 0.9, 1.0, TimeSpan.Zero, ZidimiAnimationTiming.EnterEasing, () => completed = true));
            Assert.True(element.RenderTransform is ScaleTransform);
            Assert.True(completed);
        });
    }

    [Fact]
    public async Task ZidimiAnimationEngine_PlayScale_ReplacesFrozenTemplateTransform()
    {
        await StaTestHost.RunAsync(() =>
        {
            var element = new Border();
            var frozenScale = new ScaleTransform(1.0, 1.0);
            frozenScale.Freeze();
            element.RenderTransform = frozenScale;

            Assert.True(frozenScale.IsFrozen);
            Assert.True(ZidimiAnimationEngine.PlayScale(
                element, 1.0, 1.06, TimeSpan.Zero));

            Assert.NotSame(frozenScale, element.RenderTransform);
            Assert.True(element.RenderTransform is TransformGroup);
            var group = (TransformGroup)element.RenderTransform;
            Assert.Contains(frozenScale, group.Children);
            var mutableScale = group.Children.OfType<ScaleTransform>().Single(t => !ReferenceEquals(t, frozenScale));
            Assert.False(mutableScale.IsFrozen);
            Assert.Equal(1.06, mutableScale.ScaleX);
            Assert.Equal(1.06, mutableScale.ScaleY);
            Assert.Equal(1.06, ZidimiAnimationEngine.GetCurrentScale(element));

            // Zoom out back to 1.0: should reuse the same mutable transform and not add another child
            Assert.True(ZidimiAnimationEngine.PlayScale(element, 1.06, 1.0, TimeSpan.Zero));
            Assert.Single(group.Children.OfType<ScaleTransform>(), t => !ReferenceEquals(t, frozenScale));
            Assert.Equal(1.0, mutableScale.ScaleX);
            Assert.Equal(1.0, mutableScale.ScaleY);
            Assert.Equal(1.0, ZidimiAnimationEngine.GetCurrentScale(element));
        });
    }

    [Fact]
    public async Task ZidimiAnimation_AttachedProperties_SetAndGetCorrectly()
    {
        await StaTestHost.RunAsync(() =>
        {
            var border = new Border();

            ZidimiAnimation.SetEffect(border, AnimationEffect.ZoomIn);
            ZidimiAnimation.SetDuration(border, 320);
            ZidimiAnimation.SetAutoPlayOnLoaded(border, true);
            ZidimiAnimation.SetAutoPlayOnVisibility(border, true);
            ZidimiAnimation.SetTrigger(border, 1);

            Assert.Equal(AnimationEffect.ZoomIn, ZidimiAnimation.GetEffect(border));
            Assert.Equal(320, ZidimiAnimation.GetDuration(border));
            Assert.True(ZidimiAnimation.GetAutoPlayOnLoaded(border));
            Assert.True(ZidimiAnimation.GetAutoPlayOnVisibility(border));
            Assert.Equal(1, ZidimiAnimation.GetTrigger(border));
        });
    }

    [Fact]
    public async Task ZidimiTransitionHost_ChangesContentSmoothly()
    {
        await StaTestHost.RunAsync(() =>
        {
            var control = new ZidimiTransitionHost
            {
                TransitionEffect = AnimationEffect.SlideUpFade,
                Duration = TimeSpan.FromMilliseconds(50),
                Content = "Initial Content"
            };

            var root = new Grid();
            root.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml")
            });
            root.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml")
            });

            root.Children.Add(control);
            control.ApplyTemplate();
            control.Measure(new Size(500, 300));
            control.Arrange(new Rect(0, 0, 500, 300));

            Assert.Equal("Initial Content", control.Content);

            control.Content = "New Updated Content";
            Assert.Equal("New Updated Content", control.Content);
        });
    }
}
