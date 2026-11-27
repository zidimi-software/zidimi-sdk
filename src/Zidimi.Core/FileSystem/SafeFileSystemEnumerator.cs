namespace Zidimi.Core.FileSystem;

/// <summary>
/// Streaming, cancellation-aware file enumeration that skips directory reparse points by default,
/// prevents link cycles when following them, and reports inaccessible paths without aborting the scan.
/// </summary>
public sealed class SafeFileSystemEnumerator : ISafeFileSystemEnumerator
{
    public IEnumerable<FileInfo> EnumerateFiles(
        string rootPath,
        SafeFileSystemEnumerationOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rootPath)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(rootPath));
        options ??= new SafeFileSystemEnumerationOptions();
        ValidateOptions(options);

        if (!Directory.Exists(rootPath)) yield break;

#if NETFRAMEWORK
        var comparer = StringComparer.OrdinalIgnoreCase;
#else
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
#endif
        var visitedDirectories = new HashSet<string>(comparer);
        var root = new DirectoryInfo(rootPath);

        FileAttributes rootAttributes;
        try
        {
            rootAttributes = root.Attributes;
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            ReportError(options, root.FullName, exception);
            yield break;
        }

        if (!options.FollowReparsePoints && rootAttributes.HasFlag(FileAttributes.ReparsePoint))
            yield break;

        if (!TryMarkVisited(root, rootAttributes, options, visitedDirectories, out var rootError))
        {
            if (rootError != null) ReportError(options, root.FullName, rootError);
            yield break;
        }

        int progressInterval = Math.Max(1, options.ProgressInterval);
        var pendingDirectories = new Stack<(DirectoryInfo Directory, int Depth)>();
        pendingDirectories.Push((root, 0));

        long filesDiscovered = 0;
        long directoriesVisited = 0;

        while (pendingDirectories.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (currentDirectory, depth) = pendingDirectories.Pop();
            directoriesVisited++;

            foreach (var file in EnumerateCurrentDirectoryFiles(currentDirectory, options, cancellationToken))
            {
                filesDiscovered++;
                if (filesDiscovered % progressInterval == 0)
                {
                    options.Progress?.Report(new FileSystemEnumerationProgress(
                        currentDirectory.FullName,
                        filesDiscovered,
                        directoriesVisited));
                }

                yield return file;
            }

            if (options.SearchOption != SearchOption.AllDirectories) continue;
            if (options.MaxDepth.HasValue && depth >= options.MaxDepth.Value) continue;

            IEnumerable<DirectoryInfo> subDirectories;
            try
            {
                subDirectories = currentDirectory.EnumerateDirectories("*", SearchOption.TopDirectoryOnly);
            }
            catch (Exception exception) when (IsRecoverable(exception))
            {
                ReportError(options, currentDirectory.FullName, exception);
                continue;
            }

            using var directoryEnumerator = subDirectories.GetEnumerator();
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                DirectoryInfo directory;
                try
                {
                    if (!directoryEnumerator.MoveNext()) break;
                    directory = directoryEnumerator.Current;
                }
                catch (Exception exception) when (IsRecoverable(exception))
                {
                    ReportError(options, currentDirectory.FullName, exception);
                    break;
                }

                FileAttributes attributes;
                try
                {
                    attributes = directory.Attributes;
                }
                catch (Exception exception) when (IsRecoverable(exception))
                {
                    ReportError(options, directory.FullName, exception);
                    continue;
                }

                if (!options.FollowReparsePoints && attributes.HasFlag(FileAttributes.ReparsePoint))
                    continue;

                if (!TryMarkVisited(directory, attributes, options, visitedDirectories, out var error))
                {
                    if (error != null) ReportError(options, directory.FullName, error);
                    continue;
                }

                pendingDirectories.Push((directory, depth + 1));
            }
        }

        options.Progress?.Report(new FileSystemEnumerationProgress(root.FullName, filesDiscovered, directoriesVisited));
    }

    private static IEnumerable<FileInfo> EnumerateCurrentDirectoryFiles(
        DirectoryInfo directory,
        SafeFileSystemEnumerationOptions options,
        CancellationToken cancellationToken)
    {
        IEnumerable<FileInfo> files;
        try
        {
            files = directory.EnumerateFiles(options.SearchPattern, SearchOption.TopDirectoryOnly);
        }
        catch (Exception exception) when (IsRecoverable(exception))
        {
            ReportError(options, directory.FullName, exception);
            yield break;
        }

        using var enumerator = files.GetEnumerator();
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            FileInfo file;
            try
            {
                if (!enumerator.MoveNext()) break;
                file = enumerator.Current;
            }
            catch (Exception exception) when (IsRecoverable(exception))
            {
                ReportError(options, directory.FullName, exception);
                yield break;
            }

            FileAttributes attributes;
            try
            {
                attributes = file.Attributes;
            }
            catch (Exception exception) when (IsRecoverable(exception))
            {
                ReportError(options, file.FullName, exception);
                continue;
            }

            if (ShouldInclude(attributes, options)) yield return file;
        }
    }

    private static bool TryMarkVisited(
        DirectoryInfo directory,
        FileAttributes attributes,
        SafeFileSystemEnumerationOptions options,
        HashSet<string> visited,
        out Exception? error)
    {
        error = null;
        try
        {
            string identityPath = directory.FullName;
#if !NETFRAMEWORK
            if (options.FollowReparsePoints && attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                var target = directory.ResolveLinkTarget(returnFinalTarget: true);
                if (target != null) identityPath = target.FullName;
            }

            identityPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(identityPath));
#else
            identityPath = Path.GetFullPath(identityPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
#endif
            return visited.Add(identityPath);
        }
        catch (Exception exception) when (IsRecoverable(exception) || exception is ArgumentException or NotSupportedException)
        {
            error = exception;
            return false;
        }
    }

    private static void ValidateOptions(SafeFileSystemEnumerationOptions options)
    {
        if (options.MaxDepth is < 0)
            throw new ArgumentOutOfRangeException(nameof(options), "MaxDepth must be null or non-negative.");
        if (options.ProgressInterval <= 0)
            throw new ArgumentOutOfRangeException(nameof(options), "ProgressInterval must be positive.");
#if NETFRAMEWORK
        if (string.IsNullOrWhiteSpace(options.SearchPattern))
            throw new ArgumentException("SearchPattern cannot be null or whitespace.", nameof(options));
#else
        if (string.IsNullOrWhiteSpace(options.SearchPattern)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(options.SearchPattern));
#endif
    }

    private static bool ShouldInclude(FileAttributes attributes, SafeFileSystemEnumerationOptions options)
    {
        if (!options.IncludeHiddenFiles && attributes.HasFlag(FileAttributes.Hidden)) return false;
        if (!options.IncludeSystemFiles && attributes.HasFlag(FileAttributes.System)) return false;
        return true;
    }

    private static void ReportError(SafeFileSystemEnumerationOptions options, string path, Exception exception)
        => options.ErrorHandler?.Invoke(new FileSystemEnumerationError(path, exception));

    private static bool IsRecoverable(Exception exception)
        => exception is UnauthorizedAccessException or IOException or System.Security.SecurityException;
}
