using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Projects;

namespace BizFlow360.Application.Operations;

public sealed record ProjectTaskDto(Guid Id, Guid ProjectId, string Title, string Priority, string Status, string? AssignedUserId, DateOnly? DueDate, decimal LoggedHours);
public sealed record ProjectDto(Guid Id, string Code, string Name, string? Description, DateOnly StartDate, DateOnly? DueDate, string Status, IReadOnlyList<ProjectTaskDto> Tasks);
public sealed record CreateProjectRequest(Guid? BranchId, string Code, string Name, string? Description, DateOnly StartDate, DateOnly? DueDate);
public sealed record CreateProjectTaskRequest(string Title, string? Description, string Priority, string? AssignedUserId, DateOnly? DueDate);
public sealed record UpdateTaskStatusRequest(ProjectTaskStatus Status, decimal AddHours);

public sealed record DocumentDto(Guid Id, string Category, string Title, string FileName, string ContentType, long SizeBytes, int VersionNumber, DateOnly? ExpiryDate, DateTime CreatedAtUtc);

public sealed record ExecutiveDashboardSummaryDto(
    int ActiveBranches,
    int ActiveMembers,
    int ActiveProducts,
    decimal TotalSalesAmount,
    decimal TotalPurchaseBills,
    int OpenCrmLeads,
    int UpcomingAppointments,
    int ActiveEmployees,
    int ActiveProjects,
    int StoredDocuments,
    int GarageJobCards,
    int TuitionStudents);

public interface IProjectDocumentDashboardService
{
    Task<IReadOnlyList<ProjectDto>> GetProjectsAsync(CancellationToken ct = default);
    Task<ProjectDto> CreateProjectAsync(CreateProjectRequest req, CancellationToken ct = default);
    Task<ProjectTaskDto> AddTaskAsync(Guid projectId, CreateProjectTaskRequest req, CancellationToken ct = default);
    Task<ProjectTaskDto> UpdateTaskStatusAsync(Guid taskId, UpdateTaskStatusRequest req, CancellationToken ct = default);

    Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(string? category, CancellationToken ct = default);
    Task<DocumentDto> SaveDocumentMetadataAsync(string category, string title, string fileName, string contentType, long sizeBytes, string storageKey, DateOnly? expiryDate, CancellationToken ct = default);
    Task<(DocumentRecord Record, Guid OrgId)> GetDocumentForDownloadAsync(Guid documentId, CancellationToken ct = default);
    Task DeleteDocumentAsync(Guid documentId, CancellationToken ct = default);

    Task<ExecutiveDashboardSummaryDto> GetExecutiveSummaryAsync(CancellationToken ct = default);
}

public sealed class ProjectDocumentDashboardService : IProjectDocumentDashboardService
{
    private readonly IProjectDocumentDashboardRepository _repo;
    private readonly ICurrentOrganizationService _org;
    private readonly IUnitOfWork _uow;

    public ProjectDocumentDashboardService(IProjectDocumentDashboardRepository repo, ICurrentOrganizationService org, IUnitOfWork uow)
    {
        _repo = repo;
        _org = org;
        _uow = uow;
    }

    public async Task<IReadOnlyList<ProjectDto>> GetProjectsAsync(CancellationToken ct = default)
        => (await _repo.GetProjectsAsync(_org.GetCurrentOrganizationId(), ct)).Select(MapProject).ToList();

    public async Task<ProjectDto> CreateProjectAsync(CreateProjectRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var project = ProjectItem.Create(orgId, req.BranchId, req.Code, req.Name, req.Description, req.StartDate, req.DueDate);
        await _repo.AddProjectAsync(project, ct);
        await _uow.SaveChangesAsync(ct);
        return MapProject(project);
    }

    public async Task<ProjectTaskDto> AddTaskAsync(Guid projectId, CreateProjectTaskRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        _ = await _repo.GetProjectByIdAsync(orgId, projectId, ct) ?? throw new NotFoundException(nameof(ProjectItem), projectId);
        var task = ProjectTask.Create(orgId, projectId, req.Title, req.Description, req.Priority, req.AssignedUserId, req.DueDate);
        await _repo.AddTaskAsync(task, ct);
        await _uow.SaveChangesAsync(ct);
        return new(task.Id, task.ProjectId, task.Title, task.Priority, task.Status.ToString(), task.AssignedUserId, task.DueDate, task.LoggedHours);
    }

    public async Task<ProjectTaskDto> UpdateTaskStatusAsync(Guid taskId, UpdateTaskStatusRequest req, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var task = await _repo.GetTaskByIdAsync(orgId, taskId, ct) ?? throw new NotFoundException(nameof(ProjectTask), taskId);
        task.UpdateStatus(req.Status, req.AddHours);
        await _uow.SaveChangesAsync(ct);
        return new(task.Id, task.ProjectId, task.Title, task.Priority, task.Status.ToString(), task.AssignedUserId, task.DueDate, task.LoggedHours);
    }

    public async Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(string? category, CancellationToken ct = default)
        => (await _repo.GetDocumentsAsync(_org.GetCurrentOrganizationId(), category, ct))
            .Select(d => new DocumentDto(d.Id, d.Category, d.Title, d.FileName, d.ContentType, d.SizeBytes, d.VersionNumber, d.ExpiryDate, d.CreatedAtUtc)).ToList();

    public async Task<DocumentDto> SaveDocumentMetadataAsync(string category, string title, string fileName, string contentType, long sizeBytes, string storageKey, DateOnly? expiryDate, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var doc = DocumentRecord.Create(orgId, category, title, fileName, contentType, sizeBytes, storageKey, expiryDate);
        await _repo.AddDocumentAsync(doc, ct);
        await _uow.SaveChangesAsync(ct);
        return new(doc.Id, doc.Category, doc.Title, doc.FileName, doc.ContentType, doc.SizeBytes, doc.VersionNumber, doc.ExpiryDate, doc.CreatedAtUtc);
    }

    public async Task<(DocumentRecord Record, Guid OrgId)> GetDocumentForDownloadAsync(Guid documentId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var doc = await _repo.GetDocumentByIdAsync(orgId, documentId, ct) ?? throw new NotFoundException(nameof(DocumentRecord), documentId);
        return (doc, orgId);
    }

    public async Task DeleteDocumentAsync(Guid documentId, CancellationToken ct = default)
    {
        var orgId = _org.GetCurrentOrganizationId();
        var doc = await _repo.GetDocumentByIdAsync(orgId, documentId, ct) ?? throw new NotFoundException(nameof(DocumentRecord), documentId);
        doc.SetStatus(false);
        await _uow.SaveChangesAsync(ct);
    }

    public Task<ExecutiveDashboardSummaryDto> GetExecutiveSummaryAsync(CancellationToken ct = default)
        => _repo.GetExecutiveSummaryAsync(_org.GetCurrentOrganizationId(), ct);

    private static ProjectDto MapProject(ProjectItem p) =>
        new(p.Id, p.Code, p.Name, p.Description, p.StartDate, p.DueDate, p.Status.ToString(),
            p.Tasks.Select(t => new ProjectTaskDto(t.Id, t.ProjectId, t.Title, t.Priority, t.Status.ToString(), t.AssignedUserId, t.DueDate, t.LoggedHours)).ToList());
}
