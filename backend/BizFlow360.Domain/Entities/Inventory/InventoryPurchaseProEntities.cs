using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Entities.Inventory;

public sealed class InventoryStockCount : AuditableEntity, IOrganizationScoped
{
    private InventoryStockCount() { }
    public Guid OrganizationId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal SystemQuantity { get; private set; }
    public decimal CountedQuantity { get; private set; }
    public decimal Variance { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CountedAtUtc { get; private set; }

    public static InventoryStockCount Create(
        Guid organizationId,
        Guid warehouseId,
        Guid productId,
        decimal systemQuantity,
        decimal countedQuantity,
        string? notes)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        if (warehouseId == Guid.Empty) throw new ArgumentException("WarehouseId is required.", nameof(warehouseId));
        if (productId == Guid.Empty) throw new ArgumentException("ProductId is required.", nameof(productId));

        var counted = Math.Max(0, decimal.Round(countedQuantity, 3));
        return new InventoryStockCount
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            WarehouseId = warehouseId,
            ProductId = productId,
            SystemQuantity = decimal.Round(systemQuantity, 3),
            CountedQuantity = counted,
            Variance = decimal.Round(counted - systemQuantity, 3),
            Notes = notes?.Trim(),
            CountedAtUtc = DateTime.UtcNow
        };
    }
}

public sealed class InventoryBatchLot : AuditableEntity, IOrganizationScoped
{
    private InventoryBatchLot() { }
    public Guid OrganizationId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid ProductId { get; private set; }
    public string BatchNumber { get; private set; } = default!;
    public DateOnly? ExpiryDate { get; private set; }
    public decimal QuantityRemaining { get; private set; }
    public decimal UnitCost { get; private set; }

    public static InventoryBatchLot Create(
        Guid organizationId,
        Guid warehouseId,
        Guid productId,
        string batchNumber,
        DateOnly? expiryDate,
        decimal quantityRemaining,
        decimal unitCost)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(batchNumber);
        return new InventoryBatchLot
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            WarehouseId = warehouseId,
            ProductId = productId,
            BatchNumber = batchNumber.Trim().ToUpperInvariant(),
            ExpiryDate = expiryDate,
            QuantityRemaining = Math.Max(0, decimal.Round(quantityRemaining, 3)),
            UnitCost = Math.Max(0, decimal.Round(unitCost, 2))
        };
    }
}

public sealed class PurchaseRequisition : AuditableEntity, IOrganizationScoped
{
    private PurchaseRequisition() { }
    public Guid OrganizationId { get; private set; }
    public string RequisitionNumber { get; private set; } = default!;
    public Guid BranchId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal RequestedQuantity { get; private set; }
    public DateOnly RequiredByDate { get; private set; }
    public string Status { get; private set; } = "Pending"; // Pending, Approved, Rejected, Converted
    public string? Notes { get; private set; }

    public static PurchaseRequisition Create(
        Guid organizationId,
        string requisitionNumber,
        Guid branchId,
        Guid productId,
        decimal requestedQuantity,
        DateOnly requiredByDate,
        string? notes)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(requisitionNumber);
        if (requestedQuantity <= 0) throw new BusinessRuleException("InvalidQty", "Requested quantity must be positive.");

        return new PurchaseRequisition
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            RequisitionNumber = requisitionNumber.Trim().ToUpperInvariant(),
            BranchId = branchId,
            ProductId = productId,
            RequestedQuantity = decimal.Round(requestedQuantity, 3),
            RequiredByDate = requiredByDate,
            Status = "Pending",
            Notes = notes?.Trim()
        };
    }

    public void SetStatus(string status)
    {
        Status = status.Trim();
        SetUpdatedAt();
    }
}

public sealed class PurchaseReturn : AuditableEntity, IOrganizationScoped
{
    private PurchaseReturn() { }
    public Guid OrganizationId { get; private set; }
    public string ReturnNumber { get; private set; } = default!;
    public Guid SupplierId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitCost { get; private set; }
    public decimal TotalCreditAmount { get; private set; }
    public string Reason { get; private set; } = default!;
    public DateOnly ReturnDate { get; private set; }

    public static PurchaseReturn Create(
        Guid organizationId,
        string returnNumber,
        Guid supplierId,
        Guid warehouseId,
        Guid productId,
        decimal quantity,
        decimal unitCost,
        string reason,
        DateOnly returnDate)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(returnNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (quantity <= 0) throw new BusinessRuleException("InvalidReturnQty", "Return quantity must be positive.");

        var q = decimal.Round(quantity, 3);
        var c = Math.Max(0, decimal.Round(unitCost, 2));
        return new PurchaseReturn
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            ReturnNumber = returnNumber.Trim().ToUpperInvariant(),
            SupplierId = supplierId,
            WarehouseId = warehouseId,
            ProductId = productId,
            Quantity = q,
            UnitCost = c,
            TotalCreditAmount = decimal.Round(q * c, 2),
            Reason = reason.Trim(),
            ReturnDate = returnDate
        };
    }
}