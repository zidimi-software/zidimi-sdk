namespace Zidimi.Windows.Shell;

/// <summary>Windows-backed file-system watcher with deterministic subscription cleanup.</summary>
public sealed class WindowsFileSystemWatcher : IFileSystemChangeWatcher
{
    private List<FileSystemWatcher>? _watchers;
    private bool _disposed;

    public void Start(
        IEnumerable<string> paths,
        FileSystemEventHandler created,
        FileSystemEventHandler deleted,
        RenamedEventHandler renamed,
        ErrorEventHandler error)
    {
        if (paths is null) throw new ArgumentNullException(nameof(paths));
        if (created is null) throw new ArgumentNullException(nameof(created));
        if (deleted is null) throw new ArgumentNullException(nameof(deleted));
        if (renamed is null) throw new ArgumentNullException(nameof(renamed));
        if (error is null) throw new ArgumentNullException(nameof(error));

        if (_disposed)
            return;

        Stop();
        _watchers = [];

        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                continue;

            try
            {
                var watcher = new FileSystemWatcher(path)
                {
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName,
                    IncludeSubdirectories = false,
                    EnableRaisingEvents = true
                };

                watcher.Created += created;
                watcher.Deleted += deleted;
                watcher.Renamed += renamed;
                watcher.Error += error;
                _watchers.Add(watcher);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
            catch (System.Security.SecurityException) { }
        }
    }

    public void Stop(
        FileSystemEventHandler? created = null,
        FileSystemEventHandler? deleted = null,
        RenamedEventHandler? renamed = null,
        ErrorEventHandler? error = null)
    {
        if (_watchers is null)
            return;

        foreach (var watcher in _watchers)
        {
            try
            {
                watcher.EnableRaisingEvents = false;
                if (created is not null) watcher.Created -= created;
                if (deleted is not null) watcher.Deleted -= deleted;
                if (renamed is not null) watcher.Renamed -= renamed;
                if (error is not null) watcher.Error -= error;
                watcher.Dispose();
            }
            catch (ObjectDisposedException) { }
        }

        _watchers.Clear();
        _watchers = null;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Stop();
    }
}
