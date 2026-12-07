using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Enums;
using BizFlow360.Domain.Events;
using BizFlow360.Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace BizFlow360.Tests.Domain;

public class DomainTests
{
    [Fact]
    public void CreateTenant_WithValidData_ShouldInitializeCorrectlyAndRaiseEvent()
    {
        // Arrange & Act
        var tenant = Tenant.Create("Acme Logistics", "acme-logistics", SubscriptionPlan.Starter);

        // Assert
        tenant.Should().NotBeNull();
        tenant.Name.Should().Be("Acme Logistics");
        tenant.Subdomain.Should().Be("acme-logistics");
        tenant.Status.Should().Be(TenantStatus.PendingSetup);
        tenant.Plan.Should().Be(SubscriptionPlan.Starter);
        tenant.DomainEvents.Should().ContainSingle(e => e is TenantCreatedEvent);
    }

    [Theory]
    [InlineData("", "acme")]
    [InlineData("   ", "acme")]
    [InlineData("Acme", "")]
    [InlineData("Acme", "   ")]
    public void CreateTenant_WithEmptyOrWhitespaceArguments_ShouldThrowArgumentException(string name, string subdomain)
    {
        // Act
        var act = () => Tenant.Create(name, subdomain, SubscriptionPlan.Free);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void SuspendTenant_WhenActive_ShouldUpdateStatusAndRaiseEvent()
    {
        // Arrange
        var tenant = Tenant.Create("Test Org", "test-org", SubscriptionPlan.Starter);
        tenant.Activate();
        tenant.ClearDomainEvents();

        // Act
        tenant.Suspend("Billing delinquency");

        // Assert
        tenant.Status.Should().Be(TenantStatus.Suspended);
        tenant.DomainEvents.Should().ContainSingle(e => e is TenantSuspendedEvent);
    }

    [Fact]
    public void ReactivateTenant_WhenSuspended_ShouldUpdateStatusToActive()
    {
        // Arrange
        var tenant = Tenant.Create("Test Org", "test-org", SubscriptionPlan.Starter);
        tenant.Activate();
        tenant.Suspend("Maintenance");

        // Act
        tenant.Reactivate();

        // Assert
        tenant.Status.Should().Be(TenantStatus.Active);
    }

    [Fact]
    public void ReactivateTenant_WhenNotSuspended_ShouldThrowBusinessRuleException()
    {
        // Arrange
        var tenant = Tenant.Create("Test Org", "test-org", SubscriptionPlan.Starter);
        tenant.Activate();

        // Act
        var act = () => tenant.Reactivate();

        // Assert
        act.Should().Throw<BusinessRuleException>()
            .WithMessage("*Only suspended tenants can be reactivated.*");
    }

    [Fact]
    public void EmailValueObject_WithValidEmail_ShouldCreateAndNormalise()
    {
        // Arrange & Act
        var email = Email.Create("  User@Example.COM ");

        // Assert
        email.Value.Should().Be("user@example.com");
    }

    [Theory]
    [InlineData("invalid-email")]
    [InlineData("plainaddress")]
    [InlineData("@missingusername.com")]
    public void EmailValueObject_WithInvalidEmail_ShouldThrowBusinessRuleException(string invalidEmail)
    {
        // Act
        var act = () => Email.Create(invalidEmail);

        // Assert
        act.Should().Throw<BusinessRuleException>();
    }
}
