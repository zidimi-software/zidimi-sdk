using System.IO;
using System.Windows.Media;
using System.Windows.Threading;
using Zidimi.UI.Wpf.Shell.Icons;
using Zidimi.UI.Wpf.Shell.Localization;
using Zidimi.Windows.Network;
using Zidimi.Windows.Shell;

namespace Zidimi.UI.Wpf.Shell.Browsers;

public partial class FileSystemTreeItem
{
    /// <summary>Loads the icon synchronously. Prefer the property-bound lazy path for large trees.</summary>
    public void LoadIcon()
    {
        if (_isDisposed) return;
        Interlocked.Exchange(ref _iconLoadStarted, 1);
        ShellIcon = ExtractCurrentIcon(IsExpanded);
    }

    /// <summary>Loads the icon without blocking the WPF dispatcher.</summary>
    public Task LoadIconAsync(CancellationToken cancellationToken = default)
    {
        if (_isDisposed) return Task.CompletedTask;
        Interlocked.Exchange(ref _iconLoadStarted, 1);
        return LoadIconCoreAsync(IsExpanded, cancellationToken);
    }

    private void EnsureIconLoaded()
    {
        if (_isDisposed || _shellIcon is not null || Interlocked.CompareExchange(ref _iconLoadStarted, 1, 0) != 0)
            return;

        _ = LoadIconCoreAsync(IsExpanded, CancellationToken.None);
    }

    private void BeginLoadIcon(bool openFolder)
    {
        if (_isDisposed) return;
        Interlocked.Exchange(ref _iconLoadStarted, 1);
        _ = LoadIconCoreAsync(openFolder, CancellationToken.None);
    }

    private async Task LoadIconCoreAsync(bool openFolder, CancellationToken cancellationToken)
    {
        var icon = await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ExtractCurrentIcon(openFolder);
        }, cancellationToken).ConfigureAwait(false);

        if (icon is null || _isDisposed) return;
        await RunOnUiAsync(() =>
        {
            if (_isDisposed) return;
            if (ItemType == FileSystemItemType.Folder && IsExpanded != openFolder) return;
            ShellIcon = icon;
        }).ConfigureAwait(false);
    }

    private ImageSource? ExtractCurrentIcon(bool openFolder)
    {
        if (ItemType == FileSystemItemType.Desktop)
            return ShellIconExtractor.ExtractSpecialFolderIcon(_iconProvider, SpecialShellFolder.Desktop);
        if (ItemType == FileSystemItemType.ThisPC)
            return ShellIconExtractor.ExtractSpecialFolderIcon(_iconProvider, SpecialShellFolder.ThisPC);
        if (ItemType == FileSystemItemType.Libraries)
            return ShellIconExtractor.ExtractSpecialFolderIcon(_iconProvider, SpecialShellFolder.Libraries);
        if (ItemType == FileSystemItemType.Network)
            return ShellIconExtractor.ExtractSpecialFolderIcon(_iconProvider, SpecialShellFolder.Network);
        if (ItemType == FileSystemItemType.UserDirectory)
            return ShellIconExtractor.ExtractSpecialFolderIcon(_iconProvider, SpecialShellFolder.UserProfile);
        return string.IsNullOrEmpty(FullPath)
            ? null
            : ShellIconExtractor.ExtractIcon(_iconProvider, FullPath, large: false, openFolder: openFolder);
    }
}
