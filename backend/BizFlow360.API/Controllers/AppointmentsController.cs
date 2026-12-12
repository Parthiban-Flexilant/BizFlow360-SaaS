using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Operations;
using BizFlow360.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/appointments")]
[Authorize(Policy = "RequireOrganization")]
public sealed class AppointmentsController : ControllerBase
{
    private readonly ISalesCrmBookingService _service;
    public AppointmentsController(ISalesCrmBookingService service) => _service = service;

    [HttpGet("services")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ServiceCatalogDto>>>> GetServices(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<ServiceCatalogDto>>.Ok(await _service.GetServicesAsync(ct)));

    [HttpPost("services")]
    public async Task<ActionResult<ApiResponse<ServiceCatalogDto>>> CreateService([FromBody] CreateServiceCatalogRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<ServiceCatalogDto>.Ok(await _service.CreateServiceAsync(req, ct)));

    [HttpGet("bookings")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AppointmentBookingDto>>>> GetBookings(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<AppointmentBookingDto>>.Ok(await _service.GetBookingsAsync(ct)));

    [HttpPost("bookings")]
    public async Task<ActionResult<ApiResponse<AppointmentBookingDto>>> CreateBooking([FromBody] CreateBookingRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<AppointmentBookingDto>.Ok(await _service.CreateBookingAsync(req, ct), "Appointment booked."));

    [HttpPost("bookings/{id:guid}/reschedule")]
    public async Task<ActionResult<ApiResponse<AppointmentBookingDto>>> Reschedule(Guid id, [FromBody] RescheduleBookingRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<AppointmentBookingDto>.Ok(await _service.RescheduleBookingAsync(id, req, ct), "Appointment rescheduled."));

    [HttpPatch("bookings/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<AppointmentBookingDto>>> UpdateStatus(Guid id, [FromQuery] AppointmentStatus status, CancellationToken ct = default)
        => Ok(ApiResponse<AppointmentBookingDto>.Ok(await _service.UpdateBookingStatusAsync(id, status, ct)));
}
