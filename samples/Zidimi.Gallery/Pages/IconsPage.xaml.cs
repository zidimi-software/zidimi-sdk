using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Zidimi.UI.Wpf.Controls.Button;
using Zidimi.UI.Wpf.Controls.ToastPopup;

namespace Zidimi.Gallery.Pages;

public class DisplayIconItem
{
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
}

public partial class IconsPage : UserControl
{
    private readonly List<DisplayIconItem> _allDisplayItems = [];
    public ObservableCollection<DisplayIconItem> FilteredItems { get; } = [];

    private string _selectedCategory = "All";
    private int _selectedVariantIndex = 0; // 0: All, 1: Outline, 2: Filled
    private string _currentSearch = string.Empty;
    private bool _isInitialized;

    private DisplayIconItem? _activeModalIcon;

    public IconsPage()
    {
        InitializeComponent();
        IconsItemsControl.ItemsSource = FilteredItems;

        Loaded += OnIconsPageLoaded;
    }

    private void OnIconsPageLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnIconsPageLoaded;
        LoadIconsCatalog();
        BuildCategoryPills();
        _isInitialized = true;
        ApplyFilter();
    }

    private void LoadIconsCatalog()
    {
        _allDisplayItems.Clear();

        // 1. Load the central Icons.xaml dictionary dynamically
        ResourceDictionary? iconsDict = null;
        try
        {
            iconsDict = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Icons.xaml", UriKind.Absolute)
            };
        }
        catch
        {
            iconsDict = Application.Current.Resources;
        }

        if (iconsDict == null) return;

        // 2. Collect and sort all keys in Icons.xaml
        var allKeys = new List<string>();
        foreach (var keyObj in iconsDict.Keys)
        {
            if (keyObj is string key && key.StartsWith("Icon."))
            {
                allKeys.Add(key);
            }
        }
        allKeys.Sort();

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

        // 4. Filter standalone keys (keys that are neither .Outline nor .Filled and not a base alias)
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

        // 5. Add paired icons (both Outline & Filled variants)
        foreach (var kvp in pairedBases)
        {
            var baseKey = kvp.Key;
            var (outlineKey, filledKey) = kvp.Value;

            var (name, category) = ParseIconNameAndCategory(baseKey);

            var outlineGeom = outlineKey != null ? (iconsDict[outlineKey] as Geometry ?? Application.Current.TryFindResource(outlineKey) as Geometry) : null;
            var filledGeom = filledKey != null ? (iconsDict[filledKey] as Geometry ?? Application.Current.TryFindResource(filledKey) as Geometry) : null;

            if (outlineKey != null && outlineGeom != null)
            {
                _allDisplayItems.Add(new DisplayIconItem
                {
                    Name = name,
                    Category = category,
                    Key = outlineKey,
                    Variant = "Outline",
                    Geometry = outlineGeom,
                    OppositeKey = filledKey,
                    OppositeGeometry = filledGeom,
                    OutlineKey = outlineKey,
                    OutlineGeometry = outlineGeom,
                    FilledKey = filledKey ?? string.Empty,
                    FilledGeometry = filledGeom
                });
            }

            if (filledKey != null && filledGeom != null)
            {
                _allDisplayItems.Add(new DisplayIconItem
                {
                    Name = name,
                    Category = category,
                    Key = filledKey,
                    Variant = "Filled",
                    Geometry = filledGeom,
                    OppositeKey = outlineKey,
                    OppositeGeometry = outlineGeom,
                    OutlineKey = outlineKey ?? string.Empty,
                    OutlineGeometry = outlineGeom,
                    FilledKey = filledKey,
                    FilledGeometry = filledGeom
                });
            }
        }

        // 6. Add standalone icons (Format, Tools, Chrome, Charts, etc.)
        foreach (var key in standaloneKeys)
        {
            var geom = iconsDict[key] as Geometry ?? Application.Current.TryFindResource(key) as Geometry;
            if (geom == null) continue;

            var (name, category) = ParseIconNameAndCategory(key);

            _allDisplayItems.Add(new DisplayIconItem
            {
                Name = name,
                Category = category,
                Key = key,
                Variant = "Standard",
                Geometry = geom,
                OppositeKey = null,
                OppositeGeometry = null,
                OutlineKey = key,
                OutlineGeometry = geom,
                FilledKey = string.Empty,
                FilledGeometry = null
            });
        }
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
            FilteredItems.Add(item);
        }

        if (CountLabel != null)
        {
            CountLabel.Text = $"Showing {FilteredItems.Count} of {_allDisplayItems.Count} icons";
        }
    }

    private void OnIconTileButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is DisplayIconItem displayItem)
        {
            _activeModalIcon = displayItem;
            OpenIconModal(displayItem);
        }
    }

    private Border? ComparisonCard => FindName("ComparisonBorder") as Border;
    private Border? SinglePreviewCard => FindName("SinglePreviewBorder") as Border;
    private Path? SinglePreviewPath => FindName("ModalSinglePath") as Path;
    private TextBlock? SinglePreviewKeyText => FindName("ModalSingleKeyText") as TextBlock;

    private void OpenIconModal(DisplayIconItem icon)
    {
        IconDetailModal.Title = $"{icon.Name} ({icon.Category})";

        if (icon.HasOppositeVariant)
        {
            // Show paired comparison
            if (ComparisonCard != null) ComparisonCard.Visibility = Visibility.Visible;
            if (SinglePreviewCard != null) SinglePreviewCard.Visibility = Visibility.Collapsed;

            ModalOutlinePath.Data = icon.OutlineGeometry;
            ModalFilledPath.Data = icon.FilledGeometry;

            ModalOutlineKeyText.Text = icon.OutlineKey;
            ModalFilledKeyText.Text = icon.FilledKey;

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
            if (ComparisonCard != null) ComparisonCard.Visibility = Visibility.Collapsed;
            if (SinglePreviewCard != null) SinglePreviewCard.Visibility = Visibility.Visible;

            if (SinglePreviewPath != null) SinglePreviewPath.Data = icon.Geometry;
            if (SinglePreviewKeyText != null) SinglePreviewKeyText.Text = icon.Key;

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
