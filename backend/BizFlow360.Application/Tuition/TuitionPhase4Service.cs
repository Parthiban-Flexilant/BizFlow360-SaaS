using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Tuition;

namespace BizFlow360.Application.Tuition;

public sealed class TuitionPhase4Service : ITuitionPhase4Service
{
    private readonly ITuitionPhase4Repository _repository;
    private readonly ITuitionPhase1Repository _phase1Repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentOrganizationService _currentOrgService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public TuitionPhase4Service(
        ITuitionPhase4Repository repository,
        ITuitionPhase1Repository phase1Repository,
        IUnitOfWork unitOfWork,
        ICurrentOrganizationService currentOrgService,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _phase1Repository = phase1Repository;
        _unitOfWork = unitOfWork;
        _currentOrgService = currentOrgService;
        _dateTimeProvider = dateTimeProvider;
    }

    private Guid RequireOrganizationId() => _currentOrgService.GetCurrentOrganizationId();

    public async Task<TuitionPagedResult<TuitionExamDto>> GetExamsAsync(
        bool includeInactive,
        Guid? batchId,
        Guid? courseId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var (items, total) = await _repository.GetExamsAsync(orgId, includeInactive, batchId, courseId, page, pageSize, cancellationToken);
        return new TuitionPagedResult<TuitionExamDto>(items.Select(MapExam).ToList(), total, page, pageSize);
    }

    public async Task<TuitionExamDto> CreateExamAsync(CreateExamRequest request, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        if (string.IsNullOrWhiteSpace(request.ExamName))
            throw new ValidationException(new Dictionary<string, string[]> { [nameof(request.ExamName)] = ["Exam name is required."] });

        var examType = await _phase1Repository.GetMasterByIdAsync<TuitionExamType>(orgId, request.ExamTypeId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionExamType), request.ExamTypeId);
        if (!examType.Status)
            throw new BusinessRuleException("InactiveMasterSelected", $"Exam type '{examType.Name}' is inactive.");

        var course = await _phase1Repository.GetCourseByIdAsync(orgId, request.CourseId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionCourse), request.CourseId);
        if (!course.Status)
            throw new BusinessRuleException("InactiveCourse", $"Course '{course.CourseName}' is inactive.");

        var batch = await _phase1Repository.GetBatchByIdAsync(orgId, request.BatchId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionBatch), request.BatchId);
        if (!batch.Status)
            throw new BusinessRuleException("InactiveBatch", $"Batch '{batch.BatchName}' is inactive.");
        if (batch.CourseId != course.Id)
            throw new BusinessRuleException("CourseBatchMismatch", "Selected batch does not belong to the selected course.");

        if (request.SubjectId.HasValue)
        {
            var subj = await _phase1Repository.GetMasterByIdAsync<TuitionSubject>(orgId, request.SubjectId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(TuitionSubject), request.SubjectId.Value);
            if (!subj.Status)
                throw new BusinessRuleException("InactiveMasterSelected", $"Subject '{subj.Name}' is inactive.");
        }

        var exam = TuitionExam.Create(
            orgId,
            request.ExamName,
            examType.Id,
            course.Id,
            batch.Id,
            request.SubjectId,
            request.ExamDate,
            request.MaxMarks,
            request.PassMarks);

        await _repository.AddExamAsync(exam, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var saved = await _repository.GetExamByIdAsync(orgId, exam.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionExam), exam.Id);
        return MapExam(saved);
    }

    public async Task SoftDeleteExamAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var exam = await _repository.GetExamByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionExam), id);
        exam.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<TuitionExamDto> RestoreExamAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var exam = await _repository.GetExamByIdAsync(orgId, id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionExam), id);
        exam.Restore();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return MapExam(exam);
    }

    public async Task<TuitionExamPerformanceReportDto> GetExamPerformanceReportAsync(Guid examId, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var exam = await _repository.GetExamByIdAsync(orgId, examId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionExam), examId);

        return BuildPerformanceReport(exam);
    }

    public async Task<TuitionExamPerformanceReportDto> RecordExamResultsAsync(
        Guid examId,
        RecordExamResultsRequest request,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var exam = await _repository.GetExamByIdAsync(orgId, examId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionExam), examId);
        if (!exam.Status)
            throw new BusinessRuleException("InactiveExam", "Cannot record results for an inactive exam.");

        var inputs = request.Results ?? [];
        if (inputs.Count == 0)
            throw new ValidationException(new Dictionary<string, string[]> { ["Results"] = ["At least one student result is required."] });

        var gradeScales = await _phase1Repository.GetMastersAsync<TuitionGradeScale>(orgId, includeInactive: false, null, cancellationToken);

        foreach (var input in inputs)
        {
            var student = await _phase1Repository.GetStudentByIdAsync(orgId, input.StudentId, cancellationToken)
                ?? throw new NotFoundException(nameof(TuitionStudent), input.StudentId);
            if (!student.Status)
                throw new BusinessRuleException("InactiveStudent", $"Student '{student.StudentName}' is inactive.");

            var pct = decimal.Round(decimal.Round(input.MarksObtained, 2, MidpointRounding.AwayFromZero) / exam.MaxMarks * 100m, 2, MidpointRounding.AwayFromZero);
            var matchedGrade = gradeScales
                .OrderByDescending(g => g.MinPercentage)
                .FirstOrDefault(g => pct >= g.MinPercentage && pct <= g.MaxPercentage);

            var existing = await _repository.GetExamResultAsync(orgId, exam.Id, student.Id, cancellationToken);
            if (existing is not null)
            {
                existing.UpdateMarks(exam, input.MarksObtained, matchedGrade?.Id, input.Remarks);
            }
            else
            {
                var created = TuitionExamResult.Create(
                    orgId,
                    exam,
                    student.Id,
                    input.EnrollmentId,
                    input.MarksObtained,
                    matchedGrade?.Id,
                    input.Remarks);
                await _repository.AddExamResultAsync(created, cancellationToken);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var updatedExam = await _repository.GetExamByIdAsync(orgId, exam.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionExam), exam.Id);
        return BuildPerformanceReport(updatedExam);
    }

    public async Task<IReadOnlyList<TuitionExamResultDto>> GetStudentExamResultsAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        _ = await _phase1Repository.GetStudentByIdAsync(orgId, studentId, cancellationToken)
            ?? throw new NotFoundException(nameof(TuitionStudent), studentId);

        var results = await _repository.GetStudentExamResultsAsync(orgId, studentId, cancellationToken);
        return results.Select(r => new TuitionExamResultDto(
            r.Id,
            r.ExamId,
            r.Exam?.ExamName ?? string.Empty,
            r.Exam?.ExamDate ?? default,
            r.Exam?.Subject?.Name,
            r.StudentId,
            string.Empty,
            string.Empty,
            r.MarksObtained,
            r.Exam?.MaxMarks ?? 0m,
            r.Exam?.PassMarks ?? 0m,
            r.Percentage,
            r.GradeId,
            r.GradeScale?.Name,
            r.IsPassed,
            0,
            r.Remarks)).ToList();
    }

    public async Task<TuitionDashboardDto> GetDashboardAsync(
        Guid? branchId = null,
        Guid? academicYearId = null,
        DateOnly? asOfDate = null,
        CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        var today = asOfDate ?? DateOnly.FromDateTime(_dateTimeProvider.UtcNow);
        var monthStart = new DateOnly(today.Year, today.Month, 1);

        var raw = await _repository.GetDashboardRawMetricsAsync(orgId, today, monthStart, branchId, academicYearId, cancellationToken);
        var todayPct = raw.TodayAttendanceTotal == 0
            ? 0m
            : decimal.Round((decimal)raw.TodayAttendancePresent / raw.TodayAttendanceTotal * 100m, 2, MidpointRounding.AwayFromZero);

        return new TuitionDashboardDto(
            raw.TotalStudents,
            raw.ActiveStudents,
            raw.NewAdmissionsThisMonth,
            raw.ActiveCourses,
            raw.ActiveBatches,
            raw.ActiveTeachers,
            raw.TodayAttendanceTotal,
            raw.TodayAttendancePresent,
            todayPct,
            raw.MonthlyFeeCollection,
            raw.PendingFees,
            raw.OverdueFees,
            raw.UpcomingExams.Count,
            raw.UpcomingExams.Select(MapExam).ToList(),
            Math.Max(0, raw.TodayAttendanceTotal - raw.TodayAttendancePresent),
            raw.CurrentMonthPendingFees);
    }

    public async Task<IReadOnlyList<TuitionCourseEnrollmentMetric>> GetEnrollmentSummaryAsync(CancellationToken cancellationToken = default)
    {
        var orgId = RequireOrganizationId();
        return await _repository.GetEnrollmentSummaryAsync(orgId, cancellationToken);
    }

    private static TuitionExamPerformanceReportDto BuildPerformanceReport(TuitionExam exam)
    {
        var ordered = exam.Results
            .OrderByDescending(r => r.MarksObtained)
            .ThenBy(r => r.Student?.StudentName ?? string.Empty)
            .ToList();

        var ranked = new List<TuitionExamResultDto>(ordered.Count);
        var currentRank = 0;
        decimal? lastMarks = null;

        for (var i = 0; i < ordered.Count; i++)
        {
            var r = ordered[i];
            if (!lastMarks.HasValue || r.MarksObtained < lastMarks.Value)
            {
                currentRank = i + 1;
                lastMarks = r.MarksObtained;
            }

            ranked.Add(new TuitionExamResultDto(
                r.Id,
                exam.Id,
                exam.ExamName,
                exam.ExamDate,
                exam.Subject?.Name,
                r.StudentId,
                r.Student?.AdmissionNumber ?? string.Empty,
                r.Student?.StudentName ?? string.Empty,
                r.MarksObtained,
                exam.MaxMarks,
                exam.PassMarks,
                r.Percentage,
                r.GradeId,
                r.GradeScale?.Name,
                r.IsPassed,
                currentRank,
                r.Remarks));
        }

        var total = ranked.Count;
        var passed = ranked.Count(r => r.IsPassed);
        var failed = total - passed;
        var passPct = total == 0 ? 0m : decimal.Round((decimal)passed / total * 100m, 2, MidpointRounding.AwayFromZero);
        var avg = total == 0 ? 0m : decimal.Round(ranked.Average(r => r.MarksObtained), 2, MidpointRounding.AwayFromZero);
        var highest = total == 0 ? 0m : ranked.Max(r => r.MarksObtained);

        return new TuitionExamPerformanceReportDto(
            MapExam(exam),
            total,
            passed,
            failed,
            passPct,
            avg,
            highest,
            ranked,
            ranked.Take(5).ToList(),
            ranked.Where(r => !r.IsPassed).ToList());
    }

    private static TuitionExamDto MapExam(TuitionExam e) =>
        new(
            e.Id,
            e.ExamName,
            e.ExamTypeId,
            e.ExamType?.Name ?? string.Empty,
            e.CourseId,
            e.Course?.CourseName ?? string.Empty,
            e.BatchId,
            e.Batch?.BatchName ?? string.Empty,
            e.SubjectId,
            e.Subject?.Name,
            e.ExamDate,
            e.MaxMarks,
            e.PassMarks,
            e.Status,
            e.Results.Count);
}
