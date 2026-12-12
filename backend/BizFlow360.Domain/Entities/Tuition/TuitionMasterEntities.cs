using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Entities.Tuition;

/// <summary>
/// Shared base for organization-scoped Tuition master lookup entities.
/// Uses universal soft-delete semantics via Status (true = Active / 1, false = Inactive / 0).
/// </summary>
public abstract class TuitionMasterEntity : AuditableEntity, IOrganizationScoped
{
    protected TuitionMasterEntity() { } // EF Core

    public Guid OrganizationId { get; protected set; }
    public string Name { get; protected set; } = default!;
    public string? Code { get; protected set; }
    public int DisplayOrder { get; protected set; }
    public bool Status { get; protected set; } = true;

    protected void InitializeBase(Guid organizationId, string name, string? code, int displayOrder)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");

        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Id = Guid.NewGuid();
        OrganizationId = organizationId;
        Name = name.Trim();
        Code = string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant();
        DisplayOrder = displayOrder;
        Status = true;
    }

    public void UpdateBase(string name, string? code, int displayOrder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        Code = string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant();
        DisplayOrder = displayOrder;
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

public sealed class TuitionCourseCategory : TuitionMasterEntity
{
    private TuitionCourseCategory() { }

    public static TuitionCourseCategory Create(Guid organizationId, string name, string? code = null, int displayOrder = 0)
    {
        var entity = new TuitionCourseCategory();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        return entity;
    }
}

public sealed class TuitionCourseLevel : TuitionMasterEntity
{
    private TuitionCourseLevel() { }

    public static TuitionCourseLevel Create(Guid organizationId, string name, string? code = null, int displayOrder = 0)
    {
        var entity = new TuitionCourseLevel();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        return entity;
    }
}

public sealed class TuitionClassGrade : TuitionMasterEntity
{
    private TuitionClassGrade() { }

    public static TuitionClassGrade Create(Guid organizationId, string name, string? code = null, int displayOrder = 0)
    {
        var entity = new TuitionClassGrade();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        return entity;
    }
}

public sealed class TuitionAcademicYear : TuitionMasterEntity
{
    private TuitionAcademicYear() { }

    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public bool IsCurrent { get; private set; }

    public static TuitionAcademicYear Create(
        Guid organizationId,
        string name,
        DateOnly startDate,
        DateOnly endDate,
        bool isCurrent = false,
        string? code = null,
        int displayOrder = 0)
    {
        if (endDate <= startDate)
            throw new BusinessRuleException("InvalidAcademicYearRange", "End date must be after start date.");

        var entity = new TuitionAcademicYear();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        entity.StartDate = startDate;
        entity.EndDate = endDate;
        entity.IsCurrent = isCurrent;
        return entity;
    }

    public void Update(string name, DateOnly startDate, DateOnly endDate, bool isCurrent, string? code = null, int displayOrder = 0)
    {
        if (endDate <= startDate)
            throw new BusinessRuleException("InvalidAcademicYearRange", "End date must be after start date.");

        UpdateBase(name, code, displayOrder);
        StartDate = startDate;
        EndDate = endDate;
        IsCurrent = isCurrent;
    }
}

public sealed class TuitionBatchType : TuitionMasterEntity
{
    private TuitionBatchType() { }

    public static TuitionBatchType Create(Guid organizationId, string name, string? code = null, int displayOrder = 0)
    {
        var entity = new TuitionBatchType();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        return entity;
    }
}

public sealed class TuitionFeeType : TuitionMasterEntity
{
    private TuitionFeeType() { }

    public static TuitionFeeType Create(Guid organizationId, string name, string? code = null, int displayOrder = 0)
    {
        var entity = new TuitionFeeType();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        return entity;
    }
}

public sealed class TuitionPaymentMethod : TuitionMasterEntity
{
    private TuitionPaymentMethod() { }

    public static TuitionPaymentMethod Create(Guid organizationId, string name, string? code = null, int displayOrder = 0)
    {
        var entity = new TuitionPaymentMethod();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        return entity;
    }
}

public sealed class TuitionExamType : TuitionMasterEntity
{
    private TuitionExamType() { }

    public static TuitionExamType Create(Guid organizationId, string name, string? code = null, int displayOrder = 0)
    {
        var entity = new TuitionExamType();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        return entity;
    }
}

public sealed class TuitionGradeScale : TuitionMasterEntity
{
    private TuitionGradeScale() { }

    public decimal MinPercentage { get; private set; }
    public decimal MaxPercentage { get; private set; }

    public static TuitionGradeScale Create(
        Guid organizationId,
        string name,
        decimal minPercentage,
        decimal maxPercentage,
        string? code = null,
        int displayOrder = 0)
    {
        ValidateRange(minPercentage, maxPercentage);
        var entity = new TuitionGradeScale();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        entity.MinPercentage = decimal.Round(minPercentage, 2, MidpointRounding.AwayFromZero);
        entity.MaxPercentage = decimal.Round(maxPercentage, 2, MidpointRounding.AwayFromZero);
        return entity;
    }

    public void Update(string name, decimal minPercentage, decimal maxPercentage, string? code = null, int displayOrder = 0)
    {
        ValidateRange(minPercentage, maxPercentage);
        UpdateBase(name, code, displayOrder);
        MinPercentage = decimal.Round(minPercentage, 2, MidpointRounding.AwayFromZero);
        MaxPercentage = decimal.Round(maxPercentage, 2, MidpointRounding.AwayFromZero);
    }

    private static void ValidateRange(decimal min, decimal max)
    {
        if (min < 0m || max > 100m || min > max)
            throw new BusinessRuleException("InvalidGradeScaleRange", "Grade scale percentages must be between 0 and 100 with Min <= Max.");
    }
}

public sealed class TuitionGuardianRelationship : TuitionMasterEntity
{
    private TuitionGuardianRelationship() { }

    public static TuitionGuardianRelationship Create(Guid organizationId, string name, string? code = null, int displayOrder = 0)
    {
        var entity = new TuitionGuardianRelationship();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        return entity;
    }
}

public sealed class TuitionStudentType : TuitionMasterEntity
{
    private TuitionStudentType() { }

    public bool RequiresGuardian { get; private set; }

    public static TuitionStudentType Create(
        Guid organizationId,
        string name,
        bool requiresGuardian,
        string? code = null,
        int displayOrder = 0)
    {
        var entity = new TuitionStudentType();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        entity.RequiresGuardian = requiresGuardian;
        return entity;
    }

    public void Update(string name, bool requiresGuardian, string? code = null, int displayOrder = 0)
    {
        UpdateBase(name, code, displayOrder);
        RequiresGuardian = requiresGuardian;
    }
}

public sealed class TuitionAttendanceStatus : TuitionMasterEntity
{
    private TuitionAttendanceStatus() { }

    public bool CountsAsPresent { get; private set; }

    public static TuitionAttendanceStatus Create(
        Guid organizationId,
        string name,
        bool countsAsPresent,
        string? code = null,
        int displayOrder = 0)
    {
        var entity = new TuitionAttendanceStatus();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        entity.CountsAsPresent = countsAsPresent;
        return entity;
    }

    public void Update(string name, bool countsAsPresent, string? code = null, int displayOrder = 0)
    {
        UpdateBase(name, code, displayOrder);
        CountsAsPresent = countsAsPresent;
    }
}

public sealed class TuitionSubject : TuitionMasterEntity
{
    private TuitionSubject() { }

    public static TuitionSubject Create(Guid organizationId, string name, string? code = null, int displayOrder = 0)
    {
        var entity = new TuitionSubject();
        entity.InitializeBase(organizationId, name, code, displayOrder);
        return entity;
    }
}
