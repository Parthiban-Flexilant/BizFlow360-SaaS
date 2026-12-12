using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Tuition;

public sealed class TuitionCourse : AuditableEntity, IOrganizationScoped
{
    private readonly List<TuitionCourseSubject> _courseSubjects = [];
    private readonly List<TuitionBatch> _batches = [];

    private TuitionCourse() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string CourseCode { get; private set; } = default!;
    public string CourseName { get; private set; } = default!;
    public Guid CategoryId { get; private set; }
    public Guid LevelId { get; private set; }
    public Guid? ClassId { get; private set; }
    public string? Description { get; private set; }
    public decimal DefaultMonthlyFee { get; private set; }
    public bool Status { get; private set; } = true;
    public byte[] RowVersion { get; private set; } = [];

    public TuitionCourseCategory Category { get; private set; } = default!;
    public TuitionCourseLevel Level { get; private set; } = default!;
    public TuitionClassGrade? ClassGrade { get; private set; }
    public IReadOnlyCollection<TuitionCourseSubject> CourseSubjects => _courseSubjects.AsReadOnly();
    public IReadOnlyCollection<TuitionBatch> Batches => _batches.AsReadOnly();

    public static TuitionCourse Create(
        Guid organizationId,
        string courseCode,
        string courseName,
        Guid categoryId,
        Guid levelId,
        Guid? classId,
        string? description,
        decimal defaultMonthlyFee,
        IEnumerable<Guid>? subjectIds = null)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (categoryId == Guid.Empty)
            throw new BusinessRuleException("CategoryRequired", "CategoryId is required.");
        if (levelId == Guid.Empty)
            throw new BusinessRuleException("LevelRequired", "LevelId is required.");
        if (defaultMonthlyFee < 0m)
            throw new BusinessRuleException("InvalidFeeAmount", "Default monthly fee cannot be negative.");

        ArgumentException.ThrowIfNullOrWhiteSpace(courseCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(courseName);

        var course = new TuitionCourse
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CourseCode = courseCode.Trim().ToUpperInvariant(),
            CourseName = courseName.Trim(),
            CategoryId = categoryId,
            LevelId = levelId,
            ClassId = classId,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            DefaultMonthlyFee = decimal.Round(defaultMonthlyFee, 2, MidpointRounding.AwayFromZero),
            Status = true
        };

        course.SyncSubjects(subjectIds ?? []);
        return course;
    }

    public void Update(
        string courseCode,
        string courseName,
        Guid categoryId,
        Guid levelId,
        Guid? classId,
        string? description,
        decimal defaultMonthlyFee,
        IEnumerable<Guid> subjectIds)
    {
        if (categoryId == Guid.Empty)
            throw new BusinessRuleException("CategoryRequired", "CategoryId is required.");
        if (levelId == Guid.Empty)
            throw new BusinessRuleException("LevelRequired", "LevelId is required.");
        if (defaultMonthlyFee < 0m)
            throw new BusinessRuleException("InvalidFeeAmount", "Default monthly fee cannot be negative.");

        ArgumentException.ThrowIfNullOrWhiteSpace(courseCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(courseName);

        CourseCode = courseCode.Trim().ToUpperInvariant();
        CourseName = courseName.Trim();
        CategoryId = categoryId;
        LevelId = levelId;
        ClassId = classId;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        DefaultMonthlyFee = decimal.Round(defaultMonthlyFee, 2, MidpointRounding.AwayFromZero);
        SyncSubjects(subjectIds);
        SetUpdatedAt();
    }

    public void SyncSubjects(IEnumerable<Guid> subjectIds)
    {
        _courseSubjects.Clear();
        foreach (var subjectId in (subjectIds ?? []).Where(id => id != Guid.Empty).Distinct())
        {
            _courseSubjects.Add(TuitionCourseSubject.Create(OrganizationId, Id, subjectId));
        }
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

public sealed class TuitionCourseSubject : AuditableEntity, IOrganizationScoped
{
    private TuitionCourseSubject() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid SubjectId { get; private set; }

    public TuitionCourse Course { get; private set; } = default!;
    public TuitionSubject Subject { get; private set; } = default!;

    public static TuitionCourseSubject Create(Guid organizationId, Guid courseId, Guid subjectId)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (courseId == Guid.Empty)
            throw new BusinessRuleException("CourseRequired", "CourseId is required.");
        if (subjectId == Guid.Empty)
            throw new BusinessRuleException("SubjectRequired", "SubjectId is required.");

        return new TuitionCourseSubject
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CourseId = courseId,
            SubjectId = subjectId
        };
    }
}

public sealed class TuitionTeacher : AuditableEntity, IOrganizationScoped
{
    private TuitionTeacher() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string TeacherCode { get; private set; } = default!;
    public string FullName { get; private set; } = default!;
    public string PhoneNumber { get; private set; } = default!;
    public string? Email { get; private set; }
    public string? Qualification { get; private set; }
    public string? Specialization { get; private set; }
    public DateOnly JoiningDate { get; private set; }
    public string? UserId { get; private set; }
    public bool Status { get; private set; } = true;

    public static TuitionTeacher Create(
        Guid organizationId,
        string teacherCode,
        string fullName,
        string phoneNumber,
        string? email,
        string? qualification,
        string? specialization,
        DateOnly joiningDate,
        string? userId = null)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");

        ArgumentException.ThrowIfNullOrWhiteSpace(teacherCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

        return new TuitionTeacher
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            TeacherCode = teacherCode.Trim().ToUpperInvariant(),
            FullName = fullName.Trim(),
            PhoneNumber = phoneNumber.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant(),
            Qualification = string.IsNullOrWhiteSpace(qualification) ? null : qualification.Trim(),
            Specialization = string.IsNullOrWhiteSpace(specialization) ? null : specialization.Trim(),
            JoiningDate = joiningDate,
            UserId = string.IsNullOrWhiteSpace(userId) ? null : userId.Trim(),
            Status = true
        };
    }

    public void Update(
        string teacherCode,
        string fullName,
        string phoneNumber,
        string? email,
        string? qualification,
        string? specialization,
        DateOnly joiningDate,
        string? userId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(teacherCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

        TeacherCode = teacherCode.Trim().ToUpperInvariant();
        FullName = fullName.Trim();
        PhoneNumber = phoneNumber.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();
        Qualification = string.IsNullOrWhiteSpace(qualification) ? null : qualification.Trim();
        Specialization = string.IsNullOrWhiteSpace(specialization) ? null : specialization.Trim();
        JoiningDate = joiningDate;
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

public sealed class TuitionBatch : AuditableEntity, IOrganizationScoped
{
    private readonly List<TuitionBatchSubject> _batchSubjects = [];
    private readonly List<TuitionEnrollment> _enrollments = [];

    private TuitionBatch() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public string BatchCode { get; private set; } = default!;
    public string BatchName { get; private set; } = default!;
    public Guid CourseId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid BatchTypeId { get; private set; }
    public Guid? PrimaryTeacherId { get; private set; }
    public Guid BranchId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public string? ScheduleSummary { get; private set; }
    public int MaxCapacity { get; private set; }
    public bool Status { get; private set; } = true;
    public byte[] RowVersion { get; private set; } = [];

    public TuitionCourse Course { get; private set; } = default!;
    public TuitionAcademicYear AcademicYear { get; private set; } = default!;
    public TuitionBatchType BatchType { get; private set; } = default!;
    public TuitionTeacher? PrimaryTeacher { get; private set; }
    public Branch Branch { get; private set; } = default!;
    public IReadOnlyCollection<TuitionBatchSubject> BatchSubjects => _batchSubjects.AsReadOnly();
    public IReadOnlyCollection<TuitionEnrollment> Enrollments => _enrollments.AsReadOnly();

    public static TuitionBatch Create(
        Guid organizationId,
        string batchCode,
        string batchName,
        Guid courseId,
        Guid academicYearId,
        Guid batchTypeId,
        Guid? primaryTeacherId,
        Guid branchId,
        DateOnly startDate,
        DateOnly? endDate,
        string? scheduleSummary,
        int maxCapacity,
        IEnumerable<(Guid SubjectId, Guid? TeacherId)>? batchSubjects = null)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (courseId == Guid.Empty)
            throw new BusinessRuleException("CourseRequired", "CourseId is required.");
        if (academicYearId == Guid.Empty)
            throw new BusinessRuleException("AcademicYearRequired", "AcademicYearId is required.");
        if (batchTypeId == Guid.Empty)
            throw new BusinessRuleException("BatchTypeRequired", "BatchTypeId is required.");
        if (branchId == Guid.Empty)
            throw new BusinessRuleException("BranchRequired", "BranchId is required.");
        if (endDate.HasValue && endDate.Value < startDate)
            throw new BusinessRuleException("InvalidBatchDateRange", "Batch end date cannot be earlier than start date.");
        if (maxCapacity <= 0)
            throw new BusinessRuleException("InvalidBatchCapacity", "Batch capacity must be greater than zero.");

        ArgumentException.ThrowIfNullOrWhiteSpace(batchCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(batchName);

        var batch = new TuitionBatch
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            BatchCode = batchCode.Trim().ToUpperInvariant(),
            BatchName = batchName.Trim(),
            CourseId = courseId,
            AcademicYearId = academicYearId,
            BatchTypeId = batchTypeId,
            PrimaryTeacherId = primaryTeacherId,
            BranchId = branchId,
            StartDate = startDate,
            EndDate = endDate,
            ScheduleSummary = string.IsNullOrWhiteSpace(scheduleSummary) ? null : scheduleSummary.Trim(),
            MaxCapacity = maxCapacity,
            Status = true
        };

        batch.SyncSubjects(batchSubjects ?? []);
        return batch;
    }

    public void Update(
        string batchCode,
        string batchName,
        Guid courseId,
        Guid academicYearId,
        Guid batchTypeId,
        Guid? primaryTeacherId,
        Guid branchId,
        DateOnly startDate,
        DateOnly? endDate,
        string? scheduleSummary,
        int maxCapacity,
        IEnumerable<(Guid SubjectId, Guid? TeacherId)> batchSubjects)
    {
        if (courseId == Guid.Empty)
            throw new BusinessRuleException("CourseRequired", "CourseId is required.");
        if (academicYearId == Guid.Empty)
            throw new BusinessRuleException("AcademicYearRequired", "AcademicYearId is required.");
        if (batchTypeId == Guid.Empty)
            throw new BusinessRuleException("BatchTypeRequired", "BatchTypeId is required.");
        if (branchId == Guid.Empty)
            throw new BusinessRuleException("BranchRequired", "BranchId is required.");
        if (endDate.HasValue && endDate.Value < startDate)
            throw new BusinessRuleException("InvalidBatchDateRange", "Batch end date cannot be earlier than start date.");
        if (maxCapacity <= 0)
            throw new BusinessRuleException("InvalidBatchCapacity", "Batch capacity must be greater than zero.");

        ArgumentException.ThrowIfNullOrWhiteSpace(batchCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(batchName);

        BatchCode = batchCode.Trim().ToUpperInvariant();
        BatchName = batchName.Trim();
        CourseId = courseId;
        AcademicYearId = academicYearId;
        BatchTypeId = batchTypeId;
        PrimaryTeacherId = primaryTeacherId;
        BranchId = branchId;
        StartDate = startDate;
        EndDate = endDate;
        ScheduleSummary = string.IsNullOrWhiteSpace(scheduleSummary) ? null : scheduleSummary.Trim();
        MaxCapacity = maxCapacity;
        SyncSubjects(batchSubjects);
        SetUpdatedAt();
    }

    public void SyncSubjects(IEnumerable<(Guid SubjectId, Guid? TeacherId)> subjects)
    {
        _batchSubjects.Clear();
        foreach (var entry in (subjects ?? []).Where(s => s.SubjectId != Guid.Empty).DistinctBy(s => s.SubjectId))
        {
            _batchSubjects.Add(TuitionBatchSubject.Create(OrganizationId, Id, entry.SubjectId, entry.TeacherId));
        }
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

public sealed class TuitionBatchSubject : AuditableEntity, IOrganizationScoped
{
    private TuitionBatchSubject() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid BatchId { get; private set; }
    public Guid SubjectId { get; private set; }
    public Guid? TeacherId { get; private set; }

    public TuitionBatch Batch { get; private set; } = default!;
    public TuitionSubject Subject { get; private set; } = default!;
    public TuitionTeacher? Teacher { get; private set; }

    public static TuitionBatchSubject Create(Guid organizationId, Guid batchId, Guid subjectId, Guid? teacherId)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (batchId == Guid.Empty)
            throw new BusinessRuleException("BatchRequired", "BatchId is required.");
        if (subjectId == Guid.Empty)
            throw new BusinessRuleException("SubjectRequired", "SubjectId is required.");

        return new TuitionBatchSubject
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            BatchId = batchId,
            SubjectId = subjectId,
            TeacherId = teacherId
        };
    }
}

public sealed class TuitionEnrollment : AuditableEntity, IOrganizationScoped
{
    private TuitionEnrollment() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid BatchId { get; private set; }
    public Guid? FeePlanId { get; private set; }
    public DateOnly EnrollmentDate { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public TuitionEnrollmentStatus EnrollmentStatus { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public TuitionStudent Student { get; private set; } = default!;
    public TuitionCourse Course { get; private set; } = default!;
    public TuitionBatch Batch { get; private set; } = default!;

    public static TuitionEnrollment Create(
        Guid organizationId,
        Guid studentId,
        Guid courseId,
        Guid batchId,
        Guid? feePlanId,
        DateOnly enrollmentDate,
        DateOnly startDate,
        DateOnly? endDate)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (studentId == Guid.Empty)
            throw new BusinessRuleException("StudentRequired", "StudentId is required.");
        if (courseId == Guid.Empty)
            throw new BusinessRuleException("CourseRequired", "CourseId is required.");
        if (batchId == Guid.Empty)
            throw new BusinessRuleException("BatchRequired", "BatchId is required.");
        if (endDate.HasValue && endDate.Value < startDate)
            throw new BusinessRuleException("InvalidEnrollmentDateRange", "Enrollment end date cannot be earlier than start date.");

        return new TuitionEnrollment
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            StudentId = studentId,
            CourseId = courseId,
            BatchId = batchId,
            FeePlanId = feePlanId,
            EnrollmentDate = enrollmentDate,
            StartDate = startDate,
            EndDate = endDate,
            EnrollmentStatus = TuitionEnrollmentStatus.Active
        };
    }

    public void ChangeStatus(TuitionEnrollmentStatus newStatus, DateOnly? endDate = null)
    {
        if (EnrollmentStatus == newStatus)
            throw new BusinessRuleException("InvalidEnrollmentTransition", $"Enrollment is already '{newStatus}'.");

        if (endDate.HasValue && endDate.Value < StartDate)
            throw new BusinessRuleException("InvalidEnrollmentDateRange", "Enrollment end date cannot be earlier than start date.");

        EnrollmentStatus = newStatus;
        if (endDate.HasValue) EndDate = endDate;
        SetUpdatedAt();
    }

    public void TransferBatch(Guid newBatchId)
    {
        if (newBatchId == Guid.Empty) throw new BusinessRuleException("BatchRequired", "Target batch is required.");
        if (BatchId == newBatchId) throw new BusinessRuleException("SameBatchTransfer", "Target batch must be different from current batch.");
        if (EnrollmentStatus != TuitionEnrollmentStatus.Active)
            throw new BusinessRuleException("InactiveEnrollmentTransfer", "Only active enrollments can be transferred.");
        BatchId = newBatchId;
        SetUpdatedAt();
    }
}
