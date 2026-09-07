namespace Zidimi.Windows.Memory;

public sealed record MemoryStatus(
    ulong TotalPhysicalBytes,
    ulong AvailablePhysicalBytes,
    ulong UsedPhysicalBytes,
    double UsagePercentage);
