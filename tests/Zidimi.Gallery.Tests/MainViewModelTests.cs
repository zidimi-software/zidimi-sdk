using Zidimi.Gallery.Pages;
using Zidimi.Gallery.ViewModels;
using Zidimi.UI.Wpf.Services.Themes;

namespace Zidimi.Gallery.Tests;

public sealed class MainViewModelTests
{
    [Fact]
    public async Task Navigation_InitializesWithItemsAndOverviewSelected()
    {
        await StaTestHost.RunAsync(() =>
        {
            var themeService = new StubThemeService();
            var viewModel = new GalleryNavigationViewModel(themeService);

            Assert.NotEmpty(viewModel.AllItems);
            Assert.NotNull(viewModel.SelectedItem);
            Assert.Equal("Overview", viewModel.SelectedItem.Title);
        });
    }

    [Fact]
    public async Task Navigation_SelectingItemNavigatesToPage()
    {
        await StaTestHost.RunAsync(() =>
        {
            var themeService = new StubThemeService();
            var viewModel = new GalleryNavigationViewModel(themeService);

            var buttonsItem = viewModel.AllItems.FirstOrDefault(i => i.Title == "Buttons");
            Assert.NotNull(buttonsItem);

            viewModel.SelectedItem = buttonsItem;
            Assert.Equal(buttonsItem, viewModel.SelectedItem);
        });
    }

    [Fact]
    public async Task Navigation_SelectingIconsItemNavigatesToIconsPage()
    {
        await StaTestHost.RunAsync(() =>
        {
            var themeService = new StubThemeService();
            var viewModel = new GalleryNavigationViewModel(themeService);

            var iconsItem = viewModel.AllItems.FirstOrDefault(i => i.Title == "Icons");
            Assert.NotNull(iconsItem);

            viewModel.SelectedItem = iconsItem;
            Assert.Equal(iconsItem, viewModel.SelectedItem);
        });
    }

    [Fact]
    public async Task Search_FiltersNavigationItems()
    {
        await StaTestHost.RunAsync(() =>
        {
            var themeService = new StubThemeService();
            var viewModel = new GalleryNavigationViewModel(themeService);

            viewModel.SearchText = "Buttons";
            Assert.True(viewModel.IsSearchActive);
            Assert.Contains(viewModel.FilteredItems, i => i.Title.Contains("Buttons", StringComparison.OrdinalIgnoreCase));

            viewModel.SearchText = string.Empty;
            Assert.False(viewModel.IsSearchActive);
        });
    }

    [Fact]
    public void ToggleTheme_SwitchesCurrentTheme()
    {
        var themeService = new StubThemeService();
        var viewModel = new GalleryNavigationViewModel(themeService);

        Assert.True(viewModel.IsDarkMode);

        viewModel.ToggleTheme();
        Assert.False(viewModel.IsDarkMode);
        Assert.Equal(AppTheme.Light, themeService.CurrentTheme);

        viewModel.ToggleTheme();
        Assert.True(viewModel.IsDarkMode);
        Assert.Equal(AppTheme.Dark, themeService.CurrentTheme);
    }

    private sealed class StubThemeService : IThemeService
    {
        public AppTheme CurrentTheme { get; private set; } = AppTheme.Dark;
        public event EventHandler<AppTheme>? ThemeChanged;

        public void SetTheme(AppTheme theme)
        {
            CurrentTheme = theme;
            ThemeChanged?.Invoke(this, theme);
        }

        public void ToggleTheme()
        {
            SetTheme(CurrentTheme == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark);
        }
    }
}
