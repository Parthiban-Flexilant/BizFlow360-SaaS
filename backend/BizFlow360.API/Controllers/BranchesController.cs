using BizFlow360.Application.Common.Models;
using BizFlow360.Application.CoreSaas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/branches")]
[Authorize(Policy = "RequireOrganization")]
public sealed class BranchesController : ControllerBase
{
    private readonly ICoreSaasService _service;

    public BranchesController(ICoreSaasService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BranchDto>>>> GetBranches(
        [FromQuery] string? search,
        [FromQuery] bool includeInactive = false,
        CancellationToken ct = default)
    {
        var branches = await _service.GetBranchesAsync(search, includeInactive, ct);
        return Ok(ApiResponse<IReadOnlyList<BranchDto>>.Ok(branches));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<BranchDto>>> CreateBranch(
        [FromBody] SaveBranchRequest request,
        CancellationToken ct = default)
    {
        var branch = await _service.CreateBranchAsync(request, ct);
        return CreatedAtAction(nameof(GetBranches), new { id = branch.Id }, ApiResponse<BranchDto>.Ok(branch, "Branch created successfully."));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<BranchDto>>> UpdateBranch(
        Guid id,
        [FromBody] SaveBranchRequest request,
        CancellationToken ct = default)
    {
        var branch = await _service.UpdateBranchAsync(id, request, ct);
        return Ok(ApiResponse<BranchDto>.Ok(branch, "Branch updated successfully."));
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<BranchDto>>> SetBranchStatus(
        Guid id,
        [FromBody] SetBranchStatusRequest request,
        CancellationToken ct = default)
    {
        var branch = await _service.SetBranchStatusAsync(id, request.IsActive, ct);
        return Ok(ApiResponse<BranchDto>.Ok(branch, request.IsActive ? "Branch activated." : "Branch deactivated."));
    }

    [HttpPost("{id:guid}/set-main")]
    public async Task<ActionResult<ApiResponse<BranchDto>>> SetMainBranch(Guid id, CancellationToken ct = default)
    {
        var branch = await _service.SetMainBranchAsync(id, ct);
        return Ok(ApiResponse<BranchDto>.Ok(branch, "Main branch updated."));
    }
}
