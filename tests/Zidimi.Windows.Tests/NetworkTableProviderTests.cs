using Zidimi.Windows.Networking;

namespace Zidimi.Windows.Tests;

public sealed class NetworkTableProviderTests
{
    [Fact]
    public void NetworkTables_CanBeEnumeratedWithoutBufferRaceFailure()
    {
        var provider = new NetworkTableProvider();

        IReadOnlyList<TcpConnectionInfo> tcp = provider.GetTcpConnections();
        IReadOnlyList<UdpEndpointInfo> udp = provider.GetUdpEndpoints();

        Assert.NotNull(tcp);
        Assert.NotNull(udp);
    }
}
