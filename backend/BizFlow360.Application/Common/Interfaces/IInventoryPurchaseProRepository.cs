using BizFlow360.Domain.Entities.Inventory;

namespace BizFlow360.Application.Common.Interfaces;

public interface IInventoryPurchaseProRepository
{
    Task<IReadOnlyList<InventoryStockCount>> GetStockCountsAsync(Guid orgId, CancellationToken ct = default);
    Task AddStockCountAsync(InventoryStockCount count, CancellationToken ct = default);

    Task<IReadOnlyList<InventoryBatchLot>> GetBatchLotsAsync(Guid orgId, Guid? productId, CancellationToken ct = default);
    Task AddBatchLotAsync(InventoryBatchLot lot, CancellationToken ct = default);

    Task<IReadOnlyList<PurchaseRequisition>> GetRequisitionsAsync(Guid orgId, CancellationToken ct = default);
    Task<PurchaseRequisition?> GetRequisitionByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddRequisitionAsync(PurchaseRequisition req, CancellationToken ct = default);

    Task<IReadOnlyList<PurchaseReturn>> GetPurchaseReturnsAsync(Guid orgId, CancellationToken ct = default);
    Task AddPurchaseReturnAsync(PurchaseReturn ret, CancellationToken ct = default);
}