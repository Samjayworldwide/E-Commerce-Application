namespace E_CommerceApplication.Infrastructure.Responses;

public sealed class OperationResult<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }

    private OperationResult(bool isSuccess, T? value, string? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public static OperationResult<T> Success(T value)
        => new(true, value, null);

    public static OperationResult<T> Failure(string error)
        => new(false, default, error);
}