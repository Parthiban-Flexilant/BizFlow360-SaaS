using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Entities.Garage;
using BizFlow360.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

/// <summary>
/// Organization-isolated Garage repository.
/// Every query explicitly filters by OrganizationId (in addition to EF Core Global Query Filters)
/// so even Platform Admins cannot cross organization boundaries in Garage operations.
/// </summary>
public sealed class GarageRepository : IGarageRepository
{
    private readonly ApplicationDbContext _db;

    public GarageRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Branch>> GetBranchesAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Branches
            .AsNoTracking()
            .Where(b => b.OrganizationId == organizationId && b.Status == BranchStatus.Active)
            .OrderByDescending(b => b.IsMainBranch)
            .ThenBy(b => b.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<Branch?> GetBranchAsync(
        Guid organizationId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Branches
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.OrganizationId == organizationId && b.Id == branchId && b.Status == BranchStatus.Active, cancellationToken);
    }

    public async Task<(IReadOnlyList<GarageCustomer> Items, int TotalCount)> GetCustomersAsync(
        Guid organizationId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.GarageCustomers
            .AsNoTracking()
            .Where(c => c.OrganizationId == organizationId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c =>
                c.Name.Contains(term) ||
                c.Phone.Contains(term) ||
                (c.Email != null && c.Email.Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(c => c.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(c => c.Vehicles)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<GarageCustomer?> GetCustomerByIdAsync(
        Guid organizationId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        return await _db.GarageCustomers
            .Where(c => c.OrganizationId == organizationId && c.Id == customerId)
            .Include(c => c.Vehicles)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddCustomerAsync(GarageCustomer customer, CancellationToken cancellationToken = default)
    {
        await _db.GarageCustomers.AddAsync(customer, cancellationToken);
    }

    public async Task<IReadOnlyList<GarageVehicle>> GetVehiclesByCustomerAsync(
        Guid organizationId,
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        return await _db.GarageVehicles
            .AsNoTracking()
            .Where(v => v.OrganizationId == organizationId && v.CustomerId == customerId)
            .OrderByDescending(v => v.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<GarageVehicle?> GetVehicleByIdAsync(
        Guid organizationId,
        Guid vehicleId,
        CancellationToken cancellationToken = default)
    {
        return await _db.GarageVehicles
            .FirstOrDefaultAsync(v => v.OrganizationId == organizationId && v.Id == vehicleId, cancellationToken);
    }

    public async Task<bool> VehicleRegistrationExistsAsync(
        Guid organizationId,
        string normalizedRegistration,
        Guid? excludeVehicleId = null,
        CancellationToken cancellationToken = default)
    {
        return await _db.GarageVehicles
            .AsNoTracking()
            .AnyAsync(v =>
                v.OrganizationId == organizationId &&
                v.RegistrationNumber == normalizedRegistration &&
                (!excludeVehicleId.HasValue || v.Id != excludeVehicleId.Value),
                cancellationToken);
    }

    public async Task AddVehicleAsync(GarageVehicle vehicle, CancellationToken cancellationToken = default)
    {
        await _db.GarageVehicles.AddAsync(vehicle, cancellationToken);
    }

    public async Task<(IReadOnlyList<GarageJobCard> Items, int TotalCount)> GetJobCardsAsync(
        Guid organizationId,
        GarageJobCardStatus? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _db.GarageJobCards
            .AsNoTracking()
            .Where(j => j.OrganizationId == organizationId);

        if (status.HasValue)
        {
            query = query.Where(j => j.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(j =>
                j.JobNumber.Contains(term) ||
                j.Complaint.Contains(term) ||
                (j.InvoiceNumber != null && j.InvoiceNumber.Contains(term)) ||
                j.Customer.Name.Contains(term) ||
                j.Customer.Phone.Contains(term) ||
                j.Vehicle.RegistrationNumber.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(j => j.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(j => j.Branch)
            .Include(j => j.Customer)
            .Include(j => j.Vehicle)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<GarageJobCard>> GetJobCardsByVehicleAsync(
        Guid organizationId,
        Guid vehicleId,
        CancellationToken cancellationToken = default)
    {
        return await _db.GarageJobCards
            .AsNoTracking()
            .Where(j => j.OrganizationId == organizationId && j.VehicleId == vehicleId)
            .OrderByDescending(j => j.CreatedAtUtc)
            .Include(j => j.Branch)
            .Include(j => j.Customer)
            .Include(j => j.Vehicle)
            .ToListAsync(cancellationToken);
    }

    public async Task<GarageJobCard?> GetJobCardByIdAsync(
        Guid organizationId,
        Guid jobCardId,
        CancellationToken cancellationToken = default)
    {
        return await _db.GarageJobCards
            .Where(j => j.OrganizationId == organizationId && j.Id == jobCardId)
            .Include(j => j.Branch)
            .Include(j => j.Customer)
            .Include(j => j.Vehicle)
            .Include(j => j.Items)
            .Include(j => j.StatusHistory.OrderByDescending(h => h.ChangedAtUtc))
            .Include(j => j.Payments.OrderByDescending(p => p.PaidAtUtc))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddJobCardAsync(GarageJobCard jobCard, CancellationToken cancellationToken = default)
    {
        await _db.GarageJobCards.AddAsync(jobCard, cancellationToken);
    }
}
