using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Garage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/garage/pro")]
[Authorize(Policy = "RequireOrganization")]
public sealed class GarageEnhancementController : ControllerBase
{
    private readonly IGarageEnhancementService _service;
    public GarageEnhancementController(IGarageEnhancementService service) => _service = service;

    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponse<GarageProDashboardDto>>> GetDashboard(CancellationToken ct = default)
        => Ok(ApiResponse<GarageProDashboardDto>.Ok(await _service.GetWorkshopDashboardAsync(ct)));

    [HttpGet("packages")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<GarageServicePackageDto>>>> GetPackages([FromQuery] bool includeInactive = false, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<GarageServicePackageDto>>.Ok(await _service.GetServicePackagesAsync(includeInactive, ct)));

    [HttpPost("packages")]
    public async Task<ActionResult<ApiResponse<GarageServicePackageDto>>> CreatePackage([FromBody] CreateGarageServicePackageRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<GarageServicePackageDto>.Ok(await _service.CreateServicePackageAsync(req, ct), "Service package created."));

    [HttpPatch("packages/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<GarageServicePackageDto>>> SetPackageStatus(Guid id, [FromQuery] bool active, CancellationToken ct = default)
        => Ok(ApiResponse<GarageServicePackageDto>.Ok(await _service.SetServicePackageStatusAsync(id, active, ct)));

    [HttpGet("inspections")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<GarageVehicleInspectionDto>>>> GetInspections([FromQuery] Guid? jobCardId, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<GarageVehicleInspectionDto>>.Ok(await _service.GetInspectionsAsync(jobCardId, ct)));

    [HttpPost("inspections")]
    public async Task<ActionResult<ApiResponse<GarageVehicleInspectionDto>>> CreateInspection([FromBody] CreateGarageInspectionRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<GarageVehicleInspectionDto>.Ok(await _service.CreateInspectionAsync(req, ct), "Inspection recorded."));

    [HttpGet("estimates")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<GarageEstimateDto>>>> GetEstimates([FromQuery] Guid? jobCardId, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<GarageEstimateDto>>.Ok(await _service.GetEstimatesAsync(jobCardId, ct)));

    [HttpPost("estimates")]
    public async Task<ActionResult<ApiResponse<GarageEstimateDto>>> CreateEstimate([FromBody] CreateGarageEstimateRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<GarageEstimateDto>.Ok(await _service.CreateEstimateAsync(req, ct), "Estimate created."));

    [HttpPatch("estimates/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<GarageEstimateDto>>> UpdateEstimateStatus(Guid id, [FromQuery] string status, CancellationToken ct = default)
        => Ok(ApiResponse<GarageEstimateDto>.Ok(await _service.UpdateEstimateStatusAsync(id, status, ct)));

    [HttpGet("reminders")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<GarageServiceReminderDto>>>> GetReminders([FromQuery] string? status, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<GarageServiceReminderDto>>.Ok(await _service.GetServiceRemindersAsync(status, ct)));

    [HttpPost("reminders")]
    public async Task<ActionResult<ApiResponse<GarageServiceReminderDto>>> CreateReminder([FromBody] CreateGarageReminderRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<GarageServiceReminderDto>.Ok(await _service.CreateServiceReminderAsync(req, ct), "Service reminder created."));

    [HttpPatch("reminders/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<GarageServiceReminderDto>>> UpdateReminderStatus(Guid id, [FromQuery] string status, CancellationToken ct = default)
        => Ok(ApiResponse<GarageServiceReminderDto>.Ok(await _service.UpdateReminderStatusAsync(id, status, ct)));
}