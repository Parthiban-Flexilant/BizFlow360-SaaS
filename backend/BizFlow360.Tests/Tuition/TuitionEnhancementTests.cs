using System.Text;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Tuition;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Tuition;

public class TuitionEnhancementTests
{
    private readonly Guid _orgAId = Guid.NewGuid();
    private readonly Guid _orgBId = Guid.NewGuid();

    private static (
        ITuitionPhase1Service P1,
        ITuitionPhase3Service P3,
        ITuitionEnhancementService Enh,
        ApplicationDbContext Db
    ) BuildServices(Guid orgId, string dbName)
    {
        var orgMock = new Mock<ICurrentOrganizationService>();
        orgMock.Setup(s => s.OrganizationId).Returns(orgId);
        orgMock.Setup(s => s.GetCurrentOrganizationId()).Returns(orgId);
        orgMock.Setup(s => s.IsAuthenticated).Returns(true);

        var dtMock = new Mock<IDateTimeProvider>();
        dtMock.Setup(d => d.UtcNow).Returns(new DateTime(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc));

        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(dbName).Options;
        var db = new ApplicationDbContext(options, orgMock.Object);

        var p1Repo = new TuitionPhase1Repository(db);
        var p3Repo = new TuitionPhase3Repository(db);
        var enhRepo = new TuitionEnhancementRepository(db);
        var coreRepo = new CoreSaasRepository(db);
        var uow = new UnitOfWork(db, Mock.Of<IPublisher>());
        var seeder = new TuitionMasterSeeder(db);

        var p1 = new TuitionPhase1Service(p1Repo, seeder, uow, orgMock.Object, dtMock.Object);
        var p3 = new TuitionPhase3Service(p3Repo, p1Repo, uow, orgMock.Object, dtMock.Object);
        var enh = new TuitionEnhancementService(enhRepo, coreRepo, p1Repo, orgMock.Object, uow);
        return (p1, p3, enh, db);
    }

    [Fact]
    public async Task InstituteProfile_Notices_PdfReceipt_Exports_And_OrgIsolation()
    {
        var dbName = $"TuitionEnh_{Guid.NewGuid()}";
        var (p1A, p3A, enhA, dbA) = BuildServices(_orgAId, dbName);
        var (_, _, enhB, _) = BuildServices(_orgBId, dbName);

        await p1A.SeedDefaultMastersAsync();
        var studentTypes = await p1A.GetMastersAsync("student-types", false, null);
        var adultType = studentTypes.First(t => t.RequiresGuardian == false);
        var payMethods = await p1A.GetMastersAsync("payment-methods", false, null);
        var upi = payMethods.First();

        // 1. Institute Profile
        var savedProfile = await enhA.SaveInstituteProfileAsync(new SaveTuitionInstituteProfileRequest(
            "Apex Coaching Academy", null, "12 Anna Salai, Chennai", "9876543210",
            "info@apex.test", "https://apex.test", "OFFICIAL RECEIPT", "No refunds after 7 days.", "Principal"));
        savedProfile.InstituteName.Should().Be("Apex Coaching Academy");

        // 2. Notices soft delete & restore
        var notice = await enhA.CreateNoticeAsync(new SaveTuitionNoticeRequest(
            "Holiday Notice", "Closed on Sunday", "Holiday", null, null, new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 14)), "admin-1");
        await enhA.DeactivateNoticeAsync(notice.Id);
        (await enhA.GetNoticesAsync(false)).Should().BeEmpty();
        var restored = await enhA.RestoreNoticeAsync(notice.Id);
        restored.Status.Should().BeTrue();

        // 3. Student with AlternatePhone, EmergencyContact, Notes + Partial Payment + PDF Receipt
        var student = await p1A.CreateStudentAsync(new CreateStudentRequest(
            "ADM-901", "Karthik Raja", null, "Male", "9999988888", null, null,
            adultType.Id, null, null, new DateOnly(2026, 12, 11), null,
            "9999977777", "Raja 9999966666", "Evening batch preferred"));
        student.AlternatePhone.Should().Be("9999977777");
        student.EmergencyContact.Should().Be("Raja 9999966666");

        var inv = await p3A.CreateInvoiceAsync(new CreateTuitionInvoiceRequest(
            student.Id, "2026-12", new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 20), 0m, 0m, null, true,
            [new InvoiceItemInput(null, null, null, "NEET Coaching", 1m, 1000m, 0m)]));

        var pay = await p3A.RecordPaymentAsync(new RecordTuitionPaymentRequest(
            student.Id, upi.Id, 500m, "UPI-TXN-1", "Partial", [new PaymentAllocationInput(inv.Id, 500m)]), "admin-1");

        var (pdfBytes, fileName) = await enhA.GeneratePaymentReceiptPdfAsync(pay.Id);
        fileName.Should().Contain(pay.PaymentNumber);
        Encoding.ASCII.GetString(pdfBytes[..8]).Should().StartWith("%PDF-1.4");
        Encoding.ASCII.GetString(pdfBytes).Should().Contain("Apex Coaching Academy");
        Encoding.ASCII.GetString(pdfBytes).Should().Contain("Karthik Raja");

        // Org B cannot download Org A PDF receipt
        await Assert.ThrowsAsync<NotFoundException>(() => enhB.GeneratePaymentReceiptPdfAsync(pay.Id));

        // 4. Reports & Exports
        var partialReport = await enhA.GetPartialPaymentsReportAsync();
        partialReport.Should().ContainSingle(r => r.InvoiceId == inv.Id && r.BalanceAmount == 500m);

        var revReport = await enhA.GetCourseRevenueReportAsync();
        revReport.Should().ContainSingle(r => r.CourseOrDescription == "NEET Coaching" && r.TotalBilled == 1000m && r.TotalCollected == 500m);

        var (csvBytes, _) = await enhA.ExportReportExcelCsvAsync("pending-fees");
        Encoding.UTF8.GetString(csvBytes).Should().Contain("Karthik Raja");

        var (repPdf, _) = await enhA.ExportReportPdfAsync("student-list");
        Encoding.ASCII.GetString(repPdf[..8]).Should().StartWith("%PDF-1.4");

        // 5. Communication Log
        var log = await enhA.LogCommunicationAsync(new LogTuitionCommunicationRequest(
            student.Id, null, student.StudentName, student.PhoneNumber, "WhatsAppManual", "FeeReminder", "Please pay 500", inv.InvoiceNumber));
        (await enhA.GetCommunicationLogsAsync("FeeReminder")).Should().ContainSingle(l => l.Id == log.Id);

        // 6. Phase 3 Closure: Scholarships, Batch Transfers, Exam Timetable & Student Progress
        var sch = await enhA.CreateScholarshipAsync(new CreateTuitionScholarshipRequest("MERIT-25", "Merit 25%", "Percentage", 25m, "90%+ score"));
        sch.Code.Should().Be("MERIT-25");
        (await enhB.GetScholarshipsAsync(true)).Should().BeEmpty();

        var branch = BizFlow360.Domain.Entities.Branch.Create(_orgAId, "Main", "HQ", true);
        await dbA.Branches.AddAsync(branch);
        await dbA.SaveChangesAsync();

        var cat = (await p1A.GetMastersAsync("course-categories", false, null)).First();
        var lvl = (await p1A.GetMastersAsync("course-levels", false, null)).First();
        var year = (await p1A.GetMastersAsync("academic-years", false, null)).First();
        var batchType = (await p1A.GetMastersAsync("batch-types", false, null)).First();

        var course = await p1A.CreateCourseAsync(new SaveCourseRequest("NEET-C", "NEET Coaching", cat.Id, lvl.Id, null, null, 1000m, []));
        var batch1 = await p1A.CreateBatchAsync(new SaveBatchRequest(
            "NEET-B1", "NEET Morning", course.Id, year.Id, batchType.Id, null, branch.Id, new DateOnly(2026, 4, 1), null, "8AM", 40, []));
        var batch2 = await p1A.CreateBatchAsync(new SaveBatchRequest(
            "NEET-B2", "NEET Evening", course.Id, year.Id, batchType.Id, null, branch.Id, new DateOnly(2026, 4, 1), null, "5PM", 40, []));
        var enr = await p1A.CreateEnrollmentAsync(new CreateEnrollmentRequest(
            student.Id, course.Id, batch1.Id, null, new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 1), null));
        var transfer = await enhA.TransferBatchAsync(new TransferBatchRequest(enr.Id, batch2.Id, new DateOnly(2026, 5, 1), "Schedule change"), "admin-1");
        transfer.FromBatchId.Should().Be(batch1.Id);
        transfer.ToBatchId.Should().Be(batch2.Id);
    }
}
