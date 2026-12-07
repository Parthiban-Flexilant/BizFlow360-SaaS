using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Events;

/// <summary>Raised when a new Branch location is created for an Organization.</summary>
public sealed class BranchCreatedEvent : DomainEvent
{
    public Guid OrganizationId { get; }
    public Guid BranchId { get; }
    public string BranchCode { get; }
    public string Name { get; }

    public BranchCreatedEvent(Guid organizationId, Guid branchId, string branchCode, string name)
    {
        OrganizationId = organizationId;
        BranchId = branchId;
        BranchCode = branchCode;
        Name = name;
    }
}
