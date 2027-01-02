using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using Zidimi.Gallery.Models;
using Zidimi.Gallery.Pages;
using Zidimi.UI.Wpf.Services.Themes;
using Zidimi.UI.Wpf.Controls.Chart;

namespace Zidimi.Gallery.ViewModels;

public class GalleryNavigationViewModel : INotifyPropertyChanged
{
    private readonly IThemeService _themeService;
    private GalleryItem? _selectedItem;
    private object? _currentPage;
    private string _searchText = string.Empty;
    private bool _isSearchActive;
    private bool _isDarkMode;

    public ObservableCollection<GalleryGroup> Groups { get; } = [];
    public ObservableCollection<GalleryItem> AllItems { get; } = [];
    public ObservableCollection<GalleryItem> FilteredItems { get; } = [];
    public ObservableCollection<GalleryItem> NavigationItems => IsSearchActive ? FilteredItems : AllItems;

    public GalleryItem? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (_selectedItem != value)
            {
                _selectedItem = value;
                OnPropertyChanged();
                if (value?.PageType != null)
                {
                    NavigateToPage(value.PageType);
                }
            }
        }
    }

    public object? CurrentPage
    {
        get => _currentPage;
        set
        {
            if (_currentPage != value)
            {
                _currentPage = value;
                OnPropertyChanged();
            }
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (_searchText != value)
            {
                _searchText = value;
                OnPropertyChanged();
                FilterItems(value);
            }
        }
    }

    public bool IsSearchActive
    {
        get => _isSearchActive;
        set
        {
            if (_isSearchActive != value)
            {
                _isSearchActive = value;
                OnPropertyChanged();
            }
        }
    }

    public bool IsDarkMode
    {
        get => _isDarkMode;
        set
        {
            if (_isDarkMode != value)
            {
                _isDarkMode = value;
                OnPropertyChanged();
                _themeService.SetTheme(value ? AppTheme.Dark : AppTheme.Light);
            }
        }
    }

    public GalleryNavigationViewModel(IThemeService themeService)
    {
        _themeService = themeService;
        _isDarkMode = _themeService.CurrentTheme == AppTheme.Dark;

        InitializeCatalog();

        // Select Overview page by default
        if (AllItems.Count > 0)
        {
            SelectedItem = AllItems[0];
        }
    }

    public void ToggleTheme()
    {
        IsDarkMode = !IsDarkMode;
    }

    public void NavigateTo(Type pageType)
    {
        var targetItem = AllItems.FirstOrDefault(i => i.PageType == pageType);
        if (targetItem != null)
        {
            SelectedItem = targetItem;
        }
        else
        {
            NavigateToPage(pageType);
        }
    }

    private void NavigateToPage(Type pageType)
    {
        try
        {
            CurrentPage = Activator.CreateInstance(pageType);
        }
        catch (Exception ex)
        {
            var real = GetInnermostException(ex);
            System.Diagnostics.Debug.WriteLine($"Navigation error to {pageType.Name}: {ex}");
            if (Application.Current?.MainWindow != null)
            {
                MessageBox.Show(
                    $"Không thể mở trang \"{pageType.Name}\".\n\nNguyên nhân: {real.Message}\n\nXem chi tiết stack trace trong cửa sổ Debug (Output).",
                    "Lỗi điều hướng",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }

    private static Exception GetInnermostException(Exception ex)
    {
        while (ex.InnerException != null)
        {
            ex = ex.InnerException;
        }
        return ex;
    }

    private void FilterItems(string query)
    {
        FilteredItems.Clear();

        if (string.IsNullOrWhiteSpace(query))
        {
            IsSearchActive = false;
            OnPropertyChanged(nameof(NavigationItems));
            return;
        }

        IsSearchActive = true;
        var cleanQuery = query.Trim().ToLowerInvariant();

        foreach (var item in AllItems)
        {
            if (item.Title.ToLowerInvariant().Contains(cleanQuery) ||
                item.Category.ToLowerInvariant().Contains(cleanQuery) ||
                item.Description.ToLowerInvariant().Contains(cleanQuery) ||
                item.Keywords.ToLowerInvariant().Contains(cleanQuery))
            {
                FilteredItems.Add(item);
            }
        }
        OnPropertyChanged(nameof(NavigationItems));
    }

    private void InitializeCatalog()
    {
        var app = Application.Current;

        // 1. Overview
        var overviewGroup = new GalleryGroup
        {
            Name = "Getting Started",
            Items =
            [
                new GalleryItem
                {
                    Title = "Overview",
                    Category = "Getting Started",
                    Description = "Introduction, design principles, and component catalog.",
                    PageType = typeof(OverviewPage),
                    Icon = app?.TryFindResource("Icon.Navigation.Dashboard") as Geometry,
                    Keywords = "welcome home start guide introduction"
                },
                new GalleryItem
                {
                    Title = "Design Tokens",
                    Category = "Getting Started",
                    Description = "Colors, brushes, typography, and theme tokens.",
                    PageType = typeof(DesignTokensPage),
                    Icon = app?.TryFindResource("Icon.Action.Palette") as Geometry,
                    Keywords = "colors palette brush font text typography"
                },
                new GalleryItem
                {
                    Title = "Icons",
                    Category = "Getting Started",
                    Description = "500+ vector icons with dual Outline & Filled variants, Social Media, Messaging, and modal code generator.",
                    PageType = typeof(IconsPage),
                    Icon = app?.TryFindResource("Icon.Action.Sparkles.Filled") as Geometry ?? app?.TryFindResource("Icon.Action.Sparkles") as Geometry,
                    Badge = "500+",
                    Keywords = "icons vector symbols glyphs outline filled solid line svg path social media messaging chat facebook youtube tiktok"
                }
            ]
        };

        // 2. Buttons & Actions
        var buttonsGroup = new GalleryGroup
        {
            Name = "Buttons & Actions",
            Items =
            [
                new GalleryItem
                {
                    Title = "Buttons",
                    Category = "Buttons & Actions",
                    Description = "Standard, Accent, Subtle, Danger buttons, SplitButton, ProgressButton, SegmentedControl.",
                    PageType = typeof(ButtonsPage),
                    Icon = app?.TryFindResource("Icon.Action.Rocket") as Geometry,
                    Badge = "Core",
                    Keywords = "button primary secondary danger accent split progress hyperlink segmented"
                }
            ]
        };

        // 3. Basic Inputs
        var inputsGroup = new GalleryGroup
        {
            Name = "Basic Inputs",
            Items =
            [
                new GalleryItem
                {
                    Title = "Basic Inputs",
                    Category = "Basic Inputs",
                    Description = "CheckBox, RadioButton, ToggleSwitch, Slider, and Rating.",
                    PageType = typeof(BasicInputsPage),
                    Icon = app?.TryFindResource("Icon.Action.Edit") as Geometry,
                    Badge = "Core",
                    Keywords = "checkbox radio switch toggle slider rating inputs"
                }
            ]
        };

        // 4. Text & Editors
        var textGroup = new GalleryGroup
        {
            Name = "Text & Editors",
            Items =
            [
                new GalleryItem
                {
                    Title = "Text & Inputs",
                    Category = "Text & Editors",
                    Description = "TextBox, PasswordBox, NumberBox, OtpBox, SearchBox, RichTextBox, and CodeBlock.",
                    PageType = typeof(TextInputsPage),
                    Icon = app?.TryFindResource("Icon.Action.Terminal") as Geometry,
                    Badge = "Syntax",
                    Keywords = "textbox password number spin otp code syntax editor search"
                }
            ]
        };

        // 5. Collections & Data
        var collectionsGroup = new GalleryGroup
        {
            Name = "Collections & Data",
            Items =
            [
                new GalleryItem
                {
                    Title = "Collections & Data",
                    Category = "Collections & Data",
                    Description = "DataGrid, ListView, TreeView, Pagination, and Timeline.",
                    PageType = typeof(CollectionsPage),
                    Icon = app?.TryFindResource("Icon.Navigation.LargeFiles") as Geometry,
                    Keywords = "datagrid listview treeview pagination table grid timeline data"
                }
            ]
        };

        // 6. Dialogs & Popups
        var dialogsGroup = new GalleryGroup
        {
            Name = "Dialogs & Popups",
            Items =
            [
                new GalleryItem
                {
                    Title = "Dialogs & Popups",
                    Category = "Dialogs & Popups",
                    Description = "ToastPopup, ModalDialog, MessageBox, TrayPopup, Menu, and ContextMenu.",
                    PageType = typeof(DialogsPopupsPage),
                    Icon = app?.TryFindResource("Icon.Action.Help") as Geometry,
                    Badge = "New",
                    Keywords = "toast popup notification dialog modal alert flyout tray menu context"
                }
            ]
        };

        // 7. Status & Feedback
        var statusGroup = new GalleryGroup
        {
            Name = "Status & Feedback",
            Items =
            [
                new GalleryItem
                {
                    Title = "Status & Feedback",
                    Category = "Status & Feedback",
                    Description = "InfoBar, ProgressBar, ProgressRing, Badge, EmptyState, Skeleton, and ToolTip.",
                    PageType = typeof(StatusFeedbackPage),
                    Icon = app?.TryFindResource("Icon.Action.Eye") as Geometry,
                    Keywords = "infobar progress ring badge alert skeleton loading empty tooltip"
                }
            ]
        };

        // 8. Navigation & Layout
        var layoutGroup = new GalleryGroup
        {
            Name = "Navigation & Layout",
            Items =
            [
                new GalleryItem
                {
                    Title = "Navigation & Layout",
                    Category = "Navigation & Layout",
                    Description = "TabControl, Breadcrumb, Card, ActionCard, StatCard, Expander, Divider, GlassPanel, TransitionHost.",
                    PageType = typeof(LayoutNavigationPage),
                    Icon = app?.TryFindResource("Icon.Navigation.App") as Geometry,
                    Keywords = "tab breadcrumb card statcard expander divider glass transition panel layout"
                }
            ]
        };

        // 9. Media & Data Viz
        var mediaGroup = new GalleryGroup
        {
            Name = "Media & Visuals",
            Items =
            [
                new GalleryItem
                {
                    Title = "Media & Visuals",
                    Category = "Media & Visuals",
                    Description = "ImageView with GPU shader effects, Carousel, DropZone, Charts, and Clocks.",
                    PageType = typeof(MediaChartsPage),
                    Icon = app?.TryFindResource("Icon.Navigation.Performance") as Geometry,
                    Badge = "GPU",
                    Keywords = "image gpu shader blur carousel dropzone chart clock analog digital graph"
                },
                new GalleryItem
                {
                    Title = "Unified Chart (93 Types)",
                    Category = "Media & Visuals",
                    Description = "Single ZidimiChart control with all 93 chart types via ChartType enum: Comparison, Trends, Proportion, Distribution, Correlation, Flow, KPI/Gauges.",
                    PageType = typeof(UnifiedChartPage),
                    Icon = app?.TryFindResource("Icon.Navigation.Analytics") as Geometry,
                    Badge = "93",
                    Keywords = "chart graph plot visualization data analytics unified enum 93 types column bar line area pie radar scatter heatmap gauge sankey treemap"
                },
                new GalleryItem
                {
                    Title = "Old Chart",
                    Category = "Media & Visuals",
                    Description = "Dedicated chart controls (ZidimiBarChart, ZidimiLineChart, ZidimiPieChart, ZidimiGauge).",
                    PageType = typeof(OldChartPage),
                    Icon = app?.TryFindResource("Icon.Navigation.Analytics") as Geometry,
                    Badge = "Old",
                    Keywords = "old chart dedicated bar line pie gauge"
                }
            ]
        };

        Groups.Add(overviewGroup);
        Groups.Add(buttonsGroup);
        Groups.Add(inputsGroup);
        Groups.Add(textGroup);
        Groups.Add(collectionsGroup);
        Groups.Add(dialogsGroup);
        Groups.Add(statusGroup);
        Groups.Add(layoutGroup);
        Groups.Add(mediaGroup);

        foreach (var group in Groups)
        {
            foreach (var item in group.Items)
            {
                AllItems.Add(item);
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
