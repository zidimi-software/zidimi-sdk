using System.Globalization;
using System.Windows;

namespace Zidimi.UI.Wpf.Shell.Localization;

internal static class ShellLocalization
{
    internal static string Get(string key, string fallback)
        => Application.Current?.TryFindResource(key) as string ?? fallback;

    internal static string Format(string key, string fallback, params object[] args)
    {
        var template = Get(key, fallback);

        try
        {
            return string.Format(CultureInfo.CurrentCulture, template, args);
        }
        catch (FormatException)
        {
            return template;
        }
    }
}
