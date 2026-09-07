using System.Runtime.InteropServices;

namespace Zidimi.Windows.Interop.Network;

internal enum ResourceScope : uint
{
    Connected = 1,
    GlobalNetwork = 2,
    Remembered = 3,
    Recent = 4,
    Context = 5
}

internal enum ResourceType : uint
{
    Any = 0,
    Disk = 1,
    Print = 2,
    Reserved = 8
}

internal enum ResourceDisplayType : uint
{
    Generic = 0,
    Domain = 1,
    Server = 2,
    Share = 3,
    File = 4,
    Group = 5,
    Network = 6,
    Root = 7,
    ShareAdmin = 8,
    Directory = 9,
    Tree = 10,
    NdsContainer = 11
}

[Flags]
internal enum ResourceUsage : uint
{
    All = 0,
    Connectable = 0x00000001,
    Container = 0x00000002,
    NoLocalDevice = 0x00000004,
    Sibling = 0x00000008,
    Attached = 0x00000010
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct NETRESOURCE
{
    internal ResourceScope dwScope;
    internal ResourceType dwType;
    internal ResourceDisplayType dwDisplayType;
    internal ResourceUsage dwUsage;
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string? lpLocalName;
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string? lpRemoteName;
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string? lpComment;
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string? lpProvider;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct SHARE_INFO_1
{
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string shi1_netname;
    internal uint shi1_type;
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string? shi1_remark;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct SERVER_INFO_100
{
    internal int sv100_platform_id;
    [MarshalAs(UnmanagedType.LPWStr)]
    internal string sv100_name;
}

internal static class NetworkResourceNative
{
    internal const uint STYPE_DISKTREE = 0;
    internal const uint SV_TYPE_WORKSTATION = 0x00000001;
    internal const uint SV_TYPE_SERVER = 0x00000002;
    internal const uint SV_TYPE_ALL = 0xFFFFFFFF;
    internal const int NERR_Success = 0;
    internal const int ERROR_MORE_DATA = 234;
    internal const int NO_ERROR = 0;

    [DllImport("Netapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern int NetShareEnum(
        string? servername,
        int level,
        out IntPtr bufPtr,
        int prefmaxlen,
        out int entriesread,
        out int totalentries,
        ref int resume_handle);

    [DllImport("Netapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern int NetServerEnum(
        string? servername,
        int level,
        out IntPtr bufptr,
        int prefmaxlen,
        out int entriesread,
        out int totalentries,
        uint servertype,
        string? domain,
        ref int resume_handle);

    [DllImport("Netapi32.dll", SetLastError = true)]
    internal static extern int NetApiBufferFree(IntPtr buffer);

    [DllImport("mpr.dll", CharSet = CharSet.Unicode)]
    internal static extern int WNetOpenEnum(
        ResourceScope dwScope,
        ResourceType dwType,
        ResourceUsage dwUsage,
        IntPtr lpNetResource,
        out IntPtr lphEnum);

    [DllImport("mpr.dll", CharSet = CharSet.Unicode)]
    internal static extern int WNetEnumResource(
        IntPtr hEnum,
        ref int lpcCount,
        IntPtr lpBuffer,
        ref int lpBufferSize);

    [DllImport("mpr.dll")]
    internal static extern int WNetCloseEnum(IntPtr hEnum);
}
