using BizFlow360.Application.Common.Models;
using BizFlow360.Application.CoreSaas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BizFlow360.API.Controllers;

[ApiController]
[Route("api/saas")]
[Authorize(Policy = "RequireOrganization")]
public sealed class CoreSaasController : ControllerBase
{
    private readonly ICoreSaasService _service;

    public CoreSaasController(ICoreSaasService service)
    {
        _service = service;
    }

    [HttpGet("organization")]
    public async Task<ActionResult<ApiResponse<OrganizationProfileDto>>> GetOrganizationProfile(CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationProfileDto>.Ok(await _service.GetOrganizationProfileAsync(ct)));

    [HttpPut("organization")]
    public async Task<ActionResult<ApiResponse<OrganizationProfileDto>>> UpdateOrganizationProfile(
        [FromBody] UpdateOrganizationProfileRequest request,
        CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationProfileDto>.Ok(await _service.UpdateOrganizationProfileAsync(request, ct), "Organization profile updated."));

    [HttpGet("members")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OrganizationMemberDto>>>> GetMembers(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<OrganizationMemberDto>>.Ok(await _service.GetMembersAsync(ct)));

    [HttpPost("members")]
    public async Task<ActionResult<ApiResponse<OrganizationMemberDto>>> InviteMember(
        [FromBody] InviteMemberRequest request,
        CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationMemberDto>.Ok(await _service.InviteMemberAsync(request, ct), "Member added to organization."));

    [HttpPut("members/{id:guid}/role")]
    public async Task<ActionResult<ApiResponse<OrganizationMemberDto>>> UpdateMemberRole(
        Guid id,
        [FromBody] UpdateMemberRoleRequest request,
        CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationMemberDto>.Ok(await _service.UpdateMemberRoleAsync(id, request, ct), "Member role updated."));

    [HttpPatch("members/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<OrganizationMemberDto>>> SetMemberStatus(
        Guid id,
        [FromBody] SetMemberStatusRequest request,
        CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationMemberDto>.Ok(await _service.SetMemberStatusAsync(id, request.IsActive, ct), "Member status updated."));

    [HttpGet("permissions")]
    public ActionResult<ApiResponse<IReadOnlyList<RolePermissionItemDto>>> GetRolePermissions()
        => Ok(ApiResponse<IReadOnlyList<RolePermissionItemDto>>.Ok(_service.GetRolePermissions()));

    [HttpGet("plans")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SubscriptionPlanDto>>>> GetPlans(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<SubscriptionPlanDto>>.Ok(await _service.GetPlansAsync(ct)));

    [HttpGet("subscription")]
    public async Task<ActionResult<ApiResponse<OrganizationSubscriptionDto>>> GetSubscription(CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationSubscriptionDto>.Ok(await _service.GetSubscriptionAsync(ct)));

    [HttpPost("subscription/select-plan")]
    public async Task<ActionResult<ApiResponse<OrganizationSubscriptionDto>>> SelectPlan(
        [FromBody] SelectPlanRequest request,
        CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationSubscriptionDto>.Ok(await _service.SelectPlanAsync(request, ct), "Subscription plan updated."));

    [HttpGet("entitlements")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<string>>>> GetEntitlements(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<string>>.Ok(await _service.GetEntitlementsAsync(ct)));

    [HttpGet("audit-logs")]
    public async Task<ActionResult<ApiResponse<PagedResult<AuditLogDto>>>> GetAuditLogs(
        [FromQuery] string? search,
        [FromQuery] string? entityType,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(ApiResponse<PagedResult<AuditLogDto>>.Ok(await _service.GetAuditLogsAsync(search, entityType, page, pageSize, ct)));

    [HttpGet("notifications")]
    public async Task<ActionResult<ApiResponse<object>>> GetNotifications(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        var (items, unreadCount) = await _service.GetNotificationsAsync(unreadOnly, page, pageSize, userId, ct);
        return Ok(ApiResponse<object>.Ok(new { items, unreadCount }));
    }

    [HttpPost("notifications/{id:guid}/read")]
    public async Task<ActionResult<ApiResponse>> MarkNotificationRead(Guid id, CancellationToken ct = default)
    {
        await _service.MarkNotificationReadAsync(id, ct);
        return Ok(ApiResponse.Ok("Notification marked as read."));
    }

    [HttpPost("notifications/read-all")]
    public async Task<ActionResult<ApiResponse>> MarkAllNotificationsRead(CancellationToken ct = default)
    {
        await _service.MarkAllNotificationsReadAsync(ct);
        return Ok(ApiResponse.Ok("All notifications marked as read."));
    }

    [HttpGet("settings")]
    public async Task<ActionResult<ApiResponse<OrganizationSettingDto>>> GetSettings(CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationSettingDto>.Ok(await _service.GetOrganizationSettingAsync(ct)));

    [HttpPut("settings")]
    public async Task<ActionResult<ApiResponse<OrganizationSettingDto>>> SaveSettings(
        [FromBody] SaveOrganizationSettingRequest request, CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationSettingDto>.Ok(await _service.SaveOrganizationSettingAsync(request, ct), "Settings saved."));

    [HttpGet("templates")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<NotificationTemplateDto>>>> GetTemplates(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<NotificationTemplateDto>>.Ok(await _service.GetNotificationTemplatesAsync(ct)));

    [HttpPost("templates")]
    public async Task<ActionResult<ApiResponse<NotificationTemplateDto>>> SaveTemplate(
        [FromBody] SaveNotificationTemplateRequest request, CancellationToken ct = default)
        => Ok(ApiResponse<NotificationTemplateDto>.Ok(await _service.SaveNotificationTemplateAsync(request, ct), "Notification template saved."));

    [HttpPatch("templates/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<NotificationTemplateDto>>> SetTemplateStatus(
        Guid id, [FromQuery] bool active, CancellationToken ct = default)
        => Ok(ApiResponse<NotificationTemplateDto>.Ok(await _service.SetNotificationTemplateStatusAsync(id, active, ct)));

    [HttpGet("api-keys")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OrganizationApiKeyDto>>>> GetApiKeys(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<OrganizationApiKeyDto>>.Ok(await _service.GetApiKeysAsync(ct)));

    [HttpPost("api-keys")]
    public async Task<ActionResult<ApiResponse<CreatedApiKeyResponse>>> CreateApiKey(
        [FromBody] CreateApiKeyRequest request, CancellationToken ct = default)
        => Ok(ApiResponse<CreatedApiKeyResponse>.Ok(await _service.CreateApiKeyAsync(request, ct), "API key generated."));

    [HttpPost("api-keys/{id:guid}/revoke")]
    public async Task<ActionResult<ApiResponse>> RevokeApiKey(Guid id, CancellationToken ct = default)
    {
        await _service.RevokeApiKeyAsync(id, ct);
        return Ok(ApiResponse.Ok("API key revoked."));
    }

    [HttpGet("webhooks")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OrganizationWebhookDto>>>> GetWebhooks(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<OrganizationWebhookDto>>.Ok(await _service.GetWebhooksAsync(ct)));

    [HttpPost("webhooks")]
    public async Task<ActionResult<ApiResponse<OrganizationWebhookDto>>> CreateWebhook(
        [FromBody] CreateWebhookRequest request, CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationWebhookDto>.Ok(await _service.CreateWebhookAsync(request, ct), "Webhook created."));

    [HttpPatch("webhooks/{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<OrganizationWebhookDto>>> SetWebhookStatus(
        Guid id, [FromQuery] bool active, CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationWebhookDto>.Ok(await _service.SetWebhookStatusAsync(id, active, ct)));

    [HttpGet("usage")]
    public async Task<ActionResult<ApiResponse<OrganizationUsageDto>>> GetUsage(CancellationToken ct = default)
        => Ok(ApiResponse<OrganizationUsageDto>.Ok(await _service.GetUsageSummaryAsync(ct)));

    [HttpGet("sessions")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserSessionLogDto>>>> GetSessions(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<UserSessionLogDto>>.Ok(await _service.GetSessionLogsAsync(ct)));

    [HttpPost("email/test")]
    public async Task<ActionResult<ApiResponse<EmailDeliveryLogDto>>> SendTestEmail(
        [FromBody] SendTestEmailRequest request, CancellationToken ct = default)
        => Ok(ApiResponse<EmailDeliveryLogDto>.Ok(await _service.SendTestEmailAsync(request, ct), "Test email sent."));

    [HttpGet("email/logs")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EmailDeliveryLogDto>>>> GetEmailLogs(CancellationToken ct = default)
        => Ok(ApiResponse<IReadOnlyList<EmailDeliveryLogDto>>.Ok(await _service.GetEmailLogsAsync(ct)));
}
