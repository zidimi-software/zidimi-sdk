namespace Zidimi.Core.Common;

/// <summary>
/// Represents a successful or failed operation with a return value.
/// </summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(
        bool isSuccess,
        T? value,
        string? errorCode,
        string? errorMessage,
        Exception? exception)
        : base(isSuccess, errorCode, errorMessage, exception)
    {
        _value = value;
    }

    public T Value
        => IsSuccess
            ? _value!
            : throw new InvalidOperationException(
                $"Cannot access Value on a failed result: {ErrorMessage}");

    public static Result<T> Success(T value)
        => new(true, value, null, null, null);

    public static new Result<T> Failure(
        string errorMessage,
        string? errorCode = null,
        Exception? exception = null)
        => new(false, default, errorCode, errorMessage, exception);
}
