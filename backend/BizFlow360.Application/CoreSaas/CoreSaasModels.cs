using BizFlow360.Domain.Enums;

namespace BizFlow360.Application.CoreSaas;

public sealed record BranchDto(
    Guid Id,
    Guid OrganizationId,
    string Name,
    string BranchCode,
    string Status,
    bool IsMainBranch,
    string? Address,
    string? PhoneNumber,
    string? Email,
    DateTime CreatedAtUtc);

public sealed record SaveBranchRequest(
    string Name,
    string BranchCode,
    bool IsMainBranch,
    string? Address,
    string? PhoneNumber,
    string? Email);

public sealed record SetBranchStatusRequest(bool IsActive);

public sealed record OrganizationProfileDto(
    Guid Id,
    string Name,
    string Slug,
    BusinessType BusinessType,
    string Status,
    string? Email,
    string? PhoneNumber,
    string? TaxNumber,
    string Currency,
    string TimeZone);

public sealed record UpdateOrganizationProfileRequest(
    string Name,
    string? Email,
    string? PhoneNumber,
    string? TaxNumber,
    string Currency,
    string TimeZone);

public sealed record OrganizationMemberDto(
    Guid Id,
    string UserId,
    string FullName,
    string Email,
    MemberRole Role,
    bool IsActive,
    DateTime JoinedAtUtc);

public sealed record InviteMemberRequest(
    string Email,
    string FirstName,
    string LastName,
    MemberRole Role,
    string? InitialPassword);

public sealed record UpdateMemberRoleRequest(MemberRole Role);

public sealed record SetMemberStatusRequest(bool IsActive);

public sealed record RolePermissionItemDto(
    MemberRole Role,
    string RoleName,
    IReadOnlyList<string> Permissions);

public sealed record SubscriptionPlanDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    decimal MonthlyPrice,
    decimal AnnualPrice,
    int MaxUsers,
    int MaxBranches,
    IReadOnlyList<string> IncludedModules);

public sealed record OrganizationSubscriptionDto(
    Guid Id,
    Guid PlanId,
    string PlanCode,
    string PlanName,
    string Status,
    DateTime StartsAtUtc,
    DateTime? EndsAtUtc,
    DateTime? TrialEndsAtUtc,
    bool AutoRenew,
    IReadOnlyList<string> IncludedModules);

public sealed record SelectPlanRequest(Guid PlanId, bool AutoRenew = true);

public sealed record AuditLogDto(
    Guid Id,
    string UserId,
    string? UserEmail,
    string Action,
    string EntityType,
    string? EntityId,
    string Summary,
    DateTime TimestampUtc);

public sealed record AppNotificationDto(
    Guid Id,
    string Title,
    string Message,
    string Category,
    bool IsRead,
    DateTime? ReadAtUtc,
    string? LinkPath,
    DateTime CreatedAtUtc);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record OrganizationSettingDto(
    string InvoicePrefix,
    int FiscalYearStartMonth,
    bool AllowAutoNumbering,
    string? SmtpHost,
    int? SmtpPort,
    string? SmtpUsername,
    bool HasSmtpPassword,
    bool SmtpUseSsl,
    string? SenderName,
    string? SenderEmail,
    bool IsEmailConfigured,
    string? SmsProvider,
    bool IsSmsConfigured,
    string? WhatsAppProvider,
    bool IsWhatsAppConfigured);

public sealed record SaveOrganizationSettingRequest(
    string InvoicePrefix,
    int FiscalYearStartMonth,
    bool AllowAutoNumbering,
    string? SmtpHost,
    int? SmtpPort,
    string? SmtpUsername,
    string? SmtpPassword,
    bool SmtpUseSsl,
    string? SenderName,
    string? SenderEmail,
    bool IsEmailConfigured,
    string? SmsProvider,
    bool IsSmsConfigured,
    string? WhatsAppProvider,
    bool IsWhatsAppConfigured);

public sealed record NotificationTemplateDto(
    Guid Id,
    string TemplateKey,
    string Channel,
    string Subject,
    string BodyTemplate,
    bool IsActive);

public sealed record SaveNotificationTemplateRequest(
    string TemplateKey,
    string Channel,
    string Subject,
    string BodyTemplate);

public sealed record OrganizationApiKeyDto(
    Guid Id,
    string Name,
    string KeyPrefix,
    string ScopesCsv,
    bool IsActive,
    DateTime? ExpiresAtUtc,
    DateTime? LastUsedAtUtc,
    DateTime CreatedAtUtc);

public sealed record CreateApiKeyRequest(string Name, string ScopesCsv, DateTime? ExpiresAtUtc);

public sealed record CreatedApiKeyResponse(OrganizationApiKeyDto ApiKey, string PlaintextKey);

public sealed record OrganizationWebhookDto(
    Guid Id,
    string Name,
    string TargetUrl,
    string EventsCsv,
    bool IsActive,
    DateTime? LastTriggeredAtUtc,
    DateTime CreatedAtUtc);

public sealed record CreateWebhookRequest(string Name, string TargetUrl, string EventsCsv);

public sealed record OrganizationUsageDto(
    string PlanName,
    string SubscriptionStatus,
    int ActiveUsers,
    int MaxUsers,
    int ActiveBranches,
    int MaxBranches,
    int? TrialDaysRemaining);

public sealed record UserSessionLogDto(
    Guid Id,
    string UserId,
    string UserEmail,
    string IpAddress,
    string UserAgent,
    string Status,
    DateTime LoggedInAtUtc);

public sealed record SendTestEmailRequest(string ToEmail);

public sealed record SendOrganizationEmailRequest(
    string ToEmail,
    string Subject,
    string BodyText,
    string RelatedModule,
    string? RelatedEntityId,
    string? AttachmentFileName = null,
    string? AttachmentContentType = null,
    byte[]? AttachmentBytes = null);

public sealed record EmailDeliveryLogDto(
    Guid Id,
    string RecipientEmail,
    string Subject,
    string BodyPreview,
    string? AttachmentName,
    string RelatedModule,
    string? RelatedEntityId,
    string Status,
    string? ErrorMessage,
    DateTime SentAtUtc);
