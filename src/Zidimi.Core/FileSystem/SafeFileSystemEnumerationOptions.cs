namespace Zidimi.Core.FileSystem;

public sealed class SafeFileSystemEnumerationOptions
{
    public string SearchPattern { get; init; } = "*";
    public SearchOption SearchOption { get; init; } = SearchOption.AllDirectories;
    public bool FollowReparsePoints { get; init; }
    public bool IncludeHiddenFiles { get; init; } = true;
    public bool IncludeSystemFiles { get; init; } = true;
    public int? MaxDepth { get; init; }
    public int ProgressInterval { get; init; } = 256;
    public IProgress<FileSystemEnumerationProgress>? Progress { get; init; }
    public Action<FileSystemEnumerationError>? ErrorHandler { get; init; }
}
