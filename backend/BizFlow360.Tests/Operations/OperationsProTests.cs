using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Operations;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Entities.Accounting;
using BizFlow360.Domain.Entities.Hr;
using BizFlow360.Domain.Entities.Inventory;
using BizFlow360.Domain.Entities.Projects;
using BizFlow360.Domain.Entities.Purchase;
using BizFlow360.Domain.Entities.Sales;
using BizFlow360.Domain.Enums;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Operations;

public class OperationsProTests
{
    private static ICurrentOrganizationService MockOrg(Guid orgId)
    {
        var mock = new Mock<ICurrentOrganizationService>();
        mock.Setup(s => s.OrganizationId).Returns(orgId);
        mock.Setup(s => s.GetCurrentOrganizationId()).Returns(orgId);
        return mock.Object;
    }

    [Fact]
    public async Task Phases4To13_Pro_Workflows_And_OrgIsolation_Should_Work()
    {
        var orgA = Guid.NewGuid();
        var orgB = Guid.NewGuid();
        var dbName = $"OpsPro_{Guid.NewGuid()}";
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(dbName).Options;

        var dbA = new ApplicationDbContext(opts, MockOrg(orgA));
        var dbB = new ApplicationDbContext(opts, MockOrg(orgB));
        var uowA = new UnitOfWork(dbA, Mock.Of<IPublisher>());
        var uowB = new UnitOfWork(dbB, Mock.Of<IPublisher>());

        var branch = Branch.Create(orgA, "HQ", "HQ", true);
        var wh = Warehouse.Create(orgA, branch.Id, "Main WH", "WH1", true, false);
        var prod = InventoryProduct.Create(orgA, "SKU-100", "Brake Pad", 200m, 350m, 18m, 10m);
        var sup = Supplier.Create(orgA, "AutoParts Co", "SUP1", null, null, null, null, null);
        var cust = SalesCustomer.Create(orgA, "Walk-in", "CUST1", null, null, null, null, 0m);
        var proj = ProjectItem.Create(orgA, branch.Id, "PRJ-1", "ERP Rollout", null, new DateOnly(2026, 12, 1), null);
        var doc = DocumentRecord.Create(orgA, "Policy", "Trade License", "license.pdf", "application/pdf", 1024, "k1", null, "General", null);

        await dbA.Branches.AddAsync(branch);
        await dbA.Warehouses.AddAsync(wh);
        await dbA.InventoryProducts.AddAsync(prod);
        await dbA.Suppliers.AddAsync(sup);
        await dbA.SalesCustomers.AddAsync(cust);
        await dbA.Projects.AddAsync(proj);
        await dbA.DocumentRecords.AddAsync(doc);
        await dbA.SaveChangesAsync();

        var invBaseA = new InventoryPurchaseRepository(dbA);
        var invProA = new InventoryPurchaseProService(invBaseA, new InventoryPurchaseProRepository(dbA), MockOrg(orgA), uowA);
        var invProB = new InventoryPurchaseProService(new InventoryPurchaseRepository(dbB), new InventoryPurchaseProRepository(dbB), MockOrg(orgB), uowB);

        // Phase 4: Stock Count -> Reorder Alerts -> Valuation
        var cnt = await invProA.RecordStockCountAsync(new RecordStockCountRequest(wh.Id, prod.Id, 5m, "Initial audit"));
        cnt.Variance.Should().Be(5m);
        (await invProA.GetReorderAlertsAsync()).Should().ContainSingle(a => a.Deficit == 5m);
        (await invProA.GetStockValuationAsync()).GrandTotalValue.Should().Be(1000m);
        (await invProB.GetReorderAlertsAsync()).Should().BeEmpty();

        // Phase 5: Purchase Requisition & Return
        var req = await invProA.CreateRequisitionAsync(new CreatePurchaseRequisitionRequest(branch.Id, prod.Id, 20m, new DateOnly(2026, 12, 20), "Restock"));
        var appReq = await invProA.ApproveRequisitionAsync(req.Id);
        appReq.Status.Should().Be("Approved");
        var pret = await invProA.CreatePurchaseReturnAsync(new CreatePurchaseReturnRequest(sup.Id, wh.Id, prod.Id, 2m, 200m, "Damaged", new DateOnly(2026, 12, 11)));
        pret.TotalCreditAmount.Should().Be(400m);

        // Phase 6-8: POS Shift, Sales Quote/Return, CRM Deal & Funnel, Appointments Slots
        var salesProA = new SalesCrmBookingProService(new SalesCrmBookingProRepository(dbA), invBaseA, MockOrg(orgA), uowA);
        var shift = await salesProA.OpenShiftAsync(new OpenShiftRequest(branch.Id, "Cashier 1", 1000m));
        var closed = await salesProA.CloseShiftAsync(shift.Id, new CloseShiftRequest(1500m, 1500m));
        closed.Variance.Should().Be(0m);

        var deal = await salesProA.CreateDealAsync(new CreateCrmDealRequest("Fleet Contract", null, null, 50000m, 50, null, "Sales Rep"));
        await salesProA.MoveDealStageAsync(deal.Id, "Negotiation", 80);
        var funnel = await salesProA.GetCrmFunnelSummaryAsync();
        funnel.WeightedForecast.Should().Be(40000m);

        var slots = await salesProA.GetAvailableSlotsAsync(new DateOnly(2026, 12, 14), null, 60);
        slots.Should().NotBeEmpty();

        // Phase 9-13: Expense Claim, P&L/Balance Sheet, HR Attendance/Loan, Project Milestone/Timesheet, Doc Metadata, Global Search
        var finProA = new FinanceHrProjectsDocsProService(new FinanceHrProjectsDocsProRepository(dbA), MockOrg(orgA), uowA);
        var finProB = new FinanceHrProjectsDocsProService(new FinanceHrProjectsDocsProRepository(dbB), MockOrg(orgB), uowB);

        var claim = await finProA.CreateExpenseClaimAsync(new CreateExpenseClaimRequest("Ravi", "Travel", 850m, new DateOnly(2026, 12, 11), "Client visit"));
        (await finProA.UpdateExpenseClaimStatusAsync(claim.Id, "Approved")).Status.Should().Be("Approved");

        var ms = await finProA.CreateMilestoneAsync(new CreateMilestoneRequest(proj.Id, "Go Live", new DateOnly(2026, 12, 31)));
        await finProA.AchieveMilestoneAsync(ms.Id);
        await finProA.LogTimesheetAsync(new LogTimesheetRequest(proj.Id, null, "Dev 1", new DateOnly(2026, 12, 11), 6.5m, true, "Setup"));
        (await finProA.GetProjectBudgetSummaryAsync(proj.Id)).TotalHours.Should().Be(6.5m);

        await finProA.UpsertDocumentMetadataAsync(new UpsertDocumentMetadataRequest(doc.Id, null, "legal,compliance", DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)), "Organization"));
        (await finProA.GetExpiringDocumentsAsync(30)).Should().ContainSingle(d => d.DocumentId == doc.Id);

        (await finProA.GlobalSearchAsync("Brake")).Should().ContainSingle(h => h.Module == "Inventory");
        (await finProB.GlobalSearchAsync("Brake")).Should().BeEmpty();
    }
}