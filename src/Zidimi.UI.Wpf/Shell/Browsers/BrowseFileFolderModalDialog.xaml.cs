using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Interop;
using Zidimi.UI.Wpf.Controls.ModalDialog;
using Zidimi.UI.Wpf.Controls.TreeView;
using Zidimi.UI.Wpf.Shell.Localization;
using Zidimi.Windows.Shell;

namespace Zidimi.UI.Wpf.Shell.Browsers;

/// <summary>In-window modal file/folder browser built on <see cref="ZidimiModalDialog"/>.</summary>
public class BrowseFileFolderModalDialog : ZidimiModalDialog
{
    public static readonly DependencyProperty SelectedPathProperty =
        DependencyProperty.Register(nameof(SelectedPath), typeof(string), typeof(BrowseFileFolderModalDialog),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedPathChanged));

    public static readonly DependencyProperty ShowNewFolderButtonProperty =
        DependencyProperty.Register(nameof(ShowNewFolderButton), typeof(bool), typeof(BrowseFileFolderModalDialog),
            new PropertyMetadata(true, OnShowNewFolderButtonChanged));

    public static readonly DependencyProperty NewFolderButtonVisibilityProperty =
        DependencyProperty.Register(nameof(NewFolderButtonVisibility), typeof(Visibility), typeof(BrowseFileFolderModalDialog),
            new PropertyMetadata(Visibility.Visible));

    public static readonly DependencyProperty ShowEditBoxProperty =
        DependencyProperty.Register(nameof(ShowEditBox), typeof(bool), typeof(BrowseFileFolderModalDialog),
            new PropertyMetadata(true, OnShowEditBoxChanged));

    public static readonly DependencyProperty EditBoxVisibilityProperty =
        DependencyProperty.Register(nameof(EditBoxVisibility), typeof(Visibility), typeof(BrowseFileFolderModalDialog),
            new PropertyMetadata(Visibility.Visible));

    public static readonly DependencyProperty IncludeFilesProperty =
        DependencyProperty.Register(nameof(IncludeFiles), typeof(bool), typeof(BrowseFileFolderModalDialog),
            new PropertyMetadata(true, OnIncludeFilesChanged));

    public static readonly DependencyProperty ShowCheckBoxesProperty =
        DependencyProperty.Register(nameof(ShowCheckBoxes), typeof(bool), typeof(BrowseFileFolderModalDialog),
            new PropertyMetadata(false, OnShowCheckBoxesChanged));

    public static readonly DependencyProperty CheckedPathsProperty =
        DependencyProperty.Register(nameof(CheckedPaths), typeof(ObservableCollection<string>), typeof(BrowseFileFolderModalDialog),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty CheckedCountProperty =
        DependencyProperty.Register(nameof(CheckedCount), typeof(int), typeof(BrowseFileFolderModalDialog), new PropertyMetadata(0));

    public string SelectedPath { get => (string)GetValue(SelectedPathProperty); set => SetValue(SelectedPathProperty, value); }
    public bool ShowNewFolderButton { get => (bool)GetValue(ShowNewFolderButtonProperty); set => SetValue(ShowNewFolderButtonProperty, value); }
    public Visibility NewFolderButtonVisibility { get => (Visibility)GetValue(NewFolderButtonVisibilityProperty); private set => SetValue(NewFolderButtonVisibilityProperty, value); }
    public bool ShowEditBox { get => (bool)GetValue(ShowEditBoxProperty); set => SetValue(ShowEditBoxProperty, value); }
    public Visibility EditBoxVisibility { get => (Visibility)GetValue(EditBoxVisibilityProperty); private set => SetValue(EditBoxVisibilityProperty, value); }
    public bool IncludeFiles { get => (bool)GetValue(IncludeFilesProperty); set => SetValue(IncludeFilesProperty, value); }
    public bool ShowCheckBoxes { get => (bool)GetValue(ShowCheckBoxesProperty); set => SetValue(ShowCheckBoxesProperty, value); }
    public ObservableCollection<string> CheckedPaths { get => (ObservableCollection<string>)GetValue(CheckedPathsProperty); set => SetValue(CheckedPathsProperty, value); }
    public int CheckedCount { get => (int)GetValue(CheckedCountProperty); set => SetValue(CheckedCountProperty, value); }

    public IReadOnlyList<string> ResultPaths
    {
        get
        {
            if (CheckedPaths?.Count > 0)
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
    /// Occurs when the user confirms the selection in the dialog by clicking the primary confirm button.
    /// </summary>
    public event EventHandler<IReadOnlyList<string>>? SelectionConfirmed;

    protected override void OnConfirmButtonClick(object sender, RoutedEventArgs e)
    {
        var paths = ResultPaths;
        var param = ConfirmCommandParameter ?? paths;
        if (ConfirmCommand != null && ConfirmCommand.CanExecute(param))
        {
            ConfirmCommand.Execute(param);
        }
        SelectionConfirmed?.Invoke(this, paths);
        CloseWithResult(true);
    }

    private readonly FileSystemBrowserController _browser = new();

    public ObservableCollection<FileSystemTreeItem> RootItems => _browser.RootItems;
    public IShellFolderPicker NativeFolderPicker { get; set; } = WindowsServices.ShellFolderPicker;

    private ZidimiTreeView? _treeView;
    private TextBox? _pathTextBox;
    private ButtonBase? _systemDialogButton;
    private ButtonBase? _newFolderButton;
    private ButtonBase? _refreshButton;
    private ButtonBase? _copyButton;
    private ButtonBase? _clearCheckedButton;
    private ButtonBase? _jumpPcButton;
    private ButtonBase? _jumpDesktopButton;
    private ButtonBase? _jumpNetworkButton;
    private ButtonBase? _jumpDownloadsButton;
    private ButtonBase? _jumpDocumentsButton;
    private FrameworkElement? _checkedCountBadge;
    private TextBlock? _checkedCountText;
    private bool _isCheckUpdatePending;

    static BrowseFileFolderModalDialog()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(BrowseFileFolderModalDialog),
            new FrameworkPropertyMetadata(typeof(BrowseFileFolderModalDialog)));
    }

    public BrowseFileFolderModalDialog()
    {
        Title = ShellLocalization.Get("Lng.Shell.BrowseTitle", "Browse files and folders");
        Message = ShellLocalization.Get("Lng.Shell.BrowseMessage", "Select a destination folder or file to proceed:");
        CardWidth = 640;
        CardHeight = 560;
        ConfirmText = ShellLocalization.Get("Lng.Shell.SelectItem", "Select item");
        CancelText = ShellLocalization.Get("Lng.Common.Cancel", "Cancel");
        CheckedPaths = [];
        Unloaded += (_, _) => _browser.Reset();
        LoadRootHierarchy();
    }

    public override void OnApplyTemplate()
    {
        DetachShellTemplatePartHandlers();
        base.OnApplyTemplate();

        _treeView = GetTemplateChild("PART_TreeView") as ZidimiTreeView;
        _pathTextBox = GetTemplateChild("PART_PathTextBox") as TextBox;
        _systemDialogButton = GetTemplateChild("PART_SystemDialogButton") as ButtonBase;
        _newFolderButton = GetTemplateChild("PART_NewFolderButton") as ButtonBase;
        _refreshButton = GetTemplateChild("PART_RefreshButton") as ButtonBase;
        _copyButton = GetTemplateChild("PART_CopyPathButton") as ButtonBase;
        _clearCheckedButton = GetTemplateChild("PART_ClearCheckedButton") as ButtonBase;
        _jumpPcButton = GetTemplateChild("PART_JumpPC") as ButtonBase;
        _jumpDesktopButton = GetTemplateChild("PART_JumpDesktop") as ButtonBase;
        _jumpNetworkButton = GetTemplateChild("PART_JumpNetwork") as ButtonBase;
        _jumpDownloadsButton = GetTemplateChild("PART_JumpDownloads") as ButtonBase;
        _jumpDocumentsButton = GetTemplateChild("PART_JumpDocuments") as ButtonBase;
        _checkedCountBadge = GetTemplateChild("PART_CheckedCountBadge") as FrameworkElement;
        _checkedCountText = GetTemplateChild("PART_CheckedCountText") as TextBlock;

        AttachShellTemplatePartHandlers();
        UpdateCheckedState();

        if (WindowsServices.FileSystem.GetPathKind(SelectedPath) != WindowsPathKind.Missing)
            FileSystemBrowserUiHelpers.RunAsync(() => JumpToPathAsync(SelectedPath));
    }

    private static void OnSelectedPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not BrowseFileFolderModalDialog dialog || !dialog.IsLoaded)
            return;

        if (e.NewValue is string path && WindowsServices.FileSystem.GetPathKind(path) != WindowsPathKind.Missing)
            FileSystemBrowserUiHelpers.RunAsync(() => dialog.JumpToPathSafelyAsync(path));
    }

    private async Task JumpToPathSafelyAsync(string path)
    {
        try
        {
            await JumpToPathAsync(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            // Navigation is best-effort; the selected path remains visible even when the location disappears.
        }
    }

    private static void OnShowCheckBoxesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dialog = (BrowseFileFolderModalDialog)d;
        if ((bool)e.NewValue == false)
            dialog.ClearChecked();
        else
            dialog.UpdateCheckedState();
    }

    private static void OnShowNewFolderButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((BrowseFileFolderModalDialog)d).NewFolderButtonVisibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;

    private static void OnShowEditBoxChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((BrowseFileFolderModalDialog)d).EditBoxVisibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;

    private static void OnIncludeFilesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dialog = (BrowseFileFolderModalDialog)d;
        if (dialog.CheckedPaths != null)
            FileSystemBrowserUiHelpers.RunAsync(dialog.RefreshTreeAsync);
    }

    public void LoadRootHierarchy()
    {
        _browser.LoadRootHierarchy(IncludeFiles);
        foreach (var root in RootItems)
            root.CheckChanged += OnItemCheckChanged;
        UpdateCheckedState();
    }

    public void UpdateCheckedState()
    {
        if (CheckedPaths == null) return;

        var checkedList = _browser.GetCheckedPaths();
        CheckedPaths.Clear();
        foreach (var path in checkedList) CheckedPaths.Add(path);

        CheckedCount = CheckedPaths.Count;
        if (_checkedCountBadge != null)
            _checkedCountBadge.Visibility = (ShowCheckBoxes && CheckedCount > 0) ? Visibility.Visible : Visibility.Collapsed;
        if (_clearCheckedButton != null)
            _clearCheckedButton.Visibility = (ShowCheckBoxes && CheckedCount > 0) ? Visibility.Visible : Visibility.Collapsed;

        if (ShowCheckBoxes && CheckedCount > 0)
        {
            if (_checkedCountText != null)
            {
                _checkedCountText.Text = CheckedCount == 1
                    ? ShellLocalization.Get("Lng.Shell.OneItemChecked", "1 item checked")
                    : ShellLocalization.Format("Lng.Shell.ItemsChecked", "{0} items checked", CheckedCount);
            }

            SelectedPath = string.Join("; ", CheckedPaths);
        }
        else if (_treeView?.SelectedItem is FileSystemTreeItem { FullPath.Length: > 0 } selectedItem)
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

    private void AttachShellTemplatePartHandlers()
    {
        if (_treeView != null)
        {
            _treeView.SelectedItemChanged += OnTreeViewSelectedItemChanged;
            _treeView.KeyDown += OnTreeViewKeyDown;
            _treeView.MouseRightButtonUp += OnTreeViewMouseRightButtonUp;
        }
        if (_systemDialogButton != null) _systemDialogButton.Click += OnSystemDialogButtonClick;
        if (_newFolderButton != null) _newFolderButton.Click += OnNewFolderButtonClick;
        if (_refreshButton != null) _refreshButton.Click += OnRefreshButtonClick;
        if (_copyButton != null) _copyButton.Click += OnCopyButtonClick;
        if (_clearCheckedButton != null) _clearCheckedButton.Click += OnClearCheckedButtonClick;
        if (_jumpPcButton != null) _jumpPcButton.Click += OnJumpPcButtonClick;
        if (_jumpDesktopButton != null) _jumpDesktopButton.Click += OnJumpDesktopButtonClick;
        if (_jumpNetworkButton != null) _jumpNetworkButton.Click += OnJumpNetworkButtonClick;
        if (_jumpDownloadsButton != null) _jumpDownloadsButton.Click += OnJumpDownloadsButtonClick;
        if (_jumpDocumentsButton != null) _jumpDocumentsButton.Click += OnJumpDocumentsButtonClick;
    }

    private void DetachShellTemplatePartHandlers()
    {
        if (_treeView != null)
        {
            _treeView.SelectedItemChanged -= OnTreeViewSelectedItemChanged;
            _treeView.KeyDown -= OnTreeViewKeyDown;
            _treeView.MouseRightButtonUp -= OnTreeViewMouseRightButtonUp;
        }
        if (_systemDialogButton != null) _systemDialogButton.Click -= OnSystemDialogButtonClick;
        if (_newFolderButton != null) _newFolderButton.Click -= OnNewFolderButtonClick;
        if (_refreshButton != null) _refreshButton.Click -= OnRefreshButtonClick;
        if (_copyButton != null) _copyButton.Click -= OnCopyButtonClick;
        if (_clearCheckedButton != null) _clearCheckedButton.Click -= OnClearCheckedButtonClick;
        if (_jumpPcButton != null) _jumpPcButton.Click -= OnJumpPcButtonClick;
        if (_jumpDesktopButton != null) _jumpDesktopButton.Click -= OnJumpDesktopButtonClick;
        if (_jumpNetworkButton != null) _jumpNetworkButton.Click -= OnJumpNetworkButtonClick;
        if (_jumpDownloadsButton != null) _jumpDownloadsButton.Click -= OnJumpDownloadsButtonClick;
        if (_jumpDocumentsButton != null) _jumpDocumentsButton.Click -= OnJumpDocumentsButtonClick;
    }

    private void OnTreeViewSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (e.NewValue is FileSystemTreeItem { FullPath.Length: > 0 } item)
        {
            if (CheckedCount == 0)
                SelectedPath = item.FullPath;
        }
    }

    private void OnTreeViewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        var hit = e.OriginalSource as DependencyObject;
        var treeViewItem = FileSystemBrowserUiHelpers.FindAncestor<TreeViewItem>(hit);
        if (treeViewItem?.DataContext is FileSystemTreeItem { FullPath.Length: > 0 } item)
        {
            treeViewItem.IsSelected = true;
            SelectedPath = item.FullPath;

            var window = Window.GetWindow(this);
            if (window != null)
            {
                var screenPoint = PointToScreen(e.GetPosition(this));
                var hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    if (ShellContextMenu.ShowForPath(item.FullPath, (int)screenPoint.X, (int)screenPoint.Y, hwnd))
                    {
                        e.Handled = true;
                    }
                }
            }
        }
    }

    private void OnTreeViewKeyDown(object sender, KeyEventArgs e)
    {
        if (!ShowCheckBoxes || e.Key != Key.Space || _treeView?.SelectedItem is not FileSystemTreeItem item) return;
        item.IsChecked = item.IsChecked != true;
        e.Handled = true;
    }

    private void OnSystemDialogButtonClick(object sender, RoutedEventArgs e)
    {
        IntPtr ownerHandle = IntPtr.Zero;
        if (Window.GetWindow(this) is Window parentWindow)
            ownerHandle = new WindowInteropHelper(parentWindow).Handle;

        string? selected = NativeFolderPicker.Browse(
            ownerHandle,
            Message,
            SelectedPath,
            IncludeFiles,
            ShowNewFolderButton);

        if (selected is null || string.IsNullOrEmpty(selected)) return;
        SelectedPath = selected;
        CloseWithResult(true);
    }

    private void OnNewFolderButtonClick(object sender, RoutedEventArgs e) => FileSystemBrowserUiHelpers.RunAsync(CreateNewFolderInSelectionAsync);
    private void OnRefreshButtonClick(object sender, RoutedEventArgs e) => FileSystemBrowserUiHelpers.RunAsync(RefreshTreeAsync);
    private void OnCopyButtonClick(object sender, RoutedEventArgs e) => FileSystemBrowserUiHelpers.CopySelectionToClipboard(CheckedPaths, SelectedPath);
    private void OnClearCheckedButtonClick(object sender, RoutedEventArgs e) => ClearChecked();
    private void OnJumpPcButtonClick(object sender, RoutedEventArgs e) => FileSystemBrowserUiHelpers.RunAsync(JumpToThisPcAsync);
    private void OnJumpDesktopButtonClick(object sender, RoutedEventArgs e) => FileSystemBrowserUiHelpers.RunAsync(() => JumpToPathAsync(WindowsServices.FileSystem.GetKnownFolderPath(WindowsKnownFolder.Desktop) ?? string.Empty));
    private void OnJumpNetworkButtonClick(object sender, RoutedEventArgs e) => FileSystemBrowserUiHelpers.RunAsync(JumpToNetworkAsync);
    private void OnJumpDownloadsButtonClick(object sender, RoutedEventArgs e) => FileSystemBrowserUiHelpers.RunAsync(() => JumpToPathAsync(WindowsServices.FileSystem.GetKnownFolderPath(WindowsKnownFolder.Downloads) ?? string.Empty));
    private void OnJumpDocumentsButtonClick(object sender, RoutedEventArgs e) => FileSystemBrowserUiHelpers.RunAsync(() => JumpToPathAsync(WindowsServices.FileSystem.GetKnownFolderPath(WindowsKnownFolder.Documents) ?? string.Empty));

    private void OnItemCheckChanged(object? sender, EventArgs e)
    {
        if (_isCheckUpdatePending) return;
        _isCheckUpdatePending = true;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            _isCheckUpdatePending = false;
            UpdateCheckedState();
        }), System.Windows.Threading.DispatcherPriority.Background);
    }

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
        if (_treeView == null) return;
        Dispatcher.BeginInvoke(new Action(() => FileSystemBrowserUiHelpers.FindSelectedContainer(_treeView)?.BringIntoView()),
            System.Windows.Threading.DispatcherPriority.Loaded);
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

    public async Task<string?> ShowAsync(string? initialPath = null)
    {
        if (initialPath is not null
            && !string.IsNullOrEmpty(initialPath)
            && WindowsServices.FileSystem.GetPathKind(initialPath) != WindowsPathKind.Missing)
        {
            SelectedPath = initialPath;
            if (_treeView != null) await JumpToPathAsync(initialPath);
        }

        bool confirmed = await base.ShowAsync();
        return confirmed ? SelectedPath : null;
    }

    public async Task<IReadOnlyList<string>> ShowMultiAsync(string? initialPath = null)
    {
        ShowCheckBoxes = true;
        if (initialPath is not null
            && !string.IsNullOrEmpty(initialPath)
            && WindowsServices.FileSystem.GetPathKind(initialPath) != WindowsPathKind.Missing)
        {
            SelectedPath = initialPath;
            if (_treeView != null) await JumpToPathAsync(initialPath);
        }

        bool confirmed = await base.ShowAsync();
        return confirmed ? ResultPaths : Array.Empty<string>();
    }
}
