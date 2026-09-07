using Zidimi.Core.Helpers;

namespace Zidimi.Core.Tests;

public sealed class ProcessRunnerTests
{
    [Fact]
    public async Task RunAsync_CapturesOutputAndUsesWorkingDirectory()
    {
        if (!OperatingSystem.IsWindows())
            return;

        string directory = Path.Combine(Path.GetTempPath(), "Zidimi.ProcessRunner.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            var result = await ProcessRunner.RunAsync(
                "cmd.exe",
                "/c echo Zidimi && cd",
                workingDirectory: directory,
                cancellationToken: TestContext.Current.CancellationToken);

            Assert.Equal(0, result.ExitCode);
            Assert.Contains("Zidimi", result.StandardOutput, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(directory.TrimEnd('\\'), result.StandardOutput, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
