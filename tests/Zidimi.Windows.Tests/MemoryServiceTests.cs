using Zidimi.Windows.Memory;

namespace Zidimi.Windows.Tests;

public sealed class MemoryServiceTests
{
    [Fact]
    public void GetStatus_ReturnsConsistentPhysicalMemorySnapshot()
    {
        var status = new MemoryService().GetStatus();

        Assert.True(status.TotalPhysicalBytes > 0);
        Assert.True(status.AvailablePhysicalBytes <= status.TotalPhysicalBytes);
        Assert.True(status.UsedPhysicalBytes <= status.TotalPhysicalBytes);
        Assert.InRange(status.UsagePercentage, 0, 100);
    }
}
