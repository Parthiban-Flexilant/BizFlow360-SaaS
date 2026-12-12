using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Garage;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

public sealed class GarageEnhancementRepository : IGarageEnhancementRepository
{
    private readonly ApplicationDbContext _db;
    public GarageEnhancementRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<GarageServicePackage>> GetServicePackagesAsync(Guid organizationId, bool includeInactive, CancellationToken ct = default)
    {
        var query = _db.GarageServicePackages.AsNoTracking().Where(p => p.OrganizationId == organizationId);
        if (!includeInactive) query = query.Where(p => p.IsActive);
        return await query.OrderBy(p => p.Name).ToListAsync(ct);
    }

    public Task<GarageServicePackage?> GetServicePackageByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default) =>
        _db.GarageServicePackages.FirstOrDefaultAsync(p => p.OrganizationId == organizationId && p.Id == id, ct);

    public Task<bool> ServicePackageCodeExistsAsync(Guid organizationId, string code, CancellationToken ct = default)
    {
        var norm = code.Trim().ToUpperInvariant();
        return _db.GarageServicePackages.AnyAsync(p => p.OrganizationId == organizationId && p.Code == norm, ct);
    }

    public async Task AddServicePackageAsync(GarageServicePackage pkg, CancellationToken ct = default) =>
        await _db.GarageServicePackages.AddAsync(pkg, ct);

    public async Task<IReadOnlyList<GarageVehicleInspection>> GetInspectionsAsync(Guid organizationId, Guid? jobCardId, CancellationToken ct = default)
    {
        var query = _db.GarageVehicleInspections.AsNoTracking().Include(i => i.Items).AsSplitQuery()
            .Where(i => i.OrganizationId == organizationId);
        if (jobCardId.HasValue) query = query.Where(i => i.JobCardId == jobCardId.Value);
        return await query.OrderByDescending(i => i.InspectedAtUtc).ToListAsync(ct);
    }

    public async Task AddInspectionAsync(GarageVehicleInspection inspection, CancellationToken ct = default) =>
        await _db.GarageVehicleInspections.AddAsync(inspection, ct);

    public async Task<IReadOnlyList<GarageEstimate>> GetEstimatesAsync(Guid organizationId, Guid? jobCardId, CancellationToken ct = default)
    {
        var query = _db.GarageEstimates.AsNoTracking().Where(e => e.OrganizationId == organizationId);
        if (jobCardId.HasValue) query = query.Where(e => e.JobCardId == jobCardId.Value);
        return await query.OrderByDescending(e => e.CreatedAtUtc).ToListAsync(ct);
    }

    public Task<GarageEstimate?> GetEstimateByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default) =>
        _db.GarageEstimates.FirstOrDefaultAsync(e => e.OrganizationId == organizationId && e.Id == id, ct);

    public async Task AddEstimateAsync(GarageEstimate estimate, CancellationToken ct = default) =>
        await _db.GarageEstimates.AddAsync(estimate, ct);

    public async Task<IReadOnlyList<GarageServiceReminder>> GetServiceRemindersAsync(Guid organizationId, string? status, CancellationToken ct = default)
    {
        var query = _db.GarageServiceReminders.AsNoTracking().Where(r => r.OrganizationId == organizationId);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(r => r.Status == status.Trim());
        return await query.OrderBy(r => r.DueDateUtc).ToListAsync(ct);
    }

    public Task<GarageServiceReminder?> GetServiceReminderByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default) =>
        _db.GarageServiceReminders.FirstOrDefaultAsync(r => r.OrganizationId == organizationId && r.Id == id, ct);

    public async Task AddServiceReminderAsync(GarageServiceReminder reminder, CancellationToken ct = default) =>
        await _db.GarageServiceReminders.AddAsync(reminder, ct);

    public Task<GarageJobCard?> GetJobCardAsync(Guid organizationId, Guid jobCardId, CancellationToken ct = default) =>
        _db.GarageJobCards.AsNoTracking().FirstOrDefaultAsync(j => j.OrganizationId == organizationId && j.Id == jobCardId, ct);

    public Task<GarageCustomer?> GetCustomerAsync(Guid organizationId, Guid customerId, CancellationToken ct = default) =>
        _db.GarageCustomers.AsNoTracking().FirstOrDefaultAsync(c => c.OrganizationId == organizationId && c.Id == customerId, ct);

    public Task<GarageVehicle?> GetVehicleAsync(Guid organizationId, Guid vehicleId, CancellationToken ct = default) =>
        _db.GarageVehicles.AsNoTracking().FirstOrDefaultAsync(v => v.OrganizationId == organizationId && v.Id == vehicleId, ct);

    public async Task<IReadOnlyList<GarageJobCard>> GetAllJobCardsForDashboardAsync(Guid organizationId, CancellationToken ct = default) =>
        await _db.GarageJobCards.AsNoTracking().Where(j => j.OrganizationId == organizationId).ToListAsync(ct);
}