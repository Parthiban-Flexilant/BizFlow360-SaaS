using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Operations;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Operations;

public class AccountingHrTests
{
    private readonly Guid _orgId = Guid.NewGuid();

    [Fact]
    public async Task DoubleEntry_EnforcesBalance_ReversesCleanly_And_PayrollPostsJournal()
    {
        var orgMock = new Mock<ICurrentOrganizationService>();
        orgMock.Setup(s => s.OrganizationId).Returns(_orgId);
        orgMock.Setup(s => s.GetCurrentOrganizationId()).Returns(_orgId);
        orgMock.Setup(s => s.IsAuthenticated).Returns(true);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase($"AccHr_{Guid.NewGuid()}").Options;
        var db = new ApplicationDbContext(options, orgMock.Object);
        var branch = Branch.Create(_orgId, "HQ", "HQ", true);
        db.Branches.Add(branch);
        await db.SaveChangesAsync();

        var repo = new AccountingHrRepository(db);
        var coreRepo = new CoreSaasRepository(db);
        var uow = new UnitOfWork(db, Mock.Of<IPublisher>());
        var svc = new AccountingHrService(repo, coreRepo, orgMock.Object, uow);

        var accounts = await svc.GetAccountsAsync();
        var cash = accounts.First(a => a.Code == "1000");
        var revenue = accounts.First(a => a.Code == "4000");

        // Unbalanced entry must be rejected
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            svc.PostJournalEntryAsync(new CreateJournalEntryRequest(
                new DateOnly(2026, 12, 9), "Unbalanced", null, null,
                [new JournalLineInput(cash.Id, 500m, 0m, null), new JournalLineInput(revenue.Id, 0m, 400m, null)])));

        // Balanced entry succeeds
        var je = await svc.PostJournalEntryAsync(new CreateJournalEntryRequest(
            new DateOnly(2026, 12, 9), "Cash sales", null, null,
            [new JournalLineInput(cash.Id, 500m, 0m, null), new JournalLineInput(revenue.Id, 0m, 500m, null)]));
        je.TotalDebit.Should().Be(500m);
        je.TotalCredit.Should().Be(500m);

        var rev = await svc.ReverseJournalEntryAsync(je.Id);
        rev.Status.Should().Be("Posted");

        var tb = await svc.GetTrialBalanceAsync();
        tb.Sum(r => r.DebitBalance).Should().Be(tb.Sum(r => r.CreditBalance));

        // HR Employee -> Payroll -> Auto Accounting Posting
        var emp = await svc.CreateEmployeeAsync(new CreateEmployeeRequest(branch.Id, null, null, "EMP01", "Arjun Nair", "arjun@org.test", null, new DateOnly(2026, 1, 1), 3000m, 500m, 200m));
        emp.EmployeeCode.Should().Be("EMP01");

        var run = await svc.GeneratePayrollRunAsync(2026, 12);
        run.TotalNet.Should().Be(3300m);

        var approved = await svc.ApprovePayrollRunAsync(run.Id);
        approved.Status.Should().Be("Approved");

        var journals = await svc.GetJournalEntriesAsync();
        journals.Should().Contain(j => j.Description == "Payroll PAY-202612" && j.TotalDebit == 3300m && j.TotalCredit == 3300m);
    }
}
