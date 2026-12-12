using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Tuition;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/tuition")]
[Authorize(Policy = "RequireOrganization")]
[Produces("application/json")]
public sealed class TuitionExamsDashboardController : ControllerBase
{
    private readonly ITuitionPhase4Service _service;

    public TuitionExamsDashboardController(ITuitionPhase4Service service)
    {
        _service = service;
    }

    [HttpGet("exams")]
    public async Task<IActionResult> GetExams(
        [FromQuery] bool includeInactive = false,
        [FromQuery] Guid? batchId = null,
        [FromQuery] Guid? courseId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionPagedResult<TuitionExamDto>>.Ok(
            await _service.GetExamsAsync(includeInactive, batchId, courseId, page, pageSize, cancellationToken)));

    [HttpPost("exams")]
    public async Task<IActionResult> CreateExam([FromBody] CreateExamRequest request, CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, ApiResponse<TuitionExamDto>.Ok(await _service.CreateExamAsync(request, cancellationToken), "Exam scheduled."));

    [HttpDelete("exams/{id:guid}")]
    public async Task<IActionResult> SoftDeleteExam(Guid id, CancellationToken cancellationToken)
    {
        await _service.SoftDeleteExamAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Exam deactivated."));
    }

    [HttpPost("exams/{id:guid}/restore")]
    public async Task<IActionResult> RestoreExam(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionExamDto>.Ok(await _service.RestoreExamAsync(id, cancellationToken), "Exam restored."));

    [HttpGet("exams/{examId:guid}/results")]
    [HttpGet("reports/exams/{examId:guid}")]
    public async Task<IActionResult> GetExamResults(Guid examId, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionExamPerformanceReportDto>.Ok(await _service.GetExamPerformanceReportAsync(examId, cancellationToken)));

    [HttpPost("exams/{examId:guid}/results")]
    public async Task<IActionResult> RecordExamResults(Guid examId, [FromBody] RecordExamResultsRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionExamPerformanceReportDto>.Ok(await _service.RecordExamResultsAsync(examId, request, cancellationToken), "Exam results saved."));

    [HttpGet("students/{studentId:guid}/results")]
    public async Task<IActionResult> GetStudentResults(Guid studentId, CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<TuitionExamResultDto>>.Ok(await _service.GetStudentExamResultsAsync(studentId, cancellationToken)));

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] Guid? branchId = null,
        [FromQuery] Guid? academicYearId = null,
        [FromQuery] DateOnly? asOfDate = null,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionDashboardDto>.Ok(await _service.GetDashboardAsync(branchId, academicYearId, asOfDate, cancellationToken)));

    [HttpGet("reports/enrollments/summary")]
    public async Task<IActionResult> GetEnrollmentSummary(CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<TuitionCourseEnrollmentMetric>>.Ok(await _service.GetEnrollmentSummaryAsync(cancellationToken)));
}
