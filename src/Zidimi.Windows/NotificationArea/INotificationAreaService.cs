namespace Zidimi.Windows.NotificationArea;

/// <summary>
/// Windows notification-area integration. Native handles and Shell/User32 calls remain inside
/// <see cref="Zidimi.Windows"/>; UI frameworks only provide an HWND and icon bytes.
/// </summary>
public interface INotificationAreaService
{
    /// <summary>Creates an owned HICON from an ICO file image.</summary>
    NotificationAreaIconHandle? CreateIcon(ReadOnlySpan<byte> icoData, int desiredWidth = 32, int desiredHeight = 32);

    /// <summary>Registers an icon with Explorer's notification area.</summary>
    bool AddIcon(IntPtr windowHandle, uint iconId, uint callbackMessage, NotificationAreaIconHandle? iconHandle, string? tooltip);

    /// <summary>Updates an existing notification-area icon.</summary>
    bool ModifyIcon(IntPtr windowHandle, uint iconId, NotificationAreaIconHandle? iconHandle = null, string? tooltip = null);

    /// <summary>Removes an icon from Explorer's notification area.</summary>
    bool RemoveIcon(IntPtr windowHandle, uint iconId);

    /// <summary>Shows a standard Windows notification balloon for an icon.</summary>
    bool ShowBalloon(
        IntPtr windowHandle,
        uint iconId,
        string? title,
        string? message,
        NotificationAreaBalloonIcon icon = NotificationAreaBalloonIcon.Info,
        int timeoutMilliseconds = 3000);

    /// <summary>Registers and returns the process-wide Explorer TaskbarCreated message ID.</summary>
    uint RegisterTaskbarCreatedMessage();

    /// <summary>Decodes the lParam of a notification-area callback message.</summary>
    NotificationAreaCallback GetCallback(IntPtr lParam);

    /// <summary>Brings a window to the foreground for menu/focus integration.</summary>
    bool SetForegroundWindow(IntPtr windowHandle);

    /// <summary>Returns keyboard focus to the notification area after a context menu closes.</summary>
    bool SetFocus(IntPtr windowHandle, uint iconId);
}
