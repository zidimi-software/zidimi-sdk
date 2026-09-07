using System.Runtime.InteropServices;

namespace Zidimi.Windows.Interop.Security;

[Flags]
internal enum NativeTokenAccessRights : uint
{
    Query = 0x0008,
    AdjustPrivileges = 0x0020
}

[Flags]
internal enum NativePrivilegeAttributes : uint
{
    Enabled = 0x00000002
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeLuid
{
    internal uint LowPart;
    internal int HighPart;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeLuidAndAttributes
{
    internal NativeLuid Luid;
    internal NativePrivilegeAttributes Attributes;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeTokenPrivileges
{
    internal uint PrivilegeCount;
    internal NativeLuidAndAttributes Privileges;
}

internal static class SecurityNative
{
    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool OpenProcessToken(
        IntPtr processHandle,
        NativeTokenAccessRights desiredAccess,
        out IntPtr tokenHandle);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool LookupPrivilegeValue(
        string? systemName,
        string name,
        out NativeLuid luid);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool AdjustTokenPrivileges(
        IntPtr tokenHandle,
        [MarshalAs(UnmanagedType.Bool)] bool disableAllPrivileges,
        ref NativeTokenPrivileges newState,
        uint bufferLength,
        IntPtr previousState,
        IntPtr returnLength);
}
