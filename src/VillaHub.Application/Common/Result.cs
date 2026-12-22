namespace VillaHub.Application.Common;

public enum ResultStatus
{
    Success,
    ValidationError,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict
}

public class Result<T>
{
    public bool IsSuccess { get; init; }
    public ResultStatus Status { get; init; }
    public T? Data { get; init; }
    public string? Message { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    public static Result<T> Success(T data, string? message = null) =>
        new() { IsSuccess = true, Status = ResultStatus.Success, Data = data, Message = message };

    public static Result<T> Failure(ResultStatus status, string message, IReadOnlyList<string>? errors = null) =>
        new()
        {
            IsSuccess = false,
            Status = status,
            Message = message,
            Errors = errors ?? Array.Empty<string>()
        };

    public static Result<T> Validation(IEnumerable<string> errors)
    {
        var list = errors.ToList();
        return new Result<T>
        {
            IsSuccess = false,
            Status = ResultStatus.ValidationError,
            Message = "Validation failed.",
            Errors = list
        };
    }
}
