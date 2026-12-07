namespace BizFlow360.Application.Common.Models;

/// <summary>
/// Consistent API response envelope.
/// All API responses are wrapped in this — success or failure.
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; init; }
    public T? Data { get; init; }
    public string? Message { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];

    public static ApiResponse<T> Ok(T data, string? message = null) =>
        new() { Success = true, Data = data, Message = message };

    public static ApiResponse<T> Fail(string error) =>
        new() { Success = false, Errors = [error] };

    public static ApiResponse<T> Fail(IEnumerable<string> errors) =>
        new() { Success = false, Errors = errors.ToList().AsReadOnly() };
}

/// <summary>Non-generic convenience for responses with no data payload.</summary>
public sealed class ApiResponse : ApiResponse<object?>
{
    public static ApiResponse Ok(string? message = null) =>
        new() { Success = true, Message = message };

    public new static ApiResponse Fail(string error) =>
        new() { Success = false, Errors = [error] };

    public new static ApiResponse Fail(IEnumerable<string> errors) =>
        new() { Success = false, Errors = errors.ToList().AsReadOnly() };
}
