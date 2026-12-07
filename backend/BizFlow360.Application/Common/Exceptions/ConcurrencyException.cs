namespace BizFlow360.Application.Common.Exceptions;

/// <summary>
/// Thrown when an optimistic concurrency conflict occurs during entity/aggregate persistence.
/// </summary>
public class ConcurrencyException : Exception
{
    public ConcurrencyException(string message) : base(message) { }

    public ConcurrencyException(string message, Exception innerException) : base(message, innerException) { }
}
