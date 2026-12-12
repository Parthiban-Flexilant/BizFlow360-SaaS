using BizFlow360.Application.Common.Models;
using BizFlow360.Application.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/hr")]
[Authorize(Policy = "RequireOrganization")]
public sealed class HrController : ControllerBase
{
    private readonly IAccountingHrService _service;
    public HrController(IAccountingHrService service) => _service = service;

    [HttpGet("employees")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EmployeeDto>>>> GetEmployees(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<EmployeeDto>>.Ok(await _service.GetEmployeesAsync(ct)));

    [HttpPost("employees")]
    public async Task<ActionResult<ApiResponse<EmployeeDto>>> CreateEmployee([FromBody] CreateEmployeeRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<EmployeeDto>.Ok(await _service.CreateEmployeeAsync(req, ct)));

    [HttpGet("leaves")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LeaveRequestDto>>>> GetLeaves(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<LeaveRequestDto>>.Ok(await _service.GetLeavesAsync(ct)));

    [HttpPost("leaves")]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> CreateLeave([FromBody] CreateLeaveRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<LeaveRequestDto>.Ok(await _service.CreateLeaveAsync(req, ct)));

    [HttpPost("leaves/{id:guid}/decide")]
    public async Task<ActionResult<ApiResponse<LeaveRequestDto>>> DecideLeave(Guid id, [FromQuery] bool approve, CancellationToken ct = default)
        => Ok(ApiResponse<LeaveRequestDto>.Ok(await _service.DecideLeaveAsync(id, approve, ct)));

    [HttpGet("payroll")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PayrollRunDto>>>> GetPayrollRuns(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<PayrollRunDto>>.Ok(await _service.GetPayrollRunsAsync(ct)));

    [HttpPost("payroll/generate")]
    public async Task<ActionResult<ApiResponse<PayrollRunDto>>> GeneratePayroll([FromQuery] int year, [FromQuery] int month, CancellationToken ct = default)
        => Ok(ApiResponse<PayrollRunDto>.Ok(await _service.GeneratePayrollRunAsync(year, month, ct)));

    [HttpPost("payroll/{id:guid}/approve")]
    public async Task<ActionResult<ApiResponse<PayrollRunDto>>> ApprovePayroll(Guid id, CancellationToken ct = default)
        => Ok(ApiResponse<PayrollRunDto>.Ok(await _service.ApprovePayrollRunAsync(id, ct), "Payroll approved and posted to accounting."));
}
