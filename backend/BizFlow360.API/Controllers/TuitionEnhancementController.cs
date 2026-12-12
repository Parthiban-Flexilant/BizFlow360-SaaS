using System.Security.Claims;
using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Tuition;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/tuition")]
[Authorize(Policy = "RequireOrganization")]
public sealed class TuitionEnhancementController : ControllerBase
{
    private readonly ITuitionEnhancementService _service;
    public TuitionEnhancementController(ITuitionEnhancementService service) => _service = service;

    [HttpGet("institute-profile")]
    public async Task<ActionResult<ApiResponse<TuitionInstituteProfileDto>>> GetInstituteProfile(CancellationToken ct = default)
        => Ok(ApiResponse<TuitionInstituteProfileDto>.Ok(await _service.GetInstituteProfileAsync(ct)));

    [HttpPut("institute-profile")]
    public async Task<ActionResult<ApiResponse<TuitionInstituteProfileDto>>> SaveInstituteProfile([FromBody] SaveTuitionInstituteProfileRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<TuitionInstituteProfileDto>.Ok(await _service.SaveInstituteProfileAsync(req, ct), "Institute profile saved."));

    [HttpGet("notices")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TuitionNoticeDto>>>> GetNotices([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TuitionNoticeDto>>.Ok(await _service.GetNoticesAsync(includeInactive, ct)));

    [HttpPost("notices")]
    public async Task<ActionResult<ApiResponse<TuitionNoticeDto>>> CreateNotice([FromBody] SaveTuitionNoticeRequest req, CancellationToken ct = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Ok(ApiResponse<TuitionNoticeDto>.Ok(await _service.CreateNoticeAsync(req, userId, ct), "Notice published."));
    }

    [HttpPut("notices/{id:guid}")]
    public async Task<ActionResult<ApiResponse<TuitionNoticeDto>>> UpdateNotice(Guid id, [FromBody] SaveTuitionNoticeRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<TuitionNoticeDto>.Ok(await _service.UpdateNoticeAsync(id, req, ct), "Notice updated."));

    [HttpDelete("notices/{id:guid}")]
    public async Task<ActionResult<ApiResponse>> DeactivateNotice(Guid id, CancellationToken ct = default)
    {
        await _service.DeactivateNoticeAsync(id, ct);
        return Ok(ApiResponse.Ok("Notice deactivated."));
    }

    [HttpPost("notices/{id:guid}/restore")]
    public async Task<ActionResult<ApiResponse<TuitionNoticeDto>>> RestoreNotice(Guid id, CancellationToken ct = default)
        => Ok(ApiResponse<TuitionNoticeDto>.Ok(await _service.RestoreNoticeAsync(id, ct), "Notice restored."));

    [HttpGet("payments/{id:guid}/receipt/pdf")]
    public async Task<IActionResult> DownloadReceiptPdf(Guid id, CancellationToken ct = default)
    {
        var (pdfBytes, fileName) = await _service.GeneratePaymentReceiptPdfAsync(id, ct);
        return File(pdfBytes, "application/pdf", fileName);
    }

    [HttpGet("communications")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TuitionCommunicationLogDto>>>> GetCommunications([FromQuery] string? category = null, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TuitionCommunicationLogDto>>.Ok(await _service.GetCommunicationLogsAsync(category, ct)));

    [HttpPost("communications")]
    public async Task<ActionResult<ApiResponse<TuitionCommunicationLogDto>>> LogCommunication([FromBody] LogTuitionCommunicationRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<TuitionCommunicationLogDto>.Ok(await _service.LogCommunicationAsync(req, ct), "Communication logged."));

    [HttpGet("sessions/{sessionId:guid}/absent-alerts")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TuitionAbsentAlertDto>>>> GetAbsentAlerts(Guid sessionId, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TuitionAbsentAlertDto>>.Ok(await _service.GetAbsentAlertsForSessionAsync(sessionId, ct)));

    [HttpGet("reports/course-revenue")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TuitionCourseRevenueRowDto>>>> GetCourseRevenue(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TuitionCourseRevenueRowDto>>.Ok(await _service.GetCourseRevenueReportAsync(ct)));

    [HttpGet("reports/partial-payments")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TuitionPartialPaymentInvoiceDto>>>> GetPartialPayments(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TuitionPartialPaymentInvoiceDto>>.Ok(await _service.GetPartialPaymentsReportAsync(ct)));

    [HttpGet("reports/export/pdf")]
    public async Task<IActionResult> ExportReportPdf([FromQuery] string reportType = "pending-fees", CancellationToken ct = default)
    {
        var (bytes, fileName) = await _service.ExportReportPdfAsync(reportType, ct);
        return File(bytes, "application/pdf", fileName);
    }

    [HttpGet("reports/export/excel")]
    public async Task<IActionResult> ExportReportExcel([FromQuery] string reportType = "pending-fees", CancellationToken ct = default)
    {
        var (bytes, fileName) = await _service.ExportReportExcelCsvAsync(reportType, ct);
        return File(bytes, "text/csv", fileName);
    }

    [HttpGet("batch-transfers")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TuitionBatchTransferDto>>>> GetBatchTransfers([FromQuery] Guid? studentId = null, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TuitionBatchTransferDto>>.Ok(await _service.GetBatchTransfersAsync(studentId, ct)));

    [HttpPost("batch-transfers")]
    public async Task<ActionResult<ApiResponse<TuitionBatchTransferDto>>> TransferBatch([FromBody] TransferBatchRequest req, CancellationToken ct = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Ok(ApiResponse<TuitionBatchTransferDto>.Ok(await _service.TransferBatchAsync(req, userId, ct), "Batch transferred."));
    }

    [HttpGet("scholarships")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TuitionScholarshipDto>>>> GetScholarships([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TuitionScholarshipDto>>.Ok(await _service.GetScholarshipsAsync(includeInactive, ct)));

    [HttpPost("scholarships")]
    public async Task<ActionResult<ApiResponse<TuitionScholarshipDto>>> CreateScholarship([FromBody] CreateTuitionScholarshipRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<TuitionScholarshipDto>.Ok(await _service.CreateScholarshipAsync(req, ct), "Scholarship created."));

    [HttpPatch("scholarships/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<TuitionScholarshipDto>>> SetScholarshipStatus(Guid id, [FromQuery] bool active, CancellationToken ct = default)
        => Ok(ApiResponse<TuitionScholarshipDto>.Ok(await _service.SetScholarshipStatusAsync(id, active, ct)));

    [HttpGet("exams/timetable")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TuitionExamTimetableItemDto>>>> GetExamTimetable(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TuitionExamTimetableItemDto>>.Ok(await _service.GetExamTimetableAsync(ct)));

    [HttpGet("students/{studentId:guid}/progress")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TuitionStudentProgressPointDto>>>> GetStudentProgress(Guid studentId, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TuitionStudentProgressPointDto>>.Ok(await _service.GetStudentProgressAsync(studentId, ct)));

    [HttpGet("teachers/{teacherId:guid}/batches")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TuitionTeacherBatchDto>>>> GetTeacherBatches(Guid teacherId, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<TuitionTeacherBatchDto>>.Ok(await _service.GetTeacherBatchesAsync(teacherId, ct)));
}
