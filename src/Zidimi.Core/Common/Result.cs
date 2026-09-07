namespace Zidimi.Core.Common;

/// <summary>
/// Represents a successful or failed operation without a return value.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, string? errorCode, string? errorMessage, Exception? exception)
    {
        if (isSuccess && (errorCode is not null || errorMessage is not null || exception is not null))
        {
            throw new InvalidOperationException("A successful result cannot contain error information.");
        }

        if (!isSuccess && string.IsNullOrWhiteSpace(errorMessage))
        {
            throw new InvalidOperationException("A failed result must contain an error message.");
        }

        IsSuccess = isSuccess;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        Exception = exception;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }
    public Exception? Exception { get; }

    public static Result Success()
        => new(true, null, null, null);

    public static Result Failure(
        string errorMessage,
        string? errorCode = null,
        Exception? exception = null)
        => new(false, errorCode, errorMessage, exception);

    public static Result<T> Success<T>(T value)
        => Result<T>.Success(value);

    public static Result<T> Failure<T>(
        string errorMessage,
        string? errorCode = null,
        Exception? exception = null)
        => Result<T>.Failure(errorMessage, errorCode, exception);
}
