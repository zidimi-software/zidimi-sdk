using Zidimi.Windows.Network;
using Zidimi.Windows.NotificationArea;

namespace Zidimi.Windows.Shell;

/// <summary>Lazy shared Windows service instances for UI integrations that do not use a DI container.</summary>
public static class WindowsServices
{
    private static readonly Lazy<IWindowsFileSystemService> FileSystemLazy = new(() => new WindowsFileSystemService());
    private static readonly Lazy<IShellIconProvider> ShellIconsLazy = new(() => new ShellIconProvider());
    private static readonly Lazy<IShellNetworkProvider> ShellNetworkLazy = new(() => new ShellNetworkProvider());
    private static readonly Lazy<INotificationAreaService> NotificationAreaLazy = new(() => new NotificationAreaService());
    private static readonly Lazy<IShellFolderPicker> ShellFolderPickerLazy = new(() => new ShellFolderPicker());
    private static readonly Lazy<IDriveInfoProvider> DriveInfoLazy = new(() => new WindowsDriveInfoProvider());

    public static IWindowsFileSystemService FileSystem => FileSystemLazy.Value;
    public static IShellIconProvider ShellIcons => ShellIconsLazy.Value;
    public static IShellNetworkProvider ShellNetwork => ShellNetworkLazy.Value;
    public static INotificationAreaService NotificationArea => NotificationAreaLazy.Value;
    public static IShellFolderPicker ShellFolderPicker => ShellFolderPickerLazy.Value;
    public static IDriveInfoProvider Drives => DriveInfoLazy.Value;
    /// <summary>Creates an independent watcher because each browser node owns its subscriptions.</summary>
    public static IFileSystemChangeWatcher CreateFileSystemWatcher() => new WindowsFileSystemWatcher();
}
