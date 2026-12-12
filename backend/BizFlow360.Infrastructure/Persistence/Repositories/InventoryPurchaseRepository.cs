using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities.Inventory;
using BizFlow360.Domain.Entities.Purchase;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

public sealed class InventoryPurchaseRepository : IInventoryPurchaseRepository
{
    private readonly ApplicationDbContext _db;
    public InventoryPurchaseRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<InventoryCategory>> GetCategoriesAsync(Guid orgId, bool includeInactive, CancellationToken ct = default) =>
        await _db.InventoryCategories.AsNoTracking().Where(x => x.OrganizationId == orgId && (includeInactive || x.Status)).OrderBy(x => x.Name).ToListAsync(ct);

    public async Task AddCategoryAsync(InventoryCategory cat, CancellationToken ct = default) => await _db.InventoryCategories.AddAsync(cat, ct);

    public async Task<IReadOnlyList<InventoryBrand>> GetBrandsAsync(Guid orgId, bool includeInactive, CancellationToken ct = default) =>
        await _db.InventoryBrands.AsNoTracking().Where(x => x.OrganizationId == orgId && (includeInactive || x.Status)).OrderBy(x => x.Name).ToListAsync(ct);

    public async Task AddBrandAsync(InventoryBrand brand, CancellationToken ct = default) => await _db.InventoryBrands.AddAsync(brand, ct);

    public async Task<IReadOnlyList<UnitOfMeasure>> GetUnitsAsync(Guid orgId, bool includeInactive, CancellationToken ct = default) =>
        await _db.UnitsOfMeasure.AsNoTracking().Where(x => x.OrganizationId == orgId && (includeInactive || x.Status)).OrderBy(x => x.Name).ToListAsync(ct);

    public async Task AddUnitAsync(UnitOfMeasure unit, CancellationToken ct = default) => await _db.UnitsOfMeasure.AddAsync(unit, ct);

    public async Task<IReadOnlyList<Warehouse>> GetWarehousesAsync(Guid orgId, bool includeInactive, CancellationToken ct = default) =>
        await _db.Warehouses.AsNoTracking().Where(x => x.OrganizationId == orgId && (includeInactive || x.Status)).OrderBy(x => x.Name).ToListAsync(ct);

    public Task<Warehouse?> GetWarehouseByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.Warehouses.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddWarehouseAsync(Warehouse warehouse, CancellationToken ct = default) => await _db.Warehouses.AddAsync(warehouse, ct);

    public async Task<IReadOnlyList<InventoryProduct>> GetProductsAsync(Guid orgId, string? search, bool includeInactive, CancellationToken ct = default)
    {
        var q = _db.InventoryProducts.AsNoTracking().Where(x => x.OrganizationId == orgId && (includeInactive || x.Status));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x => x.Name.Contains(term) || x.Sku.Contains(term) || (x.Barcode != null && x.Barcode.Contains(term)));
        }
        return await q.OrderBy(x => x.Name).ToListAsync(ct);
    }

    public Task<InventoryProduct?> GetProductByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.InventoryProducts.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public Task<bool> SkuExistsAsync(Guid orgId, string sku, Guid? excludeId = null, CancellationToken ct = default)
    {
        var norm = sku.Trim().ToUpperInvariant();
        return _db.InventoryProducts.AnyAsync(x => x.OrganizationId == orgId && x.Sku == norm && (!excludeId.HasValue || x.Id != excludeId.Value), ct);
    }

    public async Task AddProductAsync(InventoryProduct product, CancellationToken ct = default) => await _db.InventoryProducts.AddAsync(product, ct);

    public Task<WarehouseStock?> GetStockAsync(Guid orgId, Guid warehouseId, Guid productId, CancellationToken ct = default) =>
        _db.WarehouseStocks.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.WarehouseId == warehouseId && x.ProductId == productId, ct);

    public async Task<IReadOnlyList<WarehouseStock>> GetStocksByOrgAsync(Guid orgId, Guid? warehouseId, CancellationToken ct = default)
    {
        var q = _db.WarehouseStocks.AsNoTracking().Where(x => x.OrganizationId == orgId);
        if (warehouseId.HasValue) q = q.Where(x => x.WarehouseId == warehouseId.Value);
        return await q.ToListAsync(ct);
    }

    public async Task AddStockAsync(WarehouseStock stock, CancellationToken ct = default) => await _db.WarehouseStocks.AddAsync(stock, ct);

    public async Task<IReadOnlyList<StockLedgerEntry>> GetStockLedgerAsync(Guid orgId, Guid? productId, Guid? warehouseId, CancellationToken ct = default)
    {
        var q = _db.StockLedgerEntries.AsNoTracking().Where(x => x.OrganizationId == orgId);
        if (productId.HasValue) q = q.Where(x => x.ProductId == productId.Value);
        if (warehouseId.HasValue) q = q.Where(x => x.WarehouseId == warehouseId.Value);
        return await q.OrderByDescending(x => x.TimestampUtc).Take(200).ToListAsync(ct);
    }

    public async Task AddStockLedgerAsync(StockLedgerEntry entry, CancellationToken ct = default) => await _db.StockLedgerEntries.AddAsync(entry, ct);

    public async Task<IReadOnlyList<Supplier>> GetSuppliersAsync(Guid orgId, string? search, bool includeInactive, CancellationToken ct = default)
    {
        var q = _db.Suppliers.AsNoTracking().Where(x => x.OrganizationId == orgId && (includeInactive || x.Status));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(x => x.Name.Contains(term) || x.Code.Contains(term));
        }
        return await q.OrderBy(x => x.Name).ToListAsync(ct);
    }

    public Task<Supplier?> GetSupplierByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.Suppliers.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddSupplierAsync(Supplier supplier, CancellationToken ct = default) => await _db.Suppliers.AddAsync(supplier, ct);

    public async Task<IReadOnlyList<PurchaseOrder>> GetPurchaseOrdersAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.PurchaseOrders.Include(x => x.Items).AsSplitQuery().AsNoTracking().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.OrderDate).ToListAsync(ct);

    public Task<PurchaseOrder?> GetPurchaseOrderByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.PurchaseOrders.Include(x => x.Items).FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddPurchaseOrderAsync(PurchaseOrder po, CancellationToken ct = default) => await _db.PurchaseOrders.AddAsync(po, ct);

    public async Task<IReadOnlyList<GoodsReceipt>> GetGoodsReceiptsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.GoodsReceipts.Include(x => x.Items).AsSplitQuery().AsNoTracking().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.ReceivedDate).ToListAsync(ct);

    public async Task AddGoodsReceiptAsync(GoodsReceipt grn, CancellationToken ct = default) => await _db.GoodsReceipts.AddAsync(grn, ct);

    public async Task<IReadOnlyList<PurchaseBill>> GetPurchaseBillsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.PurchaseBills.AsNoTracking().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.BillDate).ToListAsync(ct);

    public Task<PurchaseBill?> GetPurchaseBillByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.PurchaseBills.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddPurchaseBillAsync(PurchaseBill bill, CancellationToken ct = default) => await _db.PurchaseBills.AddAsync(bill, ct);

    public async Task AddSupplierPaymentAsync(SupplierPayment payment, CancellationToken ct = default) => await _db.SupplierPayments.AddAsync(payment, ct);
}
