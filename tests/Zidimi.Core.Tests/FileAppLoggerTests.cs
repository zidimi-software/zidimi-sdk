using Zidimi.Core.Logging;

namespace Zidimi.Core.Tests;

public sealed class FileAppLoggerTests
{
    [Fact]
    public void Dispose_DrainsQueuedEntriesBeforeReturning()
    {
        string directory = Path.Combine(Path.GetTempPath(), "Zidimi.Core.Tests", Guid.NewGuid().ToString("N"));

        try
        {
            using (var logger = new FileAppLogger(directory, "test"))
            {
                for (int i = 0; i < 50; i++)
                    logger.Info($"entry-{i}");
            }

            string file = Assert.Single(Directory.GetFiles(directory, "test_*.log"));
            string text = File.ReadAllText(file);
            Assert.Contains("entry-0", text);
            Assert.Contains("entry-49", text);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }
}
