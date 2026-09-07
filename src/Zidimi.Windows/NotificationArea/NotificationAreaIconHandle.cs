using Microsoft.Win32.SafeHandles;
using Zidimi.Windows.Interop.NotificationArea;

namespace Zidimi.Windows.NotificationArea;

/// <summary>Owns a native HICON created for use by a notification-area icon.</summary>
public sealed class NotificationAreaIconHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    internal NotificationAreaIconHandle(IntPtr handle)
        : base(ownsHandle: true)
    {
        SetHandle(handle);
    }

    protected override bool ReleaseHandle()
        => NotificationAreaNative.DestroyIcon(handle);
}
