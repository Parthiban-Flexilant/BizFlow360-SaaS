namespace BizFlow360.Application.Common.Interfaces;

/// <summary>
/// Abstraction over the current date/time.
/// Injected so that use cases and tests can control time.
/// </summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
