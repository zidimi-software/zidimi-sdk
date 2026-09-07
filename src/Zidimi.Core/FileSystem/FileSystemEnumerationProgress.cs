namespace Zidimi.Core.FileSystem;

public sealed record FileSystemEnumerationProgress(
    string CurrentDirectory,
    long FilesDiscovered,
    long DirectoriesVisited);
