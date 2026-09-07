namespace Zidimi.UI.Wpf.Services.Localization;

public sealed record WpfLocalizationSource(
    string AssemblyName,
    string ResourceDirectory = "Localization");
