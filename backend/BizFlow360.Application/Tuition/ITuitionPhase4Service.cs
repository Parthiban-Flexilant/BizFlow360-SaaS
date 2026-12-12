using BizFlow360.Application.Common.Interfaces;

namespace BizFlow360.Application.Tuition;

public interface ITuitionPhase4Service
{
    Task<TuitionPagedResult<TuitionExamDto>> GetExamsAsync(bool includeInactive, Guid? batchId, Guid? courseId, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<TuitionExamDto> CreateExamAsync(CreateExamRequest request, CancellationToken cancellationToken = default);
    Task SoftDeleteExamAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TuitionExamDto> RestoreExamAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TuitionExamPerformanceReportDto> GetExamPerformanceReportAsync(Guid examId, CancellationToken cancellationToken = default);
    Task<TuitionExamPerformanceReportDto> RecordExamResultsAsync(Guid examId, RecordExamResultsRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TuitionExamResultDto>> GetStudentExamResultsAsync(Guid studentId, CancellationToken cancellationToken = default);

    Task<TuitionDashboardDto> GetDashboardAsync(Guid? branchId = null, Guid? academicYearId = null, DateOnly? asOfDate = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TuitionCourseEnrollmentMetric>> GetEnrollmentSummaryAsync(CancellationToken cancellationToken = default);
}
