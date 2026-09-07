using System.Diagnostics;
using System.IO;
using Zidimi.UI.Wpf.Controls.TreeView;
using Zidimi.UI.Wpf.Shell.Browsers;

namespace Zidimi.UI.Wpf.Tests;

public sealed class ShellBrowserTests
{
    [Fact]
    public async Task FolderContainingOnlyFiles_IsExpandableWhenFilesAreIncluded()
    {
        string directory = Path.Combine(Path.GetTempPath(), "Zidimi.Shell.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(Path.Combine(directory, "only-file.txt"), "content", TestContext.Current.CancellationToken);

        try
        {
            using var item = new FileSystemTreeItem(
                "Root",
                directory,
                FileSystemItemType.Folder,
                includeFiles: true,
                hasSubFolders: true);

            await item.LoadChildrenAsync();
            Assert.Contains(item.Children, child => child.Name == "only-file.txt" && child.ItemType == FileSystemItemType.File);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task DesktopRoot_IncludesUserDirectory_ThisPc_Libraries_And_Network()
    {
        using var desktop = new FileSystemTreeItem(
            "Desktop",
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            FileSystemItemType.Desktop,
            includeFiles: true,
            hasSubFolders: true);

        await desktop.LoadChildrenAsync();

        Assert.NotEmpty(desktop.Children);
        Assert.Contains(desktop.Children, child => child.ItemType == FileSystemItemType.ThisPC);
        Assert.Contains(desktop.Children, child => child.ItemType == FileSystemItemType.Libraries);
        Assert.Contains(desktop.Children, child => child.ItemType == FileSystemItemType.Network);
        await desktop.LoadIconAsync(TestContext.Current.CancellationToken);
        Assert.NotNull(desktop.ShellIcon);

        var librariesItem = desktop.Children.First(c => c.ItemType == FileSystemItemType.Libraries);
        await librariesItem.LoadChildrenAsync();
        Assert.NotEmpty(librariesItem.Children);
        Assert.Contains(librariesItem.Children, c => c.ItemType == FileSystemItemType.LibraryFolder);
    }

    [Fact]
    public async Task FolderWatcher_DynamicallyReflectsFileSystemChanges()
    {
        string directory = Path.Combine(Path.GetTempPath(), "Zidimi.Watcher.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            using var item = new FileSystemTreeItem(
                "WatchedRoot",
                directory,
                FileSystemItemType.Folder,
                includeFiles: true,
                hasSubFolders: true);

            item.IsExpanded = true;
            await item.LoadChildrenAsync();

            // 1. Test Created event
            string testFile = Path.Combine(directory, "dynamic-created.txt");
            await File.WriteAllTextAsync(testFile, "hello", TestContext.Current.CancellationToken);

            bool createdDetected = await WaitForConditionAsync(
                () => item.Children.Any(c => c.Name == "dynamic-created.txt" && c.ItemType == FileSystemItemType.File),
                timeoutMs: 3000);

            Assert.True(createdDetected, "FileSystemWatcher should add created file to Children");

            // 2. Test Renamed event
            string renamedFile = Path.Combine(directory, "dynamic-renamed.txt");
            File.Move(testFile, renamedFile);

            bool renameDetected = await WaitForConditionAsync(
                () => item.Children.Any(c => c.Name == "dynamic-renamed.txt") &&
                      !item.Children.Any(c => c.Name == "dynamic-created.txt"),
                timeoutMs: 3000);

            Assert.True(renameDetected, "FileSystemWatcher should reflect renamed file in Children");

            // 3. Test Deleted event
            File.Delete(renamedFile);

            bool deleteDetected = await WaitForConditionAsync(
                () => !item.Children.Any(c => c.Name == "dynamic-renamed.txt"),
                timeoutMs: 3000);

            Assert.True(deleteDetected, "FileSystemWatcher should remove deleted file from Children");
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task NavigateToNetworkAsync_SelectsAndExpandsNetworkNode()
    {
        using var desktop = new FileSystemTreeItem(
            "Desktop",
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            FileSystemItemType.Desktop,
            includeFiles: true,
            hasSubFolders: true);

        var networkItem = await FileSystemBrowserOperations.NavigateToNetworkAsync([desktop]);
        Assert.NotNull(networkItem);
        Assert.Equal(FileSystemItemType.Network, networkItem.ItemType);
        Assert.True(networkItem.IsSelected);
        Assert.True(networkItem.IsExpanded);
    }

    [Fact]
    public async Task BrowseDialog_MultiSelect_ResultPathsSplitsSemicolons()
    {
        await StaTestHost.RunAsync(() =>
        {
            var modal = new BrowseFileFolderModalDialog();
            modal.SelectedPath = @"C:\Folder\A; C:\Folder\B; C:\Folder\C";
            Assert.Equal(3, modal.ResultPaths.Count);
            Assert.Equal(@"C:\Folder\A", modal.ResultPaths[0]);
            Assert.Equal(@"C:\Folder\B", modal.ResultPaths[1]);
            Assert.Equal(@"C:\Folder\C", modal.ResultPaths[2]);

            var windowDialog = new BrowseFileFolderDialog();
            windowDialog.SelectedPath = @"D:\File1.txt; D:\File2.txt";
            Assert.Equal(2, windowDialog.SelectedPaths.Count);
            Assert.Equal(@"D:\File1.txt", windowDialog.SelectedPaths[0]);
            Assert.Equal(@"D:\File2.txt", windowDialog.SelectedPaths[1]);
        });
    }

    [Fact]
    public async Task BrowseDialog_CheckedPaths_DirectlyUpdatesResultPaths()
    {
        await StaTestHost.RunAsync(() =>
        {
            var modal = new BrowseFileFolderModalDialog();
            modal.CheckedPaths.Add(@"C:\Path\One");
            modal.CheckedPaths.Add(@"C:\Path\Two");

            Assert.Equal(2, modal.ResultPaths.Count);
            Assert.Contains(@"C:\Path\One", modal.ResultPaths);
            Assert.Contains(@"C:\Path\Two", modal.ResultPaths);
        });
    }

    [Fact]
    public async Task BrowseModalDialog_SelectedPaths_MatchesResultPaths()
    {
        await StaTestHost.RunAsync(() =>
        {
            var modal = new BrowseFileFolderModalDialog();
            modal.SelectedPath = @"C:\Alpha; C:\Beta";
            Assert.Equal(2, modal.SelectedPaths.Count);
            Assert.Equal(@"C:\Alpha", modal.SelectedPaths[0]);
            Assert.Equal(@"C:\Beta", modal.SelectedPaths[1]);
        });
    }

    [Fact]
    public async Task BrowseModalDialog_ToggleShowCheckBoxes_ClearsChecked()
    {
        await StaTestHost.RunAsync(() =>
        {
            var modal = new BrowseFileFolderModalDialog { ShowCheckBoxes = true };
            modal.CheckedPaths.Add(@"C:\Sample1");
            modal.CheckedCount = 1;
            modal.SelectedPath = @"C:\Sample1";

            // When multi-select is toggled off, checked items are cleared
            modal.ShowCheckBoxes = false;
            Assert.Empty(modal.CheckedPaths);
            Assert.Equal(0, modal.CheckedCount);
        });
    }

    [Fact]
    public void CollectCheckedPaths_CollectsDrivesUnderThisPc_WhenDesktopIsUnchecked()
    {
        var desktop = new FileSystemTreeItem("Desktop", @"C:\Users\Demo\Desktop", FileSystemItemType.Desktop, false);
        desktop.SetIsChecked(false, false, false);

        var thisPc = new FileSystemTreeItem("This PC", string.Empty, FileSystemItemType.ThisPC, false);
        thisPc.SetIsChecked(null, false, false); // indeterminate

        var driveD = new FileSystemTreeItem("SA1 (D:)", @"D:\", FileSystemItemType.Drive, false);
        driveD.SetIsChecked(true, false, false);

        var driveE = new FileSystemTreeItem("SA (E:)", @"E:\", FileSystemItemType.Drive, false);
        driveE.SetIsChecked(true, false, false);

        var driveC = new FileSystemTreeItem("Local Disk (C:)", @"C:\", FileSystemItemType.Drive, false);
        driveC.SetIsChecked(false, false, false);

        thisPc.Children.Add(driveC);
        thisPc.Children.Add(driveD);
        thisPc.Children.Add(driveE);

        desktop.Children.Add(thisPc);

        var paths = FileSystemBrowserOperations.GetCheckedPaths([desktop]);
        Assert.Equal(2, paths.Count);
        Assert.Contains(@"D:\", paths);
        Assert.Contains(@"E:\", paths);
        Assert.DoesNotContain(@"C:\", paths);
    }

    [Fact]
    public void CollectCheckedPaths_CollectsLibraries_WhenLibrariesIsChecked()
    {
        var desktop = new FileSystemTreeItem("Desktop", @"C:\Users\Demo\Desktop", FileSystemItemType.Desktop, false);
        desktop.SetIsChecked(false, false, false);

        var libraries = new FileSystemTreeItem("Libraries", string.Empty, FileSystemItemType.Libraries, false);
        libraries.SetIsChecked(true, false, false);

        desktop.Children.Add(libraries);

        var paths = FileSystemBrowserOperations.GetCheckedPaths([desktop]);
        Assert.NotEmpty(paths);
        Assert.Contains(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), paths);
    }

    [Fact]
    public void ClearChecked_ClearsThisPcAndLibrariesNodes()
    {
        var desktop = new FileSystemTreeItem("Desktop", @"C:\Users\Demo\Desktop", FileSystemItemType.Desktop, false);
        var thisPc = new FileSystemTreeItem("This PC", string.Empty, FileSystemItemType.ThisPC, false);
        var driveD = new FileSystemTreeItem("SA1 (D:)", @"D:\", FileSystemItemType.Drive, false);
        driveD.SetIsChecked(true, false, false);
        thisPc.Children.Add(driveD);
        thisPc.SetIsChecked(null, false, false);
        desktop.Children.Add(thisPc);

        FileSystemBrowserOperations.ClearChecked([desktop]);

        Assert.Equal(false, driveD.IsChecked);
        Assert.Equal(false, thisPc.IsChecked);
        Assert.Equal(false, desktop.IsChecked);
    }

    [Fact]
    public void FileSystemTreeItem_Tag_DefaultsAndCustomAssignment()
    {
        var itemWithPath = new FileSystemTreeItem("Folder", @"C:\TestFolder", FileSystemItemType.Folder, false);
        Assert.Equal(@"C:\TestFolder", itemWithPath.Tag);

        var itemVirtual = new FileSystemTreeItem("This PC", string.Empty, FileSystemItemType.ThisPC, false);
        Assert.Equal(FileSystemItemType.ThisPC, itemVirtual.Tag);

        var customTag = new { Key = 123, Note = "Custom payload" };
        var itemWithCustom = new FileSystemTreeItem("Custom", @"C:\Custom", FileSystemItemType.Folder, false, tag: customTag);
        Assert.Same(customTag, itemWithCustom.Tag);

        // Can mutate Tag dynamically
        itemWithPath.Tag = "UpdatedTagValue";
        Assert.Equal("UpdatedTagValue", itemWithPath.Tag);
    }

    [Fact]
    public void FindItemByTag_FindsMatchingNode()
    {
        var root = new FileSystemTreeItem("Root", @"C:\Root", FileSystemItemType.Folder, false);
        var sub1 = new FileSystemTreeItem("Sub1", @"C:\Root\Sub1", FileSystemItemType.Folder, false);
        var sub2 = new FileSystemTreeItem("Sub2", @"C:\Root\Sub2", FileSystemItemType.Folder, false);
        sub2.Tag = "SPECIAL_NODE";

        var thisPc = new FileSystemTreeItem("This PC", string.Empty, FileSystemItemType.ThisPC, false);

        root.Children.Add(sub1);
        root.Children.Add(sub2);
        root.Children.Add(thisPc);

        // Exact match
        var match = FileSystemBrowserOperations.FindItemByTag([root], "SPECIAL_NODE");
        Assert.NotNull(match);
        Assert.Equal("Sub2", match.Name);

        // Case-insensitive path match
        var pathMatch = FileSystemBrowserOperations.FindItemByTag([root], @"c:\root\sub1");
        Assert.NotNull(pathMatch);
        Assert.Equal("Sub1", pathMatch.Name);

        // Virtual node match by Enum
        var thisPcEnumMatch = FileSystemBrowserOperations.FindItemByTag([root], FileSystemItemType.ThisPC);
        Assert.NotNull(thisPcEnumMatch);
        Assert.Equal("This PC", thisPcEnumMatch.Name);

        // Virtual node match by String moniker
        var thisPcStringMatch = FileSystemBrowserOperations.FindItemByTag([root], "ThisPC");
        Assert.NotNull(thisPcStringMatch);
        Assert.Equal("This PC", thisPcStringMatch.Name);
    }

    [Fact]
    public async Task NavigateToTagAsync_NavigatesToVirtualAndPhysicalNodes()
    {
        var desktop = new FileSystemTreeItem("Desktop", @"C:\Users\Test\Desktop", FileSystemItemType.Desktop, false);
        var thisPc = new FileSystemTreeItem("This PC", string.Empty, FileSystemItemType.ThisPC, false);
        var libraries = new FileSystemTreeItem("Libraries", string.Empty, FileSystemItemType.Libraries, false);
        desktop.Children.Add(thisPc);
        desktop.Children.Add(libraries);

        var targetThisPc = await FileSystemBrowserOperations.NavigateToTagAsync([desktop], "ThisPC");
        Assert.NotNull(targetThisPc);
        Assert.Equal(FileSystemItemType.ThisPC, targetThisPc.ItemType);
        Assert.True(targetThisPc.IsSelected);

        var targetLibraries = await FileSystemBrowserOperations.NavigateToTagAsync([desktop], FileSystemItemType.Libraries);
        Assert.NotNull(targetLibraries);
        Assert.Equal(FileSystemItemType.Libraries, targetLibraries.ItemType);
        Assert.True(targetLibraries.IsSelected);
    }

    [Fact]
    public async Task BrowseModalDialog_TemplateApplies_TreeViewItemsSourceBindsToRootItems()
    {
        await StaTestHost.RunAsync(() =>
        {
            var host = new System.Windows.Controls.Grid();
            host.Resources.MergedDictionaries.Add(new System.Windows.ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml", UriKind.Absolute)
            });

            var modal = new BrowseFileFolderModalDialog();
            host.Children.Add(modal);
            modal.ApplyTemplate();

            var treeView = modal.Template.FindName("PART_TreeView", modal) as ZidimiTreeView;
            Assert.NotNull(treeView);
            Assert.Same(modal.RootItems, treeView.ItemsSource);
        });
    }

    private static async Task<bool> WaitForConditionAsync(Func<bool> condition, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            if (condition()) return true;
            await Task.Delay(50);
        }
        return condition();
    }
}
