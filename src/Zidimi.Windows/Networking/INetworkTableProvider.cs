namespace Zidimi.Windows.Networking;

public interface INetworkTableProvider
{
    IReadOnlyList<TcpConnectionInfo> GetTcpConnections();
    IReadOnlyList<UdpEndpointInfo> GetUdpEndpoints();
    TcpStatistics GetTcpStatistics();
    UdpStatistics GetUdpStatistics();
}
