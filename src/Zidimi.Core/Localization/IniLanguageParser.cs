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
                || trimmed.StartsWith(";", StringComparison.Ordinal)
                || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            if (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal))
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
                .Replace(@"\n", "\n")
                .Replace(@"\t", "\t");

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
#if NETFRAMEWORK
        cancellationToken.ThrowIfCancellationRequested();
        var content = File.ReadAllText(filePath, Encoding.UTF8);
        await Task.CompletedTask.ConfigureAwait(false);
#else
        var content = await File.ReadAllTextAsync(
            filePath,
            Encoding.UTF8,
            cancellationToken).ConfigureAwait(false);
#endif

        return Parse(content);
    }
}
