using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Sales;

public sealed class SalesCustomer : AuditableEntity, IOrganizationScoped
{
    private SalesCustomer() { }
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Code { get; private set; } = default!;
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string? TaxNumber { get; private set; }
    public decimal CreditLimit { get; private set; }
    public decimal OutstandingBalance { get; private set; }
    public bool Status { get; private set; } = true;

    public static SalesCustomer Create(Guid orgId, string name, string code, string? phone, string? email, string? address, string? taxNumber, decimal creditLimit = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return new SalesCustomer
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Name = name.Trim(),
            Code = code.Trim().ToUpperInvariant(),
            Phone = phone?.Trim(),
            Email = email?.Trim().ToLowerInvariant(),
            Address = address?.Trim(),
            TaxNumber = taxNumber?.Trim(),
            CreditLimit = Math.Max(0, decimal.Round(creditLimit, 2)),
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

public sealed class SalesOrder : AuditableEntity, IOrganizationScoped
{
    private readonly List<SalesOrderItem> _items = [];
    private SalesOrder() { }
    public Guid OrganizationId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid CustomerId { get; private set; }
    public string OrderNumber { get; private set; } = default!;
    public DateOnly OrderDate { get; private set; }
    public bool IsPosSale { get; private set; }
    public SalesOrderStatus Status { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal DiscountTotal { get; private set; }
    public decimal TaxTotal { get; private set; }
    public decimal GrandTotal { get; private set; }
    public IReadOnlyCollection<SalesOrderItem> Items => _items.AsReadOnly();

    public static SalesOrder Create(Guid orgId, Guid branchId, Guid warehouseId, Guid customerId, string orderNumber, DateOnly orderDate, bool isPosSale) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            CustomerId = customerId,
            OrderNumber = orderNumber.Trim().ToUpperInvariant(),
            OrderDate = orderDate,
            IsPosSale = isPosSale,
            Status = SalesOrderStatus.Draft
        };

    public void AddItem(Guid productId, decimal qty, decimal unitPrice, decimal discountAmount, decimal taxRate)
    {
        if (qty <= 0) throw new BusinessRuleException("InvalidQty", "Quantity must be positive.");
        var item = SalesOrderItem.Create(OrganizationId, Id, productId, qty, unitPrice, discountAmount, taxRate);
        _items.Add(item);
        Subtotal = decimal.Round(_items.Sum(i => i.Quantity * i.UnitPrice), 2);
        DiscountTotal = decimal.Round(_items.Sum(i => i.DiscountAmount), 2);
        TaxTotal = decimal.Round(_items.Sum(i => Math.Max(0, (i.Quantity * i.UnitPrice) - i.DiscountAmount) * (i.TaxRate / 100m)), 2);
        GrandTotal = decimal.Round(Subtotal - DiscountTotal + TaxTotal, 2);
        SetUpdatedAt();
    }

    public void MarkInvoiced() { Status = SalesOrderStatus.Invoiced; SetUpdatedAt(); }
}

public sealed class SalesOrderItem : AuditableEntity, IOrganizationScoped
{
    private SalesOrderItem() { }
    public Guid OrganizationId { get; private set; }
    public Guid SalesOrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TaxRate { get; private set; }
    public decimal LineTotal { get; private set; }

    public static SalesOrderItem Create(Guid orgId, Guid orderId, Guid productId, decimal qty, decimal unitPrice, decimal discount, decimal taxRate)
    {
        var net = Math.Max(0, decimal.Round((qty * unitPrice) - discount, 2));
        var tax = decimal.Round(net * (taxRate / 100m), 2);
        return new SalesOrderItem
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            SalesOrderId = orderId,
            ProductId = productId,
            Quantity = decimal.Round(qty, 2),
            UnitPrice = Math.Max(0, decimal.Round(unitPrice, 2)),
            DiscountAmount = Math.Max(0, decimal.Round(discount, 2)),
            TaxRate = Math.Clamp(decimal.Round(taxRate, 2), 0, 100),
            LineTotal = decimal.Round(net + tax, 2)
        };
    }
}

public sealed class SalesInvoice : AuditableEntity, IOrganizationScoped
{
    private readonly List<SalesInvoiceItem> _items = [];
    private SalesInvoice() { }
    public Guid OrganizationId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid? SalesOrderId { get; private set; }
    public string InvoiceNumber { get; private set; } = default!;
    public DateOnly InvoiceDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public SalesInvoiceStatus Status { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal DiscountTotal { get; private set; }
    public decimal TaxTotal { get; private set; }
    public decimal GrandTotal { get; private set; }
    public decimal PaidAmount { get; private set; }
    public IReadOnlyCollection<SalesInvoiceItem> Items => _items.AsReadOnly();

    public static SalesInvoice Create(Guid orgId, Guid branchId, Guid warehouseId, Guid customerId, Guid? orderId, string invoiceNumber, DateOnly invoiceDate, DateOnly dueDate) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            BranchId = branchId,
            WarehouseId = warehouseId,
            CustomerId = customerId,
            SalesOrderId = orderId,
            InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant(),
            InvoiceDate = invoiceDate,
            DueDate = dueDate,
            Status = SalesInvoiceStatus.Issued,
            PaidAmount = 0
        };

    public void AddItem(Guid productId, decimal qty, decimal unitPrice, decimal discountAmount, decimal taxRate)
    {
        var item = SalesInvoiceItem.Create(OrganizationId, Id, productId, qty, unitPrice, discountAmount, taxRate);
        _items.Add(item);
        Subtotal = decimal.Round(_items.Sum(i => i.Quantity * i.UnitPrice), 2);
        DiscountTotal = decimal.Round(_items.Sum(i => i.DiscountAmount), 2);
        TaxTotal = decimal.Round(_items.Sum(i => Math.Max(0, (i.Quantity * i.UnitPrice) - i.DiscountAmount) * (i.TaxRate / 100m)), 2);
        GrandTotal = decimal.Round(Subtotal - DiscountTotal + TaxTotal, 2);
        SetUpdatedAt();
    }

    public void RecordPayment(decimal amount)
    {
        if (Status == SalesInvoiceStatus.Void) throw new BusinessRuleException("VoidInvoice", "Cannot pay a voided invoice.");
        if (amount <= 0) throw new BusinessRuleException("InvalidAmount", "Payment amount must be positive.");
        if (PaidAmount + amount > GrandTotal) throw new BusinessRuleException("OverPayment", "Payment exceeds invoice balance.");
        PaidAmount = decimal.Round(PaidAmount + amount, 2);
        Status = PaidAmount >= GrandTotal ? SalesInvoiceStatus.Paid : SalesInvoiceStatus.PartiallyPaid;
        SetUpdatedAt();
    }

    public void Void()
    {
        if (PaidAmount > 0) throw new BusinessRuleException("PaidInvoiceCannotVoid", "Cannot void an invoice with recorded payments.");
        Status = SalesInvoiceStatus.Void;
        SetUpdatedAt();
    }
}

public sealed class SalesInvoiceItem : AuditableEntity, IOrganizationScoped
{
    private SalesInvoiceItem() { }
    public Guid OrganizationId { get; private set; }
    public Guid SalesInvoiceId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TaxRate { get; private set; }
    public decimal LineTotal { get; private set; }

    public static SalesInvoiceItem Create(Guid orgId, Guid invoiceId, Guid productId, decimal qty, decimal unitPrice, decimal discount, decimal taxRate)
    {
        var net = Math.Max(0, decimal.Round((qty * unitPrice) - discount, 2));
        var tax = decimal.Round(net * (taxRate / 100m), 2);
        return new SalesInvoiceItem
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            SalesInvoiceId = invoiceId,
            ProductId = productId,
            Quantity = decimal.Round(qty, 2),
            UnitPrice = Math.Max(0, decimal.Round(unitPrice, 2)),
            DiscountAmount = Math.Max(0, decimal.Round(discount, 2)),
            TaxRate = Math.Clamp(decimal.Round(taxRate, 2), 0, 100),
            LineTotal = decimal.Round(net + tax, 2)
        };
    }
}

public sealed class SalesPayment : AuditableEntity, IOrganizationScoped
{
    private SalesPayment() { }
    public Guid OrganizationId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid SalesInvoiceId { get; private set; }
    public string PaymentNumber { get; private set; } = default!;
    public DateOnly PaymentDate { get; private set; }
    public decimal Amount { get; private set; }
    public string PaymentMethod { get; private set; } = default!;
    public string? ReferenceNo { get; private set; }

    public static SalesPayment Create(Guid orgId, Guid customerId, Guid invoiceId, string paymentNumber, DateOnly paymentDate, decimal amount, string method, string? refNo) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            CustomerId = customerId,
            SalesInvoiceId = invoiceId,
            PaymentNumber = paymentNumber.Trim().ToUpperInvariant(),
            PaymentDate = paymentDate,
            Amount = decimal.Round(amount, 2),
            PaymentMethod = method.Trim(),
            ReferenceNo = refNo?.Trim()
        };
}
