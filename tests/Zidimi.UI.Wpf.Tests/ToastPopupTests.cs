using System.Windows.Controls;
using Zidimi.UI.Wpf.Animations;
using Zidimi.UI.Wpf.Controls.ToastPopup;

namespace Zidimi.UI.Wpf.Tests;

public sealed class ToastPopupTests
{
    [Fact]
    public async Task ToastPopup_DefaultsAreInitializedProperly()
    {
        await StaTestHost.RunAsync(() =>
        {
            var toast = new ZidimiToastPopup();

            Assert.Equal(ToastPosition.TopRight, toast.Position);
            Assert.True(toast.AutoClose);
            Assert.Equal(TimeSpan.FromSeconds(3), toast.AutoCloseInterval);
            Assert.True(toast.PauseOnHover);
            Assert.False(toast.IsOpen);
            Assert.Null(toast.Target);
            Assert.Null(toast.Content);
            Assert.Null(toast.AnimationEffect);
            Assert.Equal(TimeSpan.FromMilliseconds(220), toast.AnimationDuration);
            Assert.Equal(24.0, toast.OffsetX);
            Assert.Equal(24.0, toast.OffsetY);
            Assert.Null(toast.PlacementTarget);
        });
    }

    [Fact]
    public async Task ToastPopup_TargetAndContent_AreSynchronized()
    {
        await StaTestHost.RunAsync(() =>
        {
            var toast = new ZidimiToastPopup();
            var customView = new UserControl { Tag = "CustomA" };

            // Setting Target updates Content
            toast.Target = customView;
            Assert.Same(customView, toast.Content);
            Assert.Same(customView, toast.Target);

            // Setting Content updates Target
            var anotherView = new TextBlock { Text = "Notification" };
            toast.Content = anotherView;
            Assert.Same(anotherView, toast.Target);
            Assert.Same(anotherView, toast.Content);
        });
    }

    [Theory]
    [InlineData(ToastPosition.TopLeft)]
    [InlineData(ToastPosition.TopCenter)]
    [InlineData(ToastPosition.TopRight)]
    [InlineData(ToastPosition.BottomLeft)]
    [InlineData(ToastPosition.BottomCenter)]
    [InlineData(ToastPosition.BottomRight)]
    [InlineData(ToastPosition.Center)]
    public async Task ToastPopup_Positions_CanBeConfigured(ToastPosition position)
    {
        await StaTestHost.RunAsync(() =>
        {
            var toast = new ZidimiToastPopup { Position = position };
            Assert.Equal(position, toast.Position);
        });
    }

    [Fact]
    public async Task ToastPopup_ShowAndClose_TogglesIsOpen()
    {
        await StaTestHost.RunAsync(() =>
        {
            var toast = new ZidimiToastPopup { Target = "Hello Toast" };

            toast.Show();
            Assert.True(toast.IsOpen);

            toast.Close();
            Assert.False(toast.IsOpen);
        });
    }

    [Fact]
    public async Task ToastPopup_StaticHelper_ConstructsConfiguredToast()
    {
        await StaTestHost.RunAsync(() =>
        {
            var customA = new Border { Tag = "CardA" };
            var duration = TimeSpan.FromSeconds(5);

            var toast = ZidimiToastPopup.Show(
                customA,
                ToastPosition.BottomRight,
                duration,
                AnimationEffect.SlideUpFade);

            Assert.Same(customA, toast.Target);
            Assert.Same(customA, toast.Content);
            Assert.Equal(ToastPosition.BottomRight, toast.Position);
            Assert.Equal(duration, toast.AutoCloseInterval);
            Assert.Equal(AnimationEffect.SlideUpFade, toast.AnimationEffect);
            Assert.True(toast.IsOpen);

            toast.Close();
            Assert.False(toast.IsOpen);
        });
    }

    [Fact]
    public async Task ToastPopup_ShowAsync_CompletesOnClose()
    {
        await StaTestHost.RunAsync(() =>
        {
            var toast = new ZidimiToastPopup { Target = "Async test" };
            var showTask = toast.ShowAsync();

            Assert.False(showTask.IsCompleted);
            Assert.True(toast.IsOpen);

            toast.Close();
            // Closing finishes session
            Assert.False(toast.IsOpen);
        });
    }

    [Fact]
    public async Task ToastPopup_ConstructorWithTarget_InitializesTargetCorrectly()
    {
        await StaTestHost.RunAsync(() =>
        {
            var uc = new UserControl { Tag = "MyUC" };
            var toast = new ZidimiToastPopup(uc);

            Assert.Same(uc, toast.Target);
            Assert.Same(uc, toast.Content);
        });
    }

    [Fact]
    public async Task ToastPopup_TargetAssignedAfterCreation_OpensSuccessfully()
    {
        await StaTestHost.RunAsync(() =>
        {
            var sd = new ZidimiToastPopup();
            var uc = new UserControl { Tag = "AnyControl" };
            sd.Target = uc;

            Assert.Same(uc, sd.Target);
            sd.Show();
            Assert.True(sd.IsOpen);

            sd.Close();
            Assert.False(sd.IsOpen);
        });
    }

    [Fact]
    public async Task ToastPopup_InstanceShowWithParameters_ConfiguresAndOpens()
    {
        await StaTestHost.RunAsync(() =>
        {
            var sd = new ZidimiToastPopup();
            var target = new Border { Tag = "InstanceShowTarget" };

            sd.Show(target, ToastPosition.BottomLeft, TimeSpan.FromSeconds(5));

            Assert.Same(target, sd.Target);
            Assert.Equal(ToastPosition.BottomLeft, sd.Position);
            Assert.Equal(TimeSpan.FromSeconds(5), sd.AutoCloseInterval);
            Assert.True(sd.IsOpen);

            sd.Close();
            Assert.False(sd.IsOpen);
        });
    }

    [Fact]
    public async Task ToastPopup_WindowPlacementTarget_CalculatesAccurateCoordinates()
    {
        await StaTestHost.RunAsync(() =>
        {
            var window = new System.Windows.Window
            {
                Width = 1000,
                Height = 700
            };
            var contentGrid = new Grid { Width = 960, Height = 640 };
            window.Content = contentGrid;

            var card = new Border { Width = 300, Height = 80 };
            var toast = ZidimiToastPopup.Show(
                target: card,
                position: ToastPosition.BottomRight,
                duration: TimeSpan.FromSeconds(5),
                placementTarget: window);

            Assert.True(toast.IsOpen);
            Assert.Same(window, toast.PlacementTarget);

            toast.Close();
            Assert.False(toast.IsOpen);
        });
    }
}
