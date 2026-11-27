
namespace Zidimi.Windows.Shell;

/// <summary>
/// Windows-backed drive information provider. The Windows-specific DriveInfo probing lives
/// in Zidimi.Windows so the Core assembly remains platform-neutral.
/// </summary>
public sealed class WindowsDriveInfoProvider : IDriveInfoProvider
{
    public IReadOnlyList<DriveSpaceInfo> GetDrives()
    {
        var drives = new List<DriveSpaceInfo>();

        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady)
                    continue;

                var totalBytes = drive.TotalSize;
                var freeBytes = drive.TotalFreeSpace;
                var usedBytes = Math.Max(0, totalBytes - freeBytes);
                var usedPercentage = totalBytes <= 0
                    ? 0d
                    : Math.Min(100d, Math.Max(0d, (double)usedBytes / totalBytes * 100d));

                drives.Add(new DriveSpaceInfo(
                    DriveName: drive.Name,
                    VolumeLabel: drive.VolumeLabel,
                    DriveFormat: drive.DriveFormat,
                    DriveType: drive.DriveType,
                    TotalSizeBytes: totalBytes,
                    FreeSizeBytes: freeBytes,
                    UsedSizeBytes: usedBytes,
                    UsedPercentage: Math.Round(usedPercentage, 1)));
            }
            catch (Exception exception) when (
                exception is IOException
                or UnauthorizedAccessException
                or DriveNotFoundException)
            {
                // Removable/network drives can disappear between IsReady and property access.
            }
        }

        return drives;
    }
}
