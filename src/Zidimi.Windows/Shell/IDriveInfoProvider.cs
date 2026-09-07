namespace Zidimi.Windows.Shell;

public interface IDriveInfoProvider
{
    IReadOnlyList<DriveSpaceInfo> GetDrives();
}
