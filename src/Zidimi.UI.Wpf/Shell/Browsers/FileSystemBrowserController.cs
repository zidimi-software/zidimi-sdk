using System.Collections.ObjectModel;
using Zidimi.UI.Wpf.Shell.Localization;
using Zidimi.Windows.Network;
using Zidimi.Windows.Shell;

namespace Zidimi.UI.Wpf.Shell.Browsers;

/// <summary>
/// Owns the stateful filesystem navigation workflow shared by the folder/file dialogs.
/// UI controls only render and forward commands; navigation, refresh generation and disposal live here.
/// </summary>
internal sealed class FileSystemBrowserController : IDisposable
{
    private readonly IShellNetworkProvider _networkProvider;
    private readonly IShellIconProvider _iconProvider;
    private readonly IWindowsFileSystemService _fileSystem;
    private int _generation;
    private bool _disposed;

    public ObservableCollection<FileSystemTreeItem> RootItems { get; } = [];
    public int Generation => _generation;

    internal FileSystemBrowserController(
        IShellNetworkProvider? networkProvider = null,
        IShellIconProvider? iconProvider = null,
        IWindowsFileSystemService? fileSystem = null)
    {
        _networkProvider = networkProvider ?? WindowsServices.ShellNetwork;
        _iconProvider = iconProvider ?? WindowsServices.ShellIcons;
        _fileSystem = fileSystem ?? WindowsServices.FileSystem;
    }

    public void LoadRootHierarchy(bool includeFiles)
    {
        ThrowIfDisposed();
        _generation++;
        DisposeTree();

        var desktop = new FileSystemTreeItem(
            ShellLocalization.Get("Lng.Shell.Desktop", "Desktop"),
            _fileSystem.GetKnownFolderPath(WindowsKnownFolder.Desktop) ?? string.Empty,
            FileSystemItemType.Desktop,
            includeFiles,
            hasSubFolders: true,
            networkProvider: _networkProvider,
            iconProvider: _iconProvider);

        RootItems.Add(desktop);
        desktop.IsExpanded = true;
    }

    public async Task<FileSystemTreeItem?> RefreshAsync(string? pathToRestore, bool includeFiles)
    {
        LoadRootHierarchy(includeFiles);
        var generation = _generation;
        if (pathToRestore is null
            || string.IsNullOrWhiteSpace(pathToRestore)
            || _fileSystem.GetPathKind(pathToRestore) == WindowsPathKind.Missing)
            return null;

        var item = await NavigateToPathAsync(pathToRestore, generation);
        return generation == _generation ? item : null;
    }

    public async Task<FileSystemTreeItem?> NavigateToPathAsync(string path, int? expectedGeneration = null)
    {
        ThrowIfDisposed();
        var generation = expectedGeneration ?? _generation;
        var item = await FileSystemBrowserOperations.NavigateToPathAsync(RootItems.ToArray(), path, _fileSystem);
        if (generation != _generation)
            return null;

        return item;
    }

    public async Task<FileSystemTreeItem?> NavigateToThisPcAsync(int? expectedGeneration = null)
    {
        ThrowIfDisposed();
        var generation = expectedGeneration ?? _generation;
        var item = await FileSystemBrowserOperations.NavigateToThisPcAsync(RootItems.ToArray());
        return generation == _generation ? item : null;
    }

    public async Task<FileSystemTreeItem?> NavigateToNetworkAsync(int? expectedGeneration = null)
    {
        ThrowIfDisposed();
        var generation = expectedGeneration ?? _generation;
        var item = await FileSystemBrowserOperations.NavigateToNetworkAsync(RootItems.ToArray());
        return generation == _generation ? item : null;
    }

    public IReadOnlyList<string> GetCheckedPaths()
    {
        ThrowIfDisposed();
        return FileSystemBrowserOperations.GetCheckedPaths(RootItems);
    }

    public void ClearChecked()
    {
        ThrowIfDisposed();
        FileSystemBrowserOperations.ClearChecked(RootItems);
    }

    public List<FileSystemTreeItem> GetCheckedItems()
    {
        ThrowIfDisposed();
        var result = new List<FileSystemTreeItem>();
        foreach (var root in RootItems)
            root.CollectCheckedItems(result);
        return result;
    }

    public string CreateUniqueFolder(string? selectedPath, string folderName)
    {
        ThrowIfDisposed();
        return FileSystemBrowserOperations.CreateUniqueFolder(selectedPath, folderName, _fileSystem);
    }

    private void DisposeTree()
    {
        foreach (var item in RootItems)
            item.Dispose();
        RootItems.Clear();
    }

    public void Reset()
    {
        if (_disposed) return;
        _generation++;
        DisposeTree();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _generation++;
        DisposeTree();
    }

    private void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException((this).ToString());
    }
}
