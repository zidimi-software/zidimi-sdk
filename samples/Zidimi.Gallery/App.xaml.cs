using System.Windows;
using Zidimi.Gallery.ViewModels;
using Zidimi.UI.Wpf.Services.Themes;

namespace Zidimi.Gallery;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        IThemeService themeService = new ThemeService();
        var viewModel = new GalleryNavigationViewModel(themeService);

        MainWindow = new MainWindow(viewModel);
        MainWindow.Show();
    }
}
