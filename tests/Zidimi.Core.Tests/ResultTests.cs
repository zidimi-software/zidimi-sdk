using Zidimi.Core.Common;

namespace Zidimi.Core.Tests;

public sealed class ResultTests
{
    [Fact]
    public void Failure_RequiresMessage()
    {
        Assert.Throws<InvalidOperationException>(() => Result.Failure(string.Empty));
    }

    [Fact]
    public void GenericFailure_DoesNotExposeValue()
    {
        var result = Result.Failure<int>("No value");

        Assert.True(result.IsFailure);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }
}
