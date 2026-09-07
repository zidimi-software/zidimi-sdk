using Zidimi.Core.Formatting;

namespace Zidimi.Core.Tests;

public sealed class ByteSizeFormatterTests
{
    [Theory]
    [InlineData(0L, "0 B")]
    [InlineData(1024L, "1 KB")]
    [InlineData(1048576L, "1 MB")]
    public void Format_UsesBinaryUnits(long bytes, string expected)
        => Assert.Equal(expected, ByteSizeFormatter.Format(bytes));

    [Fact]
    public void TryParse_RoundTripsCommonValue()
    {
        Assert.True(ByteSizeFormatter.TryParse("1.5 GB", out var bytes));
        Assert.Equal(1610612736L, bytes);
    }

    [Fact]
    public void TryParse_DistinguishesLegacyKbFromSiKilobyte()
    {
        Assert.True(ByteSizeFormatter.TryParse("1 KB", out var binary));
        Assert.True(ByteSizeFormatter.TryParse("1 kB", out var decimalValue));

        Assert.Equal(1024L, binary);
        Assert.Equal(1000L, decimalValue);
    }

    [Fact]
    public void Format_LongMinValue_DoesNotOverflow()
    {
        string formatted = ByteSizeFormatter.Format(long.MinValue);
        Assert.StartsWith("-", formatted);
        Assert.EndsWith(" EB", formatted);
    }
}
