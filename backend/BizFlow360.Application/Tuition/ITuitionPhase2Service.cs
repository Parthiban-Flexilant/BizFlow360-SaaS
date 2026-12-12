using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Tuition;

public interface ITuitionPhase2Service
{
    Task<TuitionPagedResult<TuitionBatchSessionDto>> GetSessionsAsync(
        Guid? batchId,
        DateOnly? fromDate,
        DateOnly? toDate,
        TuitionSessionStatus? sessionStatus,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TuitionBatchSessionDto> CreateSessionAsync(CreateBatchSessionRequest request, CancellationToken cancellationToken = default);
    Task<TuitionBatchSessionDto> ChangeSessionStatusAsync(Guid sessionId, ChangeSessionStatusRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TuitionAttendanceRecordDto>> GetSessionAttendanceAsync(Guid sessionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TuitionAttendanceRecordDto>> RecordSessionAttendanceAsync(
        Guid sessionId,
        RecordSessionAttendanceRequest request,
        string currentUserId,
        CancellationToken cancellationToken = default);

    Task<TuitionStudentAttendanceSummaryDto> GetStudentAttendanceAsync(
        Guid studentId,
        DateOnly? fromDate,
        DateOnly? toDate,
        decimal lowThresholdPercentage = 75m,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TuitionBatchAttendanceReportDto>> GetDailyAttendanceReportAsync(
        DateOnly date,
        Guid? batchId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TuitionBatchAttendanceReportDto>> GetMonthlyAttendanceReportAsync(
        int year,
        int month,
        Guid? batchId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TuitionLowAttendanceStudentDto>> GetLowAttendanceReportAsync(
        DateOnly fromDate,
        DateOnly toDate,
        Guid? batchId,
        decimal thresholdPercentage = 75m,
        CancellationToken cancellationToken = default);
}
