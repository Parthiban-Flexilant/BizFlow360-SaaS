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

public class SalesCrmBookingTests
{
    private readonly Guid _orgId = Guid.NewGuid();

    [Fact]
    public async Task CrmConvert_SalesInvoiceDeductsStock_And_BookingConflictBlocked()
    {
        var orgMock = new Mock<ICurrentOrganizationService>();
        orgMock.Setup(s => s.OrganizationId).Returns(_orgId);
        orgMock.Setup(s => s.GetCurrentOrganizationId()).Returns(_orgId);
        orgMock.Setup(s => s.IsAuthenticated).Returns(true);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase($"SalesCrm_{Guid.NewGuid()}").Options;
        var db = new ApplicationDbContext(options, orgMock.Object);
        var branch = Branch.Create(_orgId, "HQ", "HQ", true);
        db.Branches.Add(branch);
        await db.SaveChangesAsync();

        var invRepo = new InventoryPurchaseRepository(db);
        var coreRepo = new CoreSaasRepository(db);
        var salesRepo = new SalesCrmBookingRepository(db);
        var uow = new UnitOfWork(db, Mock.Of<IPublisher>());

        var invSvc = new InventoryPurchaseService(invRepo, coreRepo, orgMock.Object, uow);
        var salesSvc = new SalesCrmBookingService(salesRepo, invRepo, coreRepo, orgMock.Object, uow);

        var wh = await invSvc.CreateWarehouseAsync(new CreateWarehouseRequest(branch.Id, "Main", "MAIN", true, false));
        var prod = await invSvc.CreateProductAsync(new CreateProductRequest("PART-1", "Brake Pad", 50m, 100m, 10m, 2m, null, null, null, null, false));
        await invSvc.AdjustStockAsync(new StockAdjustmentRequest(wh.Id, prod.Id, StockTransactionType.Opening, 10m, 50m, null, null, "Opening"));

        // CRM Lead -> Customer
        var lead = await salesSvc.CreateLeadAsync(new CreateCrmLeadRequest("Meena Fleet", "Meena Logistics", "9876543210", "meena@fleet.test", "Referral", 5000m, null));
        var customer = await salesSvc.ConvertLeadToCustomerAsync(lead.Id);
        customer.Name.Should().Be("Meena Fleet");

        // Sales Invoice deducts stock & accepts partial payment
        var inv = await salesSvc.CreateInvoiceAsync(new CreateSaleInvoiceRequest(
            branch.Id, wh.Id, customer.Id, new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 23), false, 100m, "UPI",
            [new SaleLineInput(prod.Id, 3m, 100m, 0m, 10m)]));
        inv.GrandTotal.Should().Be(330m);
        inv.PaidAmount.Should().Be(100m);
        inv.Status.Should().Be("PartiallyPaid");

        var stock = await invSvc.GetStockBalancesAsync(wh.Id);
        stock.Should().ContainSingle(s => s.ProductId == prod.Id && s.QuantityOnHand == 7m);

        // Appointment booking & conflict detection
        var svc = await salesSvc.CreateServiceAsync(new CreateServiceCatalogRequest("Full Inspection", "INSP", 60, 50m));
        var start = new DateTime(2026, 12, 10, 10, 0, 0, DateTimeKind.Utc);
        var booking = await salesSvc.CreateBookingAsync(new CreateBookingRequest(branch.Id, svc.Id, customer.Id, customer.Name, customer.Phone, "tech-1", start, null));
        booking.Status.Should().Be("Scheduled");

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            salesSvc.CreateBookingAsync(new CreateBookingRequest(branch.Id, svc.Id, null, "Walk-in", null, "tech-1", start.AddMinutes(30), null)));
    }
}
