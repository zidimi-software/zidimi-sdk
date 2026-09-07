namespace Zidimi.Core.Localization;

public interface ILanguageService
{
    LanguageInfo CurrentLanguage { get; }
    IReadOnlyList<LanguageInfo> AvailableLanguages { get; }
    event EventHandler<LanguageInfo>? LanguageChanged;

    void SetLanguage(string languageCode);
    string GetString(string key, params object[] args);
    string this[string key] { get; }
    Task LoadLanguagesAsync(
        string directoryPath,
        string defaultLanguage = "en-US",
        CancellationToken cancellationToken = default);
}
