using System.Runtime.InteropServices;

namespace Zidimi.Windows.Interop.NotificationArea;

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct NotificationAreaNativeData
{
    internal uint CbSize;
    internal IntPtr HWnd;
    internal uint UID;
    internal uint UFlags;
    internal uint UCallbackMessage;
    internal IntPtr HIcon;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
    internal string SzTip;

    internal uint DwState;
    internal uint DwStateMask;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
    internal string SzInfo;

    internal uint UTimeoutOrVersion;

    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
    internal string SzInfoTitle;

    internal uint DwInfoFlags;
    internal Guid GuidItem;
    internal IntPtr HBalloonIcon;

    internal static NotificationAreaNativeData Create()
        => new()
        {
            CbSize = (uint)Marshal.SizeOf<NotificationAreaNativeData>(),
            SzTip = string.Empty,
            SzInfo = string.Empty,
            SzInfoTitle = string.Empty
        };
}

internal static class NotificationAreaNative
{
    internal const uint NimAdd = 0x00000000;
    internal const uint NimModify = 0x00000001;
    internal const uint NimDelete = 0x00000002;
    internal const uint NimSetFocus = 0x00000003;
    internal const uint NimSetVersion = 0x00000004;
    internal const uint NotifyIconVersion4 = 4;

    internal const uint NifMessage = 0x00000001;
    internal const uint NifIcon = 0x00000002;
    internal const uint NifTip = 0x00000004;
    internal const uint NifInfo = 0x00000010;
    internal const uint NifShowTip = 0x00000080;

    internal const uint NiifNone = 0x00000000;
    internal const uint NiifInfo = 0x00000001;
    internal const uint NiifWarning = 0x00000002;
    internal const uint NiifError = 0x00000003;

    internal const uint WmLButtonUp = 0x0202;
    internal const uint WmLButtonDblClk = 0x0203;
    internal const uint WmRButtonUp = 0x0205;
    internal const uint WmMButtonUp = 0x0208;
    internal const uint NinBalloonUserClick = 0x0405;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool Shell_NotifyIcon(uint dwMessage, ref NotificationAreaNativeData lpData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern uint RegisterWindowMessage(string lpString);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    internal static extern IntPtr CreateIconFromResourceEx(
        byte[] pbIconBits,
        uint cbIconBits,
        [MarshalAs(UnmanagedType.Bool)] bool fIcon,
        uint dwVersion,
        int cxDesired,
        int cyDesired,
        uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool DestroyIcon(IntPtr hIcon);
}
