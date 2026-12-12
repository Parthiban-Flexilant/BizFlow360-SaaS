using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.Common.Interfaces;

public interface ITuitionPhase2Repository
{
    Task<(IReadOnlyList<TuitionBatchSession> Items, int TotalCount)> GetSessionsAsync(
        Guid organizationId,
        Guid? batchId,
        DateOnly? fromDate,
        DateOnly? toDate,
        TuitionSessionStatus? sessionStatus,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TuitionBatchSession?> GetSessionByIdAsync(Guid organizationId, Guid sessionId, CancellationToken cancellationToken = default);
    Task AddSessionAsync(TuitionBatchSession session, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TuitionEnrollment>> GetActiveEnrollmentsForBatchAsync(Guid organizationId, Guid batchId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TuitionAttendance>> GetSessionAttendancesAsync(Guid organizationId, Guid sessionId, CancellationToken cancellationToken = default);
    Task<TuitionAttendance?> GetAttendanceBySessionAndEnrollmentAsync(Guid organizationId, Guid sessionId, Guid enrollmentId, CancellationToken cancellationToken = default);
    Task AddAttendanceAsync(TuitionAttendance attendance, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TuitionAttendance>> GetAttendancesByStudentAsync(
        Guid organizationId,
        Guid studentId,
        DateOnly? fromDate,
        DateOnly? toDate,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TuitionAttendance>> GetAttendancesInRangeAsync(
        Guid organizationId,
        DateOnly fromDate,
        DateOnly toDate,
        Guid? batchId,
        CancellationToken cancellationToken = default);
}
