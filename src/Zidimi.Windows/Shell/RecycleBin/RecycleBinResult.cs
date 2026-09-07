namespace Zidimi.Windows.Shell.RecycleBin;

public sealed record RecycleBinResult(
    bool Succeeded,
    int NativeResultCode = 0,
    bool WasAborted = false,
    string? ErrorMessage = null);
