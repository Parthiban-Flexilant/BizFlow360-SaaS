using BizFlow360.Application.Common.Models;

namespace BizFlow360.Application.CoreSaas;

public interface ICoreSaasService
{
    Task<IReadOnlyList<BranchDto>> GetBranchesAsync(string? search, bool includeInactive, CancellationToken ct = default);
    Task<BranchDto> CreateBranchAsync(SaveBranchRequest request, CancellationToken ct = default);
    Task<BranchDto> UpdateBranchAsync(Guid branchId, SaveBranchRequest request, CancellationToken ct = default);
    Task<BranchDto> SetBranchStatusAsync(Guid branchId, bool isActive, CancellationToken ct = default);
    Task<BranchDto> SetMainBranchAsync(Guid branchId, CancellationToken ct = default);

    Task<OrganizationProfileDto> GetOrganizationProfileAsync(CancellationToken ct = default);
    Task<OrganizationProfileDto> UpdateOrganizationProfileAsync(UpdateOrganizationProfileRequest request, CancellationToken ct = default);

    Task<IReadOnlyList<OrganizationMemberDto>> GetMembersAsync(CancellationToken ct = default);
    Task<OrganizationMemberDto> InviteMemberAsync(InviteMemberRequest request, CancellationToken ct = default);
    Task<OrganizationMemberDto> UpdateMemberRoleAsync(Guid memberId, UpdateMemberRoleRequest request, CancellationToken ct = default);
    Task<OrganizationMemberDto> SetMemberStatusAsync(Guid memberId, bool isActive, CancellationToken ct = default);
    IReadOnlyList<RolePermissionItemDto> GetRolePermissions();

    Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansAsync(CancellationToken ct = default);
    Task<OrganizationSubscriptionDto> GetSubscriptionAsync(CancellationToken ct = default);
    Task<OrganizationSubscriptionDto> SelectPlanAsync(SelectPlanRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetEntitlementsAsync(CancellationToken ct = default);

    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(string? search, string? entityType, int page, int pageSize, CancellationToken ct = default);
    Task RecordAuditAsync(string action, string entityType, string? entityId, string summary, CancellationToken ct = default);

    Task<(IReadOnlyList<AppNotificationDto> Items, int UnreadCount)> GetNotificationsAsync(bool unreadOnly, int page, int pageSize, string? currentUserId = null, CancellationToken ct = default);
    Task MarkNotificationReadAsync(Guid notificationId, CancellationToken ct = default);
    Task MarkAllNotificationsReadAsync(CancellationToken ct = default);
    Task<string> GetNextSequenceAsync(string moduleKey, string defaultPrefix, CancellationToken ct = default);

    Task<OrganizationSettingDto> GetOrganizationSettingAsync(CancellationToken ct = default);
    Task<OrganizationSettingDto> SaveOrganizationSettingAsync(SaveOrganizationSettingRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<NotificationTemplateDto>> GetNotificationTemplatesAsync(CancellationToken ct = default);
    Task<NotificationTemplateDto> SaveNotificationTemplateAsync(SaveNotificationTemplateRequest request, CancellationToken ct = default);
    Task<NotificationTemplateDto> SetNotificationTemplateStatusAsync(Guid id, bool active, CancellationToken ct = default);
    Task<IReadOnlyList<OrganizationApiKeyDto>> GetApiKeysAsync(CancellationToken ct = default);
    Task<CreatedApiKeyResponse> CreateApiKeyAsync(CreateApiKeyRequest request, CancellationToken ct = default);
    Task RevokeApiKeyAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<OrganizationWebhookDto>> GetWebhooksAsync(CancellationToken ct = default);
    Task<OrganizationWebhookDto> CreateWebhookAsync(CreateWebhookRequest request, CancellationToken ct = default);
    Task<OrganizationWebhookDto> SetWebhookStatusAsync(Guid id, bool active, CancellationToken ct = default);
    Task<OrganizationUsageDto> GetUsageSummaryAsync(CancellationToken ct = default);
    Task<IReadOnlyList<UserSessionLogDto>> GetSessionLogsAsync(CancellationToken ct = default);

    Task<EmailDeliveryLogDto> SendTestEmailAsync(SendTestEmailRequest request, CancellationToken ct = default);
    Task<EmailDeliveryLogDto> SendOrganizationEmailAsync(SendOrganizationEmailRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<EmailDeliveryLogDto>> GetEmailLogsAsync(CancellationToken ct = default);
}
