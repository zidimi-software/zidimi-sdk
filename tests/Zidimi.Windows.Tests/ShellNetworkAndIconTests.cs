using System.IO;
using Zidimi.Windows.Network;
using Zidimi.Windows.Shell;

namespace Zidimi.Windows.Tests;

public sealed class ShellNetworkAndIconTests
{
    [Fact]
    public void GetSpecialFolderIcon_ReturnsValidHandleForDesktopAndThisPcAndNetwork()
    {
        var provider = new ShellIconProvider();

        using var desktopIcon = provider.GetSpecialFolderIcon(SpecialShellFolder.Desktop);
        Assert.NotNull(desktopIcon);
        Assert.False(desktopIcon.IsInvalid);

        using var thisPcIcon = provider.GetSpecialFolderIcon(SpecialShellFolder.ThisPC);
        Assert.NotNull(thisPcIcon);
        Assert.False(thisPcIcon.IsInvalid);

        using var networkIcon = provider.GetSpecialFolderIcon(SpecialShellFolder.Network);
        Assert.NotNull(networkIcon);
        Assert.False(networkIcon.IsInvalid);

        using var userProfileIcon = provider.GetSpecialFolderIcon(SpecialShellFolder.UserProfile);
        Assert.NotNull(userProfileIcon);
        Assert.False(userProfileIcon.IsInvalid);

        using var librariesIcon = provider.GetSpecialFolderIcon(SpecialShellFolder.Libraries);
        Assert.NotNull(librariesIcon);
        Assert.False(librariesIcon.IsInvalid);
    }

    [Fact]
    public void GetIcon_ForSystemDriveRoot_ReturnsValidHandle()
    {
        var provider = new ShellIconProvider();
        string systemDrive = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";

        using var driveIcon = provider.GetIcon(systemDrive, large: false);
        Assert.NotNull(driveIcon);
        Assert.False(driveIcon.IsInvalid);
    }

    [Fact]
    public async Task ShellNetworkProvider_GetNetworkComputersAsync_IncludesLocalMachine()
    {
        var provider = new ShellNetworkProvider();
        var computers = await provider.GetNetworkComputersAsync();

        Assert.NotEmpty(computers);
        Assert.Contains(computers, c => string.Equals(c.Name, Environment.MachineName, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Win32FileSystemEnumerator_AccuratelyScansDirectory()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "Zidimi.Win32Enum.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        string subDir = Path.Combine(tempDir, "SubDir");
        Directory.CreateDirectory(subDir);
        string file1 = Path.Combine(tempDir, "alpha.txt");
        await File.WriteAllTextAsync(file1, "alpha", TestContext.Current.CancellationToken);

        try
        {
            var entries = Win32FileSystemEnumerator.EnumerateEntries(tempDir, includeFiles: true).ToList();

            Assert.Equal(2, entries.Count);
            Assert.Contains(entries, e => e.Name == "SubDir" && e.IsDirectory);
            Assert.Contains(entries, e => e.Name == "alpha.txt" && !e.IsDirectory && e.FileSize > 0);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
