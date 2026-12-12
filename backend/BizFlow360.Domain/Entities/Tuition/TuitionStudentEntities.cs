using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Entities.Tuition;

public sealed class TuitionStudent : AuditableEntity, IOrganizationScoped
{
    private readonly List<TuitionStudentGuardian> _studentGuardians = [];
    private readonly List<TuitionEnrollment> _enrollments = [];

    private TuitionStudent() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string AdmissionNumber { get; private set; } = default!;
    public string StudentName { get; private set; } = default!;
    public DateOnly? DateOfBirth { get; private set; }
    public string? Gender { get; private set; }
    public string PhoneNumber { get; private set; } = default!;
    public string? AlternatePhone { get; private set; }
    public string? EmergencyContact { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string? Notes { get; private set; }
    public Guid StudentTypeId { get; private set; }
    public string? SchoolOrCollegeName { get; private set; }
    public Guid? ClassId { get; private set; }
    public DateOnly AdmissionDate { get; private set; }
    public bool Status { get; private set; } = true;
    public byte[] RowVersion { get; private set; } = [];

    public TuitionStudentType StudentType { get; private set; } = default!;
    public TuitionClassGrade? ClassGrade { get; private set; }
    public IReadOnlyCollection<TuitionStudentGuardian> StudentGuardians => _studentGuardians.AsReadOnly();
    public IReadOnlyCollection<TuitionEnrollment> Enrollments => _enrollments.AsReadOnly();

    public static TuitionStudent Create(
        Guid organizationId,
        string admissionNumber,
        string studentName,
        DateOnly? dateOfBirth,
        string? gender,
        string phoneNumber,
        string? email,
        string? address,
        Guid studentTypeId,
        string? schoolOrCollegeName,
        Guid? classId,
        DateOnly admissionDate,
        string? alternatePhone = null,
        string? emergencyContact = null,
        string? notes = null)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (studentTypeId == Guid.Empty)
            throw new BusinessRuleException("StudentTypeRequired", "StudentTypeId is required.");

        ArgumentException.ThrowIfNullOrWhiteSpace(admissionNumber);
        ArgumentException.ThrowIfNullOrWhiteSpace(studentName);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

        return new TuitionStudent
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            AdmissionNumber = admissionNumber.Trim().ToUpperInvariant(),
            StudentName = studentName.Trim(),
            DateOfBirth = dateOfBirth,
            Gender = string.IsNullOrWhiteSpace(gender) ? null : gender.Trim(),
            PhoneNumber = phoneNumber.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant(),
            Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(),
            StudentTypeId = studentTypeId,
            SchoolOrCollegeName = string.IsNullOrWhiteSpace(schoolOrCollegeName) ? null : schoolOrCollegeName.Trim(),
            ClassId = classId,
            AdmissionDate = admissionDate,
            AlternatePhone = string.IsNullOrWhiteSpace(alternatePhone) ? null : alternatePhone.Trim(),
            EmergencyContact = string.IsNullOrWhiteSpace(emergencyContact) ? null : emergencyContact.Trim(),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            Status = true
        };
    }

    public void Update(
        string studentName,
        DateOnly? dateOfBirth,
        string? gender,
        string phoneNumber,
        string? email,
        string? address,
        Guid studentTypeId,
        string? schoolOrCollegeName,
        Guid? classId,
        DateOnly admissionDate,
        string? alternatePhone = null,
        string? emergencyContact = null,
        string? notes = null)
    {
        if (studentTypeId == Guid.Empty)
            throw new BusinessRuleException("StudentTypeRequired", "StudentTypeId is required.");

        ArgumentException.ThrowIfNullOrWhiteSpace(studentName);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

        StudentName = studentName.Trim();
        DateOfBirth = dateOfBirth;
        Gender = string.IsNullOrWhiteSpace(gender) ? null : gender.Trim();
        PhoneNumber = phoneNumber.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        StudentTypeId = studentTypeId;
        SchoolOrCollegeName = string.IsNullOrWhiteSpace(schoolOrCollegeName) ? null : schoolOrCollegeName.Trim();
        ClassId = classId;
        AdmissionDate = admissionDate;
        AlternatePhone = string.IsNullOrWhiteSpace(alternatePhone) ? null : alternatePhone.Trim();
        EmergencyContact = string.IsNullOrWhiteSpace(emergencyContact) ? null : emergencyContact.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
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

public sealed class TuitionGuardian : AuditableEntity, IOrganizationScoped
{
    private readonly List<TuitionStudentGuardian> _studentGuardians = [];

    private TuitionGuardian() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string FullName { get; private set; } = default!;
    public string PhoneNumber { get; private set; } = default!;
    public string? AlternatePhone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string? Occupation { get; private set; }
    public bool Status { get; private set; } = true;

    public IReadOnlyCollection<TuitionStudentGuardian> StudentGuardians => _studentGuardians.AsReadOnly();

    public static TuitionGuardian Create(
        Guid organizationId,
        string fullName,
        string phoneNumber,
        string? alternatePhone = null,
        string? email = null,
        string? address = null,
        string? occupation = null)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");

        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

        return new TuitionGuardian
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            FullName = fullName.Trim(),
            PhoneNumber = phoneNumber.Trim(),
            AlternatePhone = string.IsNullOrWhiteSpace(alternatePhone) ? null : alternatePhone.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant(),
            Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(),
            Occupation = string.IsNullOrWhiteSpace(occupation) ? null : occupation.Trim(),
            Status = true
        };
    }

    public void Update(
        string fullName,
        string phoneNumber,
        string? alternatePhone = null,
        string? email = null,
        string? address = null,
        string? occupation = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

        FullName = fullName.Trim();
        PhoneNumber = phoneNumber.Trim();
        AlternatePhone = string.IsNullOrWhiteSpace(alternatePhone) ? null : alternatePhone.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        Occupation = string.IsNullOrWhiteSpace(occupation) ? null : occupation.Trim();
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

public sealed class TuitionStudentGuardian : AuditableEntity, IOrganizationScoped
{
    private TuitionStudentGuardian() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid GuardianId { get; private set; }
    public Guid RelationshipId { get; private set; }
    public bool IsPrimaryContact { get; private set; }
    public bool IsEmergencyContact { get; private set; }
    public bool Status { get; private set; } = true;

    public TuitionStudent Student { get; private set; } = default!;
    public TuitionGuardian Guardian { get; private set; } = default!;
    public TuitionGuardianRelationship Relationship { get; private set; } = default!;

    public static TuitionStudentGuardian Create(
        Guid organizationId,
        Guid studentId,
        Guid guardianId,
        Guid relationshipId,
        bool isPrimaryContact,
        bool isEmergencyContact)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (studentId == Guid.Empty)
            throw new BusinessRuleException("StudentRequired", "StudentId is required.");
        if (guardianId == Guid.Empty)
            throw new BusinessRuleException("GuardianRequired", "GuardianId is required.");
        if (relationshipId == Guid.Empty)
            throw new BusinessRuleException("RelationshipRequired", "RelationshipId is required.");

        return new TuitionStudentGuardian
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            StudentId = studentId,
            GuardianId = guardianId,
            RelationshipId = relationshipId,
            IsPrimaryContact = isPrimaryContact,
            IsEmergencyContact = isEmergencyContact,
            Status = true
        };
    }

    public void UpdateFlags(Guid relationshipId, bool isPrimaryContact, bool isEmergencyContact)
    {
        if (relationshipId == Guid.Empty)
            throw new BusinessRuleException("RelationshipRequired", "RelationshipId is required.");

        RelationshipId = relationshipId;
        IsPrimaryContact = isPrimaryContact;
        IsEmergencyContact = isEmergencyContact;
        Status = true;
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
