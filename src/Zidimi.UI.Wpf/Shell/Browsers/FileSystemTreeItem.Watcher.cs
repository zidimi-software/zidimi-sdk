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

    private void StartWatchers()
    {
        if (_isDisposed || !IsExpanded || !_isLoaded) return;

        var paths = new List<string>();
        if (ItemType == FileSystemItemType.Desktop)
        {
            var desktop = _fileSystem.GetKnownFolderPath(WindowsKnownFolder.Desktop);
            var commonDesktop = _fileSystem.GetKnownFolderPath(WindowsKnownFolder.CommonDesktop);
            if (!string.IsNullOrWhiteSpace(desktop)) paths.Add(desktop);
            if (!string.IsNullOrWhiteSpace(commonDesktop)) paths.Add(commonDesktop);
        }
        else if (ItemType is FileSystemItemType.Folder
                              or FileSystemItemType.Drive
                              or FileSystemItemType.UserDirectory
                              or FileSystemItemType.NetworkShare
                              or FileSystemItemType.LibraryFolder)
        {
            if (!string.IsNullOrWhiteSpace(FullPath))
                paths.Add(FullPath);
        }

        _watcher.Start(
            paths,
            OnFileSystemCreated,
            OnFileSystemDeleted,
            OnFileSystemRenamed,
            OnWatcherError);
    }

    private void StopWatchers()
        => _watcher.Stop(OnFileSystemCreated, OnFileSystemDeleted, OnFileSystemRenamed, OnWatcherError);

    private void OnFileSystemCreated(object sender, FileSystemEventArgs e)
    {
        RunOnUi(() =>
        {
            if (!_isLoaded || _isDisposed) return;
            if (Children.Any(c => !ReferenceEquals(c, _dummyChild) &&
                                  string.Equals(c.FullPath, e.FullPath, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            if (!_fileSystem.TryGetAttributes(e.FullPath, out var attributes)) return;
            bool isDirectory = attributes.HasFlag(FileAttributes.Directory);
            bool isFile = !isDirectory;
            if (isFile && !IncludeFiles) return;
            if ((attributes & FileAttributes.Hidden) != 0) return;
            if (isDirectory && (attributes & FileAttributes.System) != 0) return;

            var type = isDirectory ? FileSystemItemType.Folder : FileSystemItemType.File;
            var name = Path.GetFileName(e.FullPath);
            if (string.IsNullOrEmpty(name)) name = e.Name ?? string.Empty;

            var newItem = CreateChild(
                name,
                e.FullPath,
                type,
                IncludeFiles,
                hasSubFolders: isDirectory);
            newItem.Parent = this;

            if (_isChecked == true && CanInheritCheckedState(newItem))
            {
                newItem._isChecked = true;
            }

            newItem.CheckChanged += ForwardChildCheckChanged;
            InsertChildSorted(newItem);
            VerifyCheckState();
        });
    }

    private void OnFileSystemDeleted(object sender, FileSystemEventArgs e)
    {
        RunOnUi(() =>
        {
            if (!_isLoaded || _isDisposed) return;
            var item = Children.FirstOrDefault(c =>
                !ReferenceEquals(c, _dummyChild) &&
                string.Equals(c.FullPath, e.FullPath, StringComparison.OrdinalIgnoreCase));

            if (item != null)
            {
                item.Dispose();
                item.CheckChanged -= ForwardChildCheckChanged;
                Children.Remove(item);
                VerifyCheckState();
            }
        });
    }

    private void OnFileSystemRenamed(object sender, RenamedEventArgs e)
    {
        RunOnUi(() =>
        {
            if (!_isLoaded || _isDisposed) return;
            var item = Children.FirstOrDefault(c =>
                !ReferenceEquals(c, _dummyChild) &&
                string.Equals(c.FullPath, e.OldFullPath, StringComparison.OrdinalIgnoreCase));

            if (item != null)
            {
                var oldPath = item.FullPath;
                item.Name = e.Name ?? Path.GetFileName(e.FullPath);
                item.FullPath = e.FullPath;
                if (item.Tag is string s && string.Equals(s, oldPath, StringComparison.OrdinalIgnoreCase))
                {
                    item.Tag = e.FullPath;
                }
                item.BeginLoadIcon(openFolder: item.IsExpanded);

                if (item.ItemType == FileSystemItemType.Folder && item.Children.Count > 0)
                {
                    UpdateDescendantPaths(item, oldPath, e.FullPath);
                }

                Children.Remove(item);
                InsertChildSorted(item);
            }
        });
    }

    private void UpdateDescendantPaths(FileSystemTreeItem parent, string oldParentPath, string newParentPath)
    {
        foreach (var child in parent.Children)
        {
            if (ReferenceEquals(child, _dummyChild)) continue;
            if (!string.IsNullOrEmpty(child.FullPath) &&
                child.FullPath.StartsWith(oldParentPath, StringComparison.OrdinalIgnoreCase))
            {
                var oldChildPath = child.FullPath;
                child.FullPath = string.Concat(newParentPath, child.FullPath.AsSpan(oldParentPath.Length));
                if (child.Tag is string tagStr && string.Equals(tagStr, oldChildPath, StringComparison.OrdinalIgnoreCase))
                {
                    child.Tag = child.FullPath;
                }
                if (child.Children.Count > 0)
                {
                    UpdateDescendantPaths(child, oldParentPath, newParentPath);
                }
            }
        }
    }

    private void OnWatcherError(object sender, ErrorEventArgs e)
    {
        RunOnUi(() =>
        {
            if (IsExpanded && _isLoaded && !_isDisposed)
            {
                Refresh();
            }
        });
    }

    private void InsertChildSorted(FileSystemTreeItem newItem)
    {
        int index = 0;
        while (index < Children.Count)
        {
            var existing = Children[index];
            if (ReferenceEquals(existing, _dummyChild)) { index++; continue; }

            // Special top nodes stay at top
            if (existing.ItemType is FileSystemItemType.UserDirectory
                                 or FileSystemItemType.ThisPC
                                 or FileSystemItemType.Libraries
                                 or FileSystemItemType.Network)
            {
                index++;
                continue;
            }

            // Directories / folders before files
            if (newItem.ItemType != FileSystemItemType.File && existing.ItemType == FileSystemItemType.File)
            {
                break;
            }

            if ((newItem.ItemType == FileSystemItemType.File) == (existing.ItemType == FileSystemItemType.File))
            {
                if (string.Compare(newItem.Name, existing.Name, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    break;
                }
            }

            index++;
        }

        Children.Insert(index, newItem);
    }
}
