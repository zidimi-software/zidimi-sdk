using System.Net;

namespace Zidimi.Windows.Networking;

public sealed record UdpEndpointInfo(
    IPAddress LocalAddress,
    ushort LocalPort,
    int ProcessId);
