using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Garage;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Entities.Garage;
using BizFlow360.Domain.Enums;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Garage;

public class GarageEnhancementTests
{
    [Fact]
    public async Task Packages_DviInspections_Estimates_Reminders_And_Dashboard_Should_Work_And_Isolate_Orgs()
    {
        var orgA = Guid.NewGuid();
        var orgB = Guid.NewGuid();
        var dbName = $"GaragePro_{Guid.NewGuid()}";

        var mockA = new Mock<ICurrentOrganizationService>();
        mockA.Setup(s => s.OrganizationId).Returns(orgA);
        mockA.Setup(s => s.GetCurrentOrganizationId()).Returns(orgA);

        var mockB = new Mock<ICurrentOrganizationService>();
        mockB.Setup(s => s.OrganizationId).Returns(orgB);
        mockB.Setup(s => s.GetCurrentOrganizationId()).Returns(orgB);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseInMemoryDatabase(dbName).Options;
        var dbA = new ApplicationDbContext(options, mockA.Object);
        var dbB = new ApplicationDbContext(options, mockB.Object);

        var branch = Branch.Create(orgA, "Main", "HQ", true);
        var cust = GarageCustomer.Create(orgA, "Arjun", "9876543210");
        var veh = GarageVehicle.Create(orgA, cust.Id, "TN01AB1234", "Hyundai", "i20", 2022, "Petrol");
        var job = GarageJobCard.Create(orgA, branch.Id, cust.Id, veh.Id, "JC-0001", "Noise", null, "Alex", null, "owner-1", DateTime.UtcNow, null);
        await dbA.Branches.AddAsync(branch);
        await dbA.GarageCustomers.AddAsync(cust);
        await dbA.GarageVehicles.AddAsync(veh);
        await dbA.GarageJobCards.AddAsync(job);
        await dbA.SaveChangesAsync();

        var svcA = new GarageEnhancementService(new GarageEnhancementRepository(dbA), mockA.Object, new UnitOfWork(dbA, Mock.Of<IPublisher>()));
        var svcB = new GarageEnhancementService(new GarageEnhancementRepository(dbB), mockB.Object, new UnitOfWork(dbB, Mock.Of<IPublisher>()));

        var pkg = await svcA.CreateServicePackageAsync(new CreateGarageServicePackageRequest("OIL-1", "Full Oil Service", "Maintenance", null, 500, 1200, 1.5m));
        pkg.Code.Should().Be("OIL-1");
        (await svcB.GetServicePackagesAsync(true)).Should().BeEmpty();

        var dvi = await svcA.CreateInspectionAsync(new CreateGarageInspectionRequest(
            job.Id, "Alex", 25000, "Half", "Good", "Clean", new[] { new GarageInspectionItemInput("Brakes", "Pass", null) }));
        dvi.Items.Should().HaveCount(1);

        var est = await svcA.CreateEstimateAsync(new CreateGarageEstimateRequest(job.Id, 1000, 2000, 540, null, "Initial quote"));
        est.TotalAmount.Should().Be(3540);
        var approved = await svcA.UpdateEstimateStatusAsync(est.Id, "Approved");
        approved.Status.Should().Be("Approved");

        var rem = await svcA.CreateServiceReminderAsync(new CreateGarageReminderRequest(cust.Id, veh.Id, "10,000km Service", DateTime.UtcNow.AddDays(3), 35000, null));
        rem.Status.Should().Be("Pending");

        var dash = await svcA.GetWorkshopDashboardAsync();
        dash.OpenJobs.Should().Be(1);
        dash.DueReminders.Should().Be(1);
        dash.TechnicianWorkload.Should().ContainSingle(t => t.TechnicianName == "Alex");

        await Assert.ThrowsAsync<NotFoundException>(() => svcB.UpdateEstimateStatusAsync(est.Id, "Approved"));
    }
}