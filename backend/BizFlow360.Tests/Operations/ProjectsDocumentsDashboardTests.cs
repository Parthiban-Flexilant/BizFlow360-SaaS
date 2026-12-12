using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Operations;
using BizFlow360.Domain.Entities.Projects;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Operations;

public class ProjectsDocumentsDashboardTests
{
    private readonly Guid _orgAId = Guid.NewGuid();
    private readonly Guid _orgBId = Guid.NewGuid();

    private static IProjectDocumentDashboardService BuildService(Guid orgId, string dbName)
    {
        var orgMock = new Mock<ICurrentOrganizationService>();
        orgMock.Setup(s => s.OrganizationId).Returns(orgId);
        orgMock.Setup(s => s.GetCurrentOrganizationId()).Returns(orgId);
        orgMock.Setup(s => s.IsAuthenticated).Returns(true);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(dbName).Options;
        var db = new ApplicationDbContext(options, orgMock.Object);
        var repo = new ProjectDocumentDashboardRepository(db);
        var uow = new UnitOfWork(db, Mock.Of<IPublisher>());
        return new ProjectDocumentDashboardService(repo, orgMock.Object, uow);
    }

    [Fact]
    public async Task Projects_Documents_And_ExecutiveDashboard_EnforceOrgIsolation()
    {
        var dbName = $"ProjDoc_{Guid.NewGuid()}";
        var svcA = BuildService(_orgAId, dbName);
        var svcB = BuildService(_orgBId, dbName);

        var proj = await svcA.CreateProjectAsync(new CreateProjectRequest(null, "PRJ-01", "ERP Rollout", "Phase 1", new DateOnly(2026, 12, 9), null));
        var task = await svcA.AddTaskAsync(proj.Id, new CreateProjectTaskRequest("Configure UAT", null, "High", null, null));
        var updated = await svcA.UpdateTaskStatusAsync(task.Id, new UpdateTaskStatusRequest(ProjectTaskStatus.Done, 3.5m));
        updated.LoggedHours.Should().Be(3.5m);
        updated.Status.Should().Be("Done");

        var doc = await svcA.SaveDocumentMetadataAsync("Policy", "SOP Handbook", "sop.pdf", "application/pdf", 2048, "key-1.pdf", null);
        (await svcA.GetDocumentsAsync(null)).Should().ContainSingle(d => d.Id == doc.Id);

        // Org B cannot download or delete Org A documents
        await Assert.ThrowsAsync<NotFoundException>(() => svcB.GetDocumentForDownloadAsync(doc.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => svcB.DeleteDocumentAsync(doc.Id));

        var summaryA = await svcA.GetExecutiveSummaryAsync();
        summaryA.ActiveProjects.Should().Be(1);
        summaryA.StoredDocuments.Should().Be(1);

        var summaryB = await svcB.GetExecutiveSummaryAsync();
        summaryB.ActiveProjects.Should().Be(0);
        summaryB.StoredDocuments.Should().Be(0);
    }
}
