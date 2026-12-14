using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Interop;
using Zidimi.UI.Wpf.Controls.Window;
using Zidimi.UI.Wpf.Shell.Localization;
using Zidimi.Windows.Shell;

namespace Zidimi.UI.Wpf.Shell.Browsers;

/// <summary>
/// Standalone theme-aware dialog for browsing files and folders.
/// Supports single selection, tri-state multi-selection and real quick navigation.
/// </summary>
public partial class BrowseFileFolderDialog : ZidimiWindow
{
    public static readonly DependencyProperty SelectedPathProperty =
        DependencyProperty.Register(nameof(SelectedPath), typeof(string), typeof(BrowseFileFolderDialog),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(nameof(Message), typeof(string), typeof(BrowseFileFolderDialog),
            new PropertyMetadata("Select a destination folder or file to proceed:"));

    public static readonly DependencyProperty ShowNewFolderButtonProperty =
        DependencyProperty.Register(nameof(ShowNewFolderButton), typeof(bool), typeof(BrowseFileFolderDialog),
            new PropertyMetadata(true, OnShowNewFolderButtonChanged));

    public static readonly DependencyProperty NewFolderButtonVisibilityProperty =
        DependencyProperty.Register(nameof(NewFolderButtonVisibility), typeof(Visibility), typeof(BrowseFileFolderDialog),
            new PropertyMetadata(Visibility.Visible));

    public static readonly DependencyProperty ShowEditBoxProperty =
        DependencyProperty.Register(nameof(ShowEditBox), typeof(bool), typeof(BrowseFileFolderDialog),
            new PropertyMetadata(true, OnShowEditBoxChanged));

    public static readonly DependencyProperty EditBoxVisibilityProperty =
        DependencyProperty.Register(nameof(EditBoxVisibility), typeof(Visibility), typeof(BrowseFileFolderDialog),
            new PropertyMetadata(Visibility.Visible));

    public static readonly DependencyProperty IncludeFilesProperty =
        DependencyProperty.Register(nameof(IncludeFiles), typeof(bool), typeof(BrowseFileFolderDialog),
            new PropertyMetadata(true, OnIncludeFilesChanged));

    public static readonly DependencyProperty ShowCheckBoxesProperty =
        DependencyProperty.Register(nameof(ShowCheckBoxes), typeof(bool), typeof(BrowseFileFolderDialog),
            new PropertyMetadata(false, OnShowCheckBoxesChanged));

    public static readonly DependencyProperty CheckedPathsProperty =
        DependencyProperty.Register(nameof(CheckedPaths), typeof(ObservableCollection<string>), typeof(BrowseFileFolderDialog),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty CheckedCountProperty =
        DependencyProperty.Register(nameof(CheckedCount), typeof(int), typeof(BrowseFileFolderDialog), new PropertyMetadata(0));

    public static readonly DependencyProperty ConfirmTextProperty =
        DependencyProperty.Register(nameof(ConfirmText), typeof(string), typeof(BrowseFileFolderDialog), new PropertyMetadata("Select Item"));

    public static readonly DependencyProperty CancelTextProperty =
        DependencyProperty.Register(nameof(CancelText), typeof(string), typeof(BrowseFileFolderDialog), new PropertyMetadata("Cancel"));

    public string SelectedPath { get => (string)GetValue(SelectedPathProperty); set => SetValue(SelectedPathProperty, value); }
    public string Message { get => (string)GetValue(MessageProperty); set => SetValue(MessageProperty, value); }
    public bool ShowNewFolderButton { get => (bool)GetValue(ShowNewFolderButtonProperty); set => SetValue(ShowNewFolderButtonProperty, value); }
    public Visibility NewFolderButtonVisibility { get => (Visibility)GetValue(NewFolderButtonVisibilityProperty); private set => SetValue(NewFolderButtonVisibilityProperty, value); }
    public bool ShowEditBox { get => (bool)GetValue(ShowEditBoxProperty); set => SetValue(ShowEditBoxProperty, value); }
    public Visibility EditBoxVisibility { get => (Visibility)GetValue(EditBoxVisibilityProperty); private set => SetValue(EditBoxVisibilityProperty, value); }
    public bool IncludeFiles { get => (bool)GetValue(IncludeFilesProperty); set => SetValue(IncludeFilesProperty, value); }
    public bool ShowCheckBoxes { get => (bool)GetValue(ShowCheckBoxesProperty); set => SetValue(ShowCheckBoxesProperty, value); }
    public ObservableCollection<string> CheckedPaths { get => (ObservableCollection<string>)GetValue(CheckedPathsProperty); set => SetValue(CheckedPathsProperty, value); }
    public int CheckedCount { get => (int)GetValue(CheckedCountProperty); set => SetValue(CheckedCountProperty, value); }
    public string ConfirmText { get => (string)GetValue(ConfirmTextProperty); set => SetValue(ConfirmTextProperty, value); }
    public string CancelText { get => (string)GetValue(CancelTextProperty); set => SetValue(CancelTextProperty, value); }

    public IReadOnlyList<string> ResultPaths
    {
        get
        {
            if (CheckedPaths.Count > 0)
                return CheckedPaths.ToList();

            if (string.IsNullOrWhiteSpace(SelectedPath))
                return [];

            if (SelectedPath.Contains(';'))
            {
                return SelectedPath.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(part => part.Trim())
                    .Where(part => part.Length > 0)
                    .ToList();
            }

            return [SelectedPath];
        }
    }

    public IReadOnlyList<string> SelectedPaths => ResultPaths;

    /// <summary>
    /// Occurs when the user confirms the selection in the dialog.
    /// </summary>
    public event EventHandler<IReadOnlyList<string>>? SelectionConfirmed;

    private readonly FileSystemBrowserController _browser = new();

    public ObservableCollection<FileSystemTreeItem> RootItems => _browser.RootItems;

    private bool _isCheckUpdatePending;

    public BrowseFileFolderDialog()
    {
        InitializeComponent();
        CheckedPaths = [];
        DataContext = this;

        Title = ShellLocalization.Get("Lng.Shell.BrowseTitle", "Browse files and folders");
        Message = ShellLocalization.Get("Lng.Shell.BrowseMessage", "Select a destination folder or file to proceed:");
        ConfirmText = ShellLocalization.Get("Lng.Shell.SelectItem", "Select item");
        CancelText = ShellLocalization.Get("Lng.Common.Cancel", "Cancel");

        WireEvents();
        LoadRootHierarchy();
    }

    private void WireEvents()
    {
        PART_TreeView.SelectedItemChanged += OnTreeViewSelectedItemChanged;
        PART_TreeView.KeyDown += OnTreeViewKeyDown;
        PART_TreeView.MouseRightButtonUp += OnTreeViewMouseRightButtonUp;
        PART_ClearCheckedButton.Click += (_, _) => ClearChecked();
        PART_NewFolderButton.Click += (_, _) => FileSystemBrowserUiHelpers.RunAsync(CreateNewFolderInSelectionAsync);
        PART_RefreshButton.Click += (_, _) => FileSystemBrowserUiHelpers.RunAsync(RefreshTreeAsync);
        PART_CopyPathButton.Click += (_, _) => FileSystemBrowserUiHelpers.CopySelectionToClipboard(CheckedPaths, SelectedPath);
        PART_JumpPC.Click += (_, _) => FileSystemBrowserUiHelpers.RunAsync(JumpToThisPcAsync);
        PART_JumpDesktop.Click += (_, _) => FileSystemBrowserUiHelpers.RunAsync(() => JumpToPathAsync(WindowsServices.FileSystem.GetKnownFolderPath(WindowsKnownFolder.Desktop) ?? string.Empty));
        PART_JumpNetwork.Click += (_, _) => FileSystemBrowserUiHelpers.RunAsync(JumpToNetworkAsync);
        PART_JumpDownloads.Click += (_, _) => FileSystemBrowserUiHelpers.RunAsync(() => JumpToPathAsync(WindowsServices.FileSystem.GetKnownFolderPath(WindowsKnownFolder.Downloads) ?? string.Empty));
        PART_JumpDocuments.Click += (_, _) => FileSystemBrowserUiHelpers.RunAsync(() => JumpToPathAsync(WindowsServices.FileSystem.GetKnownFolderPath(WindowsKnownFolder.Documents) ?? string.Empty));
        PART_ConfirmButton.Click += (_, _) =>
        {
            SelectionConfirmed?.Invoke(this, ResultPaths);
            DialogResult = true;
            Close();
        };
        PART_CancelButton.Click += (_, _) => { DialogResult = false; Close(); };
        Loaded += OnDialogLoaded;
        Closed += (_, _) => DisposeTree();
    }

    private void OnTreeViewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        var hit = e.OriginalSource as DependencyObject;
        var treeViewItem = FileSystemBrowserUiHelpers.FindAncestor<TreeViewItem>(hit);
        if (treeViewItem?.DataContext is FileSystemTreeItem { FullPath.Length: > 0 } item)
        {
            treeViewItem.IsSelected = true;
            SelectedPath = item.FullPath;

            var screenPoint = PointToScreen(e.GetPosition(this));
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                if (ShellContextMenu.ShowForPath(item.FullPath, (int)screenPoint.X, (int)screenPoint.Y, hwnd))
                {
                    e.Handled = true;
                }
            }
        }
    }

    private void OnDialogLoaded(object sender, RoutedEventArgs e)
    {
        UpdateCheckedState();
        if (WindowsServices.FileSystem.GetPathKind(SelectedPath) != WindowsPathKind.Missing && PART_TreeView.SelectedItem == null)
            FileSystemBrowserUiHelpers.RunAsync(() => JumpToPathAsync(SelectedPath));
    }

    private void OnTreeViewSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is FileSystemTreeItem { FullPath.Length: > 0 } item)
        {
            if (CheckedCount == 0)
                SelectedPath = item.FullPath;
        }
    }

    private void OnTreeViewKeyDown(object sender, KeyEventArgs e)
    {
        if (!ShowCheckBoxes || e.Key != Key.Space || PART_TreeView.SelectedItem is not FileSystemTreeItem item) return;
        item.IsChecked = item.IsChecked != true;
        e.Handled = true;
    }

    private static void OnShowCheckBoxesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dialog = (BrowseFileFolderDialog)d;
        if ((bool)e.NewValue == false)
            dialog.ClearChecked();
        else
            dialog.UpdateCheckedState();
    }

    private static void OnShowNewFolderButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((BrowseFileFolderDialog)d).NewFolderButtonVisibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;

    private static void OnShowEditBoxChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((BrowseFileFolderDialog)d).EditBoxVisibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;

    private static void OnIncludeFilesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dialog = (BrowseFileFolderDialog)d;
        if (dialog.IsInitialized)
            FileSystemBrowserUiHelpers.RunAsync(dialog.RefreshTreeAsync);
    }

    public void LoadRootHierarchy()
    {
        _browser.LoadRootHierarchy(IncludeFiles);
        foreach (var root in RootItems)
            root.CheckChanged += OnItemCheckChanged;
        UpdateCheckedState();
    }

    private void OnItemCheckChanged(object? sender, EventArgs e)
    {
        if (_isCheckUpdatePending) return;
        _isCheckUpdatePending = true;

        Dispatcher.BeginInvoke(new Action(() =>
        {
            _isCheckUpdatePending = false;
            if (!IsVisible && !IsLoaded) return;
            UpdateCheckedState();
        }), System.Windows.Threading.DispatcherPriority.Background);
    }

    public void UpdateCheckedState()
    {
        var checkedList = _browser.GetCheckedPaths();
        CheckedPaths.Clear();
        foreach (var path in checkedList) CheckedPaths.Add(path);

        CheckedCount = CheckedPaths.Count;
        PART_CheckedCountBadge.Visibility = (ShowCheckBoxes && CheckedCount > 0) ? Visibility.Visible : Visibility.Collapsed;
        PART_ClearCheckedButton.Visibility = (ShowCheckBoxes && CheckedCount > 0) ? Visibility.Visible : Visibility.Collapsed;

        if (ShowCheckBoxes && CheckedCount > 0)
        {
            PART_CheckedCountText.Text = CheckedCount == 1
                ? ShellLocalization.Get("Lng.Shell.OneItemChecked", "1 item checked")
                : ShellLocalization.Format("Lng.Shell.ItemsChecked", "{0} items checked", CheckedCount);

            SelectedPath = string.Join("; ", CheckedPaths);
        }
        else if (PART_TreeView.SelectedItem is FileSystemTreeItem { FullPath.Length: > 0 } selectedItem)
        {
            SelectedPath = selectedItem.FullPath;
        }
        else if (SelectedPath?.Contains(';') == true)
        {
            SelectedPath = string.Empty;
        }
    }

    public void ClearChecked()
    {
        _browser.ClearChecked();
        UpdateCheckedState();
    }

    public List<FileSystemTreeItem> GetCheckedItems() => _browser.GetCheckedItems();

    private async Task RefreshTreeAsync()
    {
        var pathToRestore = SelectedPath;
        var item = await _browser.RefreshAsync(pathToRestore, IncludeFiles);
        UpdateCheckedState();
        if (item != null)
        {
            if (!string.IsNullOrWhiteSpace(item.FullPath)) SelectedPath = item.FullPath;
            BringSelectedItemIntoView();
        }
    }

    private Task JumpToPathAsync(string path) => JumpToPathCoreAsync(path);

    private async Task JumpToPathCoreAsync(string path)
    {
        var item = await _browser.NavigateToPathAsync(path);
        if (item == null) return;
        if (!string.IsNullOrWhiteSpace(item.FullPath)) SelectedPath = item.FullPath;
        BringSelectedItemIntoView();
    }

    private async Task JumpToThisPcAsync()
    {
        var item = await _browser.NavigateToThisPcAsync();
        if (item != null) BringSelectedItemIntoView();
    }

    private async Task JumpToNetworkAsync()
    {
        var item = await _browser.NavigateToNetworkAsync();
        if (item != null) BringSelectedItemIntoView();
    }

    private void DisposeTree() => _browser.Dispose();

    private void BringSelectedItemIntoView()
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            FileSystemBrowserUiHelpers.FindSelectedContainer(PART_TreeView)?.BringIntoView();
        }), System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private async Task CreateNewFolderInSelectionAsync()
    {
        try
        {
            string newPath = _browser.CreateUniqueFolder(
                SelectedPath,
                ShellLocalization.Get("Lng.Shell.NewFolder", "New Folder"));
            SelectedPath = newPath;
            LoadRootHierarchy();
            await JumpToPathAsync(newPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            FileSystemBrowserUiHelpers.ShowShellError(ShellLocalization.Format("Lng.Shell.CreateFolderFailed", "Failed to create folder: {0}", exception.Message));
        }
    }

    public static string? Show(
        Window? owner = null,
        string title = "Browse For Folder",
        string message = "Select a destination folder or file to proceed:",
        string? initialPath = null,
        bool includeFiles = true,
        bool showNewFolderButton = true,
        bool showCheckBoxes = false)
    {
        var dialog = new BrowseFileFolderDialog
        {
            Title = title,
            Message = message,
            IncludeFiles = includeFiles,
            ShowNewFolderButton = showNewFolderButton,
            ShowCheckBoxes = showCheckBoxes
        };

        if (owner != null) dialog.Owner = owner;
        if (initialPath is not null
            && !string.IsNullOrEmpty(initialPath)
            && WindowsServices.FileSystem.GetPathKind(initialPath) != WindowsPathKind.Missing)
            dialog.SelectedPath = initialPath;

        return dialog.ShowDialog() == true ? dialog.SelectedPath : null;
    }

    public static IReadOnlyList<string> ShowMulti(
        Window? owner = null,
        string title = "Select Items",
        string message = "Select one or more destination folders or files to proceed:",
        string? initialPath = null,
        bool includeFiles = true,
        bool showNewFolderButton = true)
    {
        var dialog = new BrowseFileFolderDialog
        {
            Title = title,
            Message = message,
            IncludeFiles = includeFiles,
            ShowNewFolderButton = showNewFolderButton,
            ShowCheckBoxes = true
        };

        if (owner != null) dialog.Owner = owner;
        if (initialPath is not null
            && !string.IsNullOrEmpty(initialPath)
            && WindowsServices.FileSystem.GetPathKind(initialPath) != WindowsPathKind.Missing)
            dialog.SelectedPath = initialPath;

        return dialog.ShowDialog() == true ? dialog.ResultPaths : Array.Empty<string>();
    }
}
