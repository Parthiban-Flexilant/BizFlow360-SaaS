using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/crm")]
[Authorize(Policy = "RequireOrganization")]
public sealed class CrmController : ControllerBase
{
    private readonly ISalesCrmBookingService _service;
    public CrmController(ISalesCrmBookingService service) => _service = service;

    [HttpGet("leads")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CrmLeadDto>>>> GetLeads([FromQuery] string? stage, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<CrmLeadDto>>.Ok(await _service.GetLeadsAsync(stage, ct)));

    [HttpPost("leads")]
    public async Task<ActionResult<ApiResponse<CrmLeadDto>>> CreateLead([FromBody] CreateCrmLeadRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<CrmLeadDto>.Ok(await _service.CreateLeadAsync(req, ct)));

    [HttpPatch("leads/{id:guid}/stage")]
    public async Task<ActionResult<ApiResponse<CrmLeadDto>>> MoveStage(Guid id, [FromBody] MoveLeadStageRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<CrmLeadDto>.Ok(await _service.MoveLeadStageAsync(id, req, ct)));

    [HttpPost("leads/{id:guid}/convert")]
    public async Task<ActionResult<ApiResponse<SalesCustomerDto>>> ConvertLead(Guid id, CancellationToken ct = default)
        => Ok(ApiResponse<SalesCustomerDto>.Ok(await _service.ConvertLeadToCustomerAsync(id, ct), "Lead converted to customer."));
}
