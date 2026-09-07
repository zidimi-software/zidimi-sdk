namespace Zidimi.Core.Localization;

public sealed record LanguageInfo(
    string Code,
    string NativeName,
    string EnglishName,
    string FilePath);
