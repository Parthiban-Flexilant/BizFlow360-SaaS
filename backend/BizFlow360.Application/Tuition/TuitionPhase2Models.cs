using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Tuition;

public sealed record TuitionBatchSessionDto(
    Guid Id,
    Guid BatchId,
    string BatchName,
    Guid? SubjectId,
    string? SubjectName,
    Guid? TeacherId,
    string? TeacherName,
    DateOnly SessionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Topic,
    string? Notes,
    TuitionSessionStatus SessionStatus,
    int RecordedCount);

public sealed record CreateBatchSessionRequest(
    Guid BatchId,
    Guid? SubjectId,
    Guid? TeacherId,
    DateOnly SessionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Topic,
    string? Notes);

public sealed record ChangeSessionStatusRequest(
    TuitionSessionStatus Status,
    string? Notes);

public sealed record TuitionAttendanceAuditDto(
    Guid Id,
    string? PreviousStatusName,
    string NewStatusName,
    string? Remarks,
    string ChangedByUserId,
    DateTime ChangedAtUtc);

public sealed record TuitionAttendanceRecordDto(
    Guid? AttendanceId,
    Guid EnrollmentId,
    Guid StudentId,
    string AdmissionNumber,
    string StudentName,
    Guid? AttendanceStatusId,
    string? AttendanceStatusName,
    bool? CountsAsPresent,
    string? Remarks,
    DateTime? RecordedAtUtc,
    IReadOnlyList<TuitionAttendanceAuditDto> AuditHistory);

public sealed record AttendanceEntryInput(
    Guid EnrollmentId,
    Guid AttendanceStatusId,
    string? Remarks);

public sealed record RecordSessionAttendanceRequest(
    IReadOnlyList<AttendanceEntryInput> Entries);

public sealed record TuitionStudentAttendanceItemDto(
    Guid AttendanceId,
    Guid BatchSessionId,
    DateOnly SessionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string BatchName,
    string? SubjectName,
    string? Topic,
    Guid AttendanceStatusId,
    string AttendanceStatusName,
    bool CountsAsPresent,
    string? Remarks,
    DateTime RecordedAtUtc);

public sealed record TuitionStudentAttendanceSummaryDto(
    Guid StudentId,
    int TotalSessions,
    int PresentCount,
    int AbsentCount,
    decimal AttendancePercentage,
    bool IsLowAttendance,
    IReadOnlyList<TuitionStudentAttendanceItemDto> Records);

public sealed record TuitionBatchAttendanceReportDto(
    Guid BatchId,
    string BatchName,
    int TotalMarks,
    int PresentMarks,
    int AbsentMarks,
    decimal AttendancePercentage);

public sealed record TuitionLowAttendanceStudentDto(
    Guid StudentId,
    string AdmissionNumber,
    string StudentName,
    int TotalSessions,
    int PresentCount,
    decimal AttendancePercentage);
