using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Inventory;

public sealed class InventoryCategory : AuditableEntity, IOrganizationScoped
{
    private InventoryCategory() { }
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Code { get; private set; }
    public bool Status { get; private set; } = true;

    public static InventoryCategory Create(Guid orgId, string name, string? code = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new InventoryCategory { Id = Guid.NewGuid(), OrganizationId = orgId, Name = name.Trim(), Code = code?.Trim().ToUpperInvariant(), Status = true };
    }
    public void Update(string name, string? code) { ArgumentException.ThrowIfNullOrWhiteSpace(name); Name = name.Trim(); Code = code?.Trim().ToUpperInvariant(); SetUpdatedAt(); }
    public void SetStatus(bool active) { Status = active; SetUpdatedAt(); }
}

public sealed class InventoryBrand : AuditableEntity, IOrganizationScoped
{
    private InventoryBrand() { }
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Code { get; private set; }
    public bool Status { get; private set; } = true;

    public static InventoryBrand Create(Guid orgId, string name, string? code = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new InventoryBrand { Id = Guid.NewGuid(), OrganizationId = orgId, Name = name.Trim(), Code = code?.Trim().ToUpperInvariant(), Status = true };
    }
    public void SetStatus(bool active) { Status = active; SetUpdatedAt(); }
}

public sealed class UnitOfMeasure : AuditableEntity, IOrganizationScoped
{
    private UnitOfMeasure() { }
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Symbol { get; private set; } = default!;
    public bool Status { get; private set; } = true;

    public static UnitOfMeasure Create(Guid orgId, string name, string symbol)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(symbol);
        return new UnitOfMeasure { Id = Guid.NewGuid(), OrganizationId = orgId, Name = name.Trim(), Symbol = symbol.Trim().ToUpperInvariant(), Status = true };
    }
    public void SetStatus(bool active) { Status = active; SetUpdatedAt(); }
}

public sealed class Warehouse : AuditableEntity, IOrganizationScoped
{
    private Warehouse() { }
    public Guid OrganizationId { get; private set; }
    public Guid BranchId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Code { get; private set; } = default!;
    public bool IsDefault { get; private set; }
    public bool AllowNegativeStock { get; private set; }
    public bool Status { get; private set; } = true;

    public static Warehouse Create(Guid orgId, Guid branchId, string name, string code, bool isDefault = false, bool allowNegativeStock = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return new Warehouse
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            BranchId = branchId,
            Name = name.Trim(),
            Code = code.Trim().ToUpperInvariant(),
            IsDefault = isDefault,
            AllowNegativeStock = allowNegativeStock,
            Status = true
        };
    }

    public void SetStatus(bool active) { Status = active; SetUpdatedAt(); }
}

public sealed class InventoryProduct : AuditableEntity, IOrganizationScoped
{
    private InventoryProduct() { }
    public Guid OrganizationId { get; private set; }
    public Guid? CategoryId { get; private set; }
    public Guid? BrandId { get; private set; }
    public Guid? UnitId { get; private set; }
    public string Sku { get; private set; } = default!;
    public string? Barcode { get; private set; }
    public string Name { get; private set; } = default!;
    public decimal CostPrice { get; private set; }
    public decimal SellingPrice { get; private set; }
    public decimal TaxRate { get; private set; }
    public decimal ReorderLevel { get; private set; }
    public bool TrackBatchExpiry { get; private set; }
    public bool Status { get; private set; } = true;

    public static InventoryProduct Create(
        Guid orgId, string sku, string name, decimal costPrice, decimal sellingPrice, decimal taxRate,
        decimal reorderLevel, Guid? categoryId = null, Guid? brandId = null, Guid? unitId = null,
        string? barcode = null, bool trackBatchExpiry = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new InventoryProduct
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            CategoryId = categoryId,
            BrandId = brandId,
            UnitId = unitId,
            Sku = sku.Trim().ToUpperInvariant(),
            Barcode = barcode?.Trim(),
            Name = name.Trim(),
            CostPrice = Math.Max(0, decimal.Round(costPrice, 2)),
            SellingPrice = Math.Max(0, decimal.Round(sellingPrice, 2)),
            TaxRate = Math.Clamp(decimal.Round(taxRate, 2), 0, 100),
            ReorderLevel = Math.Max(0, decimal.Round(reorderLevel, 2)),
            TrackBatchExpiry = trackBatchExpiry,
            Status = true
        };
    }

    public void Update(string name, decimal costPrice, decimal sellingPrice, decimal taxRate, decimal reorderLevel, string? barcode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        CostPrice = Math.Max(0, decimal.Round(costPrice, 2));
        SellingPrice = Math.Max(0, decimal.Round(sellingPrice, 2));
        TaxRate = Math.Clamp(decimal.Round(taxRate, 2), 0, 100);
        ReorderLevel = Math.Max(0, decimal.Round(reorderLevel, 2));
        Barcode = barcode?.Trim();
        SetUpdatedAt();
    }

    public void SetStatus(bool active) { Status = active; SetUpdatedAt(); }
}

public sealed class WarehouseStock : AuditableEntity, IOrganizationScoped
{
    private WarehouseStock() { }
    public Guid OrganizationId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal QuantityOnHand { get; private set; }
    public decimal ReservedQuantity { get; private set; }

    public static WarehouseStock Create(Guid orgId, Guid warehouseId, Guid productId) =>
        new() { Id = Guid.NewGuid(), OrganizationId = orgId, WarehouseId = warehouseId, ProductId = productId, QuantityOnHand = 0, ReservedQuantity = 0 };

    public decimal ApplyDelta(decimal delta, bool allowNegative)
    {
        var next = decimal.Round(QuantityOnHand + delta, 2);
        if (!allowNegative && next < 0)
            throw new BusinessRuleException("InsufficientStock", $"Insufficient stock. Available: {QuantityOnHand}, requested delta: {delta}.");
        QuantityOnHand = next;
        SetUpdatedAt();
        return QuantityOnHand;
    }

    public void Reserve(decimal qty)
    {
        if (qty <= 0) throw new BusinessRuleException("InvalidQuantity", "Reservation quantity must be positive.");
        if (QuantityOnHand - ReservedQuantity < qty)
            throw new BusinessRuleException("InsufficientAvailableStock", "Available stock is lower than reservation quantity.");
        ReservedQuantity = decimal.Round(ReservedQuantity + qty, 2);
        SetUpdatedAt();
    }
}

public sealed class StockLedgerEntry : AuditableEntity, IOrganizationScoped
{
    private StockLedgerEntry() { }
    public Guid OrganizationId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid ProductId { get; private set; }
    public StockTransactionType TransactionType { get; private set; }
    public decimal QuantityDelta { get; private set; }
    public decimal BalanceAfter { get; private set; }
    public decimal UnitCost { get; private set; }
    public string? ReferenceType { get; private set; }
    public string? ReferenceId { get; private set; }
    public string? BatchNumber { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public string? Notes { get; private set; }
    public DateTime TimestampUtc { get; private set; }

    public static StockLedgerEntry Create(
        Guid orgId, Guid warehouseId, Guid productId, StockTransactionType type, decimal delta,
        decimal balanceAfter, decimal unitCost, string? referenceType = null, string? referenceId = null,
        string? batchNumber = null, DateOnly? expiryDate = null, string? notes = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            WarehouseId = warehouseId,
            ProductId = productId,
            TransactionType = type,
            QuantityDelta = decimal.Round(delta, 2),
            BalanceAfter = decimal.Round(balanceAfter, 2),
            UnitCost = Math.Max(0, decimal.Round(unitCost, 2)),
            ReferenceType = referenceType?.Trim(),
            ReferenceId = referenceId?.Trim(),
            BatchNumber = batchNumber?.Trim(),
            ExpiryDate = expiryDate,
            Notes = notes?.Trim(),
            TimestampUtc = DateTime.UtcNow
        };
}
