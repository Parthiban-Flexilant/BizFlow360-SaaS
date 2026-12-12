using BizFlow360.Domain.Common;

namespace BizFlow360.Domain.Entities.Projects;

public enum ProjectStatus
{
    Planned = 1,
    Active = 2,
    OnHold = 3,
    Completed = 4
}

public enum ProjectTaskStatus
{
    Todo = 1,
    InProgress = 2,
    Review = 3,
    Done = 4
}

public sealed class ProjectItem : AuditableEntity, IOrganizationScoped
{
    private readonly List<ProjectTask> _tasks = [];
    private ProjectItem() { }
    public Guid OrganizationId { get; private set; }
    public Guid? BranchId { get; private set; }
    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public ProjectStatus Status { get; private set; }
    public IReadOnlyCollection<ProjectTask> Tasks => _tasks.AsReadOnly();

    public static ProjectItem Create(Guid orgId, Guid? branchId, string code, string name, string? description, DateOnly startDate, DateOnly? dueDate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new ProjectItem
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            BranchId = branchId,
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Description = description?.Trim(),
            StartDate = startDate,
            DueDate = dueDate,
            Status = ProjectStatus.Active
        };
    }

    public void SetStatus(ProjectStatus status) { Status = status; SetUpdatedAt(); }
}

public sealed class ProjectTask : AuditableEntity, IOrganizationScoped
{
    private ProjectTask() { }
    public Guid OrganizationId { get; private set; }
    public Guid ProjectId { get; private set; }
    public string Title { get; private set; } = default!;
    public string? Description { get; private set; }
    public string Priority { get; private set; } = "Medium";
    public ProjectTaskStatus Status { get; private set; }
    public string? AssignedUserId { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public decimal LoggedHours { get; private set; }

    public static ProjectTask Create(Guid orgId, Guid projectId, string title, string? description, string priority, string? assignedUserId, DateOnly? dueDate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        return new ProjectTask
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            ProjectId = projectId,
            Title = title.Trim(),
            Description = description?.Trim(),
            Priority = string.IsNullOrWhiteSpace(priority) ? "Medium" : priority.Trim(),
            Status = ProjectTaskStatus.Todo,
            AssignedUserId = assignedUserId?.Trim(),
            DueDate = dueDate,
            LoggedHours = 0
        };
    }

    public void UpdateStatus(ProjectTaskStatus status, decimal addHours = 0)
    {
        Status = status;
        if (addHours > 0) LoggedHours = decimal.Round(LoggedHours + addHours, 2);
        SetUpdatedAt();
    }
}

public sealed class DocumentRecord : AuditableEntity, IOrganizationScoped
{
    private DocumentRecord() { }
    public Guid OrganizationId { get; private set; }
    public string Category { get; private set; } = default!;
    public string Title { get; private set; } = default!;
    public string FileName { get; private set; } = default!;
    public string ContentType { get; private set; } = default!;
    public long SizeBytes { get; private set; }
    public string StorageKey { get; private set; } = default!;
    public int VersionNumber { get; private set; } = 1;
    public DateOnly? ExpiryDate { get; private set; }
    public string? RelatedModule { get; private set; }
    public string? RelatedEntityId { get; private set; }
    public bool Status { get; private set; } = true;

    public static DocumentRecord Create(
        Guid orgId, string category, string title, string fileName, string contentType,
        long sizeBytes, string storageKey, DateOnly? expiryDate = null, string? relatedModule = null, string? relatedEntityId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return new DocumentRecord
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
            Title = title.Trim(),
            FileName = Path.GetFileName(fileName.Trim()),
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType.Trim(),
            SizeBytes = Math.Max(0, sizeBytes),
            StorageKey = storageKey.Trim(),
            VersionNumber = 1,
            ExpiryDate = expiryDate,
            RelatedModule = relatedModule?.Trim(),
            RelatedEntityId = relatedEntityId?.Trim(),
            Status = true
        };
    }

    public void SetStatus(bool active) { Status = active; SetUpdatedAt(); }
}
