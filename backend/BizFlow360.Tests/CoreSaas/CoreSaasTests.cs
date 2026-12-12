using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Common.Models;
using BizFlow360.Application.CoreSaas;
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

namespace BizFlow360.Tests.CoreSaas;

public class CoreSaasTests
{
    private readonly Guid _orgAId = Guid.NewGuid();
    private readonly Guid _orgBId = Guid.NewGuid();

    private static ICurrentOrganizationService MockOrgService(Guid orgId, string userId = "owner-user-1")
    {
        var mock = new Mock<ICurrentOrganizationService>();
        mock.Setup(s => s.OrganizationId).Returns(orgId);
        mock.Setup(s => s.GetCurrentOrganizationId()).Returns(() =>
            orgId == Guid.Empty ? throw new ForbiddenException("No org") : orgId);
        mock.Setup(s => s.IsAuthenticated).Returns(true);
        return mock.Object;
    }

    private static (ICoreSaasService Service, ApplicationDbContext Db) BuildService(Guid orgId, string dbName, string userId = "owner-user-1", IEmailSenderService? emailSender = null)
    {
        var orgSvc = MockOrgService(orgId, userId);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        var db = new ApplicationDbContext(options, orgSvc);
        var repo = new CoreSaasRepository(db);
        var identityMock = new Mock<IIdentityService>();
        identityMock.Setup(i => i.GetUserByEmailAsync("staff@org.test", default))
            .ReturnsAsync(new UserDto("staff-user-1", "Sam", "Staff", "staff@org.test", true, DateTime.UtcNow));
        identityMock.Setup(i => i.GetUsersByIdsAsync(It.IsAny<IEnumerable<string>>(), default))
            .ReturnsAsync((IEnumerable<string> ids, CancellationToken _) =>
                ids.Distinct().ToDictionary(id => id, id => new UserDto(id, "User", id, $"{id}@org.test", true, DateTime.UtcNow)));

        var uow = new UnitOfWork(db, Mock.Of<IPublisher>());
        return (new CoreSaasService(repo, orgSvc, identityMock.Object, uow, emailSender), db);
    }

    [Fact]
    public async Task Branches_Create_DuplicateCode_MainProtection_And_OrgIsolation()
    {
        var dbName = $"CoreSaas_Branches_{Guid.NewGuid()}";
        var (svcA, _) = BuildService(_orgAId, dbName);
        var (svcB, _) = BuildService(_orgBId, dbName);

        var main = await svcA.CreateBranchAsync(new SaveBranchRequest("Headquarters", "HQ", true, "123 Main St", null, null));
        main.IsMainBranch.Should().BeTrue();
        main.BranchCode.Should().Be("HQ");

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            svcA.CreateBranchAsync(new SaveBranchRequest("HQ Duplicate", "hq", false, null, null, null)));

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            svcA.SetBranchStatusAsync(main.Id, false));

        var north = await svcA.CreateBranchAsync(new SaveBranchRequest("North Branch", "NORTH", false, null, null, null));
        var deactivated = await svcA.SetBranchStatusAsync(north.Id, false);
        deactivated.Status.Should().Be("Inactive");

        // Org B cannot see or mutate Org A branches
        var orgBBranches = await svcB.GetBranchesAsync(null, true);
        orgBBranches.Should().BeEmpty();
        await Assert.ThrowsAsync<NotFoundException>(() => svcB.SetBranchStatusAsync(north.Id, true));
    }

    [Fact]
    public async Task Subscriptions_SeedPlans_SelectPlan_And_AuditLogs()
    {
        var dbName = $"CoreSaas_Subs_{Guid.NewGuid()}";
        var (svcA, _) = BuildService(_orgAId, dbName);

        var plans = await svcA.GetPlansAsync();
        plans.Should().HaveCount(3);

        var defaultSub = await svcA.GetSubscriptionAsync();
        defaultSub.PlanCode.Should().Be("ENTERPRISE");

        var starter = plans.First(p => p.Code == "STARTER");
        var updated = await svcA.SelectPlanAsync(new SelectPlanRequest(starter.Id, false));
        updated.PlanCode.Should().Be("STARTER");
        updated.Status.Should().Be("Active");

        var logs = await svcA.GetAuditLogsAsync(null, null, 1, 20);
        logs.TotalCount.Should().BeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task Members_Invite_ChangeRole_And_ProtectOwner()
    {
        var dbName = $"CoreSaas_Members_{Guid.NewGuid()}";
        var (svcA, db) = BuildService(_orgAId, dbName);

        var owner = OrganizationMember.Create(_orgAId, "owner-user-1", MemberRole.Owner);
        await db.OrganizationMembers.AddAsync(owner);
        await db.SaveChangesAsync();

        var invited = await svcA.InviteMemberAsync(new InviteMemberRequest("staff@org.test", "Sam", "Staff", MemberRole.Staff, null));
        invited.Role.Should().Be(MemberRole.Staff);

        var promoted = await svcA.UpdateMemberRoleAsync(invited.Id, new UpdateMemberRoleRequest(MemberRole.Manager));
        promoted.Role.Should().Be(MemberRole.Manager);

        await Assert.ThrowsAsync<BusinessRuleException>(() => svcA.SetMemberStatusAsync(owner.Id, false));

        var notifications = await svcA.GetNotificationsAsync(false, 1, 20, "owner-user-1");
        notifications.UnreadCount.Should().Be(0);

        var (svcStaff, _) = BuildService(_orgAId, dbName, "staff-user-1");
        var staffNotifications = await svcStaff.GetNotificationsAsync(false, 1, 20, "staff-user-1");
        staffNotifications.UnreadCount.Should().Be(1);
    }

    [Fact]
    public async Task Settings_Templates_ApiKeys_Webhooks_And_Usage_Should_Work_And_Isolate_Orgs()
    {
        var dbName = $"CoreSaas_Phase1_{Guid.NewGuid()}";
        var (svcA, _) = BuildService(_orgAId, dbName);
        var (svcB, _) = BuildService(_orgBId, dbName);

        var settings = await svcA.SaveOrganizationSettingAsync(new SaveOrganizationSettingRequest(
            "BF", 4, true, "smtp.example.com", 587, "user@example.com", "secret-pass", true, "BizFlow", "noreply@example.com", true, "Twilio", false, null, false));
        settings.InvoicePrefix.Should().Be("BF");
        settings.IsEmailConfigured.Should().BeTrue();
        settings.HasSmtpPassword.Should().BeTrue();
        settings.IsSmsConfigured.Should().BeFalse();

        // Updating without resending password preserves HasSmtpPassword
        var updated = await svcA.SaveOrganizationSettingAsync(new SaveOrganizationSettingRequest(
            "BF", 4, true, "smtp.example.com", 587, "user@example.com", null, true, "BizFlow", "noreply@example.com", true, "Twilio", false, null, false));
        updated.HasSmtpPassword.Should().BeTrue();

        var tpl = await svcA.SaveNotificationTemplateAsync(new SaveNotificationTemplateRequest(
            "INVOICE_ISSUED", "Email", "Invoice {{Number}}", "Dear {{Customer}}, invoice {{Number}} is ready."));
        tpl.IsActive.Should().BeTrue();
        (await svcB.GetNotificationTemplatesAsync()).Should().BeEmpty();

        var createdKey = await svcA.CreateApiKeyAsync(new CreateApiKeyRequest("ERP Sync", "read,write", null));
        createdKey.PlaintextKey.Should().StartWith("bf360_");
        createdKey.ApiKey.IsActive.Should().BeTrue();
        await svcA.RevokeApiKeyAsync(createdKey.ApiKey.Id);
        (await svcA.GetApiKeysAsync()).Single().IsActive.Should().BeFalse();

        var webhook = await svcA.CreateWebhookAsync(new CreateWebhookRequest("Billing Hook", "https://hooks.example.com/bf", "invoice.created"));
        webhook.IsActive.Should().BeTrue();

        var usage = await svcA.GetUsageSummaryAsync();
        usage.MaxBranches.Should().BeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task SendTestEmail_And_OrgEmail_Should_Send_And_Log_With_OrgIsolation()
    {
        var dbName = $"CoreSaas_Email_{Guid.NewGuid()}";
        var emailMock = new Mock<IEmailSenderService>();
        emailMock.Setup(e => e.SendAsync(It.IsAny<SmtpSendRequest>(), default)).Returns(Task.CompletedTask);

        var (svcA, _) = BuildService(_orgAId, dbName, "owner-1", emailMock.Object);
        var (svcB, _) = BuildService(_orgBId, dbName, "owner-2", emailMock.Object);

        await svcA.SaveOrganizationSettingAsync(new SaveOrganizationSettingRequest(
            "INV", 4, true, "smtp.gmail.com", 587, "sender@gmail.com", "app-pw", true, "BizFlow", "sender@gmail.com", true, null, false, null, false));

        var log = await svcA.SendTestEmailAsync(new SendTestEmailRequest("customer@test.com"));
        log.Status.Should().Be("Sent");
        log.RecipientEmail.Should().Be("customer@test.com");

        (await svcA.GetEmailLogsAsync()).Should().ContainSingle(l => l.Id == log.Id);
        (await svcB.GetEmailLogsAsync()).Should().BeEmpty();
        emailMock.Verify(e => e.SendAsync(It.Is<SmtpSendRequest>(r => r.Host == "smtp.gmail.com" && r.Port == 587 && r.Password == "app-pw"), default), Times.Once);
    }
}
