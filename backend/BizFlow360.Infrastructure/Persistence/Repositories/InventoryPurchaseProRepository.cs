using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Inventory;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

public sealed class InventoryPurchaseProRepository : IInventoryPurchaseProRepository
{
    private readonly ApplicationDbContext _db;
    public InventoryPurchaseProRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<InventoryStockCount>> GetStockCountsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.InventoryStockCounts.AsNoTracking().Where(s => s.OrganizationId == orgId).OrderByDescending(s => s.CountedAtUtc).ToListAsync(ct);

    public async Task AddStockCountAsync(InventoryStockCount count, CancellationToken ct = default) =>
        await _db.InventoryStockCounts.AddAsync(count, ct);

    public async Task<IReadOnlyList<InventoryBatchLot>> GetBatchLotsAsync(Guid orgId, Guid? productId, CancellationToken ct = default)
    {
        var q = _db.InventoryBatchLots.AsNoTracking().Where(b => b.OrganizationId == orgId);
        if (productId.HasValue) q = q.Where(b => b.ProductId == productId.Value);
        return await q.OrderBy(b => b.ExpiryDate).ToListAsync(ct);
    }

    public async Task AddBatchLotAsync(InventoryBatchLot lot, CancellationToken ct = default) =>
        await _db.InventoryBatchLots.AddAsync(lot, ct);

    public async Task<IReadOnlyList<PurchaseRequisition>> GetRequisitionsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.PurchaseRequisitions.AsNoTracking().Where(r => r.OrganizationId == orgId).OrderByDescending(r => r.CreatedAtUtc).ToListAsync(ct);

    public Task<PurchaseRequisition?> GetRequisitionByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.PurchaseRequisitions.FirstOrDefaultAsync(r => r.OrganizationId == orgId && r.Id == id, ct);

    public async Task AddRequisitionAsync(PurchaseRequisition req, CancellationToken ct = default) =>
        await _db.PurchaseRequisitions.AddAsync(req, ct);

    public async Task<IReadOnlyList<PurchaseReturn>> GetPurchaseReturnsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.PurchaseReturns.AsNoTracking().Where(r => r.OrganizationId == orgId).OrderByDescending(r => r.ReturnDate).ToListAsync(ct);

    public async Task AddPurchaseReturnAsync(PurchaseReturn ret, CancellationToken ct = default) =>
        await _db.PurchaseReturns.AddAsync(ret, ct);
}