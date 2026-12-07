using BizFlow360.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace BizFlow360.API.Controllers;

/// <summary>
/// Health check and system status endpoints.
/// Evaluates ASP.NET Core subsystem health including MySQL database connectivity.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class HealthController : ControllerBase
{
    private readonly HealthCheckService _healthCheckService;
    private readonly IHostEnvironment _env;

    public HealthController(HealthCheckService healthCheckService, IHostEnvironment env)
    {
        _healthCheckService = healthCheckService;
        _env = env;
    }

    /// <summary>Returns overall service and database health status.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var report = await _healthCheckService.CheckHealthAsync(cancellationToken);

        var isHealthy = report.Status == HealthStatus.Healthy;
        var data = new
        {
            Status = report.Status.ToString(),
            Environment = _env.EnvironmentName,
            TotalDurationMs = report.TotalDuration.TotalMilliseconds,
            Timestamp = DateTime.UtcNow,
            Checks = report.Entries.Select(e => new
            {
                Component = e.Key,
                Status = e.Value.Status.ToString(),
                Description = e.Value.Description,
                DurationMs = e.Value.Duration.TotalMilliseconds,
                Error = e.Value.Exception?.Message
            })
        };

        return isHealthy
            ? Ok(ApiResponse<object>.Ok(data))
            : StatusCode(StatusCodes.Status503ServiceUnavailable, ApiResponse<object>.Ok(data, "Service degraded."));
    }
}
