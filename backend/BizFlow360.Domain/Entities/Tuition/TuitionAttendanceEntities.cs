using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.Tuition;

public sealed class TuitionBatchSession : AuditableEntity, IOrganizationScoped
{
    private readonly List<TuitionAttendance> _attendances = [];

    private TuitionBatchSession() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid BatchId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public Guid? TeacherId { get; private set; }
    public DateOnly SessionDate { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string? Topic { get; private set; }
    public string? Notes { get; private set; }
    public TuitionSessionStatus SessionStatus { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public TuitionBatch Batch { get; private set; } = default!;
    public TuitionSubject? Subject { get; private set; }
    public TuitionTeacher? Teacher { get; private set; }
    public IReadOnlyCollection<TuitionAttendance> Attendances => _attendances.AsReadOnly();

    public static TuitionBatchSession Create(
        Guid organizationId,
        Guid batchId,
        Guid? subjectId,
        Guid? teacherId,
        DateOnly sessionDate,
        TimeOnly startTime,
        TimeOnly endTime,
        string? topic,
        string? notes)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (batchId == Guid.Empty)
            throw new BusinessRuleException("BatchRequired", "BatchId is required.");
        if (endTime <= startTime)
            throw new BusinessRuleException("InvalidSessionTimeRange", "Session end time must be after start time.");

        return new TuitionBatchSession
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            BatchId = batchId,
            SubjectId = subjectId,
            TeacherId = teacherId,
            SessionDate = sessionDate,
            StartTime = startTime,
            EndTime = endTime,
            Topic = string.IsNullOrWhiteSpace(topic) ? null : topic.Trim(),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            SessionStatus = TuitionSessionStatus.Scheduled
        };
    }

    public void ChangeStatus(TuitionSessionStatus newStatus, string? notes = null)
    {
        if (SessionStatus == TuitionSessionStatus.Cancelled)
            throw new BusinessRuleException("SessionCancelled", "Cannot change status of a cancelled session.");

        if (SessionStatus == newStatus)
            throw new BusinessRuleException("InvalidSessionTransition", $"Session is already '{newStatus}'.");

        SessionStatus = newStatus;
        if (!string.IsNullOrWhiteSpace(notes))
            Notes = notes.Trim();
        SetUpdatedAt();
    }
}

public sealed class TuitionAttendance : AuditableEntity, IOrganizationScoped
{
    private readonly List<TuitionAttendanceAudit> _auditHistory = [];

    private TuitionAttendance() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid BatchSessionId { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid AttendanceStatusId { get; private set; }
    public string? Remarks { get; private set; }
    public string RecordedByUserId { get; private set; } = default!;
    public DateTime RecordedAtUtc { get; private set; }

    public TuitionBatchSession BatchSession { get; private set; } = default!;
    public TuitionEnrollment Enrollment { get; private set; } = default!;
    public TuitionStudent Student { get; private set; } = default!;
    public TuitionAttendanceStatus AttendanceStatus { get; private set; } = default!;
    public IReadOnlyCollection<TuitionAttendanceAudit> AuditHistory => _auditHistory.AsReadOnly();

    public static TuitionAttendance Create(
        Guid organizationId,
        Guid batchSessionId,
        Guid enrollmentId,
        Guid studentId,
        Guid attendanceStatusId,
        string? remarks,
        string recordedByUserId,
        DateTime utcNow)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessRuleException("OrganizationRequired", "OrganizationId is required.");
        if (batchSessionId == Guid.Empty)
            throw new BusinessRuleException("SessionRequired", "BatchSessionId is required.");
        if (enrollmentId == Guid.Empty)
            throw new BusinessRuleException("EnrollmentRequired", "EnrollmentId is required.");
        if (studentId == Guid.Empty)
            throw new BusinessRuleException("StudentRequired", "StudentId is required.");
        if (attendanceStatusId == Guid.Empty)
            throw new BusinessRuleException("AttendanceStatusRequired", "AttendanceStatusId is required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedByUserId);

        var attendance = new TuitionAttendance
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            BatchSessionId = batchSessionId,
            EnrollmentId = enrollmentId,
            StudentId = studentId,
            AttendanceStatusId = attendanceStatusId,
            Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim(),
            RecordedByUserId = recordedByUserId.Trim(),
            RecordedAtUtc = utcNow
        };

        attendance._auditHistory.Add(TuitionAttendanceAudit.Create(
            organizationId,
            attendance.Id,
            previousStatusId: null,
            newStatusId: attendanceStatusId,
            remarks: attendance.Remarks,
            changedByUserId: attendance.RecordedByUserId,
            changedAtUtc: utcNow));

        return attendance;
    }

    public void UpdateStatus(Guid newStatusId, string? remarks, string changedByUserId, DateTime utcNow)
    {
        if (newStatusId == Guid.Empty)
            throw new BusinessRuleException("AttendanceStatusRequired", "AttendanceStatusId is required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(changedByUserId);

        var prevStatusId = AttendanceStatusId;
        AttendanceStatusId = newStatusId;
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        RecordedByUserId = changedByUserId.Trim();
        RecordedAtUtc = utcNow;
        SetUpdatedAt();

        _auditHistory.Add(TuitionAttendanceAudit.Create(
            OrganizationId,
            Id,
            previousStatusId: prevStatusId,
            newStatusId: newStatusId,
            remarks: Remarks,
            changedByUserId: RecordedByUserId,
            changedAtUtc: utcNow));
    }
}

public sealed class TuitionAttendanceAudit : AuditableEntity, IOrganizationScoped
{
    private TuitionAttendanceAudit() { } // EF Core

    public Guid OrganizationId { get; private set; }
    public Guid AttendanceId { get; private set; }
    public Guid? PreviousStatusId { get; private set; }
    public Guid NewStatusId { get; private set; }
    public string? Remarks { get; private set; }
    public string ChangedByUserId { get; private set; } = default!;
    public DateTime ChangedAtUtc { get; private set; }

    public TuitionAttendance Attendance { get; private set; } = default!;
    public TuitionAttendanceStatus? PreviousStatus { get; private set; }
    public TuitionAttendanceStatus NewStatus { get; private set; } = default!;

    public static TuitionAttendanceAudit Create(
        Guid organizationId,
        Guid attendanceId,
        Guid? previousStatusId,
        Guid newStatusId,
        string? remarks,
        string changedByUserId,
        DateTime changedAtUtc)
    {
        return new TuitionAttendanceAudit
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            AttendanceId = attendanceId,
            PreviousStatusId = previousStatusId,
            NewStatusId = newStatusId,
            Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim(),
            ChangedByUserId = changedByUserId.Trim(),
            ChangedAtUtc = changedAtUtc
        };
    }
}
