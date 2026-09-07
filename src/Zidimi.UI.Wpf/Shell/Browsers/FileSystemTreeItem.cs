using System.Collections.ObjectModel;
using System.IO;
using Zidimi.Core.Mvvm;
using System.Windows.Media;
using System.Windows.Threading;
using Zidimi.UI.Wpf.Shell.Icons;
using Zidimi.UI.Wpf.Shell.Localization;
using Zidimi.Windows.Network;
using Zidimi.Windows.Shell;

namespace Zidimi.UI.Wpf.Shell.Browsers;

/// <summary>Hierarchical Explorer-style model with lazy loading, check-state propagation, icons and filesystem monitoring.</summary>
public partial class FileSystemTreeItem : ViewModelBase, IDisposable
{
    private readonly FileSystemTreeItem _dummyChild;

    private readonly IShellNetworkProvider _networkProvider;
    private readonly IShellIconProvider _iconProvider;
    private readonly IWindowsFileSystemService _fileSystem;
    private readonly Dispatcher? _dispatcher;

    private bool _isExpanded;
    private bool _isSelected;
    private bool _isLoading;
    private bool _isLoaded;
    private bool? _isChecked = false;
    private ImageSource? _shellIcon;
    private int _iconLoadStarted;
    private int _loadVersion;
    private Task? _currentLoadTask;
    private CancellationTokenSource? _loadCancellation;
    private readonly IFileSystemChangeWatcher _watcher;
    private bool _isDisposed;

    public FileSystemTreeItem? Parent { get; set; }
    public string Name { get; set; }
    public string FullPath { get; set; }
    public FileSystemItemType ItemType { get; set; }
    public bool IncludeFiles { get; set; }
    private readonly ObservableRangeCollection<FileSystemTreeItem> _children = [];
    public ObservableCollection<FileSystemTreeItem> Children => _children;

    public event EventHandler? CheckChanged;

    public ImageSource? ShellIcon
    {
        get
        {
            EnsureIconLoaded();
            return _shellIcon;
        }
        set => SetProperty(ref _shellIcon, value);
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public bool? IsChecked
    {
        get => _isChecked;
        set => SetIsChecked(value, updateChildren: true, updateParent: true);
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (SetProperty(ref _isExpanded, value))
            {
                if (ItemType == FileSystemItemType.Folder && !string.IsNullOrEmpty(FullPath))
                {
                    BeginLoadIcon(openFolder: value);
                }

                if (value)
                {
                    if (!_isLoaded)
                        _ = LoadChildrenAsync();
                    else
                        StartWatchers();
                }
                else
                {
                    StopWatchers();
                }
            }
        }
    }

    private object? _tag;

    /// <summary>
    /// Gets or sets an arbitrary object value that can be used to store custom information about this tree node.
    /// By default, initialized with the item's <see cref="FullPath"/> (or specialized moniker if path is empty).
    /// </summary>
    public object? Tag
    {
        get => _tag;
        set => SetProperty(ref _tag, value);
    }

    private FileSystemTreeItem()
    {
        Name = string.Empty;
        FullPath = string.Empty;
        ItemType = FileSystemItemType.Folder;
        IncludeFiles = false;
        Tag = FileSystemItemType.Folder;
        _networkProvider = null!;
        _iconProvider = null!;
        _fileSystem = null!;
        _watcher = null!;
        _dispatcher = null;
        _dummyChild = this;
    }

    public FileSystemTreeItem(
        string name,
        string fullPath,
        FileSystemItemType type,
        bool includeFiles,
        bool hasSubFolders = false,
        object? tag = null,
        IShellNetworkProvider? networkProvider = null,
        IShellIconProvider? iconProvider = null,
        IWindowsFileSystemService? fileSystem = null,
        IFileSystemChangeWatcher? watcher = null)
    {
        Name = name;
        FullPath = fullPath;
        ItemType = type;
        IncludeFiles = includeFiles;
        _networkProvider = networkProvider ?? WindowsServices.ShellNetwork;
        _iconProvider = iconProvider ?? WindowsServices.ShellIcons;
        _fileSystem = fileSystem ?? WindowsServices.FileSystem;
        _watcher = watcher ?? WindowsServices.CreateFileSystemWatcher();
        _dispatcher = Application.Current?.Dispatcher;
        Tag = tag ?? (string.IsNullOrEmpty(fullPath) ? (object)type : fullPath);
        _dummyChild = new FileSystemTreeItem();

        if (hasSubFolders || type is FileSystemItemType.Drive
                                 or FileSystemItemType.ThisPC
                                 or FileSystemItemType.Desktop
                                 or FileSystemItemType.Libraries
                                 or FileSystemItemType.Network
                                 or FileSystemItemType.NetworkComputer)
        {
            Children.Add(_dummyChild);
        }

    }

    public Task LoadChildrenAsync()
    {
        if (_isDisposed) return Task.CompletedTask;
        if (_isLoaded) return Task.CompletedTask;
        if (_currentLoadTask is { IsCompleted: false }) return _currentLoadTask;

        _loadCancellation?.Dispose();
        _loadCancellation = new CancellationTokenSource();
        int version = _loadVersion;
        _currentLoadTask = LoadChildrenCoreAsync(version, _loadCancellation.Token);
        return _currentLoadTask;
    }

    public void Refresh()
    {
        _loadVersion++;
        CancelCurrentLoad();
        _isLoaded = false;
        _currentLoadTask = null;
        IsLoading = false;
        StopWatchers();

        foreach (var child in Children)
        {
            if (!ReferenceEquals(child, _dummyChild))
                child.Dispose();
        }

        Children.Clear();

        if (ItemType != FileSystemItemType.File)
            Children.Add(_dummyChild);

        if (IsExpanded)
            _ = LoadChildrenAsync();
    }

    /// <summary>Recursively collects loaded items that are explicitly checked.</summary>
    public void CollectCheckedItems(List<FileSystemTreeItem> results)
    {
        if (IsChecked == true && !ReferenceEquals(this, _dummyChild))
            results.Add(this);

        foreach (var child in Children)
        {
            if (!ReferenceEquals(child, _dummyChild) && child.IsChecked != false)
                child.CollectCheckedItems(results);
        }
    }

    /// <summary>Recursively clears check state on this item and all loaded descendants.</summary>
    public void ClearCheckedRecursively()
    {
        SetIsChecked(false, updateChildren: false, updateParent: false);
        foreach (var child in Children)
        {
            if (!ReferenceEquals(child, _dummyChild))
                child.ClearCheckedRecursively();
        }
    }

}
