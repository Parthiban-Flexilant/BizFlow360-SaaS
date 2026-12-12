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

public class TuitionPhase3Tests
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
        mock.Setup(d => d.UtcNow).Returns(new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc));
        return mock.Object;
    }

    private static (ITuitionPhase1Service P1, ITuitionPhase3Service P3) BuildServices(ApplicationDbContext db, ICurrentOrganizationService orgService)
    {
        var repo1 = new TuitionPhase1Repository(db);
        var repo3 = new TuitionPhase3Repository(db);
        var seeder = new TuitionMasterSeeder(db);
        var uow = new UnitOfWork(db, new Mock<IPublisher>().Object);
        var dt = MockDateTimeProvider();
        return (new TuitionPhase1Service(repo1, seeder, uow, orgService, dt), new TuitionPhase3Service(repo3, repo1, uow, orgService, dt));
    }

    [Fact]
    public async Task ConsolidatedMonthlyInvoice_CombinesEnrollments_HandlesPartialPayment_AndReversal()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var branch = Branch.Create(_orgAId, "Main Campus", "MAIN", isMainBranch: true);
        await db.Branches.AddAsync(branch);
        await db.SaveChangesAsync();

        var (p1, p3) = BuildServices(db, orgService);
        await p1.SeedDefaultMastersAsync();

        var compType = (await p1.GetMastersAsync("student-types")).First(t => t.RequiresGuardian == false);
        var cat = (await p1.GetMastersAsync("course-categories")).First();
        var lvl = (await p1.GetMastersAsync("course-levels")).First();
        var year = (await p1.GetMastersAsync("academic-years")).First();
        var btype = (await p1.GetMastersAsync("batch-types")).First();
        var subj = (await p1.GetMastersAsync("subjects")).First();
        var upiId = (await p1.GetMastersAsync("payment-methods")).First(m => m.Name == "UPI").Id;

        var arun = await p1.CreateStudentAsync(new CreateStudentRequest(null, "Arun", null, null, "9000000001", null, null, compType.Id, null, null, null, null));
        var c1 = await p1.CreateCourseAsync(new SaveCourseRequest("C12", "Class 12", cat.Id, lvl.Id, null, null, 2000m, [subj.Id]));
        var c2 = await p1.CreateCourseAsync(new SaveCourseRequest("NEET", "NEET", cat.Id, lvl.Id, null, null, 3000m, [subj.Id]));
        var c3 = await p1.CreateCourseAsync(new SaveCourseRequest("MATH", "Special Maths", cat.Id, lvl.Id, null, null, 1000m, [subj.Id]));

        var b1 = await p1.CreateBatchAsync(new SaveBatchRequest("B1", "Class 12", c1.Id, year.Id, btype.Id, null, branch.Id, new DateOnly(2026, 6, 1), null, null, 30, null));
        var b2 = await p1.CreateBatchAsync(new SaveBatchRequest("B2", "NEET", c2.Id, year.Id, btype.Id, null, branch.Id, new DateOnly(2026, 6, 1), null, null, 30, null));
        var b3 = await p1.CreateBatchAsync(new SaveBatchRequest("B3", "Maths", c3.Id, year.Id, btype.Id, null, branch.Id, new DateOnly(2026, 6, 1), null, null, 30, null));

        await p1.CreateEnrollmentAsync(new CreateEnrollmentRequest(arun.Id, c1.Id, b1.Id, null, null, null, null));
        await p1.CreateEnrollmentAsync(new CreateEnrollmentRequest(arun.Id, c2.Id, b2.Id, null, null, null, null));
        await p1.CreateEnrollmentAsync(new CreateEnrollmentRequest(arun.Id, c3.Id, b3.Id, null, null, null, null));

        // Consolidated monthly invoice = 2000 + 3000 + 1000 = 6000
        var invoice = await p3.GenerateConsolidatedMonthlyInvoiceAsync(new GenerateConsolidatedMonthlyInvoiceRequest(
            arun.Id, "2026-12", null, null, 0m, 0m, null, true));

        invoice.GrandTotal.Should().Be(6000.00m);
        invoice.BalanceAmount.Should().Be(6000.00m);
        invoice.Items.Should().HaveCount(3);
        invoice.InvoiceStatus.Should().Be(TuitionInvoiceStatus.Issued);

        // Duplicate consolidated monthly invoice for same month prevented
        await FluentActions.Invoking(() => p3.GenerateConsolidatedMonthlyInvoiceAsync(new GenerateConsolidatedMonthlyInvoiceRequest(
            arun.Id, "2026-12", null, null, 0m, 0m, null, true)))
            .Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "DuplicateMonthlyInvoice");

        // Partial payment of 3000
        var pay1 = await p3.RecordPaymentAsync(new RecordTuitionPaymentRequest(
            arun.Id, upiId, 3000m, "UTR-3000", null, [new PaymentAllocationInput(invoice.Id, 3000m)]), "cashier-1");

        pay1.AllocatedAmount.Should().Be(3000.00m);
        var afterPartial = await p3.GetInvoiceByIdAsync(invoice.Id);
        afterPartial.PaidAmount.Should().Be(3000.00m);
        afterPartial.BalanceAmount.Should().Be(3000.00m);
        afterPartial.InvoiceStatus.Should().Be(TuitionInvoiceStatus.PartiallyPaid);

        // Over-allocation > remaining balance rejected
        await FluentActions.Invoking(() => p3.RecordPaymentAsync(new RecordTuitionPaymentRequest(
            arun.Id, upiId, 4000m, null, null, [new PaymentAllocationInput(invoice.Id, 4000m)]), "cashier-1"))
            .Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "OverAllocation");

        // Reverse partial payment -> invoice balance restored to 6000
        var reversed = await p3.ReversePaymentAsync(pay1.Id, new ReversePaymentRequest(TuitionPaymentStatus.Reversed, "Cheque bounce"));
        reversed.PaymentStatus.Should().Be(TuitionPaymentStatus.Reversed);

        var restoredInvoice = await p3.GetInvoiceByIdAsync(invoice.Id);
        restoredInvoice.PaidAmount.Should().Be(0m);
        restoredInvoice.BalanceAmount.Should().Be(6000.00m);
        restoredInvoice.InvoiceStatus.Should().Be(TuitionInvoiceStatus.Issued);
    }

    [Fact]
    public async Task MultiInvoiceAllocation_AndCrossOrgIsolation_WorkCorrectly()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgAService = MockOrgService(_orgAId);
        await using var dbA = CreateDbContext(orgAService, dbName);
        var (p1A, p3A) = BuildServices(dbA, orgAService);
        await p1A.SeedDefaultMastersAsync();

        var compType = (await p1A.GetMastersAsync("student-types")).First(t => t.RequiresGuardian == false);
        var cashId = (await p1A.GetMastersAsync("payment-methods")).First(m => m.Name == "Cash").Id;
        var student = await p1A.CreateStudentAsync(new CreateStudentRequest(null, "Priya", null, null, "9000000009", null, null, compType.Id, null, null, null, null));

        var inv1 = await p3A.CreateInvoiceAsync(new CreateTuitionInvoiceRequest(
            student.Id, null, null, null, 0m, 0m, null, true, [new InvoiceItemInput(null, null, null, "Admission Fee", 1m, 1000m)]));
        var inv2 = await p3A.CreateInvoiceAsync(new CreateTuitionInvoiceRequest(
            student.Id, null, null, null, 0m, 0m, null, true, [new InvoiceItemInput(null, null, null, "Material Fee", 1m, 1500m)]));

        // One payment of 2500 allocated across two invoices
        var payment = await p3A.RecordPaymentAsync(new RecordTuitionPaymentRequest(
            student.Id,
            cashId,
            2500m,
            "CASH-01",
            null,
            [new PaymentAllocationInput(inv1.Id, 1000m), new PaymentAllocationInput(inv2.Id, 1500m)]), "admin-1");

        payment.AllocatedAmount.Should().Be(2500.00m);
        payment.UnallocatedAmount.Should().Be(0m);
        (await p3A.GetInvoiceByIdAsync(inv1.Id)).InvoiceStatus.Should().Be(TuitionInvoiceStatus.Paid);
        (await p3A.GetInvoiceByIdAsync(inv2.Id)).InvoiceStatus.Should().Be(TuitionInvoiceStatus.Paid);

        // Cross-org isolation
        var orgBService = MockOrgService(_orgBId);
        await using var dbB = CreateDbContext(orgBService, dbName);
        var (_, p3B) = BuildServices(dbB, orgBService);
        await FluentActions.Invoking(() => p3B.GetInvoiceByIdAsync(inv1.Id))
            .Should().ThrowAsync<NotFoundException>();
    }
}
