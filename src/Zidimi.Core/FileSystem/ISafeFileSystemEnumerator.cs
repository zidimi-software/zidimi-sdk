namespace Zidimi.Core.FileSystem;

public interface ISafeFileSystemEnumerator
{
    IEnumerable<FileInfo> EnumerateFiles(
        string rootPath,
        SafeFileSystemEnumerationOptions? options = null,
        CancellationToken cancellationToken = default);
}
