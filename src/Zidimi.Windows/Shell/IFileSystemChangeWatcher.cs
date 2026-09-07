using System.IO;

namespace Zidimi.Windows.Shell;

/// <summary>Abstraction over Windows file-system change notifications used by UI consumers.</summary>
public interface IFileSystemChangeWatcher : IDisposable
{
    void Start(
        IEnumerable<string> paths,
        FileSystemEventHandler created,
        FileSystemEventHandler deleted,
        RenamedEventHandler renamed,
        ErrorEventHandler error);

    void Stop(
        FileSystemEventHandler? created = null,
        FileSystemEventHandler? deleted = null,
        RenamedEventHandler? renamed = null,
        ErrorEventHandler? error = null);
}
