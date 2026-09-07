namespace Zidimi.Core.FileSystem;

public sealed record FileSystemEnumerationError(
    string Path,
    Exception Exception);
