using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence;

/// <summary>
/// Unit of Work implementation.
/// Dispatches queued domain events before persisting changes.
/// </summary>
public sealed class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private readonly IPublisher _publisher;

    public UnitOfWork(ApplicationDbContext context, IPublisher publisher)
    {
        _context = context;
        _publisher = publisher;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await DispatchDomainEventsAsync(cancellationToken);
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException("A concurrency conflict occurred while saving changes.", ex);
        }
    }

    public void Clear()
    {
        _context.ChangeTracker.Clear();
    }

    private async Task DispatchDomainEventsAsync(CancellationToken cancellationToken)
    {
        var entities = _context.ChangeTracker
            .Entries<BaseEntity>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .Select(e => e.Entity)
            .ToList();

        var events = entities.SelectMany(e => e.DomainEvents).ToList();
        entities.ForEach(e => e.ClearDomainEvents());

        foreach (var domainEvent in events)
        {
            if (domainEvent is INotification notification)
            {
                await _publisher.Publish(notification, cancellationToken);
            }
            else
            {
                var wrapperType = typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType());
                var wrapped = Activator.CreateInstance(wrapperType, domainEvent)!;
                await _publisher.Publish(wrapped, cancellationToken);
            }
        }
    }

    private sealed record DomainEventNotification<TDomainEvent>(TDomainEvent DomainEvent)
        : INotification where TDomainEvent : DomainEvent;
}
