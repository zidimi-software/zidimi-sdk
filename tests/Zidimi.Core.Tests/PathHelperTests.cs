using Zidimi.Core.Helpers;

namespace Zidimi.Core.Tests;

public sealed class PathHelperTests
{
    [Fact]
    public void IsSubdirectoryOf_RejectsPrefixOnlySibling()
    {
        var root = Path.Combine(Path.GetTempPath(), "Zidimi", "Foo");
        var sibling = Path.Combine(Path.GetTempPath(), "Zidimi", "Foobar", "Child");

        Assert.False(PathHelper.IsSubdirectoryOf(root, sibling));
    }

    [Fact]
    public void IsSubdirectoryOf_AcceptsRealDescendant()
    {
        var root = Path.Combine(Path.GetTempPath(), "Zidimi", "Foo");
        var child = Path.Combine(root, "Bar", "Child");

        Assert.True(PathHelper.IsSubdirectoryOf(root, child));
    }
}
