using System.IO;
using Zidimi.UI.Wpf.Shell.Localization;
using Zidimi.Windows.Shell;

namespace Zidimi.UI.Wpf.Shell.Browsers;

public partial class FileSystemTreeItem
{
    private FileSystemTreeItem CreateChild(
        string name,
        string fullPath,
        FileSystemItemType type,
        bool includeFiles,
        bool hasSubFolders = false,
        object? tag = null)
        => new(name, fullPath, type, includeFiles, hasSubFolders, tag, _networkProvider, _iconProvider, _fileSystem);
    private async Task LoadChildrenCoreAsync(int version, CancellationToken cancellationToken)
    {
        IsLoading = true;
        Children.Clear();

        try
        {
            var localDiskLabel = ShellLocalization.Get("Lng.Shell.LocalDisk", "Local Disk");
            var thisPcLabel = ShellLocalization.Get("Lng.Shell.ThisPC", "This PC");
            var librariesLabel = ShellLocalization.Get("Lng.Shell.Libraries", "Libraries");
            var networkLabel = ShellLocalization.Get("Lng.Shell.Network", "Network");

            var results = await Task.Run(
                () => BuildChildrenAsync(localDiskLabel, thisPcLabel, librariesLabel, networkLabel, cancellationToken),
                cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (version != _loadVersion || _isDisposed) return;

            foreach (var item in results)
            {
                item.Parent = this;
                if (_isChecked == true && CanInheritCheckedState(item))
                {
                    item._isChecked = true;
                }

                item.CheckChanged += ForwardChildCheckChanged;
            }

            _children.AddRange(results);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Refresh/disposal invalidated this load. Partial results are intentionally discarded.
        }
        catch (Exception exception) when (IsRecoverableFileSystemError(exception))
        {
            // Inaccessible shell nodes are represented as empty rather than breaking navigation.
        }
        finally
        {
            IsLoading = false;
            if (version == _loadVersion && !cancellationToken.IsCancellationRequested && !_isDisposed)
            {
                _isLoaded = true;
                _currentLoadTask = null;
                if (IsExpanded)
                    StartWatchers();
            }
        }
    }

    private async Task<List<FileSystemTreeItem>> BuildChildrenAsync(
        string localDiskLabel,
        string thisPcLabel,
        string librariesLabel,
        string networkLabel,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var list = new List<FileSystemTreeItem>();

        if (ItemType == FileSystemItemType.ThisPC)
        {
            foreach (var drive in _fileSystem.GetReadyDrives())
            {
                var label = string.IsNullOrEmpty(drive.VolumeLabel) ? localDiskLabel : drive.VolumeLabel;
                var driveName = $"{label} ({drive.Name.TrimEnd('\\')})";
                list.Add(CreateChild(
                    driveName,
                    drive.RootPath,
                    FileSystemItemType.Drive,
                    IncludeFiles,
                    hasSubFolders: true));
            }
            return list;
        }

        if (ItemType == FileSystemItemType.Desktop)
        {
            var userPath = _fileSystem.GetKnownFolderPath(WindowsKnownFolder.UserProfile);
            if (userPath is not null
                && !string.IsNullOrWhiteSpace(userPath)
                && _fileSystem.GetPathKind(userPath) == WindowsPathKind.Directory)
            {
                string userName = new DirectoryInfo(userPath).Name;
                list.Add(CreateChild(
                    userName,
                    userPath,
                    FileSystemItemType.UserDirectory,
                    IncludeFiles,
                    hasSubFolders: true));
            }

            list.Add(CreateChild(
                thisPcLabel,
                string.Empty,
                FileSystemItemType.ThisPC,
                IncludeFiles,
                hasSubFolders: true));

            list.Add(CreateChild(
                librariesLabel,
                string.Empty,
                FileSystemItemType.Libraries,
                IncludeFiles,
                hasSubFolders: true));

            list.Add(CreateChild(
                networkLabel,
                string.Empty,
                FileSystemItemType.Network,
                IncludeFiles,
                hasSubFolders: true));

            AddDesktopPhysicalChildren(list);
            return list;
        }

        if (ItemType == FileSystemItemType.Libraries)
        {
            void AddLibrary(WindowsKnownFolder folder, string defaultName)
            {
                var path = _fileSystem.GetKnownFolderPath(folder);
                if (path is null
                    || string.IsNullOrWhiteSpace(path)
                    || _fileSystem.GetPathKind(path) != WindowsPathKind.Directory) return;
                var dirName = Path.GetFileName(path);
                if (string.IsNullOrWhiteSpace(dirName)) dirName = defaultName;

                list.Add(CreateChild(
                    dirName,
                    path,
                    FileSystemItemType.LibraryFolder,
                    IncludeFiles,
                    hasSubFolders: true));
            }

            AddLibrary(WindowsKnownFolder.Documents, "Documents");
            AddLibrary(WindowsKnownFolder.Pictures, "Pictures");
            AddLibrary(WindowsKnownFolder.Music, "Music");
            AddLibrary(WindowsKnownFolder.Videos, "Videos");
            return list;
        }

        if (ItemType == FileSystemItemType.Network)
        {
            try
            {
                var computers = await _networkProvider.GetNetworkComputersAsync();
                cancellationToken.ThrowIfCancellationRequested();
                foreach (var computer in computers)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    list.Add(CreateChild(
                        computer.Name,
                        computer.FullPath,
                        FileSystemItemType.NetworkComputer,
                        IncludeFiles,
                        hasSubFolders: true));
                }

                var connectedShares = _networkProvider.GetConnectedShares();
                cancellationToken.ThrowIfCancellationRequested();
                foreach (var share in connectedShares)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (list.All(item => !string.Equals(item.FullPath, share.Path, StringComparison.OrdinalIgnoreCase)))
                    {
                        list.Add(CreateChild(
                            share.Name,
                            share.Path,
                            FileSystemItemType.NetworkShare,
                            IncludeFiles,
                            hasSubFolders: true));
                    }
                }
            }
            catch (Exception exception) when (IsRecoverableFileSystemError(exception))
            {
            }
            return list;
        }

        if (ItemType == FileSystemItemType.NetworkComputer)
        {
            try
            {
                var shares = await _networkProvider.GetServerSharesAsync(Name);
                cancellationToken.ThrowIfCancellationRequested();
                foreach (var share in shares)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    list.Add(CreateChild(
                        share.Name,
                        share.Path,
                        FileSystemItemType.NetworkShare,
                        IncludeFiles,
                        hasSubFolders: true));
                }
            }
            catch (Exception exception) when (IsRecoverableFileSystemError(exception))
            {
            }
            return list;
        }

        if (!string.IsNullOrEmpty(FullPath) && _fileSystem.GetPathKind(FullPath) == WindowsPathKind.Directory)
        {
            AddPhysicalChildren(list, FullPath);
        }

        return list;
    }

    private void AddDesktopPhysicalChildren(List<FileSystemTreeItem> list)
    {
        var userDesktop = _fileSystem.GetKnownFolderPath(WindowsKnownFolder.Desktop);
        var commonDesktop = _fileSystem.GetKnownFolderPath(WindowsKnownFolder.CommonDesktop);

        var directories = new Dictionary<string, Win32FileSystemEntry>(StringComparer.OrdinalIgnoreCase);
        var files = new Dictionary<string, Win32FileSystemEntry>(StringComparer.OrdinalIgnoreCase);

        void ScanDesktopFolder(string? folderPath)
        {
            if (folderPath is null
                || string.IsNullOrWhiteSpace(folderPath)
                || _fileSystem.GetPathKind(folderPath) != WindowsPathKind.Directory) return;
            try
            {
                foreach (var entry in _fileSystem.EnumerateEntries(folderPath, IncludeFiles))
                {
                    if (entry.IsHidden) continue;
                    if (entry.IsDirectory)
                    {
                        if (entry.IsSystem) continue;
                        if (!directories.ContainsKey(entry.Name)) directories[entry.Name] = entry;
                    }
                    else if (IncludeFiles)
                    {
                        if (!files.ContainsKey(entry.Name)) files[entry.Name] = entry;
                    }
                }
            }
            catch (Exception exception) when (IsRecoverableFileSystemError(exception)) { }
        }

        ScanDesktopFolder(userDesktop);
        ScanDesktopFolder(commonDesktop);

        foreach (var dir in directories.Values.OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
        {
            list.Add(CreateChild(
                dir.Name,
                dir.FullPath,
                FileSystemItemType.Folder,
                IncludeFiles,
                hasSubFolders: true));
        }

        if (IncludeFiles)
        {
            foreach (var file in files.Values.OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase))
            {
                list.Add(CreateChild(
                    file.Name,
                    file.FullPath,
                    FileSystemItemType.File,
                    IncludeFiles));
            }
        }
    }

    private void AddPhysicalChildren(List<FileSystemTreeItem> list, string directoryPath)
    {
        try
        {
            foreach (var entry in _fileSystem.EnumerateEntries(directoryPath, IncludeFiles))
            {
                if (entry.IsHidden) continue;
                if (entry.IsDirectory && entry.IsSystem) continue;

                var type = entry.IsDirectory ? FileSystemItemType.Folder : FileSystemItemType.File;
                list.Add(CreateChild(
                    entry.Name,
                    entry.FullPath,
                    type,
                    IncludeFiles,
                    hasSubFolders: entry.IsDirectory));
            }
        }
        catch (Exception exception) when (IsRecoverableFileSystemError(exception))
        {
        }
    }
}
