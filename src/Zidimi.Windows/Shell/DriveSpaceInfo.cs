namespace Zidimi.Windows.Shell;

public sealed record DriveSpaceInfo(
    string DriveName,
    string VolumeLabel,
    string DriveFormat,
    DriveType DriveType,
    long TotalSizeBytes,
    long FreeSizeBytes,
    long UsedSizeBytes,
    double UsedPercentage);
