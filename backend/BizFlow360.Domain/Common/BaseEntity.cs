namespace BizFlow360.Domain.Common;

/// <summary>
/// Root base class for all domain entities.
/// Provides a strongly-typed Guid Id and domain event dispatch capabilities.
/// </summary>
public abstract class BaseEntity
{
    private readonly List<DomainEvent> _domainEvents = [];

    public Guid Id { get; protected set; } = Guid.NewGuid();

    public IReadOnlyCollection<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(DomainEvent domainEvent) =>
        _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
