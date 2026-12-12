using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Crm;

public sealed class CrmLead : AuditableEntity, IOrganizationScoped
{
    private CrmLead() { }
    public Guid OrganizationId { get; private set; }
    public string LeadNumber { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Company { get; private set; }
    public string? Phone { get; private set; }
    public string? Email { get; private set; }
    public string Source { get; private set; } = "Direct";
    public CrmLeadStage Stage { get; private set; }
    public decimal EstimatedValue { get; private set; }
    public string? AssignedUserId { get; private set; }
    public string? LostReason { get; private set; }
    public Guid? ConvertedCustomerId { get; private set; }
    public string? Notes { get; private set; }

    public static CrmLead Create(Guid orgId, string leadNumber, string name, string? company, string? phone, string? email, string source, decimal estimatedValue, string? notes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new CrmLead
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            LeadNumber = leadNumber.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Company = company?.Trim(),
            Phone = phone?.Trim(),
            Email = email?.Trim().ToLowerInvariant(),
            Source = string.IsNullOrWhiteSpace(source) ? "Direct" : source.Trim(),
            Stage = CrmLeadStage.New,
            EstimatedValue = Math.Max(0, decimal.Round(estimatedValue, 2)),
            Notes = notes?.Trim()
        };
    }

    public void MoveStage(CrmLeadStage stage, string? lostReason = null)
    {
        Stage = stage;
        if (stage == CrmLeadStage.Lost) LostReason = lostReason?.Trim();
        SetUpdatedAt();
    }

    public void MarkConverted(Guid customerId)
    {
        Stage = CrmLeadStage.Won;
        ConvertedCustomerId = customerId;
        SetUpdatedAt();
    }
}

public sealed class CrmActivity : AuditableEntity, IOrganizationScoped
{
    private CrmActivity() { }
    public Guid OrganizationId { get; private set; }
    public Guid LeadId { get; private set; }
    public string ActivityType { get; private set; } = default!;
    public string Subject { get; private set; } = default!;
    public string? Notes { get; private set; }
    public DateTime ScheduledAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    public static CrmActivity Create(Guid orgId, Guid leadId, string activityType, string subject, string? notes, DateTime scheduledAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        return new CrmActivity
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            LeadId = leadId,
            ActivityType = string.IsNullOrWhiteSpace(activityType) ? "FollowUp" : activityType.Trim(),
            Subject = subject.Trim(),
            Notes = notes?.Trim(),
            ScheduledAtUtc = scheduledAtUtc
        };
    }

    public void Complete() { CompletedAtUtc = DateTime.UtcNow; SetUpdatedAt(); }
}
