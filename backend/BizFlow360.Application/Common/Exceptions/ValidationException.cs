namespace BizFlow360.Application.Common.Exceptions;

/// <summary>
/// Thrown by FluentValidation pipeline behaviour when a command/query fails validation.
/// Mapped to HTTP 400 by the global exception handler.
/// </summary>
public sealed class ValidationException : Exception
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more validation failures occurred.")
    {
        Errors = errors;
    }
}
