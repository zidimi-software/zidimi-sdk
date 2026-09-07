namespace Zidimi.Windows.Security;

public sealed record PrivilegeOperationResult(
    bool Succeeded,
    int? NativeErrorCode = null,
    string? ErrorMessage = null)
{
    public static PrivilegeOperationResult Success()
        => new(true);

    public static PrivilegeOperationResult Failure(
        int? errorCode,
        string errorMessage)
        => new(false, errorCode, errorMessage);
}
