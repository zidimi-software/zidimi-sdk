namespace Zidimi.Core.Helpers;

/// <summary>
/// Path normalization and safety helpers shared by Zidimi products.
/// </summary>
public static class PathHelper
{
    private static readonly HashSet<char> InvalidFileNameCharacters =
        new(Path.GetInvalidFileNameChars());
    public static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        var fullPath = Path.GetFullPath(path);

        if (Path.GetPathRoot(fullPath)?.Equals(fullPath, StringComparison.OrdinalIgnoreCase) == true)
        {
            return fullPath;
        }

        return fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    public static string SanitizeFileName(string fileName, char replacement = '_')
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return "file";
        }

        var characters = fileName.ToCharArray();

        for (var index = 0; index < characters.Length; index++)
        {
            if (InvalidFileNameCharacters.Contains(characters[index]))
            {
                characters[index] = replacement;
            }
        }

        return new string(characters);
    }

    public static bool IsSubdirectoryOf(string parentPath, string childPath)
    {
        var parent = NormalizePath(parentPath);
        var child = NormalizePath(childPath);

        if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(child))
        {
            return false;
        }

#if NETFRAMEWORK
        var parentWithSep = parent.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? parent
            : parent + Path.DirectorySeparatorChar;
        return child.StartsWith(parentWithSep, StringComparison.OrdinalIgnoreCase) && child.Length > parentWithSep.Length;
#else
        var relativePath = Path.GetRelativePath(parent, child);

        if (relativePath is "." or "")
        {
            return false;
        }

        return !relativePath.Equals("..", StringComparison.Ordinal)
            && !relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
            && !Path.IsPathRooted(relativePath);
#endif
    }

    public static void EnsureDirectoryExists(string path, bool pathIsDirectory = false)
    {
        var directoryPath = pathIsDirectory ? path : Path.GetDirectoryName(path);

        if (!string.IsNullOrWhiteSpace(directoryPath))
        {
            Directory.CreateDirectory(directoryPath);
        }
    }
}
