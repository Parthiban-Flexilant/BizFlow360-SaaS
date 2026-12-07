using BizFlow360.Application.Common.Interfaces;

namespace BizFlow360.Infrastructure.Services;

/// <summary>
/// Provides the real UTC clock.
/// Replace with a fake in tests to control time deterministically.
/// </summary>
public sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
