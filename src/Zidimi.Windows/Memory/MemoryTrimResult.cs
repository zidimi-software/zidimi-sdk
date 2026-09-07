namespace Zidimi.Windows.Memory;

public sealed record MemoryTrimResult(
    bool Succeeded,
    int? NativeErrorCode = null,
    string? ErrorMessage = null)
{
    public static MemoryTrimResult Success()
        => new(true);

    public static MemoryTrimResult Failure(int errorCode, string errorMessage)
        => new(false, errorCode, errorMessage);
}
