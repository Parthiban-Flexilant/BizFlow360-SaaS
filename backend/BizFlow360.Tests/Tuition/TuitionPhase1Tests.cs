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

public class TuitionPhase1Tests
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

    private static ICurrentOrganizationService MockOrgService(Guid orgId, bool isPlatformAdmin = false)
    {
        var mock = new Mock<ICurrentOrganizationService>();
        mock.Setup(s => s.OrganizationId).Returns(orgId);
        mock.Setup(s => s.GetCurrentOrganizationId()).Returns(orgId);
        mock.Setup(s => s.IsAuthenticated).Returns(true);
        mock.Setup(s => s.IsPlatformAdmin).Returns(isPlatformAdmin);
        return mock.Object;
    }

    private static IDateTimeProvider MockDateTimeProvider()
    {
        var mock = new Mock<IDateTimeProvider>();
        mock.Setup(d => d.UtcNow).Returns(new DateTime(2026, 12, 8, 10, 0, 0, DateTimeKind.Utc));
        return mock.Object;
    }

    private static ITuitionPhase1Service BuildService(ApplicationDbContext db, ICurrentOrganizationService orgService)
    {
        var repo = new TuitionPhase1Repository(db);
        var seeder = new TuitionMasterSeeder(db);
        var uow = new UnitOfWork(db, new Mock<IPublisher>().Object);
        return new TuitionPhase1Service(repo, seeder, uow, orgService, MockDateTimeProvider());
    }

    [Fact]
    public void BusinessTypeEnum_IncludesEducation8_PreservingExistingValues()
    {
        ((int)BusinessType.AutomotiveRepair).Should().Be(1);
        ((int)BusinessType.Logistics).Should().Be(7);
        ((int)BusinessType.Education).Should().Be(8);
        ((int)BusinessType.Other).Should().Be(99);
    }

    [Fact]
    public async Task SeedDefaults_PopulatesMastersIdempotently_WithoutOverwritingUserEdits()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var service = BuildService(db, orgService);

        await service.SeedDefaultMastersAsync();
        var subjects1 = await service.GetMastersAsync("subjects");
        subjects1.Should().Contain(s => s.Name == "Mathematics");
        subjects1.Should().Contain(s => s.Name == "Tamil");

        var math = subjects1.First(s => s.Name == "Mathematics");
        await service.UpdateMasterAsync("subjects", math.Id, new SaveTuitionMasterRequest("Mathematics", "MATH-CUSTOM", 99));

        // Seed again — should not duplicate or overwrite MATH-CUSTOM
        await service.SeedDefaultMastersAsync();
        var subjects2 = await service.GetMastersAsync("subjects");
        subjects2.Count(s => s.Name == "Mathematics").Should().Be(1);
        subjects2.First(s => s.Name == "Mathematics").Code.Should().Be("MATH-CUSTOM");
    }

    [Fact]
    public async Task MasterSoftDeleteAndRestore_PreventsDuplicateAndRejectsInactiveSelection()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var service = BuildService(db, orgService);
        await service.SeedDefaultMastersAsync();

        var types = await service.GetMastersAsync("student-types");
        var competitiveType = types.First(t => t.RequiresGuardian == false);

        await service.SoftDeleteMasterAsync("student-types", competitiveType.Id);
        (await service.GetMastersAsync("student-types", includeInactive: false)).Should().NotContain(t => t.Id == competitiveType.Id);
        (await service.GetMastersAsync("student-types", includeInactive: true)).Should().Contain(t => t.Id == competitiveType.Id && !t.Status);

        // Inactive master cannot be selected for new student
        await FluentActions.Invoking(() => service.CreateStudentAsync(new CreateStudentRequest(
            null, "Arun Adult", null, null, "9999999999", null, null, competitiveType.Id, null, null, null, null)))
            .Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "InactiveMasterSelected");

        // Duplicate name prevented even while inactive
        await FluentActions.Invoking(() => service.CreateMasterAsync("student-types", new SaveTuitionMasterRequest(competitiveType.Name, null, 0)))
            .Should().ThrowAsync<BusinessRuleException>();

        // Restore works
        var restored = await service.RestoreMasterAsync("student-types", competitiveType.Id);
        restored.Status.Should().BeTrue();
    }

    [Fact]
    public async Task StudentGuardianRules_RequiresGuardianForSchool_AllowsNoneForCompetitive()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var service = BuildService(db, orgService);
        await service.SeedDefaultMastersAsync();

        var types = await service.GetMastersAsync("student-types");
        var schoolType = types.First(t => t.RequiresGuardian == true);
        var compType = types.First(t => t.RequiresGuardian == false);
        var rel = (await service.GetMastersAsync("guardian-relationships")).First();

        // School student without guardian -> rejected
        await FluentActions.Invoking(() => service.CreateStudentAsync(new CreateStudentRequest(
            null, "Little Arun", null, null, "9876543210", null, null, schoolType.Id, "ABC School", null, null, null)))
            .Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "GuardianRequired");

        // School student with guardian -> allowed, and cannot detach last guardian
        var schoolStudent = await service.CreateStudentAsync(new CreateStudentRequest(
            null, "Little Arun", null, null, "9876543210", null, null, schoolType.Id, "ABC School", null, null,
            new AttachGuardianInput(null, new SaveGuardianRequest("Parent Arun", "9876500000", null, null, null, null), rel.Id, true, true)));
        schoolStudent.Guardians.Should().HaveCount(1);

        await FluentActions.Invoking(() => service.DetachGuardianFromStudentAsync(schoolStudent.Id, schoolStudent.Guardians[0].GuardianId))
            .Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "GuardianRequired");

        // Competitive adult student without guardian -> allowed
        var adultStudent = await service.CreateStudentAsync(new CreateStudentRequest(
            null, "Priya UPSC", null, null, "9123456789", null, null, compType.Id, null, null, null, null));
        adultStudent.Guardians.Should().BeEmpty();
    }

    [Fact]
    public async Task MultipleEnrollments_AndDuplicatePrevention_AndSoftDeleteStudentRules()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var branch = Branch.Create(_orgAId, "Main Campus", "MAIN", isMainBranch: true);
        await db.Branches.AddAsync(branch);
        await db.SaveChangesAsync();

        var service = BuildService(db, orgService);
        await service.SeedDefaultMastersAsync();

        var compType = (await service.GetMastersAsync("student-types")).First(t => t.RequiresGuardian == false);
        var cat = (await service.GetMastersAsync("course-categories")).First();
        var lvl = (await service.GetMastersAsync("course-levels")).First();
        var year = (await service.GetMastersAsync("academic-years")).First();
        var btype = (await service.GetMastersAsync("batch-types")).First();
        var subj = (await service.GetMastersAsync("subjects")).First();

        var student = await service.CreateStudentAsync(new CreateStudentRequest(
            null, "Arun", null, null, "9998887776", null, null, compType.Id, null, null, null, null));

        var c1 = await service.CreateCourseAsync(new SaveCourseRequest("C12", "Class 12", cat.Id, lvl.Id, null, null, 2000m, [subj.Id]));
        var c2 = await service.CreateCourseAsync(new SaveCourseRequest("NEET", "NEET", cat.Id, lvl.Id, null, null, 3000m, [subj.Id]));

        var b1 = await service.CreateBatchAsync(new SaveBatchRequest("B-C12", "Class 12 Morning", c1.Id, year.Id, btype.Id, null, branch.Id, new DateOnly(2026, 6, 1), null, null, 30, null));
        var b2 = await service.CreateBatchAsync(new SaveBatchRequest("B-NEET", "NEET Evening", c2.Id, year.Id, btype.Id, null, branch.Id, new DateOnly(2026, 6, 1), null, null, 30, null));

        // Enroll same student in 2 courses/batches simultaneously
        var e1 = await service.CreateEnrollmentAsync(new CreateEnrollmentRequest(student.Id, c1.Id, b1.Id, null, null, null, null));
        var e2 = await service.CreateEnrollmentAsync(new CreateEnrollmentRequest(student.Id, c2.Id, b2.Id, null, null, null, null));

        var detail = await service.GetStudentByIdAsync(student.Id);
        detail.Enrollments.Should().HaveCount(2);

        // Duplicate active enrollment rejected
        await FluentActions.Invoking(() => service.CreateEnrollmentAsync(new CreateEnrollmentRequest(student.Id, c1.Id, b1.Id, null, null, null, null)))
            .Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "DuplicateActiveEnrollment");

        // Cannot soft delete student while active enrollments exist
        await FluentActions.Invoking(() => service.SoftDeleteStudentAsync(student.Id))
            .Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "StudentHasActiveEnrollments");

        // Drop both enrollments -> soft delete & restore succeed
        await service.ChangeEnrollmentStatusAsync(e1.Id, new ChangeEnrollmentStatusRequest(TuitionEnrollmentStatus.Dropped, null));
        await service.ChangeEnrollmentStatusAsync(e2.Id, new ChangeEnrollmentStatusRequest(TuitionEnrollmentStatus.Dropped, null));

        await service.SoftDeleteStudentAsync(student.Id);
        (await service.GetStudentByIdAsync(student.Id)).Status.Should().BeFalse();

        var restored = await service.RestoreStudentAsync(student.Id);
        restored.Status.Should().BeTrue();
    }

    [Fact]
    public async Task OrganizationIsolation_PreventsCrossOrgAccess_EvenForPlatformAdmin()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgAService = MockOrgService(_orgAId, isPlatformAdmin: true);
        await using var dbA = CreateDbContext(orgAService, dbName);
        var serviceA = BuildService(dbA, orgAService);
        await serviceA.SeedDefaultMastersAsync();

        var compTypeA = (await serviceA.GetMastersAsync("student-types")).First(t => t.RequiresGuardian == false);
        var studentA = await serviceA.CreateStudentAsync(new CreateStudentRequest(
            null, "Org A Student", null, null, "9000000001", null, null, compTypeA.Id, null, null, null, null));

        // Switch to Org B
        var orgBService = MockOrgService(_orgBId, isPlatformAdmin: true);
        await using var dbB = CreateDbContext(orgBService, dbName);
        var serviceB = BuildService(dbB, orgBService);

        (await serviceB.GetStudentsAsync(true, null, null, null, 1, 20)).Items.Should().BeEmpty();
        await FluentActions.Invoking(() => serviceB.GetStudentByIdAsync(studentA.Id))
            .Should().ThrowAsync<NotFoundException>();
    }
}
