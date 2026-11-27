using System.Globalization;
using System.Text;

namespace Zidimi.Core.Localization;

/// <summary>
/// File-backed localization service with an explicit fallback language.
/// </summary>
public sealed class LanguageService : ILanguageService
{
    private readonly Dictionary<string, string> _currentStrings =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, string> _fallbackStrings =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly List<LanguageInfo> _languages = [];
    private readonly IReadOnlyList<LanguageInfo> _languagesView;
    private readonly object _syncRoot = new();

    private string _fallbackLanguageCode = "en-US";

    public LanguageService()
    {
        _languagesView = _languages.AsReadOnly();
    }

    public LanguageInfo CurrentLanguage { get; private set; } =
        new("en-US", "English", "English", string.Empty);

    public IReadOnlyList<LanguageInfo> AvailableLanguages => _languagesView;

    public event EventHandler<LanguageInfo>? LanguageChanged;

    public string this[string key] => GetString(key);

    public string GetString(string key, params object[] args)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(key));

        string template;

        lock (_syncRoot)
        {
            if (!_currentStrings.TryGetValue(key, out template!)
                && !_fallbackStrings.TryGetValue(key, out template!))
            {
                return key;
            }
        }

        if (args.Length == 0)
        {
            return template;
        }

        try
        {
            return string.Format(CultureInfo.CurrentCulture, template, args);
        }
        catch (FormatException)
        {
            return template;
        }
    }

    public void SetLanguage(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(languageCode));

        var target = _languages.FirstOrDefault(
            language => language.Code.Equals(languageCode, StringComparison.OrdinalIgnoreCase));

        if (target is null || !File.Exists(target.FilePath))
        {
            return;
        }

        Dictionary<string, string> values;

        try
        {
            values = IniLanguageParser.Parse(
                File.ReadAllText(target.FilePath, Encoding.UTF8));
        }
        catch (IOException)
        {
            return;
        }
        catch (UnauthorizedAccessException)
        {
            return;
        }

        lock (_syncRoot)
        {
            _currentStrings.Clear();

            foreach (var pair in values)
            {
                _currentStrings[pair.Key] = pair.Value;
            }

            CurrentLanguage = target;
        }

        LanguageChanged?.Invoke(this, target);
    }

    public async Task LoadLanguagesAsync(
        string directoryPath,
        string defaultLanguage = "en-US",
        CancellationToken cancellationToken = default)
    {
        _fallbackLanguageCode = defaultLanguage;

        if (!Directory.Exists(directoryPath))
        {
            return;
        }

        var discoveredLanguages = new List<LanguageInfo>();

        foreach (var filePath in Directory.EnumerateFiles(directoryPath, "*.lng"))
        {
            cancellationToken.ThrowIfCancellationRequested();

            Dictionary<string, string> values;

            try
            {
                values = await IniLanguageParser.ParseFileAsync(
                    filePath,
                    cancellationToken).ConfigureAwait(false);
            }
            catch (IOException)
            {
                continue;
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }

            var code = values.GetValueOrDefault(
                "Meta.Code",
                values.GetValueOrDefault(
                    "LanguageCode",
                    Path.GetFileNameWithoutExtension(filePath)));

            var nativeName = values.GetValueOrDefault(
                "Meta.NativeName",
                values.GetValueOrDefault("NativeName", code));

            var englishName = values.GetValueOrDefault(
                "Meta.Name",
                values.GetValueOrDefault("EnglishName", code));

            discoveredLanguages.Add(
                new LanguageInfo(code, nativeName, englishName, filePath));
        }

        lock (_syncRoot)
        {
            _languages.Clear();
            _languages.AddRange(
                discoveredLanguages.OrderBy(language => language.EnglishName));
        }

        var fallbackLanguage = _languages.FirstOrDefault(
            language => language.Code.Equals(
                _fallbackLanguageCode,
                StringComparison.OrdinalIgnoreCase));

        if (fallbackLanguage is not null && File.Exists(fallbackLanguage.FilePath))
        {
            var fallbackValues = await IniLanguageParser.ParseFileAsync(
                fallbackLanguage.FilePath,
                cancellationToken).ConfigureAwait(false);

            lock (_syncRoot)
            {
                _fallbackStrings.Clear();

                foreach (var pair in fallbackValues)
                {
                    _fallbackStrings[pair.Key] = pair.Value;
                }
            }
        }

        var selectedLanguage = fallbackLanguage ?? _languages.FirstOrDefault();
        if (selectedLanguage is not null)
        {
            SetLanguage(selectedLanguage.Code);
        }
    }
}
