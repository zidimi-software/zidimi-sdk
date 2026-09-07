using Zidimi.Core.Settings;

namespace Zidimi.Core.Tests;

public sealed class JsonSettingsStoreTests
{
    [Fact]
    public async Task ConcurrentSaves_ProduceReadableJsonWithoutTempCollisions()
    {
        string directory = CreateTemporaryDirectory();
        string path = Path.Combine(directory, "settings.json");

        try
        {
            var store = new JsonSettingsStore(path);
            store.Set("Name", "Zidimi");
            store.Set("Version", 10);

            await Task.WhenAll(Enumerable.Range(0, 16).Select(_ => store.SaveAsync(TestContext.Current.CancellationToken)));

            var loaded = new JsonSettingsStore(path);
            await loaded.LoadAsync(TestContext.Current.CancellationToken);

            Assert.Equal("Zidimi", loaded.Get("Name", string.Empty));
            Assert.Equal(10, loaded.Get("Version", 0));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp.*"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "Zidimi.Core.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
