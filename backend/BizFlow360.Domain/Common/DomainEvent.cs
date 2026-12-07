namespace BizFlow360.Domain.Common;

/// <summary>
/// Base class for domain events.
/// Raised by aggregates; dispatched by Application layer via MediatR.
/// </summary>
public abstract class DomainEvent
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
