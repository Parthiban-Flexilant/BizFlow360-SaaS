using BizFlow360.Domain.Entities.Tuition;

namespace BizFlow360.Application.Common.Interfaces;

public interface ITuitionPhase4Repository
{
    Task<(IReadOnlyList<TuitionExam> Items, int TotalCount)> GetExamsAsync(
        Guid organizationId,
        bool includeInactive,
        Guid? batchId,
        Guid? courseId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<TuitionExam?> GetExamByIdAsync(Guid organizationId, Guid examId, CancellationToken cancellationToken = default);
    Task AddExamAsync(TuitionExam exam, CancellationToken cancellationToken = default);
    Task<TuitionExamResult?> GetExamResultAsync(Guid organizationId, Guid examId, Guid studentId, CancellationToken cancellationToken = default);
    Task AddExamResultAsync(TuitionExamResult result, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TuitionExamResult>> GetStudentExamResultsAsync(Guid organizationId, Guid studentId, CancellationToken cancellationToken = default);

    // Dashboard & Enrollment Summary queries (explicitly org-scoped)
    Task<TuitionDashboardRawMetrics> GetDashboardRawMetricsAsync(
        Guid organizationId,
        DateOnly today,
        DateOnly monthStart,
        Guid? branchId,
        Guid? academicYearId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TuitionCourseEnrollmentMetric>> GetEnrollmentSummaryAsync(Guid organizationId, CancellationToken cancellationToken = default);
}

public sealed record TuitionDashboardRawMetrics(
    int TotalStudents,
    int ActiveStudents,
    int NewAdmissionsThisMonth,
    int ActiveCourses,
    int ActiveBatches,
    int ActiveTeachers,
    int TodayAttendanceTotal,
    int TodayAttendancePresent,
    decimal MonthlyFeeCollection,
    decimal PendingFees,
    decimal OverdueFees,
    IReadOnlyList<TuitionExam> UpcomingExams,
    decimal CurrentMonthPendingFees = 0m);

public sealed record TuitionCourseEnrollmentMetric(
    Guid CourseId,
    string CourseName,
    Guid BatchId,
    string BatchName,
    int ActiveStudentsCount,
    int MaxCapacity);
