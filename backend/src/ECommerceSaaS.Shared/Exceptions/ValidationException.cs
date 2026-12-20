using ECommerceSaaS.Shared.Models;

namespace ECommerceSaaS.Shared.Exceptions;

public sealed class ValidationException : AppException
{
    public ValidationException(IReadOnlyList<ApiError> errors, string message = "Validation failed")
        : base(message) => Errors = errors;

    public ValidationException(string field, string message)
        : this([new ApiError(field, message)])
    {
    }

    public ValidationException(string message)
        : this([], message)
    {
    }

    public IReadOnlyList<ApiError> Errors { get; }
}
