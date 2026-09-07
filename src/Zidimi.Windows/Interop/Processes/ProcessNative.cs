using System.Runtime.InteropServices;

namespace Zidimi.Windows.Interop.Processes;

[Flags]
internal enum NativeProcessAccessRights : uint
{
    QueryInformation = 0x0400,
    SetQuota = 0x0100,
    VmRead = 0x0010,
    AllAccess = 0x001F0FFF
}

internal static class ProcessNative
{
    [DllImport("kernel32.dll")]
    internal static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern IntPtr OpenProcess(
        NativeProcessAccessRights desiredAccess,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandle,
        int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern IntPtr GetModuleHandle(string? moduleName);
}
