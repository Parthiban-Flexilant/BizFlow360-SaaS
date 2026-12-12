using BizFlow360.Domain.Entities.Inventory;
using BizFlow360.Domain.Entities.Purchase;

namespace BizFlow360.Application.Common.Interfaces;

public interface IInventoryPurchaseRepository
{
    Task<IReadOnlyList<InventoryCategory>> GetCategoriesAsync(Guid orgId, bool includeInactive, CancellationToken ct = default);
    Task AddCategoryAsync(InventoryCategory cat, CancellationToken ct = default);
    Task<IReadOnlyList<InventoryBrand>> GetBrandsAsync(Guid orgId, bool includeInactive, CancellationToken ct = default);
    Task AddBrandAsync(InventoryBrand brand, CancellationToken ct = default);
    Task<IReadOnlyList<UnitOfMeasure>> GetUnitsAsync(Guid orgId, bool includeInactive, CancellationToken ct = default);
    Task AddUnitAsync(UnitOfMeasure unit, CancellationToken ct = default);
    Task<IReadOnlyList<Warehouse>> GetWarehousesAsync(Guid orgId, bool includeInactive, CancellationToken ct = default);
    Task<Warehouse?> GetWarehouseByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddWarehouseAsync(Warehouse warehouse, CancellationToken ct = default);
    Task<IReadOnlyList<InventoryProduct>> GetProductsAsync(Guid orgId, string? search, bool includeInactive, CancellationToken ct = default);
    Task<InventoryProduct?> GetProductByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task<bool> SkuExistsAsync(Guid orgId, string sku, Guid? excludeId = null, CancellationToken ct = default);
    Task AddProductAsync(InventoryProduct product, CancellationToken ct = default);
    Task<WarehouseStock?> GetStockAsync(Guid orgId, Guid warehouseId, Guid productId, CancellationToken ct = default);
    Task<IReadOnlyList<WarehouseStock>> GetStocksByOrgAsync(Guid orgId, Guid? warehouseId, CancellationToken ct = default);
    Task AddStockAsync(WarehouseStock stock, CancellationToken ct = default);
    Task<IReadOnlyList<StockLedgerEntry>> GetStockLedgerAsync(Guid orgId, Guid? productId, Guid? warehouseId, CancellationToken ct = default);
    Task AddStockLedgerAsync(StockLedgerEntry entry, CancellationToken ct = default);

    Task<IReadOnlyList<Supplier>> GetSuppliersAsync(Guid orgId, string? search, bool includeInactive, CancellationToken ct = default);
    Task<Supplier?> GetSupplierByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddSupplierAsync(Supplier supplier, CancellationToken ct = default);
    Task<IReadOnlyList<PurchaseOrder>> GetPurchaseOrdersAsync(Guid orgId, CancellationToken ct = default);
    Task<PurchaseOrder?> GetPurchaseOrderByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddPurchaseOrderAsync(PurchaseOrder po, CancellationToken ct = default);
    Task<IReadOnlyList<GoodsReceipt>> GetGoodsReceiptsAsync(Guid orgId, CancellationToken ct = default);
    Task AddGoodsReceiptAsync(GoodsReceipt grn, CancellationToken ct = default);
    Task<IReadOnlyList<PurchaseBill>> GetPurchaseBillsAsync(Guid orgId, CancellationToken ct = default);
    Task<PurchaseBill?> GetPurchaseBillByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddPurchaseBillAsync(PurchaseBill bill, CancellationToken ct = default);
    Task AddSupplierPaymentAsync(SupplierPayment payment, CancellationToken ct = default);
}
