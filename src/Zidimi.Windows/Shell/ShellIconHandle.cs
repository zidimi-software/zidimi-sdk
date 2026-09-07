using Microsoft.Win32.SafeHandles;
using Zidimi.Windows.Interop.Shell;

namespace Zidimi.Windows.Shell;

/// <summary>
/// Owns a native Windows shell icon handle and releases it safely.
/// </summary>
public sealed class ShellIconHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    private ShellIconHandle()
        : base(ownsHandle: true)
    {
    }

    internal ShellIconHandle(IntPtr handle)
        : this()
    {
        SetHandle(handle);
    }

    protected override bool ReleaseHandle()
        => ShellIconNative.DestroyIcon(handle);
}
