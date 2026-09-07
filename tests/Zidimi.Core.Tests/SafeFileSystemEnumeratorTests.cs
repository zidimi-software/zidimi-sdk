using Zidimi.Core.FileSystem;

namespace Zidimi.Core.Tests;

public sealed class SafeFileSystemEnumeratorTests
{
    [Fact]
    public void EnumerateFiles_ReturnsNestedFiles()
    {
        var root = CreateTemporaryDirectory();

        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Nested"));
            File.WriteAllText(Path.Combine(root, "root.txt"), "root");
            File.WriteAllText(Path.Combine(root, "Nested", "child.txt"), "child");

            var files = new SafeFileSystemEnumerator()
                .EnumerateFiles(root, cancellationToken: TestContext.Current.CancellationToken)
                .Select(file => file.Name)
                .OrderBy(name => name)
                .ToArray();

            Assert.Equal(["child.txt", "root.txt"], files);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void EnumerateFiles_HonorsCancellation()
    {
        var root = CreateTemporaryDirectory();

        try
        {
            File.WriteAllText(Path.Combine(root, "file.txt"), "content");
            using var cancellation = new CancellationTokenSource();
            cancellation.Cancel();

            var enumeration = new SafeFileSystemEnumerator()
                .EnumerateFiles(root, cancellationToken: cancellation.Token);

            Assert.Throws<OperationCanceledException>(() => enumeration.ToArray());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "Zidimi.Core.Tests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(path);
        return path;
    }
}
