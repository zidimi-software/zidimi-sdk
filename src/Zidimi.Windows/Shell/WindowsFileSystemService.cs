using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Shell;

namespace Zidimi.Windows.Shell;

/// <summary>Default Windows filesystem implementation backed by the .NET Windows APIs and Win32 enumeration.</summary>
public sealed class WindowsFileSystemService : IWindowsFileSystemService
{
    public string? GetKnownFolderPath(WindowsKnownFolder folder)
    {
        try
        {
            if (folder == WindowsKnownFolder.Downloads)
            {
                // Downloads can be relocated by the user, so do not assume %USERPROFILE%\Downloads.
                var downloadsId = new Guid("374DE290-123F-4565-9164-39C4925E467B");
                var hr = ShellNative.SHGetKnownFolderPath(ref downloadsId, 0, IntPtr.Zero, out var nativePath);
                if (hr == 0 && nativePath != IntPtr.Zero)
                {
                    try
                    {
                        return Marshal.PtrToStringUni(nativePath);
                    }
                    finally
                    {
                        ShellNative.CoTaskMemFree(nativePath);
                    }
                }

                var fallbackProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return string.IsNullOrWhiteSpace(fallbackProfile)
                    ? null
                    : Path.Combine(fallbackProfile, "Downloads");
            }

            var specialFolder = folder switch
            {
                WindowsKnownFolder.Desktop => Environment.SpecialFolder.Desktop,
                WindowsKnownFolder.CommonDesktop => Environment.SpecialFolder.CommonDesktopDirectory,
                WindowsKnownFolder.Documents => Environment.SpecialFolder.MyDocuments,
                WindowsKnownFolder.Pictures => Environment.SpecialFolder.MyPictures,
                WindowsKnownFolder.Music => Environment.SpecialFolder.MyMusic,
                WindowsKnownFolder.Videos => Environment.SpecialFolder.MyVideos,
                WindowsKnownFolder.UserProfile => Environment.SpecialFolder.UserProfile,
                WindowsKnownFolder.ApplicationData => Environment.SpecialFolder.ApplicationData,
                _ => Environment.SpecialFolder.UserProfile
            };

            var path = Environment.GetFolderPath(specialFolder);
            return string.IsNullOrWhiteSpace(path) ? null : path;
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }

    public IReadOnlyList<WindowsDriveInfo> GetReadyDrives()
    {
        var result = new List<WindowsDriveInfo>();
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady || string.IsNullOrWhiteSpace(drive.RootDirectory.FullName))
                    continue;

                result.Add(new WindowsDriveInfo(
                    drive.Name,
                    drive.VolumeLabel ?? string.Empty,
                    drive.RootDirectory.FullName));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DriveNotFoundException)
            {
                // Removable/network drives may disappear while being queried.
            }
        }

        return result;
    }

    public WindowsPathKind GetPathKind(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return WindowsPathKind.Missing;

        try
        {
            var attributes = File.GetAttributes(path);
            return attributes.HasFlag(FileAttributes.Directory)
                ? WindowsPathKind.Directory
                : WindowsPathKind.File;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DriveNotFoundException)
        {
            return WindowsPathKind.Missing;
        }
    }

    public bool TryGetAttributes(string path, out FileAttributes attributes)
    {
        try
        {
            attributes = File.GetAttributes(path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DriveNotFoundException)
        {
            attributes = default;
            return false;
        }
    }

    public void CreateDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(path));
        Directory.CreateDirectory(path);
    }

    public IEnumerable<Win32FileSystemEntry> EnumerateEntries(string directoryPath, bool includeFiles = true)
        => Win32FileSystemEnumerator.EnumerateEntries(directoryPath, includeFiles);

}
