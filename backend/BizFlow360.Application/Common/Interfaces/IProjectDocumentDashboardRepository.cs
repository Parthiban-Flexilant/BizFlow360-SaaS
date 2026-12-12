using BizFlow360.Application.Operations;
using BizFlow360.Domain.Entities.Projects;

namespace BizFlow360.Application.Common.Interfaces;

public interface IProjectDocumentDashboardRepository
{
    Task<IReadOnlyList<ProjectItem>> GetProjectsAsync(Guid orgId, CancellationToken ct = default);
    Task<ProjectItem?> GetProjectByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddProjectAsync(ProjectItem project, CancellationToken ct = default);
    Task<ProjectTask?> GetTaskByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddTaskAsync(ProjectTask task, CancellationToken ct = default);

    Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid orgId, string? category, CancellationToken ct = default);
    Task<DocumentRecord?> GetDocumentByIdAsync(Guid orgId, Guid id, CancellationToken ct = default);
    Task AddDocumentAsync(DocumentRecord doc, CancellationToken ct = default);

    Task<ExecutiveDashboardSummaryDto> GetExecutiveSummaryAsync(Guid orgId, CancellationToken ct = default);
}
