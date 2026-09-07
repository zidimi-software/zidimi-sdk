namespace Zidimi.UI.Wpf.Services.Localization;

public interface IWpfLocalizationService
{
    string CurrentCultureCode { get; }
    event EventHandler<string>? CultureChanged;

    void SetCulture(string cultureCode);
}
