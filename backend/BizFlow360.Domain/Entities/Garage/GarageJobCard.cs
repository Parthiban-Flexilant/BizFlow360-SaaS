using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Garage;

public sealed class GarageJobCard : AuditableEntity, IOrganizationScoped
{
    private readonly List<GarageJobCardItem> _items = [];
    private readonly List<GarageJobCardStatusHistory> _statusHistory = [];
    private readonly List<GaragePayment> _payments = [];

    private static readonly Dictionary<GarageJobCardStatus, HashSet<GarageJobCardStatus>> AllowedTransitions = new()
    {
        [GarageJobCardStatus.Open] = [GarageJobCardStatus.InProgress, GarageJobCardStatus.WaitingForParts, GarageJobCardStatus.Completed, GarageJobCardStatus.Cancelled],
        [GarageJobCardStatus.InProgress] = [GarageJobCardStatus.WaitingForParts, GarageJobCardStatus.Completed, GarageJobCardStatus.Cancelled],
        [GarageJobCardStatus.WaitingForParts] = [GarageJobCardStatus.InProgress, GarageJobCardStatus.Completed, GarageJobCardStatus.Cancelled],
        [GarageJobCardStatus.Completed] = [GarageJobCardStatus.Delivered, GarageJobCardStatus.InProgress, GarageJobCardStatus.Cancelled],
        [GarageJobCardStatus.Delivered] = [],
        [GarageJobCardStatus.Cancelled] = [],
    };

    private GarageJobCard() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid VehicleId { get; private set; }
    public string JobNumber { get; private set; } = default!;
    public string Complaint { get; private set; } = default!;
    public string? Diagnosis { get; private set; }
    public string? TechnicianName { get; private set; }
    public DateTime? ExpectedDeliveryUtc { get; private set; }
    public GarageJobCardStatus Status { get; private set; }

    public decimal LabourTotal { get; private set; }
    public decimal PartsTotal { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal GrandTotal { get; private set; }

    public string? InvoiceNumber { get; private set; }
    public DateTime? InvoicedAtUtc { get; private set; }
    public decimal PaidAmount { get; private set; }
    public decimal BalanceAmount { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public Branch Branch { get; private set; } = default!;
    public GarageCustomer Customer { get; private set; } = default!;
    public GarageVehicle Vehicle { get; private set; } = default!;
    public IReadOnlyCollection<GarageJobCardItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<GarageJobCardStatusHistory> StatusHistory => _statusHistory.AsReadOnly();
    public IReadOnlyCollection<GaragePayment> Payments => _payments.AsReadOnly();

    public static GarageJobCard Create(
        Guid organizationId,
        Guid branchId,
        Guid customerId,
        Guid vehicleId,
        string jobNumber,
        string complaint,
        string? diagnosis,
        string? technicianName,
        DateTime? expectedDeliveryUtc,
        string createdByUserId,
        DateTime utcNow,
        IEnumerable<(GarageJobCardItemType ItemType, string Description, decimal Quantity, decimal UnitPrice)>? items = null)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (branchId == Guid.Empty)
            throw new BusinessRuleException("BranchRequired", "BranchId is required.");
        if (customerId == Guid.Empty)
            throw new BusinessRuleException("CustomerRequired", "CustomerId is required.");
        if (vehicleId == Guid.Empty)
            throw new BusinessRuleException("VehicleRequired", "VehicleId is required.");

        ArgumentException.ThrowIfNullOrWhiteSpace(jobNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(complaint);
        ArgumentException.ThrowIfNullOrWhiteSpace(createdByUserId);

        var jobCard = new GarageJobCard
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            BranchId = branchId,
            CustomerId = customerId,
            VehicleId = vehicleId,
            JobNumber = jobNumber.Trim().ToUpperInvariant(),
            Complaint = complaint.Trim(),
            Diagnosis = string.IsNullOrWhiteSpace(diagnosis) ? null : diagnosis.Trim(),
            TechnicianName = string.IsNullOrWhiteSpace(technicianName) ? null : technicianName.Trim(),
            ExpectedDeliveryUtc = expectedDeliveryUtc,
            Status = GarageJobCardStatus.Open,
            DiscountAmount = 0m,
            TaxAmount = 0m,
            PaidAmount = 0m
        };

        jobCard._statusHistory.Add(GarageJobCardStatusHistory.Create(
            organizationId,
            jobCard.Id,
            fromStatus: null,
            toStatus: GarageJobCardStatus.Open,
            note: "Job card opened",
            changedByUserId: createdByUserId,
            changedAtUtc: utcNow));

        if (items is not null)
        {
            foreach (var item in items)
            {
                jobCard._items.Add(GarageJobCardItem.Create(
                    organizationId,
                    jobCard.Id,
                    item.ItemType,
                    item.Description,
                    item.Quantity,
                    item.UnitPrice));
            }
        }

        jobCard.RecalculateTotals();
        return jobCard;
    }

    public void UpdateDetails(
        string complaint,
        string? diagnosis,
        string? technicianName,
        DateTime? expectedDeliveryUtc,
        IEnumerable<(GarageJobCardItemType ItemType, string Description, decimal Quantity, decimal UnitPrice)> items)
    {
        if (Status is GarageJobCardStatus.Delivered or GarageJobCardStatus.Cancelled)
        {
            throw new BusinessRuleException(
                "JobCardLocked",
                $"Cannot modify a job card in '{Status}' status.");
        }

        if (InvoicedAtUtc.HasValue)
        {
            throw new BusinessRuleException(
                "JobCardInvoiced",
                "Cannot modify line items after an invoice has been generated.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(complaint);

        Complaint = complaint.Trim();
        Diagnosis = string.IsNullOrWhiteSpace(diagnosis) ? null : diagnosis.Trim();
        TechnicianName = string.IsNullOrWhiteSpace(technicianName) ? null : technicianName.Trim();
        ExpectedDeliveryUtc = expectedDeliveryUtc;

        _items.Clear();
        foreach (var item in items ?? [])
        {
            _items.Add(GarageJobCardItem.Create(
                OrganizationId,
                Id,
                item.ItemType,
                item.Description,
                item.Quantity,
                item.UnitPrice));
        }

        RecalculateTotals();
        SetUpdatedAt();
    }

    public void TransitionStatus(
        GarageJobCardStatus toStatus,
        string changedByUserId,
        DateTime utcNow,
        string? note = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(changedByUserId);

        if (Status == toStatus)
        {
            throw new BusinessRuleException(
                "InvalidStatusTransition",
                $"Job card is already in '{Status}' status.");
        }

        if (!AllowedTransitions.TryGetValue(Status, out var allowed) || !allowed.Contains(toStatus))
        {
            throw new BusinessRuleException(
                "InvalidStatusTransition",
                $"Cannot transition job card from '{Status}' to '{toStatus}'.");
        }

        var fromStatus = Status;
        Status = toStatus;

        _statusHistory.Add(GarageJobCardStatusHistory.Create(
            OrganizationId,
            Id,
            fromStatus,
            toStatus,
            note,
            changedByUserId,
            utcNow));

        SetUpdatedAt();
    }

    public void GenerateInvoice(
        string invoiceNumber,
        decimal discountAmount,
        decimal taxAmount,
        DateTime utcNow)
    {
        if (InvoicedAtUtc.HasValue || !string.IsNullOrWhiteSpace(InvoiceNumber))
        {
            throw new BusinessRuleException(
                "DuplicateInvoice",
                $"Invoice '{InvoiceNumber}' has already been generated for this job card.");
        }

        if (Status == GarageJobCardStatus.Cancelled)
        {
            throw new BusinessRuleException(
                "InvalidInvoiceState",
                "Cannot generate an invoice for a cancelled job card.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(invoiceNumber);

        var subtotal = LabourTotal + PartsTotal;
        var roundedDiscount = decimal.Round(discountAmount, 2, MidpointRounding.AwayFromZero);
        var roundedTax = decimal.Round(taxAmount, 2, MidpointRounding.AwayFromZero);

        if (roundedDiscount < 0m)
            throw new BusinessRuleException("InvalidDiscount", "Discount cannot be negative.");
        if (roundedDiscount > subtotal)
            throw new BusinessRuleException("InvalidDiscount", "Discount cannot exceed subtotal.");
        if (roundedTax < 0m)
            throw new BusinessRuleException("InvalidTax", "Tax cannot be negative.");

        DiscountAmount = roundedDiscount;
        TaxAmount = roundedTax;
        InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant();
        InvoicedAtUtc = utcNow;

        RecalculateTotals();
        SetUpdatedAt();
    }

    public GaragePayment RecordPayment(
        decimal amount,
        GaragePaymentMethod method,
        string? reference,
        string recordedByUserId,
        DateTime utcNow)
    {
        if (Status == GarageJobCardStatus.Cancelled)
        {
            throw new BusinessRuleException(
                "InvalidPaymentState",
                "Cannot record payment for a cancelled job card.");
        }

        if (!InvoicedAtUtc.HasValue)
        {
            throw new BusinessRuleException(
                "InvoiceRequired",
                "Generate an invoice before recording payments.");
        }

        var roundedAmount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (roundedAmount <= 0m)
        {
            throw new BusinessRuleException("InvalidPaymentAmount", "Payment amount must be greater than zero.");
        }

        if (roundedAmount > BalanceAmount)
        {
            throw new BusinessRuleException(
                "Overpayment",
                $"Payment amount ({roundedAmount:F2}) exceeds outstanding balance ({BalanceAmount:F2}).");
        }

        var payment = GaragePayment.Create(
            OrganizationId,
            Id,
            roundedAmount,
            method,
            reference,
            utcNow,
            recordedByUserId);

        _payments.Add(payment);
        PaidAmount = decimal.Round(PaidAmount + roundedAmount, 2, MidpointRounding.AwayFromZero);
        BalanceAmount = decimal.Round(GrandTotal - PaidAmount, 2, MidpointRounding.AwayFromZero);
        SetUpdatedAt();

        return payment;
    }

    public void RecalculateTotals()
    {
        LabourTotal = decimal.Round(
            _items.Where(i => i.ItemType == GarageJobCardItemType.Labour).Sum(i => i.LineTotal),
            2,
            MidpointRounding.AwayFromZero);

        PartsTotal = decimal.Round(
            _items.Where(i => i.ItemType == GarageJobCardItemType.Part).Sum(i => i.LineTotal),
            2,
            MidpointRounding.AwayFromZero);

        var subtotal = LabourTotal + PartsTotal;
        GrandTotal = decimal.Round(subtotal - DiscountAmount + TaxAmount, 2, MidpointRounding.AwayFromZero);
        BalanceAmount = decimal.Round(GrandTotal - PaidAmount, 2, MidpointRounding.AwayFromZero);
    }
}
