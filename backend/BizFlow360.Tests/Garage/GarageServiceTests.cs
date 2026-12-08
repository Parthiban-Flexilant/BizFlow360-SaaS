using System.Security.Claims;
using BizFlow360.API.Extensions;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Garage;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Enums;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Garage;

public class GarageServiceTests
{
    private readonly Guid _orgAId = Guid.NewGuid();
    private readonly Guid _orgBId = Guid.NewGuid();

    private static ApplicationDbContext CreateDbContext(
        ICurrentOrganizationService currentOrgService,
        string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new ApplicationDbContext(options, currentOrgService);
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

    private static IDateTimeProvider MockDateTimeProvider(DateTime? utcNow = null)
    {
        var mock = new Mock<IDateTimeProvider>();
        mock.Setup(d => d.UtcNow).Returns(utcNow ?? new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc));
        return mock.Object;
    }

    private static async Task<(Branch OrgABranch, Branch OrgBBranch)> SeedBranchesAsync(
        ApplicationDbContext db,
        Guid orgAId,
        Guid orgBId,
        string? dbName = null)
    {
        var branchA = Branch.Create(orgAId, "Alpha HQ", "HQ-A", isMainBranch: true);
        await db.Branches.AddAsync(branchA);
        await db.SaveChangesAsync();

        var branchB = Branch.Create(orgBId, "Beta HQ", "HQ-B", isMainBranch: true);
        if (dbName is not null)
        {
            await using var dbB = CreateDbContext(MockOrgService(orgBId), dbName);
            await dbB.Branches.AddAsync(branchB);
            await dbB.SaveChangesAsync();
        }
        else if (db.IsPlatformAdmin)
        {
            await db.Branches.AddAsync(branchB);
            await db.SaveChangesAsync();
        }

        return (branchA, branchB);
    }

    private static IGarageService BuildService(
        ApplicationDbContext db,
        ICurrentOrganizationService orgService,
        IDateTimeProvider? dateTimeProvider = null)
    {
        var repo = new GarageRepository(db);
        var uow = new UnitOfWork(db, new Mock<IPublisher>().Object);
        return new GarageService(repo, uow, orgService, dateTimeProvider ?? MockDateTimeProvider());
    }

    [Fact]
    public async Task CreateCustomerAndVehicle_NormalizesRegistration_AndLinksToCustomer()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var service = BuildService(db, orgService);

        var customer = await service.CreateCustomerAsync(new CreateCustomerRequest(
            "  John Doe  ",
            " +91-9876543210 ",
            "JOHN@EXAMPLE.COM",
            "123 Main St",
            "VIP"));

        customer.Name.Should().Be("John Doe");
        customer.Phone.Should().Be("+91-9876543210");
        customer.Email.Should().Be("john@example.com");

        var vehicle = await service.CreateVehicleAsync(new CreateVehicleRequest(
            customer.Id,
            " ka-01-ab-1234 ",
            "Toyota",
            "Camry",
            2022,
            "Hybrid"));

        vehicle.RegistrationNumber.Should().Be("KA-01-AB-1234");
        vehicle.CustomerId.Should().Be(customer.Id);
    }

    [Fact]
    public async Task CreateJobCard_RejectsVehicleOwnedByDifferentCustomer()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var (branchA, _) = await SeedBranchesAsync(db, _orgAId, _orgBId);
        var service = BuildService(db, orgService);

        var cust1 = await service.CreateCustomerAsync(new CreateCustomerRequest("Alice", "111", null, null, null));
        var cust2 = await service.CreateCustomerAsync(new CreateCustomerRequest("Bob", "222", null, null, null));
        var veh2 = await service.CreateVehicleAsync(new CreateVehicleRequest(cust2.Id, "KA02BB2222", "Honda", "Civic", 2021, "Petrol"));

        var act = async () => await service.CreateJobCardAsync(
            new CreateJobCardRequest(branchA.Id, cust1.Id, veh2.Id, "Brake noise", null, "Tech 1", null, null),
            "user-1");

        await act.Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "VehicleOwnershipMismatch");
    }

    [Fact]
    public async Task CreateJobCard_CalculatesLabourAndPartsTotalsOnServer()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var (branchA, _) = await SeedBranchesAsync(db, _orgAId, _orgBId);
        var service = BuildService(db, orgService);

        var cust = await service.CreateCustomerAsync(new CreateCustomerRequest("Alice", "111", null, null, null));
        var veh = await service.CreateVehicleAsync(new CreateVehicleRequest(cust.Id, "KA01AA1111", "Hyundai", "i20", 2020, "Petrol"));

        var job = await service.CreateJobCardAsync(
            new CreateJobCardRequest(
                branchA.Id,
                cust.Id,
                veh.Id,
                "Engine oil leak",
                "Gasket wear",
                "Ramesh",
                null,
                [
                    new GarageJobCardItemInput(GarageJobCardItemType.Labour, "Diagnostics & Labour", 2m, 500m),
                    new GarageJobCardItemInput(GarageJobCardItemType.Part, "Oil Filter", 1m, 350.50m),
                    new GarageJobCardItemInput(GarageJobCardItemType.Part, "Synthetic Oil 4L", 1m, 1649.50m)
                ]),
            "user-1");

        job.JobNumber.Should().StartWith("JOB-");
        job.Status.Should().Be(GarageJobCardStatus.Open);
        job.LabourTotal.Should().Be(1000.00m);
        job.PartsTotal.Should().Be(2000.00m);
        job.GrandTotal.Should().Be(3000.00m);
        job.BalanceAmount.Should().Be(3000.00m);
        job.StatusHistory.Should().ContainSingle(h => h.ToStatus == GarageJobCardStatus.Open);
    }

    [Fact]
    public async Task StatusTransitions_AllowValidAndRejectInvalidOrTerminalTransitions()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var (branchA, _) = await SeedBranchesAsync(db, _orgAId, _orgBId);
        var service = BuildService(db, orgService);

        var cust = await service.CreateCustomerAsync(new CreateCustomerRequest("Alice", "111", null, null, null));
        var veh = await service.CreateVehicleAsync(new CreateVehicleRequest(cust.Id, "KA01AA1111", "Hyundai", "i20", 2020, "Petrol"));
        var job = await service.CreateJobCardAsync(
            new CreateJobCardRequest(branchA.Id, cust.Id, veh.Id, "AC cooling low", null, null, null, null),
            "user-1");

        // Invalid: Open -> Delivered directly
        var invalidAct = async () => await service.TransitionStatusAsync(
            job.Id,
            new TransitionJobCardStatusRequest(GarageJobCardStatus.Delivered, null),
            "user-1");
        await invalidAct.Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "InvalidStatusTransition");

        // Valid: Open -> InProgress -> Completed -> Delivered
        await service.TransitionStatusAsync(job.Id, new TransitionJobCardStatusRequest(GarageJobCardStatus.InProgress, "Started"), "user-1");
        await service.TransitionStatusAsync(job.Id, new TransitionJobCardStatusRequest(GarageJobCardStatus.Completed, "Done"), "user-1");
        var delivered = await service.TransitionStatusAsync(job.Id, new TransitionJobCardStatusRequest(GarageJobCardStatus.Delivered, "Handed over"), "user-1");

        delivered.Status.Should().Be(GarageJobCardStatus.Delivered);
        delivered.StatusHistory.Should().HaveCount(4);

        // Terminal Delivered -> InProgress rejected
        var terminalAct = async () => await service.TransitionStatusAsync(
            job.Id,
            new TransitionJobCardStatusRequest(GarageJobCardStatus.InProgress, null),
            "user-1");
        await terminalAct.Should().ThrowAsync<BusinessRuleException>();
    }

    [Fact]
    public async Task InvoiceAndPayments_HandleDiscountTaxPartialFullAndRejectOverpaymentOrDuplicateInvoice()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var (branchA, _) = await SeedBranchesAsync(db, _orgAId, _orgBId);
        var service = BuildService(db, orgService);

        var cust = await service.CreateCustomerAsync(new CreateCustomerRequest("Alice", "111", null, null, null));
        var veh = await service.CreateVehicleAsync(new CreateVehicleRequest(cust.Id, "KA01AA1111", "Hyundai", "i20", 2020, "Petrol"));
        var job = await service.CreateJobCardAsync(
            new CreateJobCardRequest(
                branchA.Id,
                cust.Id,
                veh.Id,
                "Full service",
                null,
                null,
                null,
                [new GarageJobCardItemInput(GarageJobCardItemType.Labour, "Service", 1m, 1000m)]),
            "user-1");

        var invoiced = await service.GenerateInvoiceAsync(job.Id, new GenerateInvoiceRequest(100m, 162m));
        invoiced.InvoiceNumber.Should().StartWith("INV-");
        invoiced.GrandTotal.Should().Be(1062.00m);
        invoiced.BalanceAmount.Should().Be(1062.00m);

        // Duplicate invoice prevented
        var dupInvoiceAct = async () => await service.GenerateInvoiceAsync(job.Id, new GenerateInvoiceRequest(0m, 0m));
        await dupInvoiceAct.Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "DuplicateInvoice");

        // Zero / negative payment rejected
        var zeroPayAct = async () => await service.RecordPaymentAsync(job.Id, new RecordPaymentRequest(0m, GaragePaymentMethod.Cash, null), "user-1");
        await zeroPayAct.Should().ThrowAsync<BusinessRuleException>();

        // Partial payment
        var partial = await service.RecordPaymentAsync(job.Id, new RecordPaymentRequest(500m, GaragePaymentMethod.UPI, "UPI-123"), "user-1");
        partial.PaidAmount.Should().Be(500.00m);
        partial.BalanceAmount.Should().Be(562.00m);

        // Overpayment rejected
        var overPayAct = async () => await service.RecordPaymentAsync(job.Id, new RecordPaymentRequest(600m, GaragePaymentMethod.Card, null), "user-1");
        await overPayAct.Should().ThrowAsync<BusinessRuleException>()
            .Where(ex => ex.RuleName == "Overpayment");

        // Final payment
        var paidFull = await service.RecordPaymentAsync(job.Id, new RecordPaymentRequest(562m, GaragePaymentMethod.BankTransfer, "NEFT-99"), "user-1");
        paidFull.PaidAmount.Should().Be(1062.00m);
        paidFull.BalanceAmount.Should().Be(0.00m);
        paidFull.Payments.Should().HaveCount(2);
    }

    [Fact]
    public async Task ConcurrentPayment_PropagatesConcurrencyException()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var (branchA, _) = await SeedBranchesAsync(db, _orgAId, _orgBId);

        var repo = new GarageRepository(db);
        var realUow = new UnitOfWork(db, new Mock<IPublisher>().Object);
        var service = new GarageService(repo, realUow, orgService, MockDateTimeProvider());

        var cust = await service.CreateCustomerAsync(new CreateCustomerRequest("Alice", "111", null, null, null));
        var veh = await service.CreateVehicleAsync(new CreateVehicleRequest(cust.Id, "KA01AA1111", "Hyundai", "i20", 2020, "Petrol"));
        var job = await service.CreateJobCardAsync(
            new CreateJobCardRequest(branchA.Id, cust.Id, veh.Id, "Service", null, null, null,
                [new GarageJobCardItemInput(GarageJobCardItemType.Labour, "Service", 1m, 500m)]),
            "user-1");
        await service.GenerateInvoiceAsync(job.Id, new GenerateInvoiceRequest(0m, 0m));

        var mockUow = new Mock<IUnitOfWork>();
        mockUow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ConcurrencyException("Concurrent modification detected."));

        var concurrentService = new GarageService(repo, mockUow.Object, orgService, MockDateTimeProvider());

        var act = async () => await concurrentService.RecordPaymentAsync(
            job.Id,
            new RecordPaymentRequest(500m, GaragePaymentMethod.Cash, null),
            "user-1");

        await act.Should().ThrowAsync<ConcurrencyException>();
    }

    [Fact]
    public async Task RequireOrganizationPolicy_RejectsUnscopedAndTenantIdOnlyTokens_AllowsOrganizationClaim()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "super-secure-test-signing-key-32-bytes-minimum!",
                ["Jwt:Issuer"] = "BizFlow360.API",
                ["Jwt:Audience"] = "BizFlow360.Clients"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddJwtAuthentication(config);
        await using var provider = services.BuildServiceProvider();
        var authService = provider.GetRequiredService<IAuthorizationService>();

        // 1. Unscoped user (no organization_id) -> 403
        var unscopedUser = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "u1"), new Claim("tenant_id", Guid.NewGuid().ToString())],
            "Bearer"));
        (await authService.AuthorizeAsync(unscopedUser, "RequireOrganization")).Succeeded.Should().BeFalse();

        // 2. Scoped user (valid organization_id) -> Allowed
        var scopedUser = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "u1"), new Claim("organization_id", Guid.NewGuid().ToString())],
            "Bearer"));
        (await authService.AuthorizeAsync(scopedUser, "RequireOrganization")).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task OrganizationIsolation_PreventsCrossOrgAccessAndCrossOrgReferences_EvenForPlatformAdmin()
    {
        var dbName = Guid.NewGuid().ToString();

        // Seed Org A and Org B branches + Org A records
        var adminOrgA = MockOrgService(_orgAId, isPlatformAdmin: true);
        await using var dbSeed = CreateDbContext(adminOrgA, dbName);
        var (branchA, branchB) = await SeedBranchesAsync(dbSeed, _orgAId, _orgBId);
        var serviceA = BuildService(dbSeed, adminOrgA);

        var custA = await serviceA.CreateCustomerAsync(new CreateCustomerRequest("Org A Customer", "999", null, null, null));
        var vehA = await serviceA.CreateVehicleAsync(new CreateVehicleRequest(custA.Id, "ORGA001", "Maruti", "Swift", 2023, "Petrol"));
        var jobA = await serviceA.CreateJobCardAsync(
            new CreateJobCardRequest(branchA.Id, custA.Id, vehA.Id, "Org A issue", null, null, null, null),
            "user-a");

        // Switch to Org B — INCLUDING IsPlatformAdmin = true to prove platform admin cannot bypass Garage org isolation
        var adminOrgB = MockOrgService(_orgBId, isPlatformAdmin: true);
        await using var dbOrgB = CreateDbContext(adminOrgB, dbName);
        var serviceB = BuildService(dbOrgB, adminOrgB);

        // Org B cannot list or fetch Org A records
        (await serviceB.GetCustomersAsync(null, 1, 20)).Items.Should().BeEmpty();
        (await serviceB.GetJobCardsAsync(null, null, 1, 20)).Items.Should().BeEmpty();

        await FluentActions.Invoking(() => serviceB.GetCustomerByIdAsync(custA.Id)).Should().ThrowAsync<NotFoundException>();
        await FluentActions.Invoking(() => serviceB.GetJobCardByIdAsync(jobA.Id)).Should().ThrowAsync<NotFoundException>();

        // Org B cannot create vehicle under Org A customer
        await FluentActions.Invoking(() => serviceB.CreateVehicleAsync(
            new CreateVehicleRequest(custA.Id, "ORGB001", "Tata", "Nexon", 2024, "EV")))
            .Should().ThrowAsync<NotFoundException>();

        // Org B customer + vehicle cannot reference Org A BranchId
        var custB = await serviceB.CreateCustomerAsync(new CreateCustomerRequest("Org B Customer", "888", null, null, null));
        var vehB = await serviceB.CreateVehicleAsync(new CreateVehicleRequest(custB.Id, "ORGB002", "Tata", "Nexon", 2024, "EV"));

        await FluentActions.Invoking(() => serviceB.CreateJobCardAsync(
            new CreateJobCardRequest(branchA.Id, custB.Id, vehB.Id, "Cross-org branch", null, null, null, null),
            "user-b"))
            .Should().ThrowAsync<NotFoundException>();

        // Org B cannot reference Org A CustomerId or VehicleId with Org B BranchId
        await FluentActions.Invoking(() => serviceB.CreateJobCardAsync(
            new CreateJobCardRequest(branchB.Id, custA.Id, vehA.Id, "Cross-org customer/vehicle", null, null, null, null),
            "user-b"))
            .Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateJobCard_RejectsInactiveBranch()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var inactiveBranch = Branch.Create(_orgAId, "Closed Branch", "CL-1", isMainBranch: false);
        inactiveBranch.SetStatus(BranchStatus.Inactive);
        await db.Branches.AddAsync(inactiveBranch);
        await db.SaveChangesAsync();

        var service = BuildService(db, orgService);
        var cust = await service.CreateCustomerAsync(new CreateCustomerRequest("Alice", "111", null, null, null));
        var veh = await service.CreateVehicleAsync(new CreateVehicleRequest(cust.Id, "KA01AA1111", "Hyundai", "i20", 2020, "Petrol"));

        await FluentActions.Invoking(() => service.CreateJobCardAsync(
            new CreateJobCardRequest(inactiveBranch.Id, cust.Id, veh.Id, "Noise", null, null, null, null),
            "user-1"))
            .Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateJobCard_HandlesNullItems_AndRecalculatesTotals()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var (branchA, _) = await SeedBranchesAsync(db, _orgAId, _orgBId);
        var service = BuildService(db, orgService);

        var cust = await service.CreateCustomerAsync(new CreateCustomerRequest("Alice", "111", null, null, null));
        var veh = await service.CreateVehicleAsync(new CreateVehicleRequest(cust.Id, "KA01AA1111", "Hyundai", "i20", 2020, "Petrol"));
        var job = await service.CreateJobCardAsync(
            new CreateJobCardRequest(
                branchA.Id,
                cust.Id,
                veh.Id,
                "Checkup",
                null,
                null,
                null,
                [new GarageJobCardItemInput(GarageJobCardItemType.Labour, "Inspection", 1m, 500m)]),
            "user-1");

        var updated = await service.UpdateJobCardAsync(
            job.Id,
            new UpdateJobCardRequest("Updated checkup", "Done", "Tech", null, null!));

        updated.Items.Should().BeEmpty();
        updated.GrandTotal.Should().Be(0.00m);
        updated.BalanceAmount.Should().Be(0.00m);
    }

    [Fact]
    public async Task CreateCustomer_RejectsInvalidEmailAndOversizedFields()
    {
        var dbName = Guid.NewGuid().ToString();
        var orgService = MockOrgService(_orgAId);
        await using var db = CreateDbContext(orgService, dbName);
        var service = BuildService(db, orgService);

        await FluentActions.Invoking(() => service.CreateCustomerAsync(
            new CreateCustomerRequest("Alice", "111", "not-an-email", null, null)))
            .Should().ThrowAsync<ValidationException>();

        await FluentActions.Invoking(() => service.CreateCustomerAsync(
            new CreateCustomerRequest(new string('A', 151), "111", null, null, null)))
            .Should().ThrowAsync<ValidationException>();
    }
}
