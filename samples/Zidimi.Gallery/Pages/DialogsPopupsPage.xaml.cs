using System.Windows;
using System.Windows.Controls;
using Zidimi.Gallery.Controls;
using Zidimi.UI.Wpf.Controls.MessageBox;
using Zidimi.UI.Wpf.Controls.ToastPopup;
using Zidimi.UI.Wpf.Controls.TrayPopup;
using Zidimi.UI.Wpf.Controls.NotifyIcon;
using System.Windows.Media;

namespace Zidimi.Gallery.Pages;

public partial class DialogsPopupsPage : UserControl
{
    public DialogsPopupsPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (ToastPreviewCard != null)
        {
            ToastPreviewCard.CloseRequested += UpdatePreviewCard;
            UpdatePreviewCard();
        }
    }

    private GalleryToastType GetSelectedToastType()
    {
        if (TypeSuccessRadio?.IsChecked == true) return GalleryToastType.Success;
        if (TypeWarningRadio?.IsChecked == true) return GalleryToastType.Warning;
        if (TypeDangerRadio?.IsChecked == true) return GalleryToastType.Danger;
        if (TypeSocialRadio?.IsChecked == true) return GalleryToastType.Social;
        return GalleryToastType.Info;
    }

    private (string Title, string Message) GetToastContent(GalleryToastType type, ToastPosition position)
    {
        return type switch
        {
            GalleryToastType.Success => (
                "Action Completed",
                $"Changes were successfully saved and synchronized (at {position})."),
            GalleryToastType.Warning => (
                "Storage Warning",
                $"Temporary cache directory is at 88% capacity (at {position})."),
            GalleryToastType.Danger => (
                "Service Alert",
                $"Failed to connect to remote telemetry service (at {position})."),
            GalleryToastType.Social => (
                "New Message",
                $"Quoc Khanh sent you a new direct message (at {position})."),
            _ => (
                "Update Available",
                $"Zidimi UI SDK v2.0 is now active with smooth Fluent animations (at {position}).")
        };
    }

    private TimeSpan GetToastDuration()
    {
        var seconds = ToastDurationSlider != null ? ToastDurationSlider.Value : 4;
        return TimeSpan.FromSeconds(Math.Max(1, seconds));
    }

    private void UpdatePreviewCard()
    {
        if (ToastPreviewCard == null) return;
        var type = GetSelectedToastType();
        var duration = GetToastDuration();
        var (title, message) = GetToastContent(type, ToastPosition.TopRight);

        ToastPreviewCard.Configure(
            type: type,
            title: title,
            message: message,
            category: "Preview Toast",
            timestamp: "Just now",
            primaryAction: type == GalleryToastType.Social ? "Reply" : "View Details",
            secondaryAction: "Dismiss",
            duration: duration);
    }

    private void OnToastTypeChanged(object sender, RoutedEventArgs e)
    {
        UpdatePreviewCard();
    }

    private void OnDurationSliderValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        UpdatePreviewCard();
    }

    private void TriggerToast(ToastPosition position)
    {
        var type = GetSelectedToastType();
        var duration = GetToastDuration();
        var (title, message) = GetToastContent(type, position);

        var card = new GalleryToastCard();
        card.Configure(
            type: type,
            title: title,
            message: message,
            category: "Zidimi Gallery",
            timestamp: DateTime.Now.ToString("HH:mm:ss"),
            primaryAction: type == GalleryToastType.Social ? "Reply" : "View Details",
            secondaryAction: "Dismiss",
            duration: duration);

        UIElement? placementTarget = null;
        placementTarget = (TargetWindowRadio?.IsChecked == true) ? Window.GetWindow(this) ?? Application.Current?.MainWindow : null;

        var toast = ZidimiToastPopup.Show(
            target: card,
            position: position,
            duration: duration,
            placementTarget: placementTarget);

        card.CloseRequested += () => toast.Close();
    }

    private void OnShowTopLeftToast(object sender, RoutedEventArgs e) => TriggerToast(ToastPosition.TopLeft);
    private void OnShowTopCenterToast(object sender, RoutedEventArgs e) => TriggerToast(ToastPosition.TopCenter);
    private void OnShowTopRightToast(object sender, RoutedEventArgs e) => TriggerToast(ToastPosition.TopRight);
    private void OnShowBottomLeftToast(object sender, RoutedEventArgs e) => TriggerToast(ToastPosition.BottomLeft);
    private void OnShowBottomCenterToast(object sender, RoutedEventArgs e) => TriggerToast(ToastPosition.BottomCenter);
    private void OnShowBottomRightToast(object sender, RoutedEventArgs e) => TriggerToast(ToastPosition.BottomRight);

    private void OnOpenModalDialogClick(object sender, RoutedEventArgs e)
    {
        _ = DemoModal.ShowAsync();
    }

    private void OnOpenMessageBoxClick(object sender, RoutedEventArgs e)
    {
        ZidimiMessageBox.Show(
            Window.GetWindow(this),
            "The selected service configuration has been updated and applied to your current session.",
            "Operation Successful",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private ZidimiTrayPopup? _trayPopup;
    private ZidimiNotifyIcon? _activeNotifyIcon;

    private void OnOpenFileBrowserClick(object sender, RoutedEventArgs e)
    {
        _ = DemoFileBrowser.ShowAsync();
    }

    private void OnShowTrayPopupClick(object sender, RoutedEventArgs e)
    {
        if (_trayPopup == null)
        {
            _trayPopup = new ZidimiTrayPopup();
            _trayPopup.SetLabels("Open Zidimi Gallery", "About Zidimi SDK", "Exit Application");
            _trayPopup.AboutRequested += (s, ev) =>
            {
                _trayPopup.IsOpen = false;
                ZidimiMessageBox.Show(Window.GetWindow(this), "Zidimi SDK Gallery - Theme-Aware Desktop Controls", "About Zidimi SDK");
            };
            _trayPopup.OpenRequested += (s, ev) =>
            {
                _trayPopup.IsOpen = false;
                Window.GetWindow(this)?.Activate();
            };
            _trayPopup.ExitRequested += (s, ev) =>
            {
                _trayPopup.IsOpen = false;
            };
        }

        _trayPopup.ShowAtCursor();
    }

    private void OnToggleNotifyIconClick(object sender, RoutedEventArgs e)
    {
        if (_activeNotifyIcon == null)
        {
            _activeNotifyIcon = new ZidimiNotifyIcon
            {
                TooltipText = "Zidimi Gallery Background Service"
            };
            var contextMenu = new ContextMenu();
            var itemOpen = new MenuItem { Header = "Show Gallery" };
            itemOpen.Click += (s, ev) => Window.GetWindow(this)?.Activate();
            var itemExit = new MenuItem { Header = "Dismiss Tray Icon" };
            itemExit.Click += (s, ev) => OnToggleNotifyIconClick(sender, e);
            contextMenu.Items.Add(itemOpen);
            contextMenu.Items.Add(new Separator());
            contextMenu.Items.Add(itemExit);
            _activeNotifyIcon.Menu = contextMenu;

            _activeNotifyIcon.Register();
            if (ToggleTrayBtn != null) ToggleTrayBtn.Content = "Disable Taskbar NotifyIcon";

            ZidimiToastPopup.Show(
                target: new TextBlock
                {
                    Text = "Taskbar NotifyIcon successfully registered!",
                    Margin = new Thickness(16, 12, 16, 12),
                    Foreground = TryFindResource("TextPrimaryBrush") as Brush
                },
                position: ToastPosition.BottomRight,
                duration: TimeSpan.FromSeconds(3),
                placementTarget: Window.GetWindow(this));
        }
        else
        {
            _activeNotifyIcon.Unregister();
            _activeNotifyIcon.Dispose();
            _activeNotifyIcon = null;
            if (ToggleTrayBtn != null) ToggleTrayBtn.Content = "Toggle Taskbar NotifyIcon";
        }
    }
}
