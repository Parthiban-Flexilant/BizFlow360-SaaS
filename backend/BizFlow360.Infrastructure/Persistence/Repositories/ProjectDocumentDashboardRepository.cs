using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Operations;
using BizFlow360.Domain.Entities.Projects;
using BizFlow360.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

public sealed class ProjectDocumentDashboardRepository : IProjectDocumentDashboardRepository
{
    private readonly ApplicationDbContext _db;
    public ProjectDocumentDashboardRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<ProjectItem>> GetProjectsAsync(Guid orgId, CancellationToken ct = default) =>
        await _db.Projects.Include(x => x.Tasks).AsSplitQuery().AsNoTracking().Where(x => x.OrganizationId == orgId).OrderByDescending(x => x.StartDate).ToListAsync(ct);

    public Task<ProjectItem?> GetProjectByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.Projects.Include(x => x.Tasks).FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddProjectAsync(ProjectItem project, CancellationToken ct = default) => await _db.Projects.AddAsync(project, ct);

    public Task<ProjectTask?> GetTaskByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.ProjectTasks.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id, ct);

    public async Task AddTaskAsync(ProjectTask task, CancellationToken ct = default) => await _db.ProjectTasks.AddAsync(task, ct);

    public async Task<IReadOnlyList<DocumentRecord>> GetDocumentsAsync(Guid orgId, string? category, CancellationToken ct = default)
    {
        var q = _db.DocumentRecords.AsNoTracking().Where(x => x.OrganizationId == orgId && x.Status);
        if (!string.IsNullOrWhiteSpace(category)) q = q.Where(x => x.Category == category.Trim());
        return await q.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
    }

    public Task<DocumentRecord?> GetDocumentByIdAsync(Guid orgId, Guid id, CancellationToken ct = default) =>
        _db.DocumentRecords.FirstOrDefaultAsync(x => x.OrganizationId == orgId && x.Id == id && x.Status, ct);

    public async Task AddDocumentAsync(DocumentRecord doc, CancellationToken ct = default) => await _db.DocumentRecords.AddAsync(doc, ct);

    public async Task<ExecutiveDashboardSummaryDto> GetExecutiveSummaryAsync(Guid orgId, CancellationToken ct = default)
    {
        var projected = await _db.Organizations
            .AsNoTracking()
            .Where(o => o.Id == orgId)
            .Select(o => new ExecutiveDashboardSummaryDto(
                _db.Branches.Count(b => b.OrganizationId == orgId && b.Status == BranchStatus.Active),
                _db.OrganizationMembers.Count(m => m.OrganizationId == orgId && m.IsActive),
                _db.InventoryProducts.Count(p => p.OrganizationId == orgId && p.Status),
                _db.SalesInvoices.Where(i => i.OrganizationId == orgId && i.Status != SalesInvoiceStatus.Void).Sum(i => (decimal?)i.GrandTotal) ?? 0m,
                _db.PurchaseBills.Where(b => b.OrganizationId == orgId && b.Status != PurchaseBillStatus.Void).Sum(b => (decimal?)b.TotalAmount) ?? 0m,
                _db.CrmLeads.Count(l => l.OrganizationId == orgId && l.Stage != CrmLeadStage.Won && l.Stage != CrmLeadStage.Lost),
                _db.AppointmentBookings.Count(a => a.OrganizationId == orgId && (a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Confirmed)),
                _db.HrEmployees.Count(e => e.OrganizationId == orgId && e.Status),
                _db.Projects.Count(p => p.OrganizationId == orgId && p.Status == ProjectStatus.Active),
                _db.DocumentRecords.Count(d => d.OrganizationId == orgId && d.Status),
                _db.GarageJobCards.Count(j => j.OrganizationId == orgId),
                _db.TuitionStudents.Count(s => s.OrganizationId == orgId && s.Status)))
            .FirstOrDefaultAsync(ct);

        if (projected is not null)
            return projected;

        // Fallback when Organization row is not seeded in isolated unit tests
        var branches = await _db.Branches.AsNoTracking().CountAsync(b => b.OrganizationId == orgId && b.Status == BranchStatus.Active, ct);
        var members = await _db.OrganizationMembers.AsNoTracking().CountAsync(m => m.OrganizationId == orgId && m.IsActive, ct);
        var products = await _db.InventoryProducts.AsNoTracking().CountAsync(p => p.OrganizationId == orgId && p.Status, ct);
        var salesTotal = await _db.SalesInvoices.AsNoTracking().Where(i => i.OrganizationId == orgId && i.Status != SalesInvoiceStatus.Void).SumAsync(i => (decimal?)i.GrandTotal, ct) ?? 0m;
        var purchaseTotal = await _db.PurchaseBills.AsNoTracking().Where(b => b.OrganizationId == orgId && b.Status != PurchaseBillStatus.Void).SumAsync(b => (decimal?)b.TotalAmount, ct) ?? 0m;
        var openLeads = await _db.CrmLeads.AsNoTracking().CountAsync(l => l.OrganizationId == orgId && l.Stage != CrmLeadStage.Won && l.Stage != CrmLeadStage.Lost, ct);
        var upcomingAppointments = await _db.AppointmentBookings.AsNoTracking().CountAsync(a => a.OrganizationId == orgId && (a.Status == AppointmentStatus.Scheduled || a.Status == AppointmentStatus.Confirmed), ct);
        var activeEmployees = await _db.HrEmployees.AsNoTracking().CountAsync(e => e.OrganizationId == orgId && e.Status, ct);
        var activeProjects = await _db.Projects.AsNoTracking().CountAsync(p => p.OrganizationId == orgId && p.Status == ProjectStatus.Active, ct);
        var documentsCount = await _db.DocumentRecords.AsNoTracking().CountAsync(d => d.OrganizationId == orgId && d.Status, ct);
        var garageJobs = await _db.GarageJobCards.AsNoTracking().CountAsync(j => j.OrganizationId == orgId, ct);
        var tuitionStudents = await _db.TuitionStudents.AsNoTracking().CountAsync(s => s.OrganizationId == orgId && s.Status, ct);

        return new ExecutiveDashboardSummaryDto(
            branches, members, products, salesTotal, purchaseTotal, openLeads,
            upcomingAppointments, activeEmployees, activeProjects, documentsCount, garageJobs, tuitionStudents);
    }
}
