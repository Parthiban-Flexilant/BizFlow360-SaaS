using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Authorize(Policy = "RequireOrganization")]
public sealed class SalesCrmBookingProController : ControllerBase
{
    private readonly ISalesCrmBookingProService _service;
    public SalesCrmBookingProController(ISalesCrmBookingProService service) => _service = service;

    [HttpGet("api/sales/shifts")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PosCashierShiftDto>>>> GetShifts(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<PosCashierShiftDto>>.Ok(await _service.GetShiftsAsync(ct)));

    [HttpPost("api/sales/shifts/open")]
    public async Task<ActionResult<ApiResponse<PosCashierShiftDto>>> OpenShift([FromBody] OpenShiftRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<PosCashierShiftDto>.Ok(await _service.OpenShiftAsync(req, ct), "POS shift opened."));

    [HttpPost("api/sales/shifts/{id:guid}/close")]
    public async Task<ActionResult<ApiResponse<PosCashierShiftDto>>> CloseShift(Guid id, [FromBody] CloseShiftRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<PosCashierShiftDto>.Ok(await _service.CloseShiftAsync(id, req, ct), "POS shift closed."));

    [HttpGet("api/sales/quotations")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SalesQuotationDto>>>> GetQuotations(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<SalesQuotationDto>>.Ok(await _service.GetQuotationsAsync(ct)));

    [HttpPost("api/sales/quotations")]
    public async Task<ActionResult<ApiResponse<SalesQuotationDto>>> CreateQuotation([FromBody] CreateSalesQuotationRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<SalesQuotationDto>.Ok(await _service.CreateQuotationAsync(req, ct), "Quotation created."));

    [HttpPatch("api/sales/quotations/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<SalesQuotationDto>>> UpdateQuotationStatus(Guid id, [FromQuery] string status, CancellationToken ct = default)
        => Ok(ApiResponse<SalesQuotationDto>.Ok(await _service.UpdateQuotationStatusAsync(id, status, ct)));

    [HttpGet("api/sales/returns")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SalesReturnDto>>>> GetSalesReturns(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<SalesReturnDto>>.Ok(await _service.GetSalesReturnsAsync(ct)));

    [HttpPost("api/sales/returns")]
    public async Task<ActionResult<ApiResponse<SalesReturnDto>>> CreateSalesReturn([FromBody] CreateSalesReturnRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<SalesReturnDto>.Ok(await _service.CreateSalesReturnAsync(req, ct), "Sales return recorded."));

    [HttpGet("api/crm/deals")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CrmDealDto>>>> GetDeals(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<CrmDealDto>>.Ok(await _service.GetDealsAsync(ct)));

    [HttpPost("api/crm/deals")]
    public async Task<ActionResult<ApiResponse<CrmDealDto>>> CreateDeal([FromBody] CreateCrmDealRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<CrmDealDto>.Ok(await _service.CreateDealAsync(req, ct), "Deal created."));

    [HttpPatch("api/crm/deals/{id:guid}/stage")]
    public async Task<ActionResult<ApiResponse<CrmDealDto>>> MoveDealStage(Guid id, [FromQuery] string stage, [FromQuery] int? probabilityPercent = null, CancellationToken ct = default)
        => Ok(ApiResponse<CrmDealDto>.Ok(await _service.MoveDealStageAsync(id, stage, probabilityPercent, ct)));

    [HttpGet("api/crm/funnel")]
    public async Task<ActionResult<ApiResponse<CrmFunnelSummaryDto>>> GetFunnel(CancellationToken ct = default)
        => Ok(ApiResponse<CrmFunnelSummaryDto>.Ok(await _service.GetCrmFunnelSummaryAsync(ct)));

    [HttpGet("api/appointments/schedules")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StaffScheduleDto>>>> GetSchedules(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<StaffScheduleDto>>.Ok(await _service.GetStaffSchedulesAsync(ct)));

    [HttpPost("api/appointments/schedules")]
    public async Task<ActionResult<ApiResponse<StaffScheduleDto>>> CreateSchedule([FromBody] CreateStaffScheduleRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<StaffScheduleDto>.Ok(await _service.CreateStaffScheduleAsync(req, ct), "Schedule saved."));

    [HttpGet("api/appointments/holidays")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AppointmentHolidayDto>>>> GetHolidays(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<AppointmentHolidayDto>>.Ok(await _service.GetHolidaysAsync(ct)));

    [HttpPost("api/appointments/holidays")]
    public async Task<ActionResult<ApiResponse<AppointmentHolidayDto>>> CreateHoliday([FromBody] CreateHolidayRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<AppointmentHolidayDto>.Ok(await _service.CreateHolidayAsync(req, ct), "Holiday added."));

    [HttpGet("api/appointments/available-slots")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AvailableSlotDto>>>> GetAvailableSlots(
        [FromQuery] DateOnly date, [FromQuery] string? staffName = null, [FromQuery] int slotMinutes = 30, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<AvailableSlotDto>>.Ok(await _service.GetAvailableSlotsAsync(date, staffName, slotMinutes, ct)));
}