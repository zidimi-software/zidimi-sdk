using System.Collections.ObjectModel;
using System.Globalization;

namespace Zidimi.UI.Wpf.Services.Localization;

/// <summary>
/// Applies language dictionaries as high-priority application resources.
/// Additional Zidimi UI extension assemblies can be registered without creating
/// compile-time dependencies from the base UI package.
/// </summary>
public sealed class WpfLocalizationService : IWpfLocalizationService
{
    private readonly IReadOnlyList<WpfLocalizationSource> _sources;

    public WpfLocalizationService(
        IEnumerable<WpfLocalizationSource>? additionalSources = null)
    {
        var sources = new List<WpfLocalizationSource>
        {
            new("Zidimi.UI.Wpf")
        };

        if (additionalSources is not null)
        {
            sources.AddRange(additionalSources);
        }

        _sources = sources
            .Distinct()
            .ToArray();
    }

    public string CurrentCultureCode { get; private set; } = "en-US";

    public event EventHandler<string>? CultureChanged;

    public void SetCulture(string cultureCode)
    {
        if (string.IsNullOrWhiteSpace(cultureCode)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(cultureCode));

        _ = CultureInfo.GetCultureInfo(cultureCode);

        var application = Application.Current;
        if (application is null)
        {
            CurrentCultureCode = cultureCode;
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureCode);
            return;
        }

        var dictionaries = application.Resources.MergedDictionaries;

        RemovePreviouslyAppliedLanguageDictionaries(dictionaries);

        foreach (var source in _sources)
        {
            var resourceUri =
                $"pack://application:,,,/{source.AssemblyName};component/" +
                $"{source.ResourceDirectory.Trim('/')}/{cultureCode}.xaml";

            dictionaries.Add(
                new ResourceDictionary
                {
                    Source = new Uri(resourceUri, UriKind.Absolute)
                });
        }

        CurrentCultureCode = cultureCode;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureCode);
        CultureChanged?.Invoke(this, cultureCode);
    }

    private void RemovePreviouslyAppliedLanguageDictionaries(
        Collection<ResourceDictionary> dictionaries)
    {
        for (var index = dictionaries.Count - 1; index >= 0; index--)
        {
            var sourceUri = dictionaries[index].Source?.OriginalString;

            if (sourceUri is null)
            {
                continue;
            }

            if (_sources.Any(source =>
                sourceUri.Contains(
                    $"/{source.AssemblyName};component/{source.ResourceDirectory.Trim('/')}/",
                    StringComparison.OrdinalIgnoreCase)))
            {
                dictionaries.RemoveAt(index);
            }
        }
    }
}
