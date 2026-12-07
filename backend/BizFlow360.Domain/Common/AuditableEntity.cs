using System.ComponentModel.DataAnnotations.Schema;

namespace BizFlow360.Domain.Common;

/// <summary>
/// Base class for all auditable entities.
/// Inherits from BaseEntity and tracks creation and modification UTC timestamps and actors.
/// </summary>
public abstract class AuditableEntity : BaseEntity
{
    public DateTime CreatedAtUtc { get; protected set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; protected set; }
    public string CreatedBy { get; protected set; } = "system";
    public string? UpdatedBy { get; protected set; }

    // Backward-compatibility accessors ignored by EF Core mapping
    [NotMapped]
    public DateTime CreatedAt => CreatedAtUtc;

    [NotMapped]
    public DateTime? UpdatedAt => UpdatedAtUtc;

    public void SetCreated(DateTime createdAtUtc, string createdBy = "system")
    {
        CreatedAtUtc = createdAtUtc;
        CreatedBy = createdBy;
    }

    public void SetUpdated(DateTime updatedAtUtc, string updatedBy = "system")
    {
        UpdatedAtUtc = updatedAtUtc;
        UpdatedBy = updatedBy;
    }

    protected void SetUpdatedAt(string updatedBy = "system")
    {
        UpdatedAtUtc = DateTime.UtcNow;
        UpdatedBy = updatedBy;
    }
}
