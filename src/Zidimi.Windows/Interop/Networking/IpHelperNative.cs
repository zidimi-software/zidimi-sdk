using System.Net;
using System.Runtime.InteropServices;

namespace Zidimi.Windows.Interop.Networking;

internal enum NativeTcpTableClass
{
    BasicListener,
    BasicConnections,
    BasicAll,
    OwnerPidListener,
    OwnerPidConnections,
    OwnerPidAll,
    OwnerModuleListener,
    OwnerModuleConnections,
    OwnerModuleAll
}

internal enum NativeUdpTableClass
{
    Basic,
    OwnerPid,
    OwnerModule
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeTcpConnectionRow
{
    internal uint State;
    internal uint LocalAddressValue;
    internal uint LocalPortValue;
    internal uint RemoteAddressValue;
    internal uint RemotePortValue;
    internal uint OwningProcessId;

    internal IPAddress LocalAddress => new(LocalAddressValue);
    internal ushort LocalPort => (ushort)IPAddress.NetworkToHostOrder((short)LocalPortValue);
    internal IPAddress RemoteAddress => new(RemoteAddressValue);
    internal ushort RemotePort => (ushort)IPAddress.NetworkToHostOrder((short)RemotePortValue);
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeUdpEndpointRow
{
    internal uint LocalAddressValue;
    internal uint LocalPortValue;
    internal uint OwningProcessId;

    internal IPAddress LocalAddress => new(LocalAddressValue);
    internal ushort LocalPort => (ushort)IPAddress.NetworkToHostOrder((short)LocalPortValue);
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeTcpStatistics
{
    internal uint RetransmissionAlgorithm;
    internal uint RetransmissionTimeoutMinimum;
    internal uint RetransmissionTimeoutMaximum;
    internal uint MaximumConnections;
    internal uint ActiveOpens;
    internal uint PassiveOpens;
    internal uint AttemptFailures;
    internal uint EstablishedResets;
    internal uint CurrentEstablished;
    internal uint IncomingSegments;
    internal uint OutgoingSegments;
    internal uint RetransmittedSegments;
    internal uint IncomingErrors;
    internal uint OutgoingResets;
    internal uint ConnectionCount;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeUdpStatistics
{
    internal uint IncomingDatagrams;
    internal uint NoPortErrors;
    internal uint IncomingErrors;
    internal uint OutgoingDatagrams;
    internal uint AddressCount;
}

internal static class IpHelperNative
{
    [DllImport("iphlpapi.dll", SetLastError = true)]
    internal static extern uint GetExtendedTcpTable(
        IntPtr table,
        ref int bufferLength,
        [MarshalAs(UnmanagedType.Bool)] bool order,
        uint addressFamily,
        NativeTcpTableClass tableClass,
        uint reserved);

    [DllImport("iphlpapi.dll", SetLastError = true)]
    internal static extern uint GetExtendedUdpTable(
        IntPtr table,
        ref int bufferLength,
        [MarshalAs(UnmanagedType.Bool)] bool order,
        uint addressFamily,
        NativeUdpTableClass tableClass,
        uint reserved);

    [DllImport("iphlpapi.dll", SetLastError = true)]
    internal static extern uint GetTcpStatistics(ref NativeTcpStatistics statistics);

    [DllImport("iphlpapi.dll", SetLastError = true)]
    internal static extern uint GetUdpStatistics(ref NativeUdpStatistics statistics);
}
