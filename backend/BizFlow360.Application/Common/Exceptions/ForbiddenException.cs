namespace BizFlow360.Application.Common.Exceptions;

/// <summary>
/// Thrown when an operation is not permitted due to business policy (not auth).
/// Mapped to HTTP 403 by the global exception handler.
/// </summary>
public sealed class ForbiddenException : Exception
{
    public ForbiddenException(string message) : base(message) { }
}
