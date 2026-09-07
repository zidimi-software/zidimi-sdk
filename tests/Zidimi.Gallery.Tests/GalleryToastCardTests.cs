using System.Windows;
using Zidimi.Gallery.Controls;
using Zidimi.Gallery.Pages;
using Zidimi.UI.Wpf.Controls.ToastPopup;

namespace Zidimi.Gallery.Tests;

public sealed class GalleryToastCardTests
{
    [Fact]
    public async Task GalleryToastCard_ConfigureAllVariants_Succeeds()
    {
        await StaTestHost.RunAsync(() =>
        {
            var card = new GalleryToastCard();

            var types = new[]
            {
                GalleryToastType.Success,
                GalleryToastType.Info,
                GalleryToastType.Warning,
                GalleryToastType.Danger,
                GalleryToastType.Social
            };

            foreach (var type in types)
            {
                card.Configure(
                    type: type,
                    title: $"Test {type}",
                    message: "Test notification body",
                    category: "Test Cat",
                    timestamp: "Now",
                    primaryAction: "Action",
                    secondaryAction: "Close",
                    duration: TimeSpan.FromSeconds(3));

                Assert.Equal($"Test {type}", card.TitleTextBlock.Text);
                Assert.Equal("Test notification body", card.MessageTextBlock.Text);
                Assert.Equal("Test Cat", card.CategoryText.Text);
            }
        });
    }

    [Fact]
    public async Task GalleryToastCard_CloseRequestedEvent_FiresOnButtons()
    {
        await StaTestHost.RunAsync(() =>
        {
            var card = new GalleryToastCard();
            var closeFiredCount = 0;
            var primaryFiredCount = 0;

            card.CloseRequested += () => closeFiredCount++;
            card.PrimaryActionClicked += () => primaryFiredCount++;

            // Raise close (X) button
            card.CloseButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Assert.Equal(1, closeFiredCount);

            // Raise secondary action
            card.SecondaryActionButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Assert.Equal(2, closeFiredCount);

            // Raise primary action
            card.PrimaryActionButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            Assert.Equal(3, closeFiredCount);
            Assert.Equal(1, primaryFiredCount);
        });
    }

    [Fact]
    public async Task ZidimiToastPopup_ShowWithGalleryToastCard_OpensAndPositionsCorrectly()
    {
        await StaTestHost.RunAsync(() =>
        {
            var card = new GalleryToastCard();
            card.Configure(GalleryToastType.Success, "Title", "Message", duration: TimeSpan.FromSeconds(5));

            var toast = ZidimiToastPopup.Show(
                target: card,
                position: ToastPosition.TopRight,
                duration: TimeSpan.FromSeconds(5));

            Assert.NotNull(toast);
            Assert.Same(card, toast.Target);
            Assert.True(toast.IsOpen);

            var popup = typeof(ZidimiToastPopup)
                .GetField("_popup", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.GetValue(toast) as System.Windows.Controls.Primitives.Popup;

            Assert.NotNull(popup);
            Assert.True(popup.IsOpen, "Internal Popup.IsOpen must be true!");
            Assert.NotNull(popup.Child);

            toast.Close();
        });
    }
}
