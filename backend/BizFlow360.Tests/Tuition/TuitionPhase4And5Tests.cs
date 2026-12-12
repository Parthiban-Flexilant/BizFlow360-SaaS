using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Tuition;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Tuition;

public class TuitionPhase4And5Tests
{
    private readonly Guid _orgAId = Guid.NewGuid();
    private readonly Guid _orgBId = Guid.NewGuid();

    private static ApplicationDbContext CreateDbContext(ICurrentOrganizationService orgService, string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new ApplicationDbContext(options, orgService);
    }

    private static ICurrentOrganizationService MockOrgService(Guid orgId)
    {
        var mock = new Mock<ICurrentOrganizationService>();
        mock.Setup(s => s.OrganizationId).Returns(orgId);
        mock.Setup(s => s.GetCurrentOrganizationId()).Returns(orgId);
        mock.Setup(s => s.IsAuthenticated).Returns(true);
        return mock.Object;
    }

    private static IDateTimeProvider MockDateTimeProvider()
    {
        var mock = new Mock<IDateTimeProvider>();
        mock.Setup(d => d.UtcNow).Returns(new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc));
        return mock.Object;
    }

    private static (ITuitionPhase1Service P1, ITuitionPhase3Service P3, ITuitionPhase4Service P4) BuildServices(
        ApplicationDbContext db,
        ICurrentOrganizationService orgService)
    {
        var repo1 = new TuitionPhase1Repository(db);
        var repo3 = new TuitionPhase3Repository(db);
        var repo4 = new TuitionPhase4Repository(db);
        var seeder = new TuitionMasterSeeder(db);
        var uow = new UnitOfWork(db, new Mock<IPublisher>().Object);
        var dt = MockDateTimeProvider();
        return (
            new TuitionPhase1Service(repo1, seeder, uow, orgService, dt),
            new TuitionPhase3Service(repo3, repo1, uow, orgService, dt),
            new TuitionPhase4Service(repo4, repo1, uow, orgService, dt));
    }

    [Fact]
    public async Task ExamsAndResults_AssignsGradeAndRank_RejectsOutOfRangeMarks_AndComputesDashboard()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var branch = Branch.Create(_orgAId, "Main Campus", "MAIN", isMainBranch: true);
        await db.Branches.AddAsync(branch);
        await db.SaveChangesAsync();

        var (p1, p3, p4) = BuildServices(db, orgService);
        await p1.SeedDefaultMastersAsync();

        var compType = (await p1.GetMastersAsync("student-types")).First(t => t.RequiresGuardian == false);
        var cat = (await p1.GetMastersAsync("course-categories")).First();
        var lvl = (await p1.GetMastersAsync("course-levels")).First();
        var year = (await p1.GetMastersAsync("academic-years")).First();
        var btype = (await p1.GetMastersAsync("batch-types")).First();
        var subj = (await p1.GetMastersAsync("subjects")).First();
        var examType = (await p1.GetMastersAsync("exam-types")).First();
        var upiId = (await p1.GetMastersAsync("payment-methods")).First(m => m.Name == "UPI").Id;

        var s1 = await p1.CreateStudentAsync(new CreateStudentRequest(null, "Arun", null, null, "9000000001", null, null, compType.Id, null, null, null, null));
        var s2 = await p1.CreateStudentAsync(new CreateStudentRequest(null, "Meena", null, null, "9000000002", null, null, compType.Id, null, null, null, null));
        var course = await p1.CreateCourseAsync(new SaveCourseRequest("JEE", "JEE Main", cat.Id, lvl.Id, null, null, 2500m, [subj.Id]));
        var batch = await p1.CreateBatchAsync(new SaveBatchRequest("B1", "JEE Batch 1", course.Id, year.Id, btype.Id, null, branch.Id, new DateOnly(2026, 6, 1), null, null, 30, null));

        var e1 = await p1.CreateEnrollmentAsync(new CreateEnrollmentRequest(s1.Id, course.Id, batch.Id, null, null, null, null));
        var e2 = await p1.CreateEnrollmentAsync(new CreateEnrollmentRequest(s2.Id, course.Id, batch.Id, null, null, null, null));

        var exam = await p4.CreateExamAsync(new CreateExamRequest(
            "Mock Test 1", examType.Id, course.Id, batch.Id, subj.Id, new DateOnly(2026, 12, 15), 100m, 35m));

        // Marks > MaxMarks rejected
        await FluentActions.Invoking(() => p4.RecordExamResultsAsync(exam.Id, new RecordExamResultsRequest([
            new ExamResultInput(s1.Id, e1.Id, 105m, null)
        ])))
            .Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "InvalidMarksObtained");

        var report = await p4.RecordExamResultsAsync(exam.Id, new RecordExamResultsRequest([
            new ExamResultInput(s1.Id, e1.Id, 92m, "Excellent"),
            new ExamResultInput(s2.Id, e2.Id, 30m, "Needs revision"),
        ]));

        report.TotalAppeared.Should().Be(2);
        report.PassedCount.Should().Be(1);
        report.FailedCount.Should().Be(1);
        report.PassPercentage.Should().Be(50.00m);
        report.RankedResults[0].Rank.Should().Be(1);
        report.RankedResults[0].GradeName.Should().Be("A+");
        report.RankedResults[1].Rank.Should().Be(2);
        report.RankedResults[1].IsPassed.Should().BeFalse();

        // Invoice + Payment -> verify Dashboard KPIs
        var inv = await p3.GenerateConsolidatedMonthlyInvoiceAsync(new GenerateConsolidatedMonthlyInvoiceRequest(
            s1.Id, "2026-12", null, null, 0m, 0m, null, true));
        await p3.RecordPaymentAsync(new RecordTuitionPaymentRequest(
            s1.Id, upiId, 1000m, null, null, [new PaymentAllocationInput(inv.Id, 1000m)]), "u1");

        var dash = await p4.GetDashboardAsync(branch.Id, year.Id, new DateOnly(2026, 12, 9));
        dash.ActiveStudents.Should().Be(2);
        dash.ActiveCourses.Should().Be(1);
        dash.ActiveBatches.Should().Be(1);
        dash.MonthlyFeeCollection.Should().Be(1000.00m);
        dash.PendingFees.Should().Be(1500.00m);
        dash.UpcomingExamsCount.Should().Be(1);

        var enrSummary = await p4.GetEnrollmentSummaryAsync();
        enrSummary.Should().ContainSingle(x => x.BatchId == batch.Id && x.ActiveStudentsCount == 2);
    }

    [Fact]
    public async Task ExamsAndDashboard_EnforceOrganizationIsolation()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgAService = MockOrgService(_orgAId);
        await using var dbA = CreateDbContext(orgAService, dbName);
        var (p1A, _, p4A) = BuildServices(dbA, orgAService);
        await p1A.SeedDefaultMastersAsync();

        var compType = (await p1A.GetMastersAsync("student-types")).First(t => t.RequiresGuardian == false);
        await p1A.CreateStudentAsync(new CreateStudentRequest(null, "Org A Student", null, null, "9000000001", null, null, compType.Id, null, null, null, null));

        var orgBService = MockOrgService(_orgBId);
        await using var dbB = CreateDbContext(orgBService, dbName);
        var (_, _, p4B) = BuildServices(dbB, orgBService);

        var dashB = await p4B.GetDashboardAsync();
        dashB.ActiveStudents.Should().Be(0);
    }
}
