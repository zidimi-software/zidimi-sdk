using System.IO;
using Zidimi.Core.Helpers;
using Zidimi.Windows.Shell;

namespace Zidimi.UI.Wpf.Shell.Browsers;

internal static class FileSystemBrowserOperations
{
    internal static IReadOnlyList<string> GetCheckedPaths(IEnumerable<FileSystemTreeItem> roots)
    {
        var paths = new List<string>();
        CollectCheckedPaths(roots, paths, WindowsServices.FileSystem);
        return paths;
    }

    internal static void ClearChecked(IEnumerable<FileSystemTreeItem> roots)
    {
        foreach (var item in roots)
            item.ClearCheckedRecursively();
    }

    internal static string CreateUniqueFolder(string? selectedPath, string folderName, IWindowsFileSystemService fileSystem)
    {
        var targetDirectory = ResolveTargetDirectory(selectedPath, fileSystem);
        var safeFolderName = string.IsNullOrWhiteSpace(folderName) ? "New Folder" : folderName.Trim();
        var basePath = Path.Combine(targetDirectory, safeFolderName);
        var candidate = basePath;
        var suffix = 2;

        while (fileSystem.GetPathKind(candidate) != WindowsPathKind.Missing)
            candidate = $"{basePath} ({suffix++})";

        fileSystem.CreateDirectory(candidate);
        return candidate;
    }

    internal static async Task<FileSystemTreeItem?> NavigateToPathAsync(
        IEnumerable<FileSystemTreeItem> roots,
        string path,
        IWindowsFileSystemService fileSystem)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        if (fileSystem.GetPathKind(path) == WindowsPathKind.Missing) return null;

        string target;
        try
        {
            target = NormalizePath(path);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }

        foreach (var root in roots.ToArray())
        {
            var match = await FindPathAsync(root, target);
            if (match != null)
            {
                match.IsSelected = true;
                return match;
            }
        }

        return null;
    }

    internal static Task<FileSystemTreeItem?> NavigateToThisPcAsync(IEnumerable<FileSystemTreeItem> roots)
        => NavigateToSpecialNodeAsync(roots, FileSystemItemType.ThisPC);

    internal static Task<FileSystemTreeItem?> NavigateToNetworkAsync(IEnumerable<FileSystemTreeItem> roots)
        => NavigateToSpecialNodeAsync(roots, FileSystemItemType.Network);

    internal static Task<FileSystemTreeItem?> NavigateToLibrariesAsync(IEnumerable<FileSystemTreeItem> roots)
        => NavigateToSpecialNodeAsync(roots, FileSystemItemType.Libraries);

    private static async Task<FileSystemTreeItem?> NavigateToSpecialNodeAsync(
        IEnumerable<FileSystemTreeItem> roots,
        FileSystemItemType targetType)
    {
        foreach (var root in roots.ToArray())
        {
            if (root.ItemType == targetType)
                return await SelectAndExpandAsync(root);

            if (root.ItemType != FileSystemItemType.Desktop)
                continue;

            root.IsExpanded = true;
            await root.LoadChildrenAsync();
            var target = root.Children.FirstOrDefault(item => item.ItemType == targetType);
            if (target != null)
                return await SelectAndExpandAsync(target);
        }

        return null;
    }

    private static async Task<FileSystemTreeItem> SelectAndExpandAsync(FileSystemTreeItem item)
    {
        item.IsSelected = true;
        item.IsExpanded = true;
        await item.LoadChildrenAsync();
        return item;
    }

    private static async Task<FileSystemTreeItem?> FindPathAsync(FileSystemTreeItem item, string target)
    {
        if (!string.IsNullOrWhiteSpace(item.FullPath))
        {
            string itemPath;
            try
            {
                itemPath = NormalizePath(item.FullPath);
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return null;
            }

            if (PathsEqual(itemPath, target))
                return item;

            if (!IsAncestorPath(itemPath, target) && item.ItemType is not FileSystemItemType.Desktop)
                return null;
        }
        else if (item.ItemType is not (FileSystemItemType.ThisPC or FileSystemItemType.Desktop or FileSystemItemType.Network or FileSystemItemType.Libraries))
        {
            return null;
        }

        if (item.ItemType == FileSystemItemType.File)
            return null;

        item.IsExpanded = true;
        await item.LoadChildrenAsync();

        foreach (var child in item.Children.ToArray())
        {
            if (child.ItemType is FileSystemItemType.ThisPC or FileSystemItemType.Desktop or FileSystemItemType.Network or FileSystemItemType.Libraries ||
                string.IsNullOrWhiteSpace(child.FullPath))
            {
                var specialMatch = await FindPathAsync(child, target);
                if (specialMatch != null) return specialMatch;
                continue;
            }

            string childPath;
            try
            {
                childPath = NormalizePath(child.FullPath);
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
            {
                continue;
            }

            if (!PathsEqual(childPath, target) && !IsAncestorPath(childPath, target))
                continue;

            var match = await FindPathAsync(child, target);
            if (match != null) return match;
        }

        return null;
    }

    private static string ResolveTargetDirectory(string? selectedPath, IWindowsFileSystemService fileSystem)
    {
        if (selectedPath is null || string.IsNullOrWhiteSpace(selectedPath))
            return fileSystem.GetKnownFolderPath(WindowsKnownFolder.Desktop)
                ?? throw new DirectoryNotFoundException("The Windows Desktop folder could not be resolved.");

        if (fileSystem.GetPathKind(selectedPath) == WindowsPathKind.Directory)
            return selectedPath;

        if (fileSystem.GetPathKind(selectedPath) == WindowsPathKind.File)
        {
            var parent = Path.GetDirectoryName(selectedPath);
            if (parent is not null && !string.IsNullOrWhiteSpace(parent)) return parent;
        }

        throw new DirectoryNotFoundException($"The selected location does not exist: {selectedPath}");
    }

    private static string NormalizePath(string path)
        => PathHelper.NormalizePath(path);

    private static bool PathsEqual(string left, string right)
        => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private static bool IsAncestorPath(string ancestor, string candidate)
    {
        if (PathsEqual(ancestor, candidate)) return true;

        string prefix = ancestor.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? ancestor
            : ancestor + Path.DirectorySeparatorChar;

        return candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    private static void CollectCheckedPaths(IEnumerable<FileSystemTreeItem> items, ICollection<string> paths, IWindowsFileSystemService fileSystem)
    {
        foreach (var item in items)
        {
            if (item.ItemType == FileSystemItemType.Desktop)
            {
                if (item.IsChecked == true && !string.IsNullOrWhiteSpace(item.FullPath))
                    paths.Add(item.FullPath);

                CollectCheckedPaths(item.Children, paths, fileSystem);
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.FullPath))
            {
                if (item.ItemType == FileSystemItemType.Libraries && item.IsChecked == true &&
                    (item.Children.Count == 0 || item.Children.All(c => string.IsNullOrEmpty(c.FullPath))))
                {
                    AddSpecialFolder(WindowsKnownFolder.Documents, paths, fileSystem);
                    AddSpecialFolder(WindowsKnownFolder.Pictures, paths, fileSystem);
                    AddSpecialFolder(WindowsKnownFolder.Music, paths, fileSystem);
                    AddSpecialFolder(WindowsKnownFolder.Videos, paths, fileSystem);
                    continue;
                }

                if (item.ItemType == FileSystemItemType.ThisPC && item.IsChecked == true &&
                    (item.Children.Count == 0 || item.Children.All(c => string.IsNullOrEmpty(c.FullPath))))
                {
                    foreach (var drive in fileSystem.GetReadyDrives())
                    {
                        if (!string.IsNullOrWhiteSpace(drive.RootPath))
                            paths.Add(drive.RootPath);
                    }
                    continue;
                }

                if (item.IsChecked != false && item.Children.Count > 0)
                    CollectCheckedPaths(item.Children, paths, fileSystem);

                continue;
            }

            if (item.IsChecked == true)
            {
                paths.Add(item.FullPath);
                continue;
            }

            if (item.IsChecked == null && item.Children.Count > 0)
                CollectCheckedPaths(item.Children, paths, fileSystem);
        }
    }

    private static void AddSpecialFolder(WindowsKnownFolder folder, ICollection<string> paths, IWindowsFileSystemService fileSystem)
    {
        var path = fileSystem.GetKnownFolderPath(folder);
        if (path is not null
            && !string.IsNullOrWhiteSpace(path)
            && fileSystem.GetPathKind(path) == WindowsPathKind.Directory)
            paths.Add(path);
    }

    internal static async Task<FileSystemTreeItem?> NavigateToTagAsync(IEnumerable<FileSystemTreeItem> roots, object tag)
    {
        if (tag == null) return null;

        if (tag is string path && WindowsServices.FileSystem.GetPathKind(path) != WindowsPathKind.Missing)
        {
            return await NavigateToPathAsync(roots, path, WindowsServices.FileSystem);
        }

        if (tag is FileSystemItemType type)
        {
            return type switch
            {
                FileSystemItemType.ThisPC => await NavigateToThisPcAsync(roots),
                FileSystemItemType.Network => await NavigateToNetworkAsync(roots),
                FileSystemItemType.Libraries => await NavigateToLibrariesAsync(roots),
                FileSystemItemType.Desktop => roots.FirstOrDefault(r => r.ItemType == FileSystemItemType.Desktop),
                _ => FindItemByTag(roots, tag)
            };
        }

        if (tag is string moniker)
        {
            if (string.Equals(moniker, nameof(FileSystemItemType.ThisPC), StringComparison.OrdinalIgnoreCase))
                return await NavigateToThisPcAsync(roots);
            if (string.Equals(moniker, nameof(FileSystemItemType.Network), StringComparison.OrdinalIgnoreCase))
                return await NavigateToNetworkAsync(roots);
            if (string.Equals(moniker, nameof(FileSystemItemType.Libraries), StringComparison.OrdinalIgnoreCase))
                return await NavigateToLibrariesAsync(roots);
            if (string.Equals(moniker, nameof(FileSystemItemType.Desktop), StringComparison.OrdinalIgnoreCase))
                return roots.FirstOrDefault(r => r.ItemType == FileSystemItemType.Desktop);
        }

        return FindItemByTag(roots, tag);
    }

    internal static FileSystemTreeItem? FindItemByTag(IEnumerable<FileSystemTreeItem> roots, object tag)
    {
        if (tag == null) return null;

        FileSystemTreeItem? Search(FileSystemTreeItem current)
        {
            if (IsTagMatch(current, tag)) return current;
            foreach (var child in current.Children)
            {
                var found = Search(child);
                if (found != null) return found;
            }
            return null;
        }

        foreach (var root in roots)
        {
            var found = Search(root);
            if (found != null) return found;
        }
        return null;
    }

    private static bool IsTagMatch(FileSystemTreeItem item, object targetTag)
    {
        if (item.Tag != null)
        {
            if (Equals(item.Tag, targetTag)) return true;

            if (item.Tag is string currentStr && targetTag is string targetStr)
            {
                if (string.Equals(currentStr, targetStr, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            if (item.Tag is FileSystemItemType currentType && targetTag is string targetTypeStr)
            {
                if (string.Equals(currentType.ToString(), targetTypeStr, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            if (targetTag is FileSystemItemType targetType && item.Tag is string currentTypeStr)
            {
                if (string.Equals(currentTypeStr, targetType.ToString(), StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }

        if (targetTag is FileSystemItemType reqType && item.ItemType == reqType)
            return true;

        if (targetTag is string typeName && string.Equals(item.ItemType.ToString(), typeName, StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }
}
