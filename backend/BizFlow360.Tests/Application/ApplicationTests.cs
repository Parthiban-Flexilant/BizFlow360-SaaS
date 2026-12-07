using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Tenants.Commands;
using BizFlow360.Application.Tenants.Queries;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Enums;
using FluentAssertions;
using FluentValidation.TestHelper;
using Moq;
using Xunit;

namespace BizFlow360.Tests.Application;

public class ApplicationTests
{
    private readonly CreateTenantCommandValidator _validator = new();

    [Fact]
    public void CreateTenantCommandValidator_WithValidData_ShouldNotHaveErrors()
    {
        var command = new CreateTenantCommand("Global Motors", "global-motors", SubscriptionPlan.Professional);
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void CreateTenantCommandValidator_WithInvalidName_ShouldHaveValidationError(string? name)
    {
        var command = new CreateTenantCommand(name!, "valid-subdomain", SubscriptionPlan.Free);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Theory]
    [InlineData("Invalid Subdomain!")]
    [InlineData("sub_domain")]
    [InlineData("UPPERCASE")]
    public void CreateTenantCommandValidator_WithInvalidSubdomainCharacters_ShouldHaveValidationError(string subdomain)
    {
        var command = new CreateTenantCommand("Valid Name", subdomain, SubscriptionPlan.Free);
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Subdomain);
    }

    [Fact]
    public async Task CreateTenantCommandHandler_WhenSubdomainIsUnique_ShouldPersistAndReturnResult()
    {
        // Arrange
        var tenantRepoMock = new Mock<ITenantRepository>();
        var unitOfWorkMock = new Mock<IUnitOfWork>();

        tenantRepoMock.Setup(r => r.SubdomainExistsAsync("new-tenant", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        tenantRepoMock.Setup(r => r.AddAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        unitOfWorkMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var handler = new CreateTenantCommandHandler(tenantRepoMock.Object, unitOfWorkMock.Object);
        var command = new CreateTenantCommand("New Tenant", "new-tenant", SubscriptionPlan.Starter);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.TenantId.Should().NotBeEmpty();
        result.Subdomain.Should().Be("new-tenant");
        tenantRepoMock.Verify(r => r.AddAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateTenantCommandHandler_WhenSubdomainAlreadyExists_ShouldThrowValidationException()
    {
        // Arrange
        var tenantRepoMock = new Mock<ITenantRepository>();
        var unitOfWorkMock = new Mock<IUnitOfWork>();

        tenantRepoMock.Setup(r => r.SubdomainExistsAsync("existing-subdomain", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new CreateTenantCommandHandler(tenantRepoMock.Object, unitOfWorkMock.Object);
        var command = new CreateTenantCommand("New Tenant", "existing-subdomain", SubscriptionPlan.Starter);

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
        tenantRepoMock.Verify(r => r.AddAsync(It.IsAny<Tenant>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
