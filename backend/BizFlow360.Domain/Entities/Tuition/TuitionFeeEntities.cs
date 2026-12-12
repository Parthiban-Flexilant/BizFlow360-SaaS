using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Tuition;

public sealed class TuitionFeePlan : AuditableEntity, IOrganizationScoped
{
    private TuitionFeePlan() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string PlanName { get; private set; } = default!;
    public Guid? CourseId { get; private set; }
    public Guid? BatchId { get; private set; }
    public Guid FeeTypeId { get; private set; }
    public decimal Amount { get; private set; }
    public TuitionBillingCycle BillingCycle { get; private set; }
    public int? DueDayOfMonth { get; private set; }
    public bool Status { get; private set; } = true;
    public byte[] RowVersion { get; private set; } = [];

    public TuitionCourse? Course { get; private set; }
    public TuitionBatch? Batch { get; private set; }
    public TuitionFeeType FeeType { get; private set; } = default!;

    public static TuitionFeePlan Create(
        Guid organizationId,
        string planName,
        Guid? courseId,
        Guid? batchId,
        Guid feeTypeId,
        decimal amount,
        TuitionBillingCycle billingCycle,
        int? dueDayOfMonth)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (feeTypeId == Guid.Empty)
            throw new BusinessRuleException("FeeTypeRequired", "FeeTypeId is required.");
        if (amount < 0m)
            throw new BusinessRuleException("InvalidFeeAmount", "Fee plan amount cannot be negative.");
        if (dueDayOfMonth.HasValue && (dueDayOfMonth.Value < 1 || dueDayOfMonth.Value > 28))
            throw new BusinessRuleException("InvalidDueDay", "Due day of month must be between 1 and 28.");

        ArgumentException.ThrowIfNullOrWhiteSpace(planName);

        return new TuitionFeePlan
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            PlanName = planName.Trim(),
            CourseId = courseId,
            BatchId = batchId,
            FeeTypeId = feeTypeId,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            BillingCycle = billingCycle,
            DueDayOfMonth = dueDayOfMonth,
            Status = true
        };
    }

    public void Update(
        string planName,
        Guid? courseId,
        Guid? batchId,
        Guid feeTypeId,
        decimal amount,
        TuitionBillingCycle billingCycle,
        int? dueDayOfMonth)
    {
        if (feeTypeId == Guid.Empty)
            throw new BusinessRuleException("FeeTypeRequired", "FeeTypeId is required.");
        if (amount < 0m)
            throw new BusinessRuleException("InvalidFeeAmount", "Fee plan amount cannot be negative.");
        if (dueDayOfMonth.HasValue && (dueDayOfMonth.Value < 1 || dueDayOfMonth.Value > 28))
            throw new BusinessRuleException("InvalidDueDay", "Due day of month must be between 1 and 28.");

        ArgumentException.ThrowIfNullOrWhiteSpace(planName);

        PlanName = planName.Trim();
        CourseId = courseId;
        BatchId = batchId;
        FeeTypeId = feeTypeId;
        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        BillingCycle = billingCycle;
        DueDayOfMonth = dueDayOfMonth;
        SetUpdatedAt();
    }

    public void Deactivate()
    {
        if (!Status) return;
        Status = false;
        SetUpdatedAt();
    }

    public void Restore()
    {
        if (Status) return;
        Status = true;
        SetUpdatedAt();
    }
}

public sealed class TuitionInvoice : AuditableEntity, IOrganizationScoped
{
    private readonly List<TuitionInvoiceItem> _items = [];
    private readonly List<TuitionPaymentAllocation> _allocations = [];

    private TuitionInvoice() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string InvoiceNumber { get; private set; } = default!;
    public Guid StudentId { get; private set; }
    public string? BillingMonth { get; private set; }
    public DateOnly IssueDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal GrandTotal { get; private set; }
    public decimal PaidAmount { get; private set; }
    public decimal BalanceAmount { get; private set; }
    public TuitionInvoiceStatus InvoiceStatus { get; private set; }
    public string? Notes { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public TuitionStudent Student { get; private set; } = default!;
    public IReadOnlyCollection<TuitionInvoiceItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<TuitionPaymentAllocation> Allocations => _allocations.AsReadOnly();

    public static TuitionInvoice Create(
        Guid organizationId,
        string invoiceNumber,
        Guid studentId,
        string? billingMonth,
        DateOnly issueDate,
        DateOnly dueDate,
        decimal discountAmount,
        decimal taxAmount,
        string? notes,
        bool issueImmediately,
        IEnumerable<(Guid? EnrollmentId, Guid? FeePlanId, Guid? FeeTypeId, string Description, decimal Quantity, decimal UnitAmount, decimal DiscountAmount)> items)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (studentId == Guid.Empty)
            throw new BusinessRuleException("StudentRequired", "StudentId is required.");
        if (dueDate < issueDate)
            throw new BusinessRuleException("InvalidDueDate", "Due date cannot be earlier than issue date.");

        ArgumentException.ThrowIfNullOrWhiteSpace(invoiceNumber);

        var itemList = items.ToList();
        if (itemList.Count == 0)
            throw new BusinessRuleException("InvoiceItemsRequired", "At least one invoice line item is required.");

        var invoice = new TuitionInvoice
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant(),
            StudentId = studentId,
            BillingMonth = string.IsNullOrWhiteSpace(billingMonth) ? null : billingMonth.Trim(),
            IssueDate = issueDate,
            DueDate = dueDate,
            DiscountAmount = decimal.Round(discountAmount, 2, MidpointRounding.AwayFromZero),
            TaxAmount = decimal.Round(taxAmount, 2, MidpointRounding.AwayFromZero),
            PaidAmount = 0m,
            InvoiceStatus = issueImmediately ? TuitionInvoiceStatus.Issued : TuitionInvoiceStatus.Draft,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        };

        if (invoice.DiscountAmount < 0m)
            throw new BusinessRuleException("InvalidDiscount", "Invoice discount cannot be negative.");
        if (invoice.TaxAmount < 0m)
            throw new BusinessRuleException("InvalidTax", "Invoice tax cannot be negative.");

        foreach (var item in itemList)
        {
            invoice._items.Add(TuitionInvoiceItem.Create(
                organizationId,
                invoice.Id,
                item.EnrollmentId,
                item.FeePlanId,
                item.FeeTypeId,
                item.Description,
                item.Quantity,
                item.UnitAmount,
                item.DiscountAmount));
        }

        invoice.RecalculateTotals();
        if (invoice.DiscountAmount > invoice.Subtotal)
            throw new BusinessRuleException("InvalidDiscount", "Invoice discount cannot exceed subtotal.");

        return invoice;
    }

    public void Issue()
    {
        if (InvoiceStatus != TuitionInvoiceStatus.Draft)
            throw new BusinessRuleException("InvalidInvoiceState", $"Only Draft invoices can be issued (current: '{InvoiceStatus}').");

        InvoiceStatus = BalanceAmount <= 0m ? TuitionInvoiceStatus.Paid : TuitionInvoiceStatus.Issued;
        SetUpdatedAt();
    }

    public void CancelOrVoid(TuitionInvoiceStatus targetStatus, string? reason)
    {
        if (targetStatus is not (TuitionInvoiceStatus.Cancelled or TuitionInvoiceStatus.Void))
            throw new BusinessRuleException("InvalidInvoiceState", "Target status must be Cancelled or Void.");

        if (PaidAmount > 0m)
            throw new BusinessRuleException("InvoiceHasPayments", "Reverse allocated payments before cancelling or voiding this invoice.");

        if (InvoiceStatus is TuitionInvoiceStatus.Cancelled or TuitionInvoiceStatus.Void)
            throw new BusinessRuleException("InvalidInvoiceState", $"Invoice is already '{InvoiceStatus}'.");

        InvoiceStatus = targetStatus;
        if (!string.IsNullOrWhiteSpace(reason))
            Notes = string.IsNullOrWhiteSpace(Notes) ? reason.Trim() : $"{Notes} | {reason.Trim()}";
        SetUpdatedAt();
    }

    public void ApplyPaymentAllocation(decimal amount)
    {
        if (InvoiceStatus is TuitionInvoiceStatus.Draft or TuitionInvoiceStatus.Cancelled or TuitionInvoiceStatus.Void)
            throw new BusinessRuleException("InvalidInvoiceState", $"Cannot allocate payment to an invoice in '{InvoiceStatus}' status.");

        var rounded = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (rounded <= 0m)
            throw new BusinessRuleException("InvalidAllocationAmount", "Allocation amount must be greater than zero.");

        if (rounded > BalanceAmount)
            throw new BusinessRuleException("OverAllocation", $"Allocation ({rounded:F2}) exceeds invoice balance ({BalanceAmount:F2}).");

        PaidAmount = decimal.Round(PaidAmount + rounded, 2, MidpointRounding.AwayFromZero);
        BalanceAmount = decimal.Round(GrandTotal - PaidAmount, 2, MidpointRounding.AwayFromZero);
        InvoiceStatus = BalanceAmount == 0m ? TuitionInvoiceStatus.Paid : TuitionInvoiceStatus.PartiallyPaid;
        SetUpdatedAt();
    }

    public void ReversePaymentAllocation(decimal amount)
    {
        var rounded = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (rounded <= 0m || rounded > PaidAmount)
            throw new BusinessRuleException("InvalidReversalAmount", "Reversal amount exceeds paid amount on invoice.");

        PaidAmount = decimal.Round(PaidAmount - rounded, 2, MidpointRounding.AwayFromZero);
        BalanceAmount = decimal.Round(GrandTotal - PaidAmount, 2, MidpointRounding.AwayFromZero);
        InvoiceStatus = PaidAmount == 0m ? TuitionInvoiceStatus.Issued : TuitionInvoiceStatus.PartiallyPaid;
        SetUpdatedAt();
    }

    public void RecalculateTotals()
    {
        Subtotal = decimal.Round(_items.Sum(i => i.LineTotal), 2, MidpointRounding.AwayFromZero);
        GrandTotal = decimal.Round(Subtotal - DiscountAmount + TaxAmount, 2, MidpointRounding.AwayFromZero);
        if (GrandTotal < 0m)
            throw new BusinessRuleException("InvalidInvoiceTotal", "Grand total cannot be negative.");
        BalanceAmount = decimal.Round(GrandTotal - PaidAmount, 2, MidpointRounding.AwayFromZero);
    }
}

public sealed class TuitionInvoiceItem : AuditableEntity, IOrganizationScoped
{
    private TuitionInvoiceItem() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid InvoiceId { get; private set; }
    public Guid? EnrollmentId { get; private set; }
    public Guid? FeePlanId { get; private set; }
    public Guid? FeeTypeId { get; private set; }
    public string Description { get; private set; } = default!;
    public decimal Quantity { get; private set; }
    public decimal UnitAmount { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal LineTotal { get; private set; }

    public TuitionInvoice Invoice { get; private set; } = default!;

    public static TuitionInvoiceItem Create(
        Guid organizationId,
        Guid invoiceId,
        Guid? enrollmentId,
        Guid? feePlanId,
        Guid? feeTypeId,
        string description,
        decimal quantity,
        decimal unitAmount,
        decimal discountAmount)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (invoiceId == Guid.Empty)
            throw new BusinessRuleException("InvoiceRequired", "InvoiceId is required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        var qty = decimal.Round(quantity, 2, MidpointRounding.AwayFromZero);
        var unit = decimal.Round(unitAmount, 2, MidpointRounding.AwayFromZero);
        var disc = decimal.Round(discountAmount, 2, MidpointRounding.AwayFromZero);

        if (qty <= 0m)
            throw new BusinessRuleException("InvalidQuantity", "Quantity must be greater than zero.");
        if (unit < 0m)
            throw new BusinessRuleException("InvalidUnitAmount", "Unit amount cannot be negative.");
        if (disc < 0m)
            throw new BusinessRuleException("InvalidDiscount", "Line discount cannot be negative.");

        var gross = decimal.Round(qty * unit, 2, MidpointRounding.AwayFromZero);
        if (disc > gross)
            throw new BusinessRuleException("InvalidDiscount", "Line discount cannot exceed line gross amount.");

        return new TuitionInvoiceItem
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            InvoiceId = invoiceId,
            EnrollmentId = enrollmentId,
            FeePlanId = feePlanId,
            FeeTypeId = feeTypeId,
            Description = description.Trim(),
            Quantity = qty,
            UnitAmount = unit,
            DiscountAmount = disc,
            LineTotal = decimal.Round(gross - disc, 2, MidpointRounding.AwayFromZero)
        };
    }
}

public sealed class TuitionPayment : AuditableEntity, IOrganizationScoped
{
    private readonly List<TuitionPaymentAllocation> _allocations = [];

    private TuitionPayment() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string PaymentNumber { get; private set; } = default!;
    public Guid StudentId { get; private set; }
    public Guid PaymentMethodId { get; private set; }
    public decimal Amount { get; private set; }
    public decimal AllocatedAmount { get; private set; }
    public decimal UnallocatedAmount { get; private set; }
    public DateTime PaymentDateUtc { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public string? Notes { get; private set; }
    public TuitionPaymentStatus PaymentStatus { get; private set; }
    public string RecordedByUserId { get; private set; } = default!;
    public byte[] RowVersion { get; private set; } = [];

    public TuitionStudent Student { get; private set; } = default!;
    public TuitionPaymentMethod PaymentMethod { get; private set; } = default!;
    public IReadOnlyCollection<TuitionPaymentAllocation> Allocations => _allocations.AsReadOnly();

    public static TuitionPayment Create(
        Guid organizationId,
        string paymentNumber,
        Guid studentId,
        Guid paymentMethodId,
        decimal amount,
        DateTime paymentDateUtc,
        string? referenceNumber,
        string? notes,
        string recordedByUserId)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (studentId == Guid.Empty)
            throw new BusinessRuleException("StudentRequired", "StudentId is required.");
        if (paymentMethodId == Guid.Empty)
            throw new BusinessRuleException("PaymentMethodRequired", "PaymentMethodId is required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(paymentNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedByUserId);

        var rounded = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (rounded <= 0m)
            throw new BusinessRuleException("InvalidPaymentAmount", "Payment amount must be greater than zero.");

        return new TuitionPayment
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            PaymentNumber = paymentNumber.Trim().ToUpperInvariant(),
            StudentId = studentId,
            PaymentMethodId = paymentMethodId,
            Amount = rounded,
            AllocatedAmount = 0m,
            UnallocatedAmount = rounded,
            PaymentDateUtc = paymentDateUtc,
            ReferenceNumber = string.IsNullOrWhiteSpace(referenceNumber) ? null : referenceNumber.Trim(),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            PaymentStatus = TuitionPaymentStatus.Posted,
            RecordedByUserId = recordedByUserId.Trim()
        };
    }

    public TuitionPaymentAllocation AddAllocation(TuitionInvoice invoice, decimal amount, DateTime utcNow)
    {
        if (PaymentStatus != TuitionPaymentStatus.Posted)
            throw new BusinessRuleException("InvalidPaymentState", $"Cannot allocate a payment in '{PaymentStatus}' status.");

        var rounded = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (rounded <= 0m)
            throw new BusinessRuleException("InvalidAllocationAmount", "Allocation amount must be greater than zero.");
        if (rounded > UnallocatedAmount)
            throw new BusinessRuleException("OverAllocation", $"Allocation ({rounded:F2}) exceeds unallocated payment amount ({UnallocatedAmount:F2}).");
        if (invoice.StudentId != StudentId)
            throw new BusinessRuleException("StudentInvoiceMismatch", "Payment can only be allocated to invoices belonging to the same student.");

        invoice.ApplyPaymentAllocation(rounded);

        var allocation = TuitionPaymentAllocation.Create(OrganizationId, Id, invoice.Id, rounded, utcNow);
        _allocations.Add(allocation);
        AllocatedAmount = decimal.Round(AllocatedAmount + rounded, 2, MidpointRounding.AwayFromZero);
        UnallocatedAmount = decimal.Round(Amount - AllocatedAmount, 2, MidpointRounding.AwayFromZero);
        SetUpdatedAt();
        return allocation;
    }

    public void Reverse(TuitionPaymentStatus targetStatus, string? reason)
    {
        if (targetStatus is not (TuitionPaymentStatus.Reversed or TuitionPaymentStatus.Void))
            throw new BusinessRuleException("InvalidPaymentState", "Target status must be Reversed or Void.");
        if (PaymentStatus != TuitionPaymentStatus.Posted)
            throw new BusinessRuleException("InvalidPaymentState", $"Payment is already '{PaymentStatus}'.");

        foreach (var alloc in _allocations.Where(a => !a.IsReversed))
        {
            alloc.Invoice.ReversePaymentAllocation(alloc.AllocatedAmount);
            alloc.MarkReversed();
        }

        AllocatedAmount = 0m;
        UnallocatedAmount = 0m;
        PaymentStatus = targetStatus;
        if (!string.IsNullOrWhiteSpace(reason))
            Notes = string.IsNullOrWhiteSpace(Notes) ? reason.Trim() : $"{Notes} | {reason.Trim()}";
        SetUpdatedAt();
    }
}

public sealed class TuitionPaymentAllocation : AuditableEntity, IOrganizationScoped
{
    private TuitionPaymentAllocation() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid PaymentId { get; private set; }
    public Guid InvoiceId { get; private set; }
    public decimal AllocatedAmount { get; private set; }
    public DateTime AllocatedAtUtc { get; private set; }
    public bool IsReversed { get; private set; }

    public TuitionPayment Payment { get; private set; } = default!;
    public TuitionInvoice Invoice { get; private set; } = default!;

    public static TuitionPaymentAllocation Create(
        Guid organizationId,
        Guid paymentId,
        Guid invoiceId,
        decimal allocatedAmount,
        DateTime utcNow)
    {
        return new TuitionPaymentAllocation
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            PaymentId = paymentId,
            InvoiceId = invoiceId,
            AllocatedAmount = decimal.Round(allocatedAmount, 2, MidpointRounding.AwayFromZero),
            AllocatedAtUtc = utcNow,
            IsReversed = false
        };
    }

    public void MarkReversed()
    {
        if (IsReversed) return;
        IsReversed = true;
        SetUpdatedAt();
    }
}
