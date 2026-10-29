using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Zidimi.UI.Wpf.Controls.Button;
using Zidimi.UI.Wpf.Controls.SegmentedControl;
using Zidimi.UI.Wpf.Controls.ToastPopup;

namespace Zidimi.Gallery.Pages;

public class DisplayIconItem : INotifyPropertyChanged
{
    private bool _isGridMode = true;
    private string _viewMode = "Grid";
    private string _density = "Comfortable";

    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string Variant { get; set; } = "Outline"; // "Outline", "Filled", or "Standard"
    public Geometry? Geometry { get; set; }
    public string? OppositeKey { get; set; }
    public Geometry? OppositeGeometry { get; set; }
    public bool HasOppositeVariant => !string.IsNullOrEmpty(OppositeKey) && OppositeGeometry != null;
    public string OutlineKey { get; set; } = string.Empty;
    public Geometry? OutlineGeometry { get; set; }
    public string FilledKey { get; set; } = string.Empty;
    public Geometry? FilledGeometry { get; set; }

    public bool IsGridMode
    {
        get => _isGridMode;
        set { _isGridMode = value; OnPropertyChanged(); }
    }

    public string ViewMode
    {
        get => _viewMode;
        set { _viewMode = value; OnPropertyChanged(); UpdateLayout(); }
    }

    public string Density
    {
        get => _density;
        set { _density = value; OnPropertyChanged(); UpdateLayout(); }
    }

    public double TileWidth => ViewMode == "List" ? double.NaN : GetTileWidth();
    public double TileHeight => ViewMode == "List" ? double.NaN : GetTileHeight();
    public double IconSize => ViewMode == "List" ? 20 : GetIconSize();
    public bool ShowVariantBadge => Variant != "Standard" && ViewMode == "Grid";

    private double GetTileWidth() => Density switch
    {
        "Compact" => 100,
        "Comfortable" => 120,
        "Spacious" => 140,
        _ => 120
    };

    private double GetTileHeight() => Density switch
    {
        "Compact" => 75,
        "Comfortable" => 90,
        "Spacious" => 105,
        _ => 90
    };

    private double GetIconSize() => Density switch
    {
        "Compact" => 20,
        "Comfortable" => 24,
        "Spacious" => 28,
        _ => 24
    };

    private void UpdateLayout()
    {
        OnPropertyChanged(nameof(TileWidth));
        OnPropertyChanged(nameof(TileHeight));
        OnPropertyChanged(nameof(IconSize));
        OnPropertyChanged(nameof(ShowVariantBadge));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public partial class IconsPage : UserControl
{
    private readonly List<DisplayIconItem> _allDisplayItems = [];
    public ObservableCollection<DisplayIconItem> FilteredItems { get; } = [];

    private string _selectedCategory = "All";
    private int _selectedVariantIndex = 0; // 0: All, 1: Outline, 2: Filled
    private string _currentSearch = string.Empty;
    private bool _isInitialized;
    private string _currentViewMode = "Grid";
    private string _currentDensity = "Comfortable";

    private DisplayIconItem? _activeModalIcon;

    public IconsPage()
    {
        InitializeComponent();
        IconsItemsControl.ItemsSource = FilteredItems;
        IconsListView.ItemsSource = FilteredItems;

        Loaded += OnIconsPageLoaded;
        KeyDown += OnKeyDown;
    }

    private async void OnIconsPageLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnIconsPageLoaded;
        await LoadIconsCatalogAsync();
        BuildCategoryPills();
        _isInitialized = true;
        ApplyFilter();
        UpdateSubtitle();

        // Hide loading overlay, show content
        LoadingOverlay.Visibility = Visibility.Collapsed;
        MainScrollViewer.Visibility = Visibility.Visible;
    }

    private async Task LoadIconsCatalogAsync()
    {
        // Step 1: Quick UI-thread work - load ResourceDictionary and extract keys only
        var (allKeys, iconsDict) = await Task.Run(() => ExtractIconKeys());

        if (allKeys.Count == 0) return;

        // Step 2: Heavy string parsing & categorization on background thread
        var parsedData = await Task.Run(() => ParseAndCategorizeKeys(allKeys));

        // Step 3: Back on UI thread - retrieve & freeze geometries
        var displayItems = await RetrieveAndFreezeGeometriesAsync(parsedData, iconsDict);

        // Step 4: Populate collection
        _allDisplayItems.Clear();
        _allDisplayItems.AddRange(displayItems);
    }

    // Runs on background thread - extracts keys from ResourceDictionary (must be on UI thread, so we do it via Dispatcher)
    private (List<string> keys, ResourceDictionary? dict) ExtractIconKeys()
    {
        ResourceDictionary? iconsDict = null;
        try
        {
            // This MUST run on UI thread - use Dispatcher.Invoke
            iconsDict = Application.Current.Dispatcher.Invoke(() =>
            {
                var dict = new ResourceDictionary
                {
                    Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Icons.xaml", UriKind.Absolute)
                };
                return dict;
            });
        }
        catch
        {
            iconsDict = Application.Current.Dispatcher.Invoke(() => Application.Current.Resources);
        }

        if (iconsDict == null) return ([], null);

        var allKeys = new List<string>();
        // Keys collection access must be on UI thread
        var keys = Application.Current.Dispatcher.Invoke(() =>
        {
            var keyList = new List<string>();
            foreach (var keyObj in iconsDict.Keys)
            {
                if (keyObj is string key && key.StartsWith("Icon."))
                {
                    keyList.Add(key);
                }
            }
            return keyList;
        });

        keys.Sort();
        return (keys, iconsDict);
    }

    // Pure background work - no UI thread dependencies
    private ParsedIconData ParseAndCategorizeKeys(List<string> allKeys)
    {
        // 3. Map paired bases (keys ending with .Outline and .Filled)
        var pairedBases = new Dictionary<string, (string? outlineKey, string? filledKey)>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in allKeys)
        {
            if (key.EndsWith(".Outline", StringComparison.OrdinalIgnoreCase))
            {
                var baseKey = key.Substring(0, key.Length - 8);
                pairedBases.TryGetValue(baseKey, out var existing);
                pairedBases[baseKey] = (key, existing.filledKey);
            }
            else if (key.EndsWith(".Filled", StringComparison.OrdinalIgnoreCase))
            {
                var baseKey = key.Substring(0, key.Length - 7);
                pairedBases.TryGetValue(baseKey, out var existing);
                pairedBases[baseKey] = (existing.outlineKey, key);
            }
        }

        // 4. Filter standalone keys
        var standaloneKeys = new List<string>();
        foreach (var key in allKeys)
        {
            if (!key.EndsWith(".Outline", StringComparison.OrdinalIgnoreCase) &&
                !key.EndsWith(".Filled", StringComparison.OrdinalIgnoreCase))
            {
                if (!pairedBases.ContainsKey(key))
                {
                    standaloneKeys.Add(key);
                }
            }
        }

        // 5. Build paired icon metadata (without geometries)
        var pairedItems = new List<IconMetadata>();
        foreach (var kvp in pairedBases)
        {
            var baseKey = kvp.Key;
            var (outlineKey, filledKey) = kvp.Value;

            var (name, category) = ParseIconNameAndCategory(baseKey);

            if (outlineKey != null)
            {
                pairedItems.Add(new IconMetadata
                {
                    Name = name,
                    Category = category,
                    Key = outlineKey,
                    Variant = "Outline",
                    OppositeKey = filledKey,
                    OutlineKey = outlineKey,
                    FilledKey = filledKey ?? string.Empty
                });
            }

            if (filledKey != null)
            {
                pairedItems.Add(new IconMetadata
                {
                    Name = name,
                    Category = category,
                    Key = filledKey,
                    Variant = "Filled",
                    OppositeKey = outlineKey,
                    OutlineKey = outlineKey ?? string.Empty,
                    FilledKey = filledKey
                });
            }
        }

        // 6. Build standalone icon metadata
        var standaloneItems = new List<IconMetadata>();
        foreach (var key in standaloneKeys)
        {
            var (name, category) = ParseIconNameAndCategory(key);
            standaloneItems.Add(new IconMetadata
            {
                Name = name,
                Category = category,
                Key = key,
                Variant = "Standard",
                OppositeKey = null,
                OutlineKey = key,
                FilledKey = string.Empty
            });
        }

        return new ParsedIconData
        {
            PairedItems = pairedItems,
            StandaloneItems = standaloneItems
        };
    }

    // Runs on UI thread - retrieves geometries and freezes them for cross-thread safety
    private async Task<List<DisplayIconItem>> RetrieveAndFreezeGeometriesAsync(ParsedIconData parsedData, ResourceDictionary? iconsDict)
    {
        var result = new List<DisplayIconItem>();

        // Retrieve paired geometries
        foreach (var meta in parsedData.PairedItems)
        {
            var outlineGeom = await Application.Current.Dispatcher.InvokeAsync(() =>
                GetFrozenGeometry(meta.OutlineKey, iconsDict)).Task.ConfigureAwait(true);

            var filledGeom = await Application.Current.Dispatcher.InvokeAsync(() =>
                GetFrozenGeometry(meta.FilledKey, iconsDict)).Task.ConfigureAwait(true);

            if (outlineGeom != null && meta.Variant == "Outline")
            {
                result.Add(new DisplayIconItem
                {
                    Name = meta.Name,
                    Category = meta.Category,
                    Key = meta.Key,
                    Variant = "Outline",
                    Geometry = outlineGeom,
                    OppositeKey = meta.OppositeKey,
                    OppositeGeometry = filledGeom,
                    OutlineKey = meta.OutlineKey,
                    OutlineGeometry = outlineGeom,
                    FilledKey = meta.FilledKey,
                    FilledGeometry = filledGeom
                });
            }

            if (filledGeom != null && meta.Variant == "Filled")
            {
                result.Add(new DisplayIconItem
                {
                    Name = meta.Name,
                    Category = meta.Category,
                    Key = meta.Key,
                    Variant = "Filled",
                    Geometry = filledGeom,
                    OppositeKey = meta.OppositeKey,
                    OppositeGeometry = outlineGeom,
                    OutlineKey = meta.OutlineKey,
                    OutlineGeometry = outlineGeom,
                    FilledKey = meta.FilledKey,
                    FilledGeometry = filledGeom
                });
            }
        }

        // Retrieve standalone geometries
        foreach (var meta in parsedData.StandaloneItems)
        {
            var geom = await Application.Current.Dispatcher.InvokeAsync(() =>
                GetFrozenGeometry(meta.Key, iconsDict)).Task.ConfigureAwait(true);

            if (geom != null)
            {
                result.Add(new DisplayIconItem
                {
                    Name = meta.Name,
                    Category = meta.Category,
                    Key = meta.Key,
                    Variant = "Standard",
                    Geometry = geom,
                    OppositeKey = null,
                    OppositeGeometry = null,
                    OutlineKey = meta.Key,
                    OutlineGeometry = geom,
                    FilledKey = string.Empty,
                    FilledGeometry = null
                });
            }
        }

        return result;
    }

    private Geometry? GetFrozenGeometry(string key, ResourceDictionary? iconsDict)
    {
        if (string.IsNullOrEmpty(key)) return null;

        var geom = iconsDict?[key] as Geometry ?? Application.Current.TryFindResource(key) as Geometry;
        if (geom != null && geom.CanFreeze)
        {
            geom.Freeze(); // Makes it thread-safe for cross-thread access
        }
        return geom;
    }

    // Helper classes for background parsing
    private sealed class ParsedIconData
    {
        public List<IconMetadata> PairedItems { get; set; } = [];
        public List<IconMetadata> StandaloneItems { get; set; } = [];
    }

    private sealed class IconMetadata
    {
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string Variant { get; set; } = string.Empty; // "Outline", "Filled", "Standard"
        public string? OppositeKey { get; set; }
        public string OutlineKey { get; set; } = string.Empty;
        public string FilledKey { get; set; } = string.Empty;
    }

    private static (string name, string category) ParseIconNameAndCategory(string key)
    {
        var parts = key.Split('.');
        if (parts.Length >= 3)
        {
            var rawCat = parts[1];
            var name = string.Join(".", parts.Skip(2));
            return (name, NormalizeCategory(rawCat));
        }
        else if (parts.Length == 2)
        {
            return (parts[1], "App & Brand");
        }

        return (key, "General");
    }

    private static string NormalizeCategory(string rawCat)
    {
        return rawCat switch
        {
            "Action" => "Actions",
            "Nav" or "Navigation" or "TreeView" => "Navigation",
            "Comm" => "Communication",
            "Social" => "Social Media",
            "Finance" => "Finance",
            "Security" or "Privilege" => "Security",
            "Media" => "Media",
            "Hardware" or "Device" => "Hardware",
            "System" or "Time" or "Dashboard" => "System",
            "User" => "Users",
            "Dev" or "Cloud" => "Developer",
            "Content" or "File" or "Edit" => "Content & Files",
            "Status" or "Message" => "Status",
            "Chart" => "Charts & Analytics",
            "Format" => "Formatting",
            "Tool" or "Cleanup" => "System Tools",
            "Chrome" => "Window Controls",
            "Database" => "Database",
            "Search" => "Search & Filter",
            "ComboBox" or "CheckBox" or "RadioButton" => "Form Controls",
            "Tab" or "Toast" => "UI Components",
            "Profile" => "User Profile",
            "Menu" => "Menus & Navigation",
            "Sun" or "Moon" => "Theme & Time",
            "Extensions" => "Extensions",
            "Progress" => "Progress & Loading",
            "Process" => "Process & Tasks",
            "Quarantine" => "Security",
            "Restore" => "Backup & Restore",
            "Download" or "Upload" => "File Transfer",
            "Find" => "Find & Replace",
            "Memory" or "Cpu" or "Gpu" or "Battery" or "Network" or "Bluetooth" or "Display" or "Usb" => "Hardware",
            "Storage" or "Drive" or "Architecture" => "System",
            "Thermometer" or "Fan" or "Motherboard" or "Wifi" or "Ethernet" or "Router" or "Server" or "Printer" or "Camera" or "Smartphone" or "Laptop" => "Hardware",
            "Keyboard" or "Mouse" => "Peripherals",
            "Heart" or "ThumbsUp" or "Star" or "Bookmark" or "Tag" or "Calendar" or "Clock" or "Alarm" or "Timer" or "Stopwatch" or "Hourglass" => "System",
            "Vulnerability" or "Fingerprint" or "Incognito" or "Certificate" or "Firewall" or "Key" or "Lock" or "Unlock" or "Shield" or "Scan" => "Security",
            "Code" or "GitBranch" or "GitCommit" or "GitPullRequest" or "Api" or "FileCode" => "Developer",
            "Bold" or "Italic" or "Underline" or "Strikethrough" or "AlignLeft" or "AlignCenter" or "AlignRight" or "AlignJustify" or "ListBulleted" or "ListNumbered" or "Clear" or "Undo" or "Redo" => "Text Formatting",
            "DocumentText" or "ClipboardList" or "Layers" or "Archive" or "Inbox" => "Content & Files",
            "Chat" or "Megaphone" or "Mention" => "Communication",
            "Lightbulb" or "Compass" or "MapPin" or "Zap" or "Flame" or "Sliders" => "System",
            "Wallet" or "CreditCard" or "Cart" or "Receipt" or "Crown" or "Diamond" or "Gift" => "Finance",
            "Facebook" or "Messenger" or "Instagram" or "Twitter" or "X" or "YouTube" or "TikTok" or "LinkedIn" or "Discord" or "Telegram" or "WhatsApp" => "Social Media",
            "Play" or "Pause" or "Stop" or "Forward" or "Rewind" or "VolumeHigh" or "VolumeMute" or "Microphone" or "Music" or "PlayCircle" or "PauseCircle" => "Media Playback",
            "Image" or "Video" or "Audio" or "Pdf" or "Text" or "Zip" or "Ppt" or "Photoshop" or "Word" or "FileDoc" or "FileImage" or "FileCarver" => "File Types",
            "Bucket" or "Cloud" => "Cloud & Sync",
            "Error" or "Warning" or "Info" or "Question" or "Check" or "Close" or "Success" => "Status & Feedback",
            "NewFolder" or "FolderPlus" => "File Management",
            "Partition" or "HardDrive" or "RecycleBin" => "Storage",
            "Desktop" or "Advanced" => "System",
            "Rename" or "ZoomIn" or "ZoomOut" => "View Tools",
            "ImageTools" => "Image Editing",
            "Startup" => "Startup & Boot",
            "Theme" => "Appearance",
            "Parent" => "Navigation",
            "Reload" or "Back" or "Forward" or "Stop" or "Home" or "ArrowLeft" or "ArrowRight" or "ArrowUp" or "ArrowDown" or "ChevronLeft" or "ChevronRight" or "ChevronUp" or "ChevronDown" => "Navigation",
            "More" => "Overflow Actions",
            "Plus" or "Minus" or "SortAsc" or "SortDesc" => "Data Actions",
            "Fullscreen" => "View",
            "SelectAll" => "Selection",
            "DiscImage" => "Media",
            "StateOn" or "StateOff" => "State Indicators",
            "Launch" or "Shortcut" => "Launch & Shortcuts",
            "Cluster" => "Clustering",
            "Rescan" => "Scanning",
            "ReloadAll" => "System",
            "Gear" => "Settings",
            "Target" => "Targeting",
            "External" => "External Links",
            "Hotkeys" => "Keyboard Shortcuts",
            "Restart" => "System",
            "CheckCircle" => "Status & Feedback",
            "Help" => "Help & Info",
            "History" => "History",
            "Terminal" => "Developer",
            "Power" => "Power & Energy",
            "Rocket" => "Launch",
            "Sparkles" => "AI & Magic",
            "Bug" => "Debugging",
            _ => rawCat
        };
    }

    private void BuildCategoryPills()
    {
        CategoryFilterPanel.Children.Clear();

        var categories = new List<string> { "All" };
        categories.AddRange(_allDisplayItems.Select(m => m.Category).Distinct().OrderBy(c => c));

        foreach (var cat in categories)
        {
            var btn = new ZidimiButton
            {
                Content = cat,
                Margin = new Thickness(0, 0, 8, 8),
                Padding = new Thickness(10, 4, 10, 4),
                FontSize = 11.5,
                Style = GetCategoryButtonStyle(cat == _selectedCategory),
                Tag = cat
            };

            btn.Click += (s, e) =>
            {
                _selectedCategory = (string)((Button)s).Tag;
                UpdateCategoryButtonStyles();
                ApplyFilter();
            };

            CategoryFilterPanel.Children.Add(btn);
        }
    }

    private void UpdateCategoryButtonStyles()
    {
        foreach (UIElement child in CategoryFilterPanel.Children)
        {
            if (child is ZidimiButton btn && btn.Tag is string cat)
            {
                btn.Style = GetCategoryButtonStyle(cat == _selectedCategory);
            }
        }
    }

    private Style? GetCategoryButtonStyle(bool isSelected)
    {
        var key = isSelected ? "ZidimiPrimaryButtonStyle" : "ZidimiSecondaryButtonStyle";
        return (TryFindResource(key) ?? Application.Current.TryFindResource(key)) as Style;
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_isInitialized) return;
        _currentSearch = IconSearchBox?.Text?.Trim().ToLowerInvariant() ?? string.Empty;
        ApplyFilter();
    }

    private void OnVariantSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized) return;
        _selectedVariantIndex = VariantSegment?.SelectedIndex ?? 0;
        ApplyFilter();
    }

    private void OnViewModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized) return;
        if (ViewModeSegment?.SelectedItem is ZidimiSegmentedItem item && item.Tag is string mode)
        {
            _currentViewMode = mode;
            UpdateViewMode(mode);
        }
    }

    private void OnDensityChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_isInitialized) return;
        if (DensitySegment?.SelectedItem is ZidimiSegmentedItem item && item.Tag is string density)
        {
            _currentDensity = density;
            UpdateDensity(density);
        }
    }

    private void UpdateViewMode(string mode)
    {
        _currentViewMode = mode;
        var isGrid = mode == "Grid";

        IconsItemsControl.Visibility = isGrid ? Visibility.Visible : Visibility.Collapsed;
        IconsListView.Visibility = isGrid ? Visibility.Collapsed : Visibility.Visible;

        foreach (var item in _allDisplayItems)
        {
            item.ViewMode = mode;
        }
    }

    private void UpdateDensity(string density)
    {
        _currentDensity = density;
        foreach (var item in _allDisplayItems)
        {
            item.Density = density;
        }
    }

    private void ApplyFilter()
    {
        if (!_isInitialized) return;

        FilteredItems.Clear();

        var filtered = _allDisplayItems.AsEnumerable();

        // 1. Variant filter
        if (_selectedVariantIndex == 1) // Outline only
        {
            filtered = filtered.Where(i => i.Variant == "Outline");
        }
        else if (_selectedVariantIndex == 2) // Filled only
        {
            filtered = filtered.Where(i => i.Variant == "Filled");
        }

        // 2. Category filter
        if (_selectedCategory != "All")
        {
            filtered = filtered.Where(i => i.Category.Equals(_selectedCategory, StringComparison.OrdinalIgnoreCase));
        }

        // 3. Search query
        if (!string.IsNullOrWhiteSpace(_currentSearch))
        {
            filtered = filtered.Where(i =>
                i.Name.ToLowerInvariant().Contains(_currentSearch) ||
                i.Category.ToLowerInvariant().Contains(_currentSearch) ||
                i.Key.ToLowerInvariant().Contains(_currentSearch));
        }

        foreach (var item in filtered)
        {
            item.ViewMode = _currentViewMode;
            item.Density = _currentDensity;
            FilteredItems.Add(item);
        }

        UpdateCounts();
        UpdateSubtitle();
    }

    private void UpdateCounts()
    {
        if (CountLabel != null)
        {
            CountLabel.Text = $"Showing {FilteredItems.Count} of {_allDisplayItems.Count} icons";
        }
    }

    private void UpdateSubtitle()
    {
        if (SubtitleText != null)
        {
            var outlineCount = _allDisplayItems.Count(i => i.Variant == "Outline");
            var filledCount = _allDisplayItems.Count(i => i.Variant == "Filled");
            var standardCount = _allDisplayItems.Count(i => i.Variant == "Standard");
            var pairedCount = outlineCount; // Each pair has one outline + one filled

            SubtitleText.Text = $"{_allDisplayItems.Count} total icons ({pairedCount} paired Outline/Filled, {standardCount} standalone) across {_allDisplayItems.Select(i => i.Category).Distinct().Count()} categories. Click any icon for details and XAML markup.";
        }
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        // Ignore if typing in search box
        if (Keyboard.FocusedElement is TextBox) return;

        switch (e.Key)
        {
            case Key.OemQuestion when Keyboard.Modifiers == ModifierKeys.Shift: // Shift+/ = ?
            case Key.Divide: // / key
                e.Handled = true;
                IconSearchBox?.Focus();
                IconSearchBox?.SelectAll();
                break;

            case Key.G:
                e.Handled = true;
                SetViewMode("Grid");
                break;

            case Key.L:
                e.Handled = true;
                SetViewMode("List");
                break;

            case Key.D:
                e.Handled = true;
                CycleDensity();
                break;

            case Key.E:
                e.Handled = true;
                ExportVisibleIcons();
                break;

            case Key.Escape:
                if (IconDetailModal.IsOpen)
                {
                    e.Handled = true;
                    IconDetailModal.CloseWithResult(false);
                }
                else if (IconSearchBox?.IsFocused == true)
                {
                    e.Handled = true;
                    IconSearchBox.Clear();
                    Keyboard.ClearFocus();
                }
                break;
        }
    }

    private void SetViewMode(string mode)
    {
        if (ViewModeSegment?.SelectedItem is ZidimiSegmentedItem current && current.Tag as string == mode) return;

        if (ViewModeSegment?.Items == null) return;

        foreach (ZidimiSegmentedItem item in ViewModeSegment.Items)
        {
            if (item.Tag as string == mode)
            {
                ViewModeSegment.SelectedItem = item;
                break;
            }
        }
    }

    private void CycleDensity()
    {
        var densities = new[] { "Compact", "Comfortable", "Spacious" };
        var currentIndex = Array.IndexOf(densities, _currentDensity);
        var nextIndex = (currentIndex + 1) % densities.Length;
        var nextDensity = densities[nextIndex];

        if (DensitySegment?.Items == null) return;

        foreach (ZidimiSegmentedItem item in DensitySegment.Items)
        {
            if (item.Tag as string == nextDensity)
            {
                DensitySegment.SelectedItem = item;
                break;
            }
        }
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        ExportVisibleIcons();
    }

    private void ExportVisibleIcons()
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!-- Exported Icons -->");
        sb.AppendLine($"<!-- Total: {FilteredItems.Count} icons -->");
        sb.AppendLine($"<!-- Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss} -->");
        sb.AppendLine();

        foreach (var item in FilteredItems.OrderBy(i => i.Category).ThenBy(i => i.Name))
        {
            sb.AppendLine($"<!-- {item.Name} ({item.Category}) [{item.Variant}] -->");
            sb.AppendLine($"<Path Data=\"{{StaticResource {item.Key}}}\"");
            sb.AppendLine($"      Fill=\"{{DynamicResource {(item.Variant == "Filled" ? "AccentBrush" : "TextPrimaryBrush")}}}\"");
            sb.AppendLine($"      Width=\"20\" Height=\"20\" Stretch=\"Uniform\"/>");
            sb.AppendLine();
        }

        Clipboard.SetText(sb.ToString());
        ShowToast($"Exported {FilteredItems.Count} icons to clipboard!");
    }

    private void OnIconTileButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DisplayIconItem displayItem)
        {
            _activeModalIcon = displayItem;
            OpenIconModal(displayItem);
        }
    }

    private void OnListViewDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (IconsListView.SelectedItem is DisplayIconItem item)
        {
            _activeModalIcon = item;
            OpenIconModal(item);
        }
    }

    private void OnCopyKeyFromListClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DisplayIconItem item)
        {
            Clipboard.SetText(item.Key);
            ShowToast($"Copied {item.Key}");
        }
    }

    // Use generated fields from IconsPage.g.cs directly (no FindName needed)
    // Generated field names:
    // ComparisonBorder, SinglePreviewBorder, ModalSinglePath, ModalSingleKeyText
    // ModalHeaderIconPath, ModalIconNameText, ModalIconCategoryText, ModalIconKeyText
    // ModalOutlineIconPath, ModalFilledPath, ModalOutlineKeyTextBlock, ModalFilledKeyText

    private void OpenIconModal(DisplayIconItem icon)
    {
        IconDetailModal.Title = $"{icon.Name} ({icon.Category})";

        // Update header
        if (ModalHeaderIconPath != null) ModalHeaderIconPath.Data = icon.Geometry;
        if (ModalIconNameText != null) ModalIconNameText.Text = icon.Name;
        if (ModalIconCategoryText != null) ModalIconCategoryText.Text = icon.Category;
        if (ModalIconKeyText != null) ModalIconKeyText.Text = icon.Key;

        if (icon.HasOppositeVariant)
        {
            // Show paired comparison
            if (ComparisonBorder != null) ComparisonBorder.Visibility = Visibility.Visible;
            if (SinglePreviewBorder != null) SinglePreviewBorder.Visibility = Visibility.Collapsed;

            if (ModalOutlineIconPath != null) ModalOutlineIconPath.Data = icon.OutlineGeometry;
            if (ModalFilledPath != null) ModalFilledPath.Data = icon.FilledGeometry;

            if (ModalOutlineKeyTextBlock != null) ModalOutlineKeyTextBlock.Text = icon.OutlineKey;
            if (ModalFilledKeyText != null) ModalFilledKeyText.Text = icon.FilledKey;

            // Generate clean paired XAML snippet
            var xamlCode =
$@"<!-- 1. Outline Variant (Default / Line) -->
<Path Data=""{{StaticResource {icon.OutlineKey}}}""
      Fill=""{{DynamicResource TextPrimaryBrush}}""
      Width=""20"" Height=""20"" Stretch=""Uniform""/>

<!-- 2. Filled Variant (Solid / Active) -->
<Path Data=""{{StaticResource {icon.FilledKey}}}""
      Fill=""{{DynamicResource AccentBrush}}""
      Width=""20"" Height=""20"" Stretch=""Uniform""/>

<!-- 3. Usage inside ZidimiButton -->
<button:ZidimiButton Content=""{icon.Name}"">
    <button:ZidimiButton.Icon>
        <Path Data=""{{StaticResource {icon.OutlineKey}}}""
              Fill=""{{DynamicResource TextPrimaryBrush}}""
              Width=""16"" Height=""16"" Stretch=""Uniform""/>
    </button:ZidimiButton.Icon>
</button:ZidimiButton>";

            ModalCodeBlock.Code = xamlCode;
        }
        else
        {
            // Show standalone single preview
            if (ComparisonBorder != null) ComparisonBorder.Visibility = Visibility.Collapsed;
            if (SinglePreviewBorder != null) SinglePreviewBorder.Visibility = Visibility.Visible;

            if (ModalSinglePath != null) ModalSinglePath.Data = icon.Geometry;
            if (ModalSingleKeyText != null) ModalSingleKeyText.Text = icon.Key;

            var xamlCode =
$@"<!-- {icon.Name} Icon -->
<Path Data=""{{StaticResource {icon.Key}}}""
      Fill=""{{DynamicResource TextPrimaryBrush}}""
      Width=""20"" Height=""20"" Stretch=""Uniform""/>

<!-- Usage inside ZidimiButton -->
<button:ZidimiButton Content=""{icon.Name}"">
    <button:ZidimiButton.Icon>
        <Path Data=""{{StaticResource {icon.Key}}}""
              Fill=""{{DynamicResource TextPrimaryBrush}}""
              Width=""16"" Height=""16"" Stretch=""Uniform""/>
    </button:ZidimiButton.Icon>
</button:ZidimiButton>";

            ModalCodeBlock.Code = xamlCode;
        }

        _ = IconDetailModal.ShowAsync();
    }

    private void OnCopyOutlineKeyClick(object sender, RoutedEventArgs e)
    {
        if (_activeModalIcon == null) return;
        Clipboard.SetText(_activeModalIcon.OutlineKey);
        ShowToast($"Copied {_activeModalIcon.OutlineKey}");
    }

    private void OnCopyFilledKeyClick(object sender, RoutedEventArgs e)
    {
        if (_activeModalIcon == null) return;
        Clipboard.SetText(_activeModalIcon.FilledKey);
        ShowToast($"Copied {_activeModalIcon.FilledKey}");
    }

    private void OnCopySingleKeyClick(object sender, RoutedEventArgs e)
    {
        if (_activeModalIcon == null) return;
        Clipboard.SetText(_activeModalIcon.Key);
        ShowToast($"Copied {_activeModalIcon.Key}");
    }

    private void OnCopyOutlineXamlClick(object sender, RoutedEventArgs e)
    {
        if (_activeModalIcon == null) return;
        var xaml = $@"<Path Data=""{{StaticResource {_activeModalIcon.OutlineKey}}}"" Fill=""{{DynamicResource TextPrimaryBrush}}"" Width=""20"" Height=""20"" Stretch=""Uniform""/>";
        Clipboard.SetText(xaml);
        ShowToast($"Copied Outline XAML for {_activeModalIcon.OutlineKey}");
    }

    private void OnCopyFilledXamlClick(object sender, RoutedEventArgs e)
    {
        if (_activeModalIcon == null) return;
        var xaml = $@"<Path Data=""{{StaticResource {_activeModalIcon.FilledKey}}}"" Fill=""{{DynamicResource AccentBrush}}"" Width=""20"" Height=""20"" Stretch=""Uniform""/>";
        Clipboard.SetText(xaml);
        ShowToast($"Copied Filled XAML for {_activeModalIcon.FilledKey}");
    }

    private void OnCopySingleXamlClick(object sender, RoutedEventArgs e)
    {
        if (_activeModalIcon == null) return;
        var xaml = $@"<Path Data=""{{StaticResource {_activeModalIcon.Key}}}"" Fill=""{{DynamicResource TextPrimaryBrush}}"" Width=""20"" Height=""20"" Stretch=""Uniform""/>";
        Clipboard.SetText(xaml);
        ShowToast($"Copied XAML for {_activeModalIcon.Key}");
    }

    private void OnCopyFullXamlClick(object sender, RoutedEventArgs e)
    {
        if (ModalCodeBlock != null && !string.IsNullOrEmpty(ModalCodeBlock.Code))
        {
            Clipboard.SetText(ModalCodeBlock.Code);
            ShowToast("Full XAML snippet copied to clipboard!");
        }
    }

    private void ShowToast(string message)
    {
        var app = Application.Current;
        var surface = (Brush)app.TryFindResource("SurfaceBrush");
        var border = (Brush)app.TryFindResource("BorderBrush");
        var textPrimary = (Brush)app.TryFindResource("TextPrimaryBrush");
        var accent = (Brush)app.TryFindResource("AccentBrush");

        var card = new Border
        {
            Background = surface,
            BorderBrush = border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 10, 14, 10),
            Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 12,
                ShadowDepth = 2,
                Opacity = 0.25,
                Color = Colors.Black
            }
        };

        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        var icon = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M12,2A10,10 0 1,0 22,12A10,10 0 0,0 12,2M10,17L5,12L6.41,10.59L10,14.17L17.59,6.58L19,8L10,17Z"),
            Fill = accent,
            Width = 16,
            Height = 16,
            Stretch = Stretch.Uniform,
            Margin = new Thickness(0, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        var tb = new TextBlock
        {
            Text = message,
            FontSize = 12,
            FontWeight = FontWeights.Medium,
            Foreground = textPrimary,
            VerticalAlignment = VerticalAlignment.Center
        };

        sp.Children.Add(icon);
        sp.Children.Add(tb);
        card.Child = sp;

        var window = Window.GetWindow(this);
        ZidimiToastPopup.Show(card, ToastPosition.TopRight, TimeSpan.FromSeconds(2), placementTarget: window);
    }
}