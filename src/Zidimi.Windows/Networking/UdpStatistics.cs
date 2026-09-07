namespace Zidimi.Windows.Networking;

public sealed record UdpStatistics(
    uint IncomingDatagrams,
    uint NoPortErrors,
    uint IncomingErrors,
    uint OutgoingDatagrams,
    uint AddressCount);
