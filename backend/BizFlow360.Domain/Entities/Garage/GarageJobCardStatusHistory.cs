using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Garage;

public sealed class GarageJobCardStatusHistory : AuditableEntity, IOrganizationScoped
{
    private GarageJobCardStatusHistory() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid JobCardId { get; private set; }
    public GarageJobCardStatus? FromStatus { get; private set; }
    public GarageJobCardStatus ToStatus { get; private set; }
    public string? Note { get; private set; }
    public string ChangedByUserId { get; private set; } = default!;
    public DateTime ChangedAtUtc { get; private set; }

    public GarageJobCard JobCard { get; private set; } = default!;

    public static GarageJobCardStatusHistory Create(
        Guid organizationId,
        Guid jobCardId,
        GarageJobCardStatus? fromStatus,
        GarageJobCardStatus toStatus,
        string? note,
        string changedByUserId,
        DateTime changedAtUtc)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (jobCardId == Guid.Empty)
            throw new BusinessRuleException("JobCardRequired", "JobCardId is required.");

        ArgumentException.ThrowIfNullOrWhiteSpace(changedByUserId);

        return new GarageJobCardStatusHistory
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            JobCardId = jobCardId,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            ChangedByUserId = changedByUserId.Trim(),
            ChangedAtUtc = changedAtUtc
        };
    }
}
