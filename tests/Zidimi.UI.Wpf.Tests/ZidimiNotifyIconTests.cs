using System.Windows.Controls;
using System.Windows.Input;
using Zidimi.UI.Wpf.Controls.Menu;
using Zidimi.UI.Wpf.Controls.NotifyIcon;
using Zidimi.Windows.NotificationArea;

namespace Zidimi.UI.Wpf.Tests;

public sealed class ZidimiNotifyIconTests
{
    private sealed class RelayTestCommand : ICommand
    {
        public bool Executed { get; private set; }
        public object? LastParameter { get; private set; }
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) { Executed = true; LastParameter = parameter; }
    }

    private sealed class FakeNotificationAreaService : INotificationAreaService
    {
        public int AddCount { get; private set; }
        public int RemoveCount { get; private set; }
        public int ModifyCount { get; private set; }
        public int FocusCount { get; private set; }

        public NotificationAreaIconHandle? CreateIcon(ReadOnlySpan<byte> icoData, int desiredWidth = 32, int desiredHeight = 32) => null;
        public bool AddIcon(IntPtr windowHandle, uint iconId, uint callbackMessage, NotificationAreaIconHandle? iconHandle, string? tooltip) { AddCount++; return true; }
        public bool ModifyIcon(IntPtr windowHandle, uint iconId, NotificationAreaIconHandle? iconHandle = null, string? tooltip = null) { ModifyCount++; return true; }
        public bool RemoveIcon(IntPtr windowHandle, uint iconId) { RemoveCount++; return true; }
        public bool ShowBalloon(IntPtr windowHandle, uint iconId, string? title, string? message, NotificationAreaBalloonIcon icon = NotificationAreaBalloonIcon.Info, int timeoutMilliseconds = 3000) => true;
        public uint RegisterTaskbarCreatedMessage() => 0xC001;
        public NotificationAreaCallback GetCallback(IntPtr lParam) => NotificationAreaCallback.None;
        public bool SetForegroundWindow(IntPtr windowHandle) => true;
        public bool SetFocus(IntPtr windowHandle, uint iconId) { FocusCount++; return true; }
    }

    [Fact]
    public async Task NotifyIcon_DefaultProperties_AreCorrect()
    {
        await StaTestHost.RunAsync(() =>
        {
            using var notifyIcon = new ZidimiNotifyIcon(new FakeNotificationAreaService());
            Assert.True(notifyIcon.IsRegistered);
            Assert.False(notifyIcon.FocusOnLeftClick);
            Assert.Equal(string.Empty, notifyIcon.TooltipText);
            Assert.Null(notifyIcon.Icon);
            Assert.Null(notifyIcon.Menu);
            Assert.Null(notifyIcon.TrayPopup);
            Assert.Null(notifyIcon.Command);
            Assert.Null(notifyIcon.DoubleClickCommand);
            Assert.Null(notifyIcon.MiddleClickCommand);
        });
    }

    [Fact]
    public async Task NotifyIcon_PropertiesCanBeAssignedAndRetrieved()
    {
        await StaTestHost.RunAsync(() =>
        {
            using var notifyIcon = new ZidimiNotifyIcon(new FakeNotificationAreaService());
            var command = new RelayTestCommand();
            var menu = new ZidimiContextMenu();

            notifyIcon.TooltipText = "Test Tray Tooltip";
            notifyIcon.FocusOnLeftClick = true;
            notifyIcon.Command = command;
            notifyIcon.CommandParameter = "arg1";
            notifyIcon.Menu = menu;

            Assert.Equal("Test Tray Tooltip", notifyIcon.TooltipText);
            Assert.True(notifyIcon.FocusOnLeftClick);
            Assert.Same(command, notifyIcon.Command);
            Assert.Equal("arg1", notifyIcon.CommandParameter);
            Assert.Same(menu, notifyIcon.Menu);
        });
    }

    [Fact]
    public async Task NotifyIcon_RegisterAndUnregister_UseWindowsServiceBoundary()
    {
        await StaTestHost.RunAsync(() =>
        {
            var service = new FakeNotificationAreaService();
            using var notifyIcon = new ZidimiNotifyIcon(service) { IsRegistered = false };

            notifyIcon.Register();
            Assert.Equal(1, service.AddCount);

            notifyIcon.Unregister();
            Assert.Equal(1, service.RemoveCount);
        });
    }

    [Fact]
    public async Task NotifyIcon_Dispose_IsIdempotent()
    {
        await StaTestHost.RunAsync(() =>
        {
            var service = new FakeNotificationAreaService();
            var notifyIcon = new ZidimiNotifyIcon(service) { IsRegistered = false };
            notifyIcon.Register();
            notifyIcon.Dispose();
            notifyIcon.Dispose();
            Assert.Equal(1, service.RemoveCount);
        });
    }

    [Fact]
    public void BalloonTipIcon_EnumValues_AreExpected()
    {
        Assert.Equal(0, (int)BalloonTipIcon.None);
        Assert.Equal(1, (int)BalloonTipIcon.Info);
        Assert.Equal(2, (int)BalloonTipIcon.Warning);
        Assert.Equal(3, (int)BalloonTipIcon.Error);
    }
}
