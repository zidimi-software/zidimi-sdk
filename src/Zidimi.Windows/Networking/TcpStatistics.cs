namespace Zidimi.Windows.Networking;

public sealed record TcpStatistics(
    uint ActiveOpens,
    uint PassiveOpens,
    uint AttemptFailures,
    uint EstablishedResets,
    uint CurrentEstablished,
    uint IncomingSegments,
    uint OutgoingSegments,
    uint RetransmittedSegments,
    uint IncomingErrors,
    uint OutgoingResets,
    uint ConnectionCount);
