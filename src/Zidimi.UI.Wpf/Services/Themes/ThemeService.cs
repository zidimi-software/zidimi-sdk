using System.Collections.ObjectModel;

namespace Zidimi.UI.Wpf.Services.Themes;

/// <summary>
/// Replaces only the Zidimi theme dictionary while leaving application resources intact.
/// </summary>
public sealed class ThemeService : IThemeService
{
    private const string DarkThemeUri =
        "pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml";

    private const string LightThemeUri =
        "pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Light.xaml";

    public AppTheme CurrentTheme { get; private set; } = AppTheme.Dark;

    public event EventHandler<AppTheme>? ThemeChanged;

    public void SetTheme(AppTheme theme)
    {
        var application = Application.Current;
        if (application is null)
        {
            CurrentTheme = theme;
            return;
        }

        var dictionaries = application.Resources.MergedDictionaries;
        var existingIndex = FindThemeDictionaryIndex(dictionaries);

        var replacement = new ResourceDictionary
        {
            Source = new Uri(
                theme == AppTheme.Dark
                    ? DarkThemeUri
                    : LightThemeUri,
                UriKind.Absolute)
        };

        if (existingIndex >= 0)
        {
            dictionaries[existingIndex] = replacement;
        }
        else
        {
            dictionaries.Insert(0, replacement);
        }

        CurrentTheme = theme;
        ThemeChanged?.Invoke(this, theme);
    }

    public void ToggleTheme()
        => SetTheme(
            CurrentTheme == AppTheme.Dark
                ? AppTheme.Light
                : AppTheme.Dark);

    private static int FindThemeDictionaryIndex(
        Collection<ResourceDictionary> dictionaries)
    {
        for (var index = 0; index < dictionaries.Count; index++)
        {
            var source = dictionaries[index].Source?.OriginalString;

            if (source?.Contains(
                    "/Themes/Dark.xaml",
                    StringComparison.OrdinalIgnoreCase) == true
                || source?.Contains(
                    "/Themes/Light.xaml",
                    StringComparison.OrdinalIgnoreCase) == true)
            {
                return index;
            }
        }

        return -1;
    }
}
