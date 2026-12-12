using BizFlow360.Application.Common.Models;
using BizFlow360.Application.CoreSaas;
using BizFlow360.Application.Operations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/projects")]
[Authorize(Policy = "RequireOrganization")]
public sealed class ProjectsController : ControllerBase
{
    private readonly IProjectDocumentDashboardService _service;
    public ProjectsController(IProjectDocumentDashboardService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ProjectDto>>>> GetProjects(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<ProjectDto>>.Ok(await _service.GetProjectsAsync(ct)));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<ProjectDto>>> CreateProject([FromBody] CreateProjectRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<ProjectDto>.Ok(await _service.CreateProjectAsync(req, ct)));

    [HttpPost("{id:guid}/tasks")]
    public async Task<ActionResult<ApiResponse<ProjectTaskDto>>> AddTask(Guid id, [FromBody] CreateProjectTaskRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<ProjectTaskDto>.Ok(await _service.AddTaskAsync(id, req, ct)));

    [HttpPatch("tasks/{taskId:guid}/status")]
    public async Task<ActionResult<ApiResponse<ProjectTaskDto>>> UpdateTaskStatus(Guid taskId, [FromBody] UpdateTaskStatusRequest req, CancellationToken ct = default)
        => Ok(ApiResponse<ProjectTaskDto>.Ok(await _service.UpdateTaskStatusAsync(taskId, req, ct)));
}

[ApiController]
[Route("api/documents")]
[Authorize(Policy = "RequireOrganization")]
public sealed class DocumentsController : ControllerBase
{
    private static readonly HashSet<string> AllowedExtensions = [".pdf", ".png", ".jpg", ".jpeg", ".txt", ".csv", ".xlsx", ".docx"];
    private const long MaxFileSizeBytes = 10 * 1024 * 1024;
    private readonly IProjectDocumentDashboardService _service;
    private readonly IWebHostEnvironment _env;
    private readonly ICoreSaasService _coreSaasService;

    public DocumentsController(IProjectDocumentDashboardService service, IWebHostEnvironment env, ICoreSaasService coreSaasService)
    {
        _service = service;
        _env = env;
        _coreSaasService = coreSaasService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DocumentDto>>>> GetDocuments([FromQuery] string? category, CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<DocumentDto>>.Ok(await _service.GetDocumentsAsync(category, ct)));

    [HttpPost("upload")]
    public async Task<ActionResult<ApiResponse<DocumentDto>>> Upload(
        [FromForm] string title,
        [FromForm] string category,
        [FromForm] IFormFile file,
        CancellationToken ct = default)
    {
        if (file is null || file.Length == 0) return BadRequest(ApiResponse.Fail("File is required."));
        if (file.Length > MaxFileSizeBytes) return BadRequest(ApiResponse.Fail("File exceeds 10 MB limit."));
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) return BadRequest(ApiResponse.Fail("Unsupported file extension."));

        var storageKey = $"{Guid.NewGuid():N}{ext}";
        var root = Path.Combine(_env.ContentRootPath, "App_Data", "Documents");
        Directory.CreateDirectory(root);
        var fullPath = Path.Combine(root, storageKey);
        await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream, ct);
        }

        var dto = await _service.SaveDocumentMetadataAsync(category, title, file.FileName, file.ContentType, file.Length, storageKey, null, ct);
        return Ok(ApiResponse<DocumentDto>.Ok(dto, "Document uploaded."));
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct = default)
    {
        var (doc, _) = await _service.GetDocumentForDownloadAsync(id, ct);
        var fullPath = Path.Combine(_env.ContentRootPath, "App_Data", "Documents", Path.GetFileName(doc.StorageKey));
        if (!System.IO.File.Exists(fullPath)) return NotFound();
        return PhysicalFile(fullPath, doc.ContentType, doc.FileName);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse>> SoftDelete(Guid id, CancellationToken ct = default)
    {
        await _service.DeleteDocumentAsync(id, ct);
        return Ok(ApiResponse.Ok("Document archived."));
    }

    public sealed record SendDocumentEmailRequest(string ToEmail, string? Subject, string? Message);

    [HttpPost("{id:guid}/send-email")]
    public async Task<ActionResult<ApiResponse<EmailDeliveryLogDto>>> SendDocumentEmail(
        Guid id,
        [FromBody] SendDocumentEmailRequest request,
        CancellationToken ct = default)
    {
        var (doc, _) = await _service.GetDocumentForDownloadAsync(id, ct);
        var fullPath = Path.Combine(_env.ContentRootPath, "App_Data", "Documents", Path.GetFileName(doc.StorageKey));
        byte[]? bytes = System.IO.File.Exists(fullPath) ? await System.IO.File.ReadAllBytesAsync(fullPath, ct) : null;

        var subject = string.IsNullOrWhiteSpace(request.Subject) ? $"Document: {doc.Title}" : request.Subject;
        var body = string.IsNullOrWhiteSpace(request.Message)
            ? $"Please find attached the document '{doc.Title}' ({doc.FileName})."
            : request.Message;

        var log = await _coreSaasService.SendOrganizationEmailAsync(new SendOrganizationEmailRequest(
            request.ToEmail,
            subject,
            body,
            "Documents",
            doc.Id.ToString(),
            doc.FileName,
            doc.ContentType,
            bytes), ct);

        return Ok(ApiResponse<EmailDeliveryLogDto>.Ok(log, "Document emailed successfully."));
    }
}

[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = "RequireOrganization")]
public sealed class ExecutiveDashboardController : ControllerBase
{
    private readonly IProjectDocumentDashboardService _service;
    public ExecutiveDashboardController(IProjectDocumentDashboardService service) => _service = service;

    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponse<ExecutiveDashboardSummaryDto>>> GetSummary(CancellationToken ct = default)
        => Ok(ApiResponse<ExecutiveDashboardSummaryDto>.Ok(await _service.GetExecutiveSummaryAsync(ct)));
}
