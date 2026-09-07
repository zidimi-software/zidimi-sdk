namespace Zidimi.Windows.Registry;

public sealed record RegistryOperationResult(
    bool Succeeded,
    int? ErrorCode = null,
    string? ErrorMessage = null,
    Exception? Exception = null)
{
    public static RegistryOperationResult Success()
        => new(true);

    public static RegistryOperationResult Failure(Exception exception)
        => new(
            false,
            exception.HResult,
            exception.Message,
            exception);
}
