using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Purchase;

public sealed class Supplier : AuditableEntity, IOrganizationScoped
{
    private Supplier() { }
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Code { get; private set; } = default!;
    public string? ContactPerson { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string? TaxNumber { get; private set; }
    public decimal OutstandingBalance { get; private set; }
    public bool Status { get; private set; } = true;

    public static Supplier Create(Guid orgId, string name, string code, string? contactPerson, string? phone, string? email, string? address, string? taxNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return new Supplier
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Name = name.Trim(),
            Code = code.Trim().ToUpperInvariant(),
            ContactPerson = contactPerson?.Trim(),
            Phone = phone?.Trim(),
            Email = email?.Trim().ToLowerInvariant(),
            Address = address?.Trim(),
            TaxNumber = taxNumber?.Trim(),
            OutstandingBalance = 0,
            Status = true
        };
    }

    public void AdjustBalance(decimal delta)
    {
        OutstandingBalance = Math.Max(0, decimal.Round(OutstandingBalance + delta, 2));
        SetUpdatedAt();
    }

    public void SetStatus(bool active) { Status = active; SetUpdatedAt(); }
}

public sealed class PurchaseOrder : AuditableEntity, IOrganizationScoped
{
    private readonly List<PurchaseOrderItem> _items = [];
    private PurchaseOrder() { }

    public Guid OrganizationId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid SupplierId { get; private set; }
    public string OrderNumber { get; private set; } = default!;
    public DateOnly OrderDate { get; private set; }
    public DateOnly? ExpectedDate { get; private set; }
    public PurchaseOrderStatus Status { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal TaxTotal { get; private set; }
    public decimal GrandTotal { get; private set; }
    public string? Notes { get; private set; }
    public IReadOnlyCollection<PurchaseOrderItem> Items => _items.AsReadOnly();

    public static PurchaseOrder Create(Guid orgId, Guid branchId, Guid warehouseId, Guid supplierId, string orderNumber, DateOnly orderDate, DateOnly? expectedDate, string? notes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderNumber);
        return new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            SupplierId = supplierId,
            OrderNumber = orderNumber.Trim().ToUpperInvariant(),
            OrderDate = orderDate,
            ExpectedDate = expectedDate,
            Status = PurchaseOrderStatus.Draft,
            Notes = notes?.Trim()
        };
    }

    public void AddItem(Guid productId, decimal orderedQty, decimal unitCost, decimal taxRate)
    {
        if (orderedQty <= 0) throw new BusinessRuleException("InvalidQty", "Ordered quantity must be positive.");
        var item = PurchaseOrderItem.Create(OrganizationId, Id, productId, orderedQty, unitCost, taxRate);
        _items.Add(item);
        RecalculateTotals();
    }

    public void RecalculateTotals()
    {
        Subtotal = decimal.Round(_items.Sum(i => i.OrderedQty * i.UnitCost), 2);
        TaxTotal = decimal.Round(_items.Sum(i => i.OrderedQty * i.UnitCost * (i.TaxRate / 100m)), 2);
        GrandTotal = decimal.Round(Subtotal + TaxTotal, 2);
        SetUpdatedAt();
    }

    public void Approve()
    {
        if (Status != PurchaseOrderStatus.Draft) throw new BusinessRuleException("InvalidStatus", "Only draft POs can be approved.");
        if (_items.Count == 0) throw new BusinessRuleException("EmptyPurchaseOrder", "Cannot approve a purchase order without line items.");
        Status = PurchaseOrderStatus.Approved;
        SetUpdatedAt();
    }

    public void MarkReceivingProgress()
    {
        if (Status == PurchaseOrderStatus.Cancelled) throw new BusinessRuleException("CancelledPo", "Cancelled PO cannot be received.");
        Status = _items.All(i => i.ReceivedQty >= i.OrderedQty)
            ? PurchaseOrderStatus.Received
            : PurchaseOrderStatus.PartiallyReceived;
        SetUpdatedAt();
    }
}

public sealed class PurchaseOrderItem : AuditableEntity, IOrganizationScoped
{
    private PurchaseOrderItem() { }
    public Guid OrganizationId { get; private set; }
    public Guid PurchaseOrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal OrderedQty { get; private set; }
    public decimal ReceivedQty { get; private set; }
    public decimal UnitCost { get; private set; }
    public decimal TaxRate { get; private set; }
    public decimal LineTotal { get; private set; }

    public static PurchaseOrderItem Create(Guid orgId, Guid poId, Guid productId, decimal orderedQty, decimal unitCost, decimal taxRate)
    {
        var net = decimal.Round(orderedQty * unitCost, 2);
        var tax = decimal.Round(net * (taxRate / 100m), 2);
        return new PurchaseOrderItem
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            PurchaseOrderId = poId,
            ProductId = productId,
            OrderedQty = decimal.Round(orderedQty, 2),
            ReceivedQty = 0,
            UnitCost = Math.Max(0, decimal.Round(unitCost, 2)),
            TaxRate = Math.Clamp(decimal.Round(taxRate, 2), 0, 100),
            LineTotal = decimal.Round(net + tax, 2)
        };
    }

    public void RecordReceipt(decimal qty)
    {
        if (qty <= 0) throw new BusinessRuleException("InvalidQty", "Received quantity must be positive.");
        if (ReceivedQty + qty > OrderedQty) throw new BusinessRuleException("OverReceipt", "Received quantity exceeds ordered quantity.");
        ReceivedQty = decimal.Round(ReceivedQty + qty, 2);
        SetUpdatedAt();
    }
}

public sealed class GoodsReceipt : AuditableEntity, IOrganizationScoped
{
    private readonly List<GoodsReceiptItem> _items = [];
    private GoodsReceipt() { }
    public Guid OrganizationId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid SupplierId { get; private set; }
    public Guid PurchaseOrderId { get; private set; }
    public string ReceiptNumber { get; private set; } = default!;
    public DateOnly ReceivedDate { get; private set; }
    public string? Notes { get; private set; }
    public IReadOnlyCollection<GoodsReceiptItem> Items => _items.AsReadOnly();

    public static GoodsReceipt Create(Guid orgId, Guid branchId, Guid warehouseId, Guid supplierId, Guid poId, string receiptNumber, DateOnly receivedDate, string? notes) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            SupplierId = supplierId,
            PurchaseOrderId = poId,
            ReceiptNumber = receiptNumber.Trim().ToUpperInvariant(),
            ReceivedDate = receivedDate,
            Notes = notes?.Trim()
        };

    public void AddItem(Guid poItemId, Guid productId, decimal receivedQty, decimal rejectedQty, decimal unitCost, string? batchNumber, DateOnly? expiryDate)
    {
        _items.Add(GoodsReceiptItem.Create(OrganizationId, Id, poItemId, productId, receivedQty, rejectedQty, unitCost, batchNumber, expiryDate));
    }
}

public sealed class GoodsReceiptItem : AuditableEntity, IOrganizationScoped
{
    private GoodsReceiptItem() { }
    public Guid OrganizationId { get; private set; }
    public Guid GoodsReceiptId { get; private set; }
    public Guid PurchaseOrderItemId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal ReceivedQty { get; private set; }
    public decimal RejectedQty { get; private set; }
    public decimal UnitCost { get; private set; }
    public string? BatchNumber { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }

    public static GoodsReceiptItem Create(Guid orgId, Guid grnId, Guid poItemId, Guid productId, decimal receivedQty, decimal rejectedQty, decimal unitCost, string? batchNumber, DateOnly? expiryDate) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            GoodsReceiptId = grnId,
            PurchaseOrderItemId = poItemId,
            ProductId = productId,
            ReceivedQty = decimal.Round(receivedQty, 2),
            RejectedQty = Math.Max(0, decimal.Round(rejectedQty, 2)),
            UnitCost = Math.Max(0, decimal.Round(unitCost, 2)),
            BatchNumber = batchNumber?.Trim(),
            ExpiryDate = expiryDate
        };
}

public sealed class PurchaseBill : AuditableEntity, IOrganizationScoped
{
    private PurchaseBill() { }
    public Guid OrganizationId { get; private set; }
    public Guid SupplierId { get; private set; }
    public Guid? GoodsReceiptId { get; private set; }
    public string BillNumber { get; private set; } = default!;
    public DateOnly BillDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public decimal TotalAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public PurchaseBillStatus Status { get; private set; }

    public static PurchaseBill Create(Guid orgId, Guid supplierId, Guid? grnId, string billNumber, DateOnly billDate, DateOnly dueDate, decimal totalAmount) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            SupplierId = supplierId,
            GoodsReceiptId = grnId,
            BillNumber = billNumber.Trim().ToUpperInvariant(),
            BillDate = billDate,
            DueDate = dueDate,
            TotalAmount = Math.Max(0, decimal.Round(totalAmount, 2)),
            PaidAmount = 0,
            Status = PurchaseBillStatus.Open
        };

    public void ApplyPayment(decimal amount)
    {
        if (amount <= 0) throw new BusinessRuleException("InvalidAmount", "Payment amount must be positive.");
        if (PaidAmount + amount > TotalAmount) throw new BusinessRuleException("OverPayment", "Payment exceeds outstanding bill balance.");
        PaidAmount = decimal.Round(PaidAmount + amount, 2);
        Status = PaidAmount >= TotalAmount ? PurchaseBillStatus.Paid : PurchaseBillStatus.PartiallyPaid;
        SetUpdatedAt();
    }
}

public sealed class SupplierPayment : AuditableEntity, IOrganizationScoped
{
    private SupplierPayment() { }
    public Guid OrganizationId { get; private set; }
    public Guid SupplierId { get; private set; }
    public Guid PurchaseBillId { get; private set; }
    public string PaymentNumber { get; private set; } = default!;
    public DateOnly PaymentDate { get; private set; }
    public decimal Amount { get; private set; }
    public string PaymentMethod { get; private set; } = default!;
    public string? ReferenceNo { get; private set; }

    public static SupplierPayment Create(Guid orgId, Guid supplierId, Guid billId, string paymentNumber, DateOnly paymentDate, decimal amount, string method, string? refNo) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            SupplierId = supplierId,
            PurchaseBillId = billId,
            PaymentNumber = paymentNumber.Trim().ToUpperInvariant(),
            PaymentDate = paymentDate,
            Amount = decimal.Round(amount, 2),
            PaymentMethod = method.Trim(),
            ReferenceNo = refNo?.Trim()
        };
}
