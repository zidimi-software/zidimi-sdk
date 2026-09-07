using System.IO;

namespace Zidimi.Windows.Shell;

/// <summary>
/// Windows-specific filesystem and known-folder operations used by Windows UI components.
/// Keeps platform APIs and filesystem probing out of presentation projects.
/// </summary>
public interface IWindowsFileSystemService
{
    string? GetKnownFolderPath(WindowsKnownFolder folder);
    IReadOnlyList<WindowsDriveInfo> GetReadyDrives();
    WindowsPathKind GetPathKind(string path);
    bool TryGetAttributes(string path, out FileAttributes attributes);
    void CreateDirectory(string path);
    IEnumerable<Win32FileSystemEntry> EnumerateEntries(string directoryPath, bool includeFiles = true);
}

public enum WindowsKnownFolder
{
    Desktop,
    CommonDesktop,
    Downloads,
    Documents,
    Pictures,
    Music,
    Videos,
    UserProfile,
    ApplicationData
}

public enum WindowsPathKind
{
    Missing,
    File,
    Directory
}

public sealed record WindowsDriveInfo(string Name, string VolumeLabel, string RootPath);
