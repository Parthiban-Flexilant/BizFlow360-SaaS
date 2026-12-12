using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Entities.CoreSaas;
using BizFlow360.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using SubscriptionPlanEntity = BizFlow360.Domain.Entities.CoreSaas.SubscriptionPlan;

namespace BizFlow360.Infrastructure.Persistence.Repositories;

public sealed class CoreSaasRepository : ICoreSaasRepository
{
    private readonly ApplicationDbContext _db;

    public CoreSaasRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Branch>> GetBranchesAsync(Guid organizationId, string? search, bool includeInactive, CancellationToken ct = default)
    {
        var query = _db.Branches.AsNoTracking().Where(b => b.OrganizationId == organizationId);
        if (!includeInactive)
            query = query.Where(b => b.Status == BranchStatus.Active);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(b => b.Name.Contains(term) || b.BranchCode.Contains(term));
        }

        return await query.OrderByDescending(b => b.IsMainBranch).ThenBy(b => b.Name).ToListAsync(ct);
    }

    public Task<Branch?> GetBranchByIdAsync(Guid organizationId, Guid branchId, CancellationToken ct = default) =>
        _db.Branches.FirstOrDefaultAsync(b => b.OrganizationId == organizationId && b.Id == branchId, ct);

    public Task<bool> BranchCodeExistsAsync(Guid organizationId, string branchCode, Guid? excludeBranchId = null, CancellationToken ct = default)
    {
        var normalized = branchCode.Trim().ToUpperInvariant();
        return _db.Branches.AnyAsync(
            b => b.OrganizationId == organizationId && b.BranchCode == normalized && (!excludeBranchId.HasValue || b.Id != excludeBranchId.Value),
            ct);
    }

    public async Task AddBranchAsync(Branch branch, CancellationToken ct = default) =>
        await _db.Branches.AddAsync(branch, ct);

    public Task<Organization?> GetOrganizationByIdAsync(Guid organizationId, CancellationToken ct = default) =>
        _db.Organizations.FirstOrDefaultAsync(o => o.Id == organizationId, ct);

    public async Task<IReadOnlyList<OrganizationMember>> GetMembersAsync(Guid organizationId, CancellationToken ct = default) =>
        await _db.OrganizationMembers.AsNoTracking()
            .Where(m => m.OrganizationId == organizationId)
            .OrderBy(m => m.Role)
            .ThenBy(m => m.JoinedAtUtc)
            .ToListAsync(ct);

    public Task<OrganizationMember?> GetMemberByIdAsync(Guid organizationId, Guid memberId, CancellationToken ct = default) =>
        _db.OrganizationMembers.FirstOrDefaultAsync(m => m.OrganizationId == organizationId && m.Id == memberId, ct);

    public async Task AddMemberAsync(OrganizationMember member, CancellationToken ct = default) =>
        await _db.OrganizationMembers.AddAsync(member, ct);

    public async Task<IReadOnlyList<SubscriptionPlanEntity>> GetActivePlansAsync(CancellationToken ct = default) =>
        await _db.SubscriptionPlans.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.MonthlyPrice)
            .ToListAsync(ct);

    public Task<SubscriptionPlanEntity?> GetPlanByIdAsync(Guid planId, CancellationToken ct = default) =>
        _db.SubscriptionPlans.FirstOrDefaultAsync(p => p.Id == planId && p.IsActive, ct);

    public async Task AddPlansAsync(IEnumerable<SubscriptionPlanEntity> plans, CancellationToken ct = default) =>
        await _db.SubscriptionPlans.AddRangeAsync(plans, ct);

    public Task<OrganizationSubscription?> GetSubscriptionByOrgAsync(Guid organizationId, CancellationToken ct = default) =>
        _db.OrganizationSubscriptions
            .Include(s => s.Plan)
            .Where(s => s.OrganizationId == organizationId)
            .OrderByDescending(s => s.StartsAtUtc)
            .FirstOrDefaultAsync(ct);

    public async Task AddSubscriptionAsync(OrganizationSubscription subscription, CancellationToken ct = default) =>
        await _db.OrganizationSubscriptions.AddAsync(subscription, ct);

    public async Task<(IReadOnlyList<AuditLogEntry> Items, int TotalCount)> GetAuditLogsAsync(
        Guid organizationId, string? search, string? entityType, int page, int pageSize, CancellationToken ct = default)
    {
        var query = _db.AuditLogEntries.AsNoTracking().Where(a => a.OrganizationId == organizationId);
        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(a => a.EntityType == entityType.Trim());
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(a => a.Summary.Contains(term) || a.Action.Contains(term) || (a.UserEmail != null && a.UserEmail.Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(a => a.TimestampUtc)
            .Skip((Math.Max(1, page) - 1) * Math.Clamp(pageSize, 1, 100))
            .Take(Math.Clamp(pageSize, 1, 100))
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task AddAuditLogAsync(AuditLogEntry entry, CancellationToken ct = default) =>
        await _db.AuditLogEntries.AddAsync(entry, ct);

    public async Task<(IReadOnlyList<AppNotification> Items, int UnreadCount)> GetNotificationsAsync(
        Guid organizationId, string? userId, bool unreadOnly, int page, int pageSize, CancellationToken ct = default)
    {
        var baseQuery = _db.AppNotifications.AsNoTracking()
            .Where(n => n.OrganizationId == organizationId && (n.UserId == null || (userId != null && n.UserId == userId)));

        var unreadCount = await baseQuery.CountAsync(n => !n.IsRead, ct);
        var query = unreadOnly ? baseQuery.Where(n => !n.IsRead) : baseQuery;
        var items = await query
            .OrderByDescending(n => n.CreatedAtUtc)
            .Skip((Math.Max(1, page) - 1) * Math.Clamp(pageSize, 1, 100))
            .Take(Math.Clamp(pageSize, 1, 100))
            .ToListAsync(ct);

        return (items, unreadCount);
    }

    public Task<AppNotification?> GetNotificationByIdAsync(Guid organizationId, Guid notificationId, CancellationToken ct = default) =>
        _db.AppNotifications.FirstOrDefaultAsync(n => n.OrganizationId == organizationId && n.Id == notificationId, ct);

    public async Task<IReadOnlyList<AppNotification>> GetUnreadNotificationsAsync(Guid organizationId, string? userId, CancellationToken ct = default) =>
        await _db.AppNotifications
            .Where(n => n.OrganizationId == organizationId && !n.IsRead && (n.UserId == null || (userId != null && n.UserId == userId)))
            .ToListAsync(ct);

    public async Task AddNotificationAsync(AppNotification notification, CancellationToken ct = default) =>
        await _db.AppNotifications.AddAsync(notification, ct);

    public Task<NumberingSequence?> GetNumberingSequenceAsync(Guid organizationId, string moduleKey, CancellationToken ct = default)
    {
        var normalized = moduleKey.Trim().ToUpperInvariant();
        return _db.NumberingSequences.FirstOrDefaultAsync(n => n.OrganizationId == organizationId && n.ModuleKey == normalized, ct);
    }

    public async Task AddNumberingSequenceAsync(NumberingSequence sequence, CancellationToken ct = default) =>
        await _db.NumberingSequences.AddAsync(sequence, ct);

    public Task<OrganizationSetting?> GetOrganizationSettingAsync(Guid organizationId, CancellationToken ct = default) =>
        _db.OrganizationSettings.FirstOrDefaultAsync(s => s.OrganizationId == organizationId, ct);

    public async Task AddOrganizationSettingAsync(OrganizationSetting setting, CancellationToken ct = default) =>
        await _db.OrganizationSettings.AddAsync(setting, ct);

    public async Task<IReadOnlyList<NotificationTemplate>> GetNotificationTemplatesAsync(Guid organizationId, CancellationToken ct = default) =>
        await _db.NotificationTemplates.AsNoTracking().Where(t => t.OrganizationId == organizationId).OrderBy(t => t.TemplateKey).ToListAsync(ct);

    public Task<NotificationTemplate?> GetNotificationTemplateByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default) =>
        _db.NotificationTemplates.FirstOrDefaultAsync(t => t.OrganizationId == organizationId && t.Id == id, ct);

    public Task<NotificationTemplate?> GetNotificationTemplateByKeyAsync(Guid organizationId, string templateKey, string channel, CancellationToken ct = default)
    {
        var key = templateKey.Trim().ToUpperInvariant();
        var ch = channel.Trim();
        return _db.NotificationTemplates.FirstOrDefaultAsync(t => t.OrganizationId == organizationId && t.TemplateKey == key && t.Channel == ch, ct);
    }

    public async Task AddNotificationTemplateAsync(NotificationTemplate template, CancellationToken ct = default) =>
        await _db.NotificationTemplates.AddAsync(template, ct);

    public async Task<IReadOnlyList<OrganizationApiKey>> GetApiKeysAsync(Guid organizationId, CancellationToken ct = default) =>
        await _db.OrganizationApiKeys.AsNoTracking().Where(k => k.OrganizationId == organizationId).OrderByDescending(k => k.CreatedAtUtc).ToListAsync(ct);

    public Task<OrganizationApiKey?> GetApiKeyByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default) =>
        _db.OrganizationApiKeys.FirstOrDefaultAsync(k => k.OrganizationId == organizationId && k.Id == id, ct);

    public async Task AddApiKeyAsync(OrganizationApiKey apiKey, CancellationToken ct = default) =>
        await _db.OrganizationApiKeys.AddAsync(apiKey, ct);

    public async Task<IReadOnlyList<OrganizationWebhook>> GetWebhooksAsync(Guid organizationId, CancellationToken ct = default) =>
        await _db.OrganizationWebhooks.AsNoTracking().Where(w => w.OrganizationId == organizationId).OrderByDescending(w => w.CreatedAtUtc).ToListAsync(ct);

    public Task<OrganizationWebhook?> GetWebhookByIdAsync(Guid organizationId, Guid id, CancellationToken ct = default) =>
        _db.OrganizationWebhooks.FirstOrDefaultAsync(w => w.OrganizationId == organizationId && w.Id == id, ct);

    public async Task AddWebhookAsync(OrganizationWebhook webhook, CancellationToken ct = default) =>
        await _db.OrganizationWebhooks.AddAsync(webhook, ct);

    public async Task<IReadOnlyList<UserSessionLog>> GetSessionLogsAsync(Guid organizationId, int take = 50, CancellationToken ct = default) =>
        await _db.UserSessionLogs.AsNoTracking().Where(s => s.OrganizationId == organizationId).OrderByDescending(s => s.LoggedInAtUtc).Take(Math.Clamp(take, 1, 100)).ToListAsync(ct);

    public async Task AddSessionLogAsync(UserSessionLog log, CancellationToken ct = default) =>
        await _db.UserSessionLogs.AddAsync(log, ct);

    public async Task<IReadOnlyList<EmailDeliveryLog>> GetEmailLogsAsync(Guid organizationId, int take = 50, CancellationToken ct = default) =>
        await _db.EmailDeliveryLogs.AsNoTracking().Where(e => e.OrganizationId == organizationId).OrderByDescending(e => e.SentAtUtc).Take(Math.Clamp(take, 1, 100)).ToListAsync(ct);

    public async Task AddEmailLogAsync(EmailDeliveryLog log, CancellationToken ct = default) =>
        await _db.EmailDeliveryLogs.AddAsync(log, ct);
}
