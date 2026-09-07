using System.Net;

namespace Zidimi.Windows.Networking;

public sealed record TcpConnectionInfo(
    IPAddress LocalAddress,
    ushort LocalPort,
    IPAddress RemoteAddress,
    ushort RemotePort,
    int ProcessId,
    TcpConnectionState State);
