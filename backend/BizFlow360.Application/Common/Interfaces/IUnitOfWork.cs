namespace BizFlow360.Application.Common.Interfaces;

/// <summary>
/// Unit of Work — coordinates saving all aggregate changes in one transaction.
/// Dispatches domain events before persisting changes.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears tracked entities from the persistence context (e.g. after a concurrency conflict or rollback).
    /// </summary>
    void Clear();
}
