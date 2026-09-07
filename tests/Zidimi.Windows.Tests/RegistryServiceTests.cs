using System.Text.Json;
using Microsoft.Win32;
using Win32Registry = Microsoft.Win32.Registry;
using Zidimi.Windows.Registry;

namespace Zidimi.Windows.Tests;

public sealed class RegistryServiceTests
{
    [Fact]
    public async Task BackupKeyToJsonAsync_PreservesRecursiveAndTypedValues()
    {
        string testKey = $@"Software\Zidimi.Tests\{Guid.NewGuid():N}";
        string output = Path.Combine(Path.GetTempPath(), $"zidimi-registry-{Guid.NewGuid():N}.json");

        try
        {
            using (RegistryKey root = Win32Registry.CurrentUser.CreateSubKey(testKey, writable: true))
            {
                root.SetValue("Binary", new byte[] { 1, 2, 3, 4 }, RegistryValueKind.Binary);
                root.SetValue("Multi", new[] { "one", "two" }, RegistryValueKind.MultiString);
                root.SetValue("Dword", 42, RegistryValueKind.DWord);
                using RegistryKey child = root.CreateSubKey("Child", writable: true);
                child.SetValue("Name", "Nested", RegistryValueKind.String);
            }

            var service = new RegistryService();
            RegistryOperationResult result = await service.BackupKeyToJsonAsync(
                RegistryHive.CurrentUser,
                testKey,
                output,
                cancellationToken: TestContext.Current.CancellationToken);

            Assert.True(result.Succeeded, result.ErrorMessage);
            using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(output, TestContext.Current.CancellationToken));
            JsonElement rootElement = document.RootElement;

            JsonElement values = rootElement.GetProperty("Values");
            Assert.Contains(values.EnumerateArray(), value =>
                value.GetProperty("Name").GetString() == "Binary" &&
                value.GetProperty("BinaryValue").GetBytesFromBase64().Length == 4);

            JsonElement children = rootElement.GetProperty("SubKeys");
            Assert.Contains(children.EnumerateArray(), child =>
                child.GetProperty("SubKeyPath").GetString()?.EndsWith("Child", StringComparison.Ordinal) == true);
        }
        finally
        {
            try { Win32Registry.CurrentUser.DeleteSubKeyTree(testKey, throwOnMissingSubKey: false); }
            catch (Exception exception) when (exception is UnauthorizedAccessException or System.Security.SecurityException or IOException)
            {
                // Best-effort test cleanup only.
            }

            if (File.Exists(output)) File.Delete(output);
        }
    }
}
