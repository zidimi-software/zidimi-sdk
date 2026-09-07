using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Networking;

namespace Zidimi.Windows.Networking;

/// <summary>Managed IPv4 TCP/UDP owner-PID tables and transport statistics backed by IP Helper API.</summary>
public sealed class NetworkTableProvider : INetworkTableProvider
{
    private const uint AddressFamilyInterNetwork = 2;
    private const uint ErrorInsufficientBuffer = 122;
    private const int MaxBufferRetries = 4;

    public IReadOnlyList<TcpConnectionInfo> GetTcpConnections()
    {
        for (int attempt = 0; attempt < MaxBufferRetries; attempt++)
        {
            int bufferLength = QueryTcpBufferLength();
            IntPtr buffer = Marshal.AllocHGlobal(bufferLength);

            try
            {
                int actualLength = bufferLength;
                uint result = IpHelperNative.GetExtendedTcpTable(
                    buffer,
                    ref actualLength,
                    order: true,
                    AddressFamilyInterNetwork,
                    NativeTcpTableClass.OwnerPidAll,
                    reserved: 0);

                if (result == ErrorInsufficientBuffer)
                    continue;

                ThrowIfNativeError(result, "GetExtendedTcpTable");
                return ParseTcpConnections(buffer, actualLength);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        throw new Win32Exception((int)ErrorInsufficientBuffer,
            "GetExtendedTcpTable could not obtain a stable buffer after multiple retries.");
    }

    public IReadOnlyList<UdpEndpointInfo> GetUdpEndpoints()
    {
        for (int attempt = 0; attempt < MaxBufferRetries; attempt++)
        {
            int bufferLength = QueryUdpBufferLength();
            IntPtr buffer = Marshal.AllocHGlobal(bufferLength);

            try
            {
                int actualLength = bufferLength;
                uint result = IpHelperNative.GetExtendedUdpTable(
                    buffer,
                    ref actualLength,
                    order: true,
                    AddressFamilyInterNetwork,
                    NativeUdpTableClass.OwnerPid,
                    reserved: 0);

                if (result == ErrorInsufficientBuffer)
                    continue;

                ThrowIfNativeError(result, "GetExtendedUdpTable");
                return ParseUdpEndpoints(buffer, actualLength);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        throw new Win32Exception((int)ErrorInsufficientBuffer,
            "GetExtendedUdpTable could not obtain a stable buffer after multiple retries.");
    }

    public TcpStatistics GetTcpStatistics()
    {
        var nativeStatistics = default(NativeTcpStatistics);
        var result = IpHelperNative.GetTcpStatistics(ref nativeStatistics);
        ThrowIfNativeError(result, "GetTcpStatistics");

        return new TcpStatistics(
            nativeStatistics.ActiveOpens,
            nativeStatistics.PassiveOpens,
            nativeStatistics.AttemptFailures,
            nativeStatistics.EstablishedResets,
            nativeStatistics.CurrentEstablished,
            nativeStatistics.IncomingSegments,
            nativeStatistics.OutgoingSegments,
            nativeStatistics.RetransmittedSegments,
            nativeStatistics.IncomingErrors,
            nativeStatistics.OutgoingResets,
            nativeStatistics.ConnectionCount);
    }

    public UdpStatistics GetUdpStatistics()
    {
        var nativeStatistics = default(NativeUdpStatistics);
        var result = IpHelperNative.GetUdpStatistics(ref nativeStatistics);
        ThrowIfNativeError(result, "GetUdpStatistics");

        return new UdpStatistics(
            nativeStatistics.IncomingDatagrams,
            nativeStatistics.NoPortErrors,
            nativeStatistics.IncomingErrors,
            nativeStatistics.OutgoingDatagrams,
            nativeStatistics.AddressCount);
    }

    private static int QueryTcpBufferLength()
    {
        int length = 0;
        uint result = IpHelperNative.GetExtendedTcpTable(
            IntPtr.Zero,
            ref length,
            order: true,
            AddressFamilyInterNetwork,
            NativeTcpTableClass.OwnerPidAll,
            reserved: 0);

        if (result != ErrorInsufficientBuffer && result != 0)
            ThrowIfNativeError(result, "GetExtendedTcpTable");

        return ValidateBufferLength(length, "TCP");
    }

    private static int QueryUdpBufferLength()
    {
        int length = 0;
        uint result = IpHelperNative.GetExtendedUdpTable(
            IntPtr.Zero,
            ref length,
            order: true,
            AddressFamilyInterNetwork,
            NativeUdpTableClass.OwnerPid,
            reserved: 0);

        if (result != ErrorInsufficientBuffer && result != 0)
            ThrowIfNativeError(result, "GetExtendedUdpTable");

        return ValidateBufferLength(length, "UDP");
    }

    private static IReadOnlyList<TcpConnectionInfo> ParseTcpConnections(IntPtr buffer, int bufferLength)
    {
        int rowCount = Marshal.ReadInt32(buffer);
        int rowSize = Marshal.SizeOf<NativeTcpConnectionRow>();
        ValidateTableBounds(rowCount, rowSize, bufferLength, "TCP");

        var connections = new List<TcpConnectionInfo>(rowCount);
        IntPtr current = IntPtr.Add(buffer, sizeof(int));
        for (int index = 0; index < rowCount; index++)
        {
            var row = Marshal.PtrToStructure<NativeTcpConnectionRow>(current);
            connections.Add(new TcpConnectionInfo(
                row.LocalAddress,
                row.LocalPort,
                row.RemoteAddress,
                row.RemotePort,
                unchecked((int)row.OwningProcessId),
                (TcpConnectionState)row.State));
            current = IntPtr.Add(current, rowSize);
        }

        return connections;
    }

    private static IReadOnlyList<UdpEndpointInfo> ParseUdpEndpoints(IntPtr buffer, int bufferLength)
    {
        int rowCount = Marshal.ReadInt32(buffer);
        int rowSize = Marshal.SizeOf<NativeUdpEndpointRow>();
        ValidateTableBounds(rowCount, rowSize, bufferLength, "UDP");

        var endpoints = new List<UdpEndpointInfo>(rowCount);
        IntPtr current = IntPtr.Add(buffer, sizeof(int));
        for (int index = 0; index < rowCount; index++)
        {
            var row = Marshal.PtrToStructure<NativeUdpEndpointRow>(current);
            endpoints.Add(new UdpEndpointInfo(
                row.LocalAddress,
                row.LocalPort,
                unchecked((int)row.OwningProcessId)));
            current = IntPtr.Add(current, rowSize);
        }

        return endpoints;
    }

    private static int ValidateBufferLength(int length, string tableName)
    {
        if (length < sizeof(int))
            throw new InvalidDataException($"Windows returned an invalid {tableName} table buffer size: {length}.");
        return length;
    }

    private static void ValidateTableBounds(int rowCount, int rowSize, int bufferLength, string tableName)
    {
        if (rowCount < 0)
            throw new InvalidDataException($"Windows returned a negative {tableName} table row count.");

        long requiredBytes = sizeof(int) + (long)rowCount * rowSize;
        if (requiredBytes > bufferLength)
            throw new InvalidDataException($"Windows returned a truncated {tableName} table buffer.");
    }

    private static void ThrowIfNativeError(uint result, string operation)
    {
        if (result == 0) return;
        throw new Win32Exception(unchecked((int)result), $"{operation} failed with Windows error {result}.");
    }
}
