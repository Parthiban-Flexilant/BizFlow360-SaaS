using System.Security.Claims;
using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Tuition;
using BizFlow360.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/tuition")]
[Authorize(Policy = "RequireOrganization")]
[Produces("application/json")]
public sealed class TuitionAttendanceController : ControllerBase
{
    private readonly ITuitionPhase2Service _service;

    public TuitionAttendanceController(ITuitionPhase2Service service)
    {
        _service = service;
    }

    [HttpGet("sessions")]
    public async Task<IActionResult> GetSessions(
        [FromQuery] Guid? batchId = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] TuitionSessionStatus? sessionStatus = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionPagedResult<TuitionBatchSessionDto>>.Ok(
            await _service.GetSessionsAsync(batchId, fromDate, toDate, sessionStatus, page, pageSize, cancellationToken)));

    [HttpPost("sessions")]
    public async Task<IActionResult> CreateSession([FromBody] CreateBatchSessionRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateSessionAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<TuitionBatchSessionDto>.Ok(result, "Session scheduled."));
    }

    [HttpPatch("sessions/{id:guid}/status")]
    public async Task<IActionResult> ChangeSessionStatus(Guid id, [FromBody] ChangeSessionStatusRequest request, CancellationToken cancellationToken) =>
        Ok(ApiResponse<TuitionBatchSessionDto>.Ok(await _service.ChangeSessionStatusAsync(id, request, cancellationToken), "Session status updated."));

    [HttpGet("sessions/{sessionId:guid}/attendance")]
    public async Task<IActionResult> GetSessionAttendance(Guid sessionId, CancellationToken cancellationToken) =>
        Ok(ApiResponse<IReadOnlyList<TuitionAttendanceRecordDto>>.Ok(await _service.GetSessionAttendanceAsync(sessionId, cancellationToken)));

    [HttpPost("sessions/{sessionId:guid}/attendance")]
    public async Task<IActionResult> RecordSessionAttendance(
        Guid sessionId,
        [FromBody] RecordSessionAttendanceRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var result = await _service.RecordSessionAttendanceAsync(sessionId, request, userId, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<TuitionAttendanceRecordDto>>.Ok(result, "Attendance saved."));
    }

    [HttpGet("students/{studentId:guid}/attendance")]
    public async Task<IActionResult> GetStudentAttendance(
        Guid studentId,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] decimal threshold = 75m,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<TuitionStudentAttendanceSummaryDto>.Ok(
            await _service.GetStudentAttendanceAsync(studentId, fromDate, toDate, threshold, cancellationToken)));

    [HttpGet("reports/attendance/daily")]
    public async Task<IActionResult> GetDailyReport(
        [FromQuery] DateOnly date,
        [FromQuery] Guid? batchId = null,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<IReadOnlyList<TuitionBatchAttendanceReportDto>>.Ok(
            await _service.GetDailyAttendanceReportAsync(date, batchId, cancellationToken)));

    [HttpGet("reports/attendance/monthly")]
    public async Task<IActionResult> GetMonthlyReport(
        [FromQuery] int year,
        [FromQuery] int month,
        [FromQuery] Guid? batchId = null,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<IReadOnlyList<TuitionBatchAttendanceReportDto>>.Ok(
            await _service.GetMonthlyAttendanceReportAsync(year, month, batchId, cancellationToken)));

    [HttpGet("reports/attendance/low-attendance")]
    public async Task<IActionResult> GetLowAttendanceReport(
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate,
        [FromQuery] Guid? batchId = null,
        [FromQuery] decimal threshold = 75m,
        CancellationToken cancellationToken = default) =>
        Ok(ApiResponse<IReadOnlyList<TuitionLowAttendanceStudentDto>>.Ok(
            await _service.GetLowAttendanceReportAsync(fromDate, toDate, batchId, threshold, cancellationToken)));

    private string GetCurrentUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("User identity claim not found.");
        return userId;
    }
}
