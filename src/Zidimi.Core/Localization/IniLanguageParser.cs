using System.Text;

namespace Zidimi.Core.Localization;

public static class IniLanguageParser
{
    public static Dictionary<string, string> Parse(string content)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var reader = new StringReader(content);

        var currentSection = string.Empty;
        string? line;

        while ((line = reader.ReadLine()) is not null)
        {
            var trimmed = line.Trim();

            if (string.IsNullOrWhiteSpace(trimmed)
                || trimmed.StartsWith(';')
                || trimmed.StartsWith('#'))
            {
                continue;
            }

            if (trimmed.StartsWith('[') && trimmed.EndsWith(']'))
            {
                currentSection = trimmed[1..^1].Trim();
                continue;
            }

            var equalsIndex = trimmed.IndexOf('=');
            if (equalsIndex <= 0)
            {
                continue;
            }

            var key = trimmed[..equalsIndex].Trim();
            var value = trimmed[(equalsIndex + 1)..].Trim()
                .Replace(@"\n", "\n", StringComparison.Ordinal)
                .Replace(@"\t", "\t", StringComparison.Ordinal);

            values[key] = value;

            if (!string.IsNullOrEmpty(currentSection))
            {
                values[$"{currentSection}.{key}"] = value;
                values[$"Lng.{currentSection}.{key}"] = value;
            }
        }

        return values;
    }

    public static async Task<Dictionary<string, string>> ParseFileAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        var content = await File.ReadAllTextAsync(
            filePath,
            Encoding.UTF8,
            cancellationToken).ConfigureAwait(false);

        return Parse(content);
    }
}
