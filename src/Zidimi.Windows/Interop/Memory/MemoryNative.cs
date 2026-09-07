using System.Runtime.InteropServices;

namespace Zidimi.Windows.Interop.Memory;

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
internal struct NativeMemoryStatus
{
    internal uint Length;
    internal uint MemoryLoad;
    internal ulong TotalPhysical;
    internal ulong AvailablePhysical;
    internal ulong TotalPageFile;
    internal ulong AvailablePageFile;
    internal ulong TotalVirtual;
    internal ulong AvailableVirtual;
    internal ulong AvailableExtendedVirtual;

    internal static NativeMemoryStatus Create()
        => new()
        {
            Length = (uint)Marshal.SizeOf<NativeMemoryStatus>()
        };
}

internal static class MemoryNative
{
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GlobalMemoryStatusEx(ref NativeMemoryStatus buffer);

    [DllImport("psapi.dll", SetLastError = true)]
    internal static extern int EmptyWorkingSet(IntPtr processHandle);
}
