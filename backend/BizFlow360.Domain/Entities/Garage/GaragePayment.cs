using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Garage;

public sealed class GaragePayment : AuditableEntity, IOrganizationScoped
{
    private GaragePayment() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid JobCardId { get; private set; }
    public decimal Amount { get; private set; }
    public GaragePaymentMethod Method { get; private set; }
    public string? Reference { get; private set; }
    public DateTime PaidAtUtc { get; private set; }
    public string RecordedByUserId { get; private set; } = default!;

    public GarageJobCard JobCard { get; private set; } = default!;

    public static GaragePayment Create(
        Guid organizationId,
        Guid jobCardId,
        decimal amount,
        GaragePaymentMethod method,
        string? reference,
        DateTime paidAtUtc,
        string recordedByUserId)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (jobCardId == Guid.Empty)
            throw new BusinessRuleException("JobCardRequired", "JobCardId is required.");
        if (amount <= 0m)
            throw new BusinessRuleException("InvalidPaymentAmount", "Payment amount must be greater than zero.");

        ArgumentException.ThrowIfNullOrWhiteSpace(recordedByUserId);

        return new GaragePayment
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            JobCardId = jobCardId,
            Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero),
            Method = method,
            Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim(),
            PaidAtUtc = paidAtUtc,
            RecordedByUserId = recordedByUserId.Trim()
        };
    }
}
