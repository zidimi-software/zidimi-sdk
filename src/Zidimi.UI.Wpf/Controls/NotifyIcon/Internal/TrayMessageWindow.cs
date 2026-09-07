using System.Windows.Interop;
using Zidimi.Windows.NotificationArea;

namespace Zidimi.UI.Wpf.Controls.NotifyIcon.Internal;

/// <summary>WPF message sink for the Windows notification-area callback window.</summary>
internal sealed class TrayMessageWindow : IDisposable
{
    private readonly INotificationAreaService _notificationArea;
    private readonly HwndSource _hwndSource;
    private readonly uint _taskbarCreatedMsg;
    private readonly uint _callbackMessage;
    private bool _isDisposed;

    public IntPtr Handle => _hwndSource.Handle;

    public event Action? TaskbarCreated;
    public event Action? LeftClick;
    public event Action? LeftDoubleClick;
    public event Action? RightClick;
    public event Action? MiddleClick;
    public event Action? BalloonClick;

    public TrayMessageWindow(INotificationAreaService notificationArea, uint callbackMessage)
    {
        _notificationArea = notificationArea ?? throw new ArgumentNullException(nameof(notificationArea));
        _callbackMessage = callbackMessage;

        var parameters = new HwndSourceParameters("ZidimiNotifyIconMessageSink")
        {
            WindowStyle = 0,
            ExtendedWindowStyle = 0,
            ParentWindow = new IntPtr(-3) // HWND_MESSAGE
        };
        parameters.SetPosition(0, 0);
        parameters.SetSize(0, 0);

        _hwndSource = new HwndSource(parameters);
        _hwndSource.AddHook(WndProc);
        _taskbarCreatedMsg = _notificationArea.RegisterTaskbarCreatedMessage();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if ((uint)msg == _taskbarCreatedMsg)
        {
            TaskbarCreated?.Invoke();
            handled = true;
            return IntPtr.Zero;
        }

        if ((uint)msg != _callbackMessage)
            return IntPtr.Zero;

        switch (_notificationArea.GetCallback(lParam))
        {
            case NotificationAreaCallback.LeftClick:
                LeftClick?.Invoke();
                handled = true;
                break;
            case NotificationAreaCallback.LeftDoubleClick:
                LeftDoubleClick?.Invoke();
                handled = true;
                break;
            case NotificationAreaCallback.RightClick:
                RightClick?.Invoke();
                handled = true;
                break;
            case NotificationAreaCallback.MiddleClick:
                MiddleClick?.Invoke();
                handled = true;
                break;
            case NotificationAreaCallback.BalloonClick:
                BalloonClick?.Invoke();
                handled = true;
                break;
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;
        _hwndSource.RemoveHook(WndProc);
        _hwndSource.Dispose();
    }
}
