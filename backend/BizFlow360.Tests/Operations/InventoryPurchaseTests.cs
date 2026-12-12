using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Operations;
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

namespace BizFlow360.Tests.Operations;

public class InventoryPurchaseTests
{
    private readonly Guid _orgAId = Guid.NewGuid();
    private readonly Guid _orgBId = Guid.NewGuid();

    private static (IInventoryPurchaseService Service, Branch Branch) BuildService(Guid orgId, string dbName)
    {
        var orgMock = new Mock<ICurrentOrganizationService>();
        orgMock.Setup(s => s.OrganizationId).Returns(orgId);
        orgMock.Setup(s => s.GetCurrentOrganizationId()).Returns(orgId);
        orgMock.Setup(s => s.IsAuthenticated).Returns(true);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(dbName).Options;
        var db = new ApplicationDbContext(options, orgMock.Object);
        var branch = Branch.Create(orgId, "HQ", "HQ", true);
        db.Branches.Add(branch);
        db.SaveChanges();

        var repo = new InventoryPurchaseRepository(db);
        var coreRepo = new CoreSaasRepository(db);
        var uow = new UnitOfWork(db, Mock.Of<IPublisher>());
        return (new InventoryPurchaseService(repo, coreRepo, orgMock.Object, uow), branch);
    }

    [Fact]
    public async Task PurchaseOrder_ReceiveGoods_UpdatesStockLedger_Bill_And_PreventsNegativeStock()
    {
        var dbName = $"InvPur_{Guid.NewGuid()}";
        var (svcA, branchA) = BuildService(_orgAId, dbName);
        var (svcB, _) = BuildService(_orgBId, dbName);

        var wh = await svcA.CreateWarehouseAsync(new CreateWarehouseRequest(branchA.Id, "Main Store", "MAIN", true, false));
        var prod = await svcA.CreateProductAsync(new CreateProductRequest("OIL-5W30", "Synthetic Oil", 20m, 35m, 18m, 5m, null, null, null, null, false));
        var sup = await svcA.CreateSupplierAsync(new CreateSupplierRequest("Apex Lubricants", "SUP-01", "Ravi", "9999999999", null, null, null));

        // Cannot issue stock when 0 on hand
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            svcA.AdjustStockAsync(new StockAdjustmentRequest(wh.Id, prod.Id, StockTransactionType.Issue, -2m, 20m, null, null, "Test")));

        var po = await svcA.CreatePurchaseOrderAsync(new CreatePurchaseOrderRequest(
            branchA.Id, wh.Id, sup.Id, new DateOnly(2026, 12, 9), null, "Initial restock",
            [new PurchaseOrderItemInput(prod.Id, 10m, 20m, 18m)]));

        po.GrandTotal.Should().Be(236m);
        var approved = await svcA.ApprovePurchaseOrderAsync(po.Id);
        approved.Status.Should().Be("Approved");

        var grn = await svcA.ReceiveGoodsAsync(po.Id, new ReceiveGoodsRequest(
            new DateOnly(2026, 12, 9), "Received 6", true,
            [new ReceiveGoodsItemInput(po.Items[0].Id, 6m, 0m, "BATCH-1", null)]));

        grn.TotalValue.Should().Be(141.60m);

        var stock = await svcA.GetStockBalancesAsync(wh.Id);
        stock.Should().ContainSingle(s => s.ProductId == prod.Id && s.QuantityOnHand == 6m);

        var ledger = await svcA.GetStockLedgerAsync(prod.Id, wh.Id);
        ledger.Should().ContainSingle(l => l.TransactionType == "Receipt" && l.QuantityDelta == 6m && l.BalanceAfter == 6m);

        var bills = await svcA.GetPurchaseBillsAsync();
        bills.Should().HaveCount(1);

        var paid = await svcA.PayPurchaseBillAsync(bills[0].Id, new PaySupplierBillRequest(new DateOnly(2026, 12, 9), 100m, "BankTransfer", "UTR-1"));
        paid.Status.Should().Be("PartiallyPaid");
        paid.PaidAmount.Should().Be(100m);

        // Org B cannot see Org A products or suppliers
        (await svcB.GetProductsAsync(null, true)).Should().BeEmpty();
        (await svcB.GetSuppliersAsync(null, true)).Should().BeEmpty();
    }
}
