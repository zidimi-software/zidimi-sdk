namespace Zidimi.Windows.Registry;

public sealed record RegistryReadResult<T>(
    bool Succeeded,
    bool ValueExists,
    T? Value,
    int? ErrorCode = null,
    string? ErrorMessage = null,
    Exception? Exception = null)
{
    public static RegistryReadResult<T> Success(T? value, bool valueExists)
        => new(true, valueExists, value);

    public static RegistryReadResult<T> Failure(Exception exception)
        => new(
            false,
            false,
            default,
            exception.HResult,
            exception.Message,
            exception);
}
