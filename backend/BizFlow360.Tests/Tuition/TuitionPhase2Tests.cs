using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Tuition;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Enums;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Tuition;

public class TuitionPhase2Tests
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
        mock.Setup(d => d.UtcNow).Returns(new DateTime(2026, 12, 9, 9, 0, 0, DateTimeKind.Utc));
        return mock.Object;
    }

    private static (ITuitionPhase1Service P1, ITuitionPhase2Service P2) BuildServices(ApplicationDbContext db, ICurrentOrganizationService orgService)
    {
        var repo1 = new TuitionPhase1Repository(db);
        var repo2 = new TuitionPhase2Repository(db);
        var seeder = new TuitionMasterSeeder(db);
        var uow = new UnitOfWork(db, new Mock<IPublisher>().Object);
        var dt = MockDateTimeProvider();
        return (new TuitionPhase1Service(repo1, seeder, uow, orgService, dt), new TuitionPhase2Service(repo2, repo1, uow, orgService, dt));
    }

    [Fact]
    public async Task SessionAndAttendance_RecordsMarks_TracksAuditOnEdit_AndComputesPercentagesAndReports()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var branch = Branch.Create(_orgAId, "Main Campus", "MAIN", isMainBranch: true);
        await db.Branches.AddAsync(branch);
        await db.SaveChangesAsync();

        var (p1, p2) = BuildServices(db, orgService);
        await p1.SeedDefaultMastersAsync();

        var compType = (await p1.GetMastersAsync("student-types")).First(t => t.RequiresGuardian == false);
        var cat = (await p1.GetMastersAsync("course-categories")).First();
        var lvl = (await p1.GetMastersAsync("course-levels")).First();
        var year = (await p1.GetMastersAsync("academic-years")).First();
        var btype = (await p1.GetMastersAsync("batch-types")).First();
        var subj = (await p1.GetMastersAsync("subjects")).First();
        var attStatuses = await p1.GetMastersAsync("attendance-statuses");
        var presentId = attStatuses.First(a => a.Name == "Present").Id;
        var absentId = attStatuses.First(a => a.Name == "Absent").Id;

        var s1 = await p1.CreateStudentAsync(new CreateStudentRequest(null, "Arun", null, null, "9000000001", null, null, compType.Id, null, null, null, null));
        var s2 = await p1.CreateStudentAsync(new CreateStudentRequest(null, "Divya", null, null, "9000000002", null, null, compType.Id, null, null, null, null));
        var course = await p1.CreateCourseAsync(new SaveCourseRequest("NEET", "NEET", cat.Id, lvl.Id, null, null, 3000m, [subj.Id]));
        var batch = await p1.CreateBatchAsync(new SaveBatchRequest("B1", "NEET Batch 1", course.Id, year.Id, btype.Id, null, branch.Id, new DateOnly(2026, 6, 1), null, null, 30, null));

        var e1 = await p1.CreateEnrollmentAsync(new CreateEnrollmentRequest(s1.Id, course.Id, batch.Id, null, null, null, null));
        var e2 = await p1.CreateEnrollmentAsync(new CreateEnrollmentRequest(s2.Id, course.Id, batch.Id, null, null, null, null));

        var session = await p2.CreateSessionAsync(new CreateBatchSessionRequest(
            batch.Id, subj.Id, null, new DateOnly(2026, 12, 9), new TimeOnly(9, 0), new TimeOnly(10, 30), "Mechanics", null));

        var sheet1 = await p2.RecordSessionAttendanceAsync(session.Id, new RecordSessionAttendanceRequest([
            new AttendanceEntryInput(e1.Id, presentId, "On time"),
            new AttendanceEntryInput(e2.Id, absentId, "Sick"),
        ]), "teacher-1");

        sheet1.Should().HaveCount(2);

        // Edit e2 from Absent -> Present and verify audit history has 2 entries
        var sheet2 = await p2.RecordSessionAttendanceAsync(session.Id, new RecordSessionAttendanceRequest([
            new AttendanceEntryInput(e2.Id, presentId, "Joined late, corrected"),
        ]), "teacher-1");

        var e2Record = sheet2.First(r => r.EnrollmentId == e2.Id);
        e2Record.AuditHistory.Should().HaveCount(2);

        var s1Summary = await p2.GetStudentAttendanceAsync(s1.Id, null, null);
        s1Summary.AttendancePercentage.Should().Be(100.00m);

        var daily = await p2.GetDailyAttendanceReportAsync(new DateOnly(2026, 12, 9), null);
        daily.Should().ContainSingle(d => d.BatchId == batch.Id && d.PresentMarks == 2);
    }

    [Fact]
    public async Task CancelledSession_AndCrossOrgAccess_AreRejected()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgAService = MockOrgService(_orgAId);
        await using var dbA = CreateDbContext(orgAService, dbName);
        var branchA = Branch.Create(_orgAId, "A Campus", "A1", isMainBranch: true);
        await dbA.Branches.AddAsync(branchA);
        await dbA.SaveChangesAsync();

        var (p1A, p2A) = BuildServices(dbA, orgAService);
        await p1A.SeedDefaultMastersAsync();
        var cat = (await p1A.GetMastersAsync("course-categories")).First();
        var lvl = (await p1A.GetMastersAsync("course-levels")).First();
        var year = (await p1A.GetMastersAsync("academic-years")).First();
        var btype = (await p1A.GetMastersAsync("batch-types")).First();
        var subj = (await p1A.GetMastersAsync("subjects")).First();

        var course = await p1A.CreateCourseAsync(new SaveCourseRequest("C1", "Course 1", cat.Id, lvl.Id, null, null, 1000m, [subj.Id]));
        var batch = await p1A.CreateBatchAsync(new SaveBatchRequest("B1", "Batch 1", course.Id, year.Id, btype.Id, null, branchA.Id, new DateOnly(2026, 6, 1), null, null, 20, null));
        var session = await p2A.CreateSessionAsync(new CreateBatchSessionRequest(batch.Id, subj.Id, null, new DateOnly(2026, 12, 9), new TimeOnly(10, 0), new TimeOnly(11, 0), null, null));

        await p2A.ChangeSessionStatusAsync(session.Id, new ChangeSessionStatusRequest(TuitionSessionStatus.Cancelled, "Holiday"));
        await FluentActions.Invoking(() => p2A.RecordSessionAttendanceAsync(session.Id, new RecordSessionAttendanceRequest([]), "u1"))
            .Should().ThrowAsync<BusinessRuleException>();

        // Org B cannot access Org A session
        var orgBService = MockOrgService(_orgBId);
        await using var dbB = CreateDbContext(orgBService, dbName);
        var (_, p2B) = BuildServices(dbB, orgBService);

        await FluentActions.Invoking(() => p2B.GetSessionAttendanceAsync(session.Id))
            .Should().ThrowAsync<NotFoundException>();
    }
}
