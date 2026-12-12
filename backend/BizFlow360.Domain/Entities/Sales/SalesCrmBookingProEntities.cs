using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Entities.Sales;

public sealed class PosCashierShift : AuditableEntity, IOrganizationScoped
{
    private PosCashierShift() { }
    public Guid OrganizationId { get; private set; }
    public Guid BranchId { get; private set; }
    public string CashierName { get; private set; } = default!;
    public decimal OpeningFloat { get; private set; }
    public decimal? ClosingCashCount { get; private set; }
    public decimal? ExpectedCash { get; private set; }
    public decimal? Variance { get; private set; }
    public string Status { get; private set; } = "Open"; // Open, Closed
    public DateTime OpenedAtUtc { get; private set; }
    public DateTime? ClosedAtUtc { get; private set; }

    public static PosCashierShift Open(Guid orgId, Guid branchId, string cashierName, decimal openingFloat)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        ArgumentException.ThrowIfNullOrWhiteSpace(cashierName);
        return new PosCashierShift
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            BranchId = branchId,
            CashierName = cashierName.Trim(),
            OpeningFloat = Math.Max(0, decimal.Round(openingFloat, 2)),
            Status = "Open",
            OpenedAtUtc = DateTime.UtcNow
        };
    }

    public void Close(decimal closingCashCount, decimal expectedCash)
    {
        if (Status == "Closed") throw new BusinessRuleException("ShiftAlreadyClosed", "Cashier shift is already closed.");
        ClosingCashCount = Math.Max(0, decimal.Round(closingCashCount, 2));
        ExpectedCash = decimal.Round(expectedCash, 2);
        Variance = decimal.Round(ClosingCashCount.Value - ExpectedCash.Value, 2);
        Status = "Closed";
        ClosedAtUtc = DateTime.UtcNow;
        SetUpdatedAt();
    }
}

public sealed class SalesQuotation : AuditableEntity, IOrganizationScoped
{
    private SalesQuotation() { }
    public Guid OrganizationId { get; private set; }
    public string QuoteNumber { get; private set; } = default!;
    public Guid CustomerId { get; private set; }
    public DateOnly QuoteDate { get; private set; }
    public DateOnly? ValidUntil { get; private set; }
    public decimal GrandTotal { get; private set; }
    public string Status { get; private set; } = "Draft"; // Draft, Sent, Accepted, Declined, Converted
    public string? Notes { get; private set; }

    public static SalesQuotation Create(Guid orgId, string quoteNumber, Guid customerId, DateOnly quoteDate, DateOnly? validUntil, decimal grandTotal, string? notes)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        ArgumentException.ThrowIfNullOrWhiteSpace(quoteNumber);
        return new SalesQuotation
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            QuoteNumber = quoteNumber.Trim().ToUpperInvariant(),
            CustomerId = customerId,
            QuoteDate = quoteDate,
            ValidUntil = validUntil,
            GrandTotal = Math.Max(0, decimal.Round(grandTotal, 2)),
            Status = "Draft",
            Notes = notes?.Trim()
        };
    }

    public void SetStatus(string status) { Status = status.Trim(); SetUpdatedAt(); }
}

public sealed class SalesReturn : AuditableEntity, IOrganizationScoped
{
    private SalesReturn() { }
    public Guid OrganizationId { get; private set; }
    public string ReturnNumber { get; private set; } = default!;
    public Guid CustomerId { get; private set; }
    public Guid WarehouseId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal RefundAmount { get; private set; }
    public string Reason { get; private set; } = default!;
    public DateOnly ReturnDate { get; private set; }

    public static SalesReturn Create(Guid orgId, string returnNumber, Guid customerId, Guid warehouseId, Guid productId, decimal quantity, decimal unitPrice, string reason, DateOnly returnDate)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        ArgumentException.ThrowIfNullOrWhiteSpace(returnNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (quantity <= 0) throw new BusinessRuleException("InvalidReturnQty", "Return quantity must be positive.");

        var q = decimal.Round(quantity, 3);
        var p = Math.Max(0, decimal.Round(unitPrice, 2));
        return new SalesReturn
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            ReturnNumber = returnNumber.Trim().ToUpperInvariant(),
            CustomerId = customerId,
            WarehouseId = warehouseId,
            ProductId = productId,
            Quantity = q,
            UnitPrice = p,
            RefundAmount = decimal.Round(q * p, 2),
            Reason = reason.Trim(),
            ReturnDate = returnDate
        };
    }
}

public sealed class CrmDeal : AuditableEntity, IOrganizationScoped
{
    private CrmDeal() { }
    public Guid OrganizationId { get; private set; }
    public string DealNumber { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public Guid? LeadId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string Stage { get; private set; } = "Qualification"; // Qualification, Proposal, Negotiation, ClosedWon, ClosedLost
    public decimal ExpectedValue { get; private set; }
    public int ProbabilityPercent { get; private set; }
    public DateOnly? ExpectedCloseDate { get; private set; }
    public string? OwnerName { get; private set; }

    public static CrmDeal Create(Guid orgId, string dealNumber, string title, Guid? leadId, Guid? customerId, decimal expectedValue, int probabilityPercent, DateOnly? expectedCloseDate, string? ownerName)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        return new CrmDeal
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            DealNumber = dealNumber.Trim().ToUpperInvariant(),
            Title = title.Trim(),
            LeadId = leadId,
            CustomerId = customerId,
            Stage = "Qualification",
            ExpectedValue = Math.Max(0, decimal.Round(expectedValue, 2)),
            ProbabilityPercent = Math.Clamp(probabilityPercent, 0, 100),
            ExpectedCloseDate = expectedCloseDate,
            OwnerName = ownerName?.Trim()
        };
    }

    public void MoveStage(string stage, int? probabilityPercent = null)
    {
        Stage = stage.Trim();
        if (probabilityPercent.HasValue) ProbabilityPercent = Math.Clamp(probabilityPercent.Value, 0, 100);
        SetUpdatedAt();
    }
}

public sealed class AppointmentStaffSchedule : AuditableEntity, IOrganizationScoped
{
    private AppointmentStaffSchedule() { }
    public Guid OrganizationId { get; private set; }
    public string StaffName { get; private set; } = default!;
    public int DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public bool IsAvailable { get; private set; } = true;

    public static AppointmentStaffSchedule Create(Guid orgId, string staffName, int dayOfWeek, TimeOnly startTime, TimeOnly endTime, bool isAvailable = true)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        ArgumentException.ThrowIfNullOrWhiteSpace(staffName);
        if (endTime <= startTime) throw new BusinessRuleException("InvalidScheduleTime", "End time must be after start time.");
        return new AppointmentStaffSchedule
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            StaffName = staffName.Trim(),
            DayOfWeek = Math.Clamp(dayOfWeek, 0, 6),
            StartTime = startTime,
            EndTime = endTime,
            IsAvailable = isAvailable
        };
    }
}

public sealed class AppointmentHoliday : AuditableEntity, IOrganizationScoped
{
    private AppointmentHoliday() { }
    public Guid OrganizationId { get; private set; }
    public string Title { get; private set; } = default!;
    public DateOnly HolidayDate { get; private set; }
    public Guid? BranchId { get; private set; }
    public string? Notes { get; private set; }

    public static AppointmentHoliday Create(Guid orgId, string title, DateOnly holidayDate, Guid? branchId, string? notes)
    {
        if (orgId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(orgId));
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        return new AppointmentHoliday
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Title = title.Trim(),
            HolidayDate = holidayDate,
            BranchId = branchId,
            Notes = notes?.Trim()
        };
    }
}