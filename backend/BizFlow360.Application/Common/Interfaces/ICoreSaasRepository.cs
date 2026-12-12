using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Entities.CoreSaas;

namespace BizFlow360.Application.Common.Interfaces;

public interface ICoreSaasRepository
{
    // Branches
    Task<IReadOnlyList<Branch>> GetBranchesAsync(Guid organizationId, string? search, bool includeInactive, CancellationToken ct = default);
    Task<Branch?> GetBranchByIdAsync(Guid organizationId, Guid branchId, CancellationToken ct = default);
    Task<bool> BranchCodeExistsAsync(Guid organizationId, string branchCode, Guid? excludeBranchId = null, CancellationToken ct = default);
    Task AddBranchAsync(Branch branch, CancellationToken ct = default);

    // Organization & Members
    Task<Organization?> GetOrganizationByIdAsync(Guid organizationId, CancellationToken ct = default);
    Task<IReadOnlyList<OrganizationMember>> GetMembersAsync(Guid organizationId, CancellationToken ct = default);
    Task<OrganizationMember?> GetMemberByIdAsync(Guid organizationId, Guid memberId, CancellationToken ct = default);
    Task AddMemberAsync(OrganizationMember member, CancellationToken ct = default);

    // Subscriptions & Plans
    Task<IReadOnlyList<SubscriptionPlan>> GetActivePlansAsync(CancellationToken ct = default);
    Task<SubscriptionPlan?> GetPlanByIdAsync(Guid planId, CancellationToken ct = default);
    Task AddPlansAsync(IEnumerable<SubscriptionPlan> plans, CancellationToken ct = default);
    Task<OrganizationSubscription?> GetSubscriptionByOrgAsync(Guid organizationId, CancellationToken ct = default);
    Task AddSubscriptionAsync(OrganizationSubscription subscription, CancellationToken ct = default);

    // Audit & Notifications
    Task<(IReadOnlyList<AuditLogEntry> Items, int TotalCount)> GetAuditLogsAsync(
        Guid organizationId, string? search, string? entityType, int page, int pageSize, CancellationToken ct = default);
    Task AddAuditLogAsync(AuditLogEntry entry, CancellationToken ct = default);

    Task<(IReadOnlyList<AppNotification> Items, int UnreadCount)> GetNotificationsAsync(
        Guid organizationId, string? userId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default);
    Task<AppNotification?> GetNotificationByIdAsync(Guid organizationId, Guid notificationId, CancellationToken ct = default);
    Task<IReadOnlyList<AppNotification>> GetUnreadNotificationsAsync(Guid organizationId, string? userId, CancellationToken ct = default);
    Task AddNotificationAsync(AppNotification notification, CancellationToken ct = default);

    // Numbering
    Task<NumberingSequence?> GetNumberingSequenceAsync(Guid organizationId, string moduleKey, CancellationToken ct = default);
    Task AddNumberingSequenceAsync(NumberingSequence sequence, CancellationToken ct = default);

    // Organization Settings, Templates, API Keys, Webhooks & Sessions
    Task<OrganizationSetting?> GetOrganizationSettingAsync(Guid organizationId, CancellationToken ct = default);
    Task AddOrganizationSettingAsync(OrganizationSetting setting, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationTemplate>> GetNotificationTemplatesAsync(Guid organizationId, CancellationToken ct = default);
    Task<NotificationTemplate?> GetNotificationTemplateByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default);
    Task<NotificationTemplate?> GetNotificationTemplateByKeyAsync(Guid organizationId, string templateKey, string channel, CancellationToken ct = default);
    Task AddNotificationTemplateAsync(NotificationTemplate template, CancellationToken ct = default);
    Task<IReadOnlyList<OrganizationApiKey>> GetApiKeysAsync(Guid organizationId, CancellationToken ct = default);
    Task<OrganizationApiKey?> GetApiKeyByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default);
    Task AddApiKeyAsync(OrganizationApiKey apiKey, CancellationToken ct = default);
    Task<IReadOnlyList<OrganizationWebhook>> GetWebhooksAsync(Guid organizationId, CancellationToken ct = default);
    Task<OrganizationWebhook?> GetWebhookByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default);
    Task AddWebhookAsync(OrganizationWebhook webhook, CancellationToken ct = default);
    Task<IReadOnlyList<UserSessionLog>> GetSessionLogsAsync(Guid organizationId, int take = 50, CancellationToken ct = default);
    Task AddSessionLogAsync(UserSessionLog log, CancellationToken ct = default);

    Task<IReadOnlyList<EmailDeliveryLog>> GetEmailLogsAsync(Guid organizationId, int take = 50, CancellationToken ct = default);
    Task AddEmailLogAsync(EmailDeliveryLog log, CancellationToken ct = default);
}
