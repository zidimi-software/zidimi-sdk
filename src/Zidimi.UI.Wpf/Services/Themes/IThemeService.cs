namespace Zidimi.UI.Wpf.Services.Themes;

public interface IThemeService
{
    AppTheme CurrentTheme { get; }
    event EventHandler<AppTheme>? ThemeChanged;

    void SetTheme(AppTheme theme);
    void ToggleTheme();
}
