using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Appointments;

public sealed class ServiceCatalogItem : AuditableEntity, IOrganizationScoped
{
    private ServiceCatalogItem() { }
    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string Code { get; private set; } = default!;
    public int DurationMinutes { get; private set; }
    public decimal Price { get; private set; }
    public bool Status { get; private set; } = true;

    public static ServiceCatalogItem Create(Guid orgId, string name, string code, int durationMinutes, decimal price)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return new ServiceCatalogItem
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Name = name.Trim(),
            Code = code.Trim().ToUpperInvariant(),
            DurationMinutes = Math.Clamp(durationMinutes, 5, 480),
            Price = Math.Max(0, decimal.Round(price, 2)),
            Status = true
        };
    }

    public void SetStatus(bool active) { Status = active; SetUpdatedAt(); }
}

public sealed class AppointmentBooking : AuditableEntity, IOrganizationScoped
{
    private AppointmentBooking() { }
    public Guid OrganizationId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid ServiceId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string BookingNumber { get; private set; } = default!;
    public string CustomerName { get; private set; } = default!;
    public string? CustomerPhone { get; private set; }
    public string? StaffUserId { get; private set; }
    public DateTime StartAtUtc { get; private set; }
    public DateTime EndAtUtc { get; private set; }
    public AppointmentStatus Status { get; private set; }
    public string? Notes { get; private set; }

    public static AppointmentBooking Create(
        Guid orgId, Guid branchId, Guid serviceId, Guid? customerId, string bookingNumber,
        string customerName, string? customerPhone, string? staffUserId, DateTime startAtUtc, DateTime endAtUtc, string? notes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerName);
        if (endAtUtc <= startAtUtc) throw new BusinessRuleException("InvalidSlot", "Appointment end time must be after start time.");
        return new AppointmentBooking
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            BranchId = branchId,
            ServiceId = serviceId,
            CustomerId = customerId,
            BookingNumber = bookingNumber.Trim().ToUpperInvariant(),
            CustomerName = customerName.Trim(),
            CustomerPhone = customerPhone?.Trim(),
            StaffUserId = staffUserId?.Trim(),
            StartAtUtc = startAtUtc,
            EndAtUtc = endAtUtc,
            Status = AppointmentStatus.Scheduled,
            Notes = notes?.Trim()
        };
    }

    public void Reschedule(DateTime newStartUtc, DateTime newEndUtc)
    {
        if (Status == AppointmentStatus.Cancelled || Status == AppointmentStatus.Completed)
            throw new BusinessRuleException("CannotReschedule", "Completed or cancelled bookings cannot be rescheduled.");
        if (newEndUtc <= newStartUtc) throw new BusinessRuleException("InvalidSlot", "End time must be after start time.");
        StartAtUtc = newStartUtc;
        EndAtUtc = newEndUtc;
        SetUpdatedAt();
    }

    public void UpdateStatus(AppointmentStatus status) { Status = status; SetUpdatedAt(); }
}
