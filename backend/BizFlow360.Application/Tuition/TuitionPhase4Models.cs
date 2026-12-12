using BizFlow360.Application.Common.Interfaces;

namespace BizFlow360.Application.Tuition;

public sealed record TuitionExamDto(
    Guid Id,
    string ExamName,
    Guid ExamTypeId,
    string ExamTypeName,
    Guid CourseId,
    string CourseName,
    Guid BatchId,
    string BatchName,
    Guid? SubjectId,
    string? SubjectName,
    DateOnly ExamDate,
    decimal MaxMarks,
    decimal PassMarks,
    bool Status,
    int ResultCount);

public sealed record CreateExamRequest(
    string ExamName,
    Guid ExamTypeId,
    Guid CourseId,
    Guid BatchId,
    Guid? SubjectId,
    DateOnly ExamDate,
    decimal MaxMarks,
    decimal PassMarks);

public sealed record ExamResultInput(
    Guid StudentId,
    Guid? EnrollmentId,
    decimal MarksObtained,
    string? Remarks);

public sealed record RecordExamResultsRequest(
    IReadOnlyList<ExamResultInput> Results);

public sealed record TuitionExamResultDto(
    Guid Id,
    Guid ExamId,
    string ExamName,
    DateOnly ExamDate,
    string? SubjectName,
    Guid StudentId,
    string AdmissionNumber,
    string StudentName,
    decimal MarksObtained,
    decimal MaxMarks,
    decimal PassMarks,
    decimal Percentage,
    Guid? GradeId,
    string? GradeName,
    bool IsPassed,
    int Rank,
    string? Remarks);

public sealed record TuitionExamPerformanceReportDto(
    TuitionExamDto Exam,
    int TotalAppeared,
    int PassedCount,
    int FailedCount,
    decimal PassPercentage,
    decimal AverageMarks,
    decimal HighestMarks,
    IReadOnlyList<TuitionExamResultDto> RankedResults,
    IReadOnlyList<TuitionExamResultDto> TopPerformers,
    IReadOnlyList<TuitionExamResultDto> NeedsImprovement);

public sealed record TuitionDashboardDto(
    int TotalStudents,
    int ActiveStudents,
    int NewAdmissionsThisMonth,
    int ActiveCourses,
    int ActiveBatches,
    int ActiveTeachers,
    int TodayAttendanceTotal,
    int TodayAttendancePresent,
    decimal TodayAttendancePercentage,
    decimal MonthlyFeeCollection,
    decimal PendingFees,
    decimal OverdueFees,
    int UpcomingExamsCount,
    IReadOnlyList<TuitionExamDto> UpcomingExams,
    int TodayAttendanceAbsent = 0,
    decimal CurrentMonthPendingFees = 0m);
