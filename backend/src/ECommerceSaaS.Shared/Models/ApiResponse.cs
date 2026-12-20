namespace ECommerceSaaS.Shared.Models;

public sealed record ApiError(string Field, string Message);

public sealed class ApiResponse<T>
{
    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;

    public T? Data { get; init; }

    public IReadOnlyList<ApiError>? Errors { get; init; }

    public string? CorrelationId { get; init; }

    public static ApiResponse<T> Ok(T data, string message = "Operation successful") =>
        new() { Success = true, Message = message, Data = data };

    public static ApiResponse<T> Fail(
        string message,
        IReadOnlyList<ApiError>? errors = null,
        string? correlationId = null) =>
        new() { Success = false, Message = message, Errors = errors, CorrelationId = correlationId };
}
