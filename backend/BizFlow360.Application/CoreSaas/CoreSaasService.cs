using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Application.Common.Models;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Entities.CoreSaas;
using BizFlow360.Domain.Enums;
using SubscriptionPlanEntity = BizFlow360.Domain.Entities.CoreSaas.SubscriptionPlan;

namespace BizFlow360.Application.CoreSaas;

public sealed class CoreSaasService : ICoreSaasService
{
    private readonly ICoreSaasRepository _repo;
    private readonly ICurrentOrganizationService _orgService;
    private readonly IIdentityService _identityService;
    private readonly IUnitOfWork _uow;
    private readonly IEmailSenderService? _emailSender;
    private readonly ISecretProtector? _secretProtector;

    public CoreSaasService(
        ICoreSaasRepository repo,
        ICurrentOrganizationService orgService,
        IIdentityService identityService,
        IUnitOfWork uow,
        IEmailSenderService? emailSender = null,
        ISecretProtector? secretProtector = null)
    {
        _repo = repo;
        _orgService = orgService;
        _identityService = identityService;
        _uow = uow;
        _emailSender = emailSender;
        _secretProtector = secretProtector;
    }

    private (Guid OrgId, string UserId) RequireOrgContext()
    {
        var orgId = _orgService.GetCurrentOrganizationId();
        return (orgId, "org-user");
    }

    public async Task<IReadOnlyList<BranchDto>> GetBranchesAsync(string? search, bool includeInactive, CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var items = await _repo.GetBranchesAsync(orgId, search, includeInactive, ct);
        return items.Select(MapBranch).ToList();
    }

    public async Task<BranchDto> CreateBranchAsync(SaveBranchRequest request, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        if (string.IsNullOrWhiteSpace(request.Name)) throw new BusinessRuleException("BranchNameRequired", "Branch name is required.");
        if (string.IsNullOrWhiteSpace(request.BranchCode)) throw new BusinessRuleException("BranchCodeRequired", "Branch code is required.");

        if (await _repo.BranchCodeExistsAsync(orgId, request.BranchCode, null, ct))
            throw new BusinessRuleException("DuplicateBranchCode", $"Branch code '{request.BranchCode.Trim().ToUpperInvariant()}' already exists in this organization.");

        var sub = await _repo.GetSubscriptionByOrgAsync(orgId, ct);
        if (sub is not null)
        {
            var activeBranches = (await _repo.GetBranchesAsync(orgId, null, false, ct)).Count;
            if (activeBranches >= sub.Plan.MaxBranches)
                throw new BusinessRuleException("BranchLimitReached", $"Active branch limit ({sub.Plan.MaxBranches}) reached for plan {sub.Plan.Name}.");
        }

        if (request.IsMainBranch)
        {
            var existing = await _repo.GetBranchesAsync(orgId, null, true, ct);
            foreach (var b in existing.Where(x => x.IsMainBranch))
            {
                var tracked = await _repo.GetBranchByIdAsync(orgId, b.Id, ct);
                tracked?.SetMainBranch(false);
            }
        }

        var branch = Branch.Create(orgId, request.Name, request.BranchCode, request.IsMainBranch, request.Address, request.PhoneNumber, request.Email);
        await _repo.AddBranchAsync(branch, ct);
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, "Create", "Branch", branch.Id.ToString(), $"Created branch {branch.Name} ({branch.BranchCode})"), ct);
        await _uow.SaveChangesAsync(ct);

        return MapBranch(branch);
    }

    public async Task<BranchDto> UpdateBranchAsync(Guid branchId, SaveBranchRequest request, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        var branch = await _repo.GetBranchByIdAsync(orgId, branchId, ct)
            ?? throw new NotFoundException(nameof(Branch), branchId);

        if (string.IsNullOrWhiteSpace(request.Name)) throw new BusinessRuleException("BranchNameRequired", "Branch name is required.");

        branch.UpdateDetails(request.Name, request.Address, request.PhoneNumber, request.Email);
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, "Update", "Branch", branch.Id.ToString(), $"Updated branch {branch.Name}"), ct);
        await _uow.SaveChangesAsync(ct);

        return MapBranch(branch);
    }

    public async Task<BranchDto> SetBranchStatusAsync(Guid branchId, bool isActive, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        var branch = await _repo.GetBranchByIdAsync(orgId, branchId, ct)
            ?? throw new NotFoundException(nameof(Branch), branchId);

        if (!isActive && branch.IsMainBranch)
            throw new BusinessRuleException("MainBranchCannotDeactivate", "The main headquarters branch cannot be deactivated.");

        branch.SetStatus(isActive ? BranchStatus.Active : BranchStatus.Inactive);
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, isActive ? "Activate" : "Deactivate", "Branch", branch.Id.ToString(), $"{(isActive ? "Activated" : "Deactivated")} branch {branch.Name}"), ct);
        await _uow.SaveChangesAsync(ct);

        return MapBranch(branch);
    }

    public async Task<BranchDto> SetMainBranchAsync(Guid branchId, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        var target = await _repo.GetBranchByIdAsync(orgId, branchId, ct)
            ?? throw new NotFoundException(nameof(Branch), branchId);

        if (target.Status != BranchStatus.Active)
            throw new BusinessRuleException("InactiveMainBranch", "Only an active branch can be set as the main branch.");

        var all = await _repo.GetBranchesAsync(orgId, null, true, ct);
        foreach (var b in all.Where(x => x.IsMainBranch && x.Id != branchId))
        {
            var tracked = await _repo.GetBranchByIdAsync(orgId, b.Id, ct);
            tracked?.SetMainBranch(false);
        }

        target.SetMainBranch(true);
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, "SetMain", "Branch", target.Id.ToString(), $"Set {target.Name} as main branch"), ct);
        await _uow.SaveChangesAsync(ct);

        return MapBranch(target);
    }

    public async Task<OrganizationProfileDto> GetOrganizationProfileAsync(CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var org = await _repo.GetOrganizationByIdAsync(orgId, ct)
            ?? throw new NotFoundException(nameof(Organization), orgId);
        return MapOrg(org);
    }

    public async Task<OrganizationProfileDto> UpdateOrganizationProfileAsync(UpdateOrganizationProfileRequest request, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        var org = await _repo.GetOrganizationByIdAsync(orgId, ct)
            ?? throw new NotFoundException(nameof(Organization), orgId);

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BusinessRuleException("OrgNameRequired", "Organization name is required.");

        org.UpdateProfile(request.Name, request.Email, request.PhoneNumber, request.TaxNumber, null);
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, "Update", "Organization", org.Id.ToString(), $"Updated organization profile {org.Name}"), ct);
        await _uow.SaveChangesAsync(ct);

        return MapOrg(org);
    }

    public async Task<IReadOnlyList<OrganizationMemberDto>> GetMembersAsync(CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var members = await _repo.GetMembersAsync(orgId, ct);
        var users = await _identityService.GetUsersByIdsAsync(members.Select(m => m.UserId), ct);

        return members.Select(m =>
        {
            users.TryGetValue(m.UserId, out var u);
            var fullName = u is not null ? $"{u.FirstName} {u.LastName}".Trim() : m.UserId;
            return new OrganizationMemberDto(m.Id, m.UserId, fullName, u?.Email ?? m.UserId, m.Role, m.IsActive, m.JoinedAtUtc);
        }).ToList();
    }

    public async Task<OrganizationMemberDto> InviteMemberAsync(InviteMemberRequest request, CancellationToken ct = default)
    {
        var (orgId, actorUserId) = RequireOrgContext();
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new BusinessRuleException("EmailRequired", "Member email is required.");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var user = await _identityService.GetUserByEmailAsync(normalizedEmail, ct);
        if (user is null)
        {
            var password = string.IsNullOrWhiteSpace(request.InitialPassword) ? "BizFlow@123" : request.InitialPassword.Trim();
            var (succeeded, userId, errors) = await _identityService.CreateUserAsync(
                string.IsNullOrWhiteSpace(request.FirstName) ? "Team" : request.FirstName,
                string.IsNullOrWhiteSpace(request.LastName) ? "Member" : request.LastName,
                normalizedEmail,
                password,
                ct);

            if (!succeeded || string.IsNullOrWhiteSpace(userId))
                throw new BusinessRuleException("CreateUserFailed", string.Join("; ", errors));

            user = await _identityService.GetUserByIdAsync(userId, ct)
                ?? throw new BusinessRuleException("UserLookupFailed", "Created user could not be loaded.");
        }

        var existingMembers = await _repo.GetMembersAsync(orgId, ct);
        if (existingMembers.Any(m => m.UserId == user.Id))
            throw new BusinessRuleException("DuplicateMember", $"'{normalizedEmail}' is already a member of this organization.");

        var member = OrganizationMember.Create(orgId, user.Id, request.Role);
        await _repo.AddMemberAsync(member, ct);
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, actorUserId, null, "Invite", "OrganizationMember", member.Id.ToString(), $"Added {normalizedEmail} as {request.Role}"), ct);
        await _repo.AddNotificationAsync(AppNotification.Create(orgId, user.Id, "Welcome to Workspace", $"You have been added with role {request.Role}.", NotificationCategory.Success, "/settings"), ct);
        await _uow.SaveChangesAsync(ct);

        return new OrganizationMemberDto(member.Id, user.Id, $"{user.FirstName} {user.LastName}".Trim(), user.Email, member.Role, member.IsActive, member.JoinedAtUtc);
    }

    public async Task<OrganizationMemberDto> UpdateMemberRoleAsync(Guid memberId, UpdateMemberRoleRequest request, CancellationToken ct = default)
    {
        var (orgId, actorUserId) = RequireOrgContext();
        var member = await _repo.GetMemberByIdAsync(orgId, memberId, ct)
            ?? throw new NotFoundException(nameof(OrganizationMember), memberId);

        member.ChangeRole(request.Role);
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, actorUserId, null, "ChangeRole", "OrganizationMember", member.Id.ToString(), $"Changed member role to {request.Role}"), ct);
        await _uow.SaveChangesAsync(ct);

        var user = await _identityService.GetUserByIdAsync(member.UserId, ct);
        var fullName = user is not null ? $"{user.FirstName} {user.LastName}".Trim() : member.UserId;
        return new OrganizationMemberDto(member.Id, member.UserId, fullName, user?.Email ?? member.UserId, member.Role, member.IsActive, member.JoinedAtUtc);
    }

    public async Task<OrganizationMemberDto> SetMemberStatusAsync(Guid memberId, bool isActive, CancellationToken ct = default)
    {
        var (orgId, actorUserId) = RequireOrgContext();
        var member = await _repo.GetMemberByIdAsync(orgId, memberId, ct)
            ?? throw new NotFoundException(nameof(OrganizationMember), memberId);

        if (isActive) member.Activate(); else member.Deactivate();
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, actorUserId, null, isActive ? "Activate" : "Deactivate", "OrganizationMember", member.Id.ToString(), $"{(isActive ? "Activated" : "Deactivated")} member"), ct);
        await _uow.SaveChangesAsync(ct);

        var user = await _identityService.GetUserByIdAsync(member.UserId, ct);
        var fullName = user is not null ? $"{user.FirstName} {user.LastName}".Trim() : member.UserId;
        return new OrganizationMemberDto(member.Id, member.UserId, fullName, user?.Email ?? member.UserId, member.Role, member.IsActive, member.JoinedAtUtc);
    }

    public IReadOnlyList<RolePermissionItemDto> GetRolePermissions() =>
    [
        new(MemberRole.Owner, "Owner", ["org.manage", "branches.manage", "members.manage", "billing.manage", "audit.read", "modules.all"]),
        new(MemberRole.Admin, "Admin", ["org.manage", "branches.manage", "members.manage", "audit.read", "modules.all"]),
        new(MemberRole.Manager, "Manager", ["branches.read", "modules.write", "reports.read", "approvals.manage"]),
        new(MemberRole.Staff, "Staff", ["modules.write", "customers.manage", "invoices.create"]),
        new(MemberRole.Technician, "Technician", ["garage.jobs.update", "appointments.view", "tasks.update"]),
        new(MemberRole.Viewer, "Viewer", ["modules.read", "reports.read"])
    ];

    private async Task<IReadOnlyList<SubscriptionPlanEntity>> EnsureSeedPlansAsync(CancellationToken ct)
    {
        var plans = await _repo.GetActivePlansAsync(ct);
        if (plans.Count > 0) return plans;

        var defaults = new[]
        {
            SubscriptionPlanEntity.Create("STARTER", "Starter", "Essential core workspace for small teams.", 29m, 290m, 5, 2, "Garage,Tuition,CRM,Appointments,Documents", 1),
            SubscriptionPlanEntity.Create("GROWTH", "Growth", "Full operations suite with Inventory, Purchase, Sales & HR.", 79m, 790m, 25, 10, "Garage,Tuition,Inventory,Purchase,Sales,CRM,Appointments,HR,Projects,Documents", 2),
            SubscriptionPlanEntity.Create("ENTERPRISE", "Enterprise", "Complete BizFlow360 ERP with Double-Entry Accounting & unlimited scale.", 199m, 1990m, 250, 50, "Garage,Tuition,Inventory,Purchase,Sales,CRM,Appointments,Accounting,HR,Projects,Documents", 3)
        };
        await _repo.AddPlansAsync(defaults, ct);
        await _uow.SaveChangesAsync(ct);
        return defaults;
    }

    public async Task<IReadOnlyList<SubscriptionPlanDto>> GetPlansAsync(CancellationToken ct = default)
    {
        var plans = await EnsureSeedPlansAsync(ct);
        return plans.Select(p => new SubscriptionPlanDto(
            p.Id, p.Code, p.Name, p.Description, p.MonthlyPrice, p.AnnualPrice, p.MaxUsers, p.MaxBranches, p.GetIncludedModules())).ToList();
    }

    public async Task<OrganizationSubscriptionDto> GetSubscriptionAsync(CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var plans = await EnsureSeedPlansAsync(ct);
        var sub = await _repo.GetSubscriptionByOrgAsync(orgId, ct);
        if (sub is null)
        {
            var enterprise = plans.FirstOrDefault(p => p.Code == "ENTERPRISE") ?? plans[^1];
            sub = OrganizationSubscription.Create(orgId, enterprise.Id, SubscriptionStatus.Trial, DateTime.UtcNow, null, DateTime.UtcNow.AddDays(30));
            await _repo.AddSubscriptionAsync(sub, ct);
            await _uow.SaveChangesAsync(ct);
            sub = await _repo.GetSubscriptionByOrgAsync(orgId, ct) ?? sub;
        }

        var plan = sub.Plan ?? plans.First(p => p.Id == sub.PlanId);
        return new OrganizationSubscriptionDto(
            sub.Id, sub.PlanId, plan.Code, plan.Name, sub.Status.ToString(),
            sub.StartsAtUtc, sub.EndsAtUtc, sub.TrialEndsAtUtc, sub.AutoRenew, plan.GetIncludedModules());
    }

    public async Task<OrganizationSubscriptionDto> SelectPlanAsync(SelectPlanRequest request, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        await EnsureSeedPlansAsync(ct);
        var plan = await _repo.GetPlanByIdAsync(request.PlanId, ct)
            ?? throw new NotFoundException(nameof(SubscriptionPlanEntity), request.PlanId);

        var sub = await _repo.GetSubscriptionByOrgAsync(orgId, ct);
        var now = DateTime.UtcNow;
        if (sub is null)
        {
            sub = OrganizationSubscription.Create(orgId, plan.Id, SubscriptionStatus.Active, now, now.AddMonths(1), null, request.AutoRenew);
            await _repo.AddSubscriptionAsync(sub, ct);
        }
        else
        {
            sub.SwitchPlan(plan.Id, SubscriptionStatus.Active, now, now.AddMonths(1), request.AutoRenew);
        }

        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, "SwitchPlan", "OrganizationSubscription", sub.Id.ToString(), $"Switched subscription plan to {plan.Name}"), ct);
        await _uow.SaveChangesAsync(ct);

        return new OrganizationSubscriptionDto(
            sub.Id, plan.Id, plan.Code, plan.Name, sub.Status.ToString(),
            sub.StartsAtUtc, sub.EndsAtUtc, sub.TrialEndsAtUtc, sub.AutoRenew, plan.GetIncludedModules());
    }

    public async Task<IReadOnlyList<string>> GetEntitlementsAsync(CancellationToken ct = default)
    {
        var sub = await GetSubscriptionAsync(ct);
        return sub.IncludedModules;
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(string? search, string? entityType, int page, int pageSize, CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var (items, total) = await _repo.GetAuditLogsAsync(orgId, search, entityType, page, pageSize, ct);
        var dtos = items.Select(a => new AuditLogDto(a.Id, a.UserId, a.UserEmail, a.Action, a.EntityType, a.EntityId, a.Summary, a.TimestampUtc)).ToList();
        return PagedResult<AuditLogDto>.Create(dtos, total, Math.Max(1, page), Math.Clamp(pageSize, 1, 100));
    }

    public async Task RecordAuditAsync(string action, string entityType, string? entityId, string summary, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, action, entityType, entityId, summary), ct);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<(IReadOnlyList<AppNotificationDto> Items, int UnreadCount)> GetNotificationsAsync(bool unreadOnly, int page, int pageSize, string? currentUserId = null, CancellationToken ct = default)
    {
        var (orgId, fallbackUserId) = RequireOrgContext();
        var effectiveUserId = string.IsNullOrWhiteSpace(currentUserId) ? fallbackUserId : currentUserId;
        var (items, unreadCount) = await _repo.GetNotificationsAsync(orgId, effectiveUserId, unreadOnly, page, pageSize, ct);
        var dtos = items.Select(n => new AppNotificationDto(n.Id, n.Title, n.Message, n.Category.ToString(), n.IsRead, n.ReadAtUtc, n.LinkPath, n.CreatedAtUtc)).ToList();
        return (dtos, unreadCount);
    }

    public async Task MarkNotificationReadAsync(Guid notificationId, CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var notification = await _repo.GetNotificationByIdAsync(orgId, notificationId, ct)
            ?? throw new NotFoundException(nameof(AppNotification), notificationId);
        notification.MarkRead();
        await _uow.SaveChangesAsync(ct);
    }

    public async Task MarkAllNotificationsReadAsync(CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        var items = await _repo.GetUnreadNotificationsAsync(orgId, userId, ct);
        foreach (var item in items) item.MarkRead();
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<string> GetNextSequenceAsync(string moduleKey, string defaultPrefix, CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var seq = await _repo.GetNumberingSequenceAsync(orgId, moduleKey, ct);
        if (seq is null)
        {
            seq = NumberingSequence.Create(orgId, moduleKey, defaultPrefix);
            await _repo.AddNumberingSequenceAsync(seq, ct);
        }

        var next = seq.ConsumeNext();
        await _uow.SaveChangesAsync(ct);
        return next;
    }

    public async Task<OrganizationSettingDto> GetOrganizationSettingAsync(CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var setting = await _repo.GetOrganizationSettingAsync(orgId, ct);
        if (setting is null)
        {
            setting = OrganizationSetting.CreateDefault(orgId);
            await _repo.AddOrganizationSettingAsync(setting, ct);
            await _uow.SaveChangesAsync(ct);
        }
        return MapSetting(setting);
    }

    public async Task<OrganizationSettingDto> SaveOrganizationSettingAsync(SaveOrganizationSettingRequest request, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        var setting = await _repo.GetOrganizationSettingAsync(orgId, ct);
        if (setting is null)
        {
            setting = OrganizationSetting.CreateDefault(orgId);
            await _repo.AddOrganizationSettingAsync(setting, ct);
        }
        var protectedPassword = !string.IsNullOrWhiteSpace(request.SmtpPassword)
            ? (_secretProtector is not null ? _secretProtector.Protect(request.SmtpPassword) : request.SmtpPassword)
            : null;

        setting.Update(
            request.InvoicePrefix,
            request.FiscalYearStartMonth,
            request.AllowAutoNumbering,
            request.SmtpHost,
            request.SmtpPort,
            request.SmtpUsername,
            protectedPassword,
            request.SmtpUseSsl,
            request.SenderName,
            request.SenderEmail,
            request.IsEmailConfigured,
            request.SmsProvider,
            request.IsSmsConfigured,
            request.WhatsAppProvider,
            request.IsWhatsAppConfigured);

        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, "Update", "OrganizationSetting", setting.Id.ToString(), "Updated organization settings & communication configuration"), ct);
        await _uow.SaveChangesAsync(ct);
        return MapSetting(setting);
    }

    public async Task<IReadOnlyList<NotificationTemplateDto>> GetNotificationTemplatesAsync(CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var list = await _repo.GetNotificationTemplatesAsync(orgId, ct);
        return list.Select(t => new NotificationTemplateDto(t.Id, t.TemplateKey, t.Channel, t.Subject, t.BodyTemplate, t.IsActive)).ToList();
    }

    public async Task<NotificationTemplateDto> SaveNotificationTemplateAsync(SaveNotificationTemplateRequest request, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        if (string.IsNullOrWhiteSpace(request.TemplateKey)) throw new BusinessRuleException("TemplateKeyRequired", "Template key is required.");
        if (string.IsNullOrWhiteSpace(request.Channel)) throw new BusinessRuleException("ChannelRequired", "Channel is required.");
        if (string.IsNullOrWhiteSpace(request.Subject)) throw new BusinessRuleException("SubjectRequired", "Subject is required.");
        if (string.IsNullOrWhiteSpace(request.BodyTemplate)) throw new BusinessRuleException("BodyRequired", "Body template is required.");

        var existing = await _repo.GetNotificationTemplateByKeyAsync(orgId, request.TemplateKey, request.Channel, ct);
        if (existing is null)
        {
            existing = NotificationTemplate.Create(orgId, request.TemplateKey, request.Channel, request.Subject, request.BodyTemplate);
            await _repo.AddNotificationTemplateAsync(existing, ct);
        }
        else
        {
            existing.Update(request.Subject, request.BodyTemplate);
        }

        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, "Save", "NotificationTemplate", existing.Id.ToString(), $"Saved template {existing.TemplateKey} ({existing.Channel})"), ct);
        await _uow.SaveChangesAsync(ct);
        return new NotificationTemplateDto(existing.Id, existing.TemplateKey, existing.Channel, existing.Subject, existing.BodyTemplate, existing.IsActive);
    }

    public async Task<NotificationTemplateDto> SetNotificationTemplateStatusAsync(Guid id, bool active, CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var tpl = await _repo.GetNotificationTemplateByIdAsync(orgId, id, ct)
            ?? throw new NotFoundException(nameof(NotificationTemplate), id);
        tpl.SetActive(active);
        await _uow.SaveChangesAsync(ct);
        return new NotificationTemplateDto(tpl.Id, tpl.TemplateKey, tpl.Channel, tpl.Subject, tpl.BodyTemplate, tpl.IsActive);
    }

    public async Task<IReadOnlyList<OrganizationApiKeyDto>> GetApiKeysAsync(CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var keys = await _repo.GetApiKeysAsync(orgId, ct);
        return keys.Select(k => new OrganizationApiKeyDto(k.Id, k.Name, k.KeyPrefix, k.ScopesCsv, k.IsActive, k.ExpiresAtUtc, k.LastUsedAtUtc, k.CreatedAtUtc)).ToList();
    }

    public async Task<CreatedApiKeyResponse> CreateApiKeyAsync(CreateApiKeyRequest request, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        if (string.IsNullOrWhiteSpace(request.Name)) throw new BusinessRuleException("ApiKeyNameRequired", "API key name is required.");

        var rawSecret = $"bf360_{Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(20)).ToLowerInvariant()}";
        var prefix = rawSecret[..14];
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(rawSecret)));

        var entity = OrganizationApiKey.Create(orgId, request.Name, prefix, hash, request.ScopesCsv, request.ExpiresAtUtc);
        await _repo.AddApiKeyAsync(entity, ct);
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, "Create", "OrganizationApiKey", entity.Id.ToString(), $"Created API key {entity.Name} ({entity.KeyPrefix}...)"), ct);
        await _uow.SaveChangesAsync(ct);

        var dto = new OrganizationApiKeyDto(entity.Id, entity.Name, entity.KeyPrefix, entity.ScopesCsv, entity.IsActive, entity.ExpiresAtUtc, entity.LastUsedAtUtc, entity.CreatedAtUtc);
        return new CreatedApiKeyResponse(dto, rawSecret);
    }

    public async Task RevokeApiKeyAsync(Guid id, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        var key = await _repo.GetApiKeyByIdAsync(orgId, id, ct)
            ?? throw new NotFoundException(nameof(OrganizationApiKey), id);
        key.Revoke();
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, "Revoke", "OrganizationApiKey", key.Id.ToString(), $"Revoked API key {key.Name}"), ct);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<OrganizationWebhookDto>> GetWebhooksAsync(CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var list = await _repo.GetWebhooksAsync(orgId, ct);
        return list.Select(w => new OrganizationWebhookDto(w.Id, w.Name, w.TargetUrl, w.EventsCsv, w.IsActive, w.LastTriggeredAtUtc, w.CreatedAtUtc)).ToList();
    }

    public async Task<OrganizationWebhookDto> CreateWebhookAsync(CreateWebhookRequest request, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        if (string.IsNullOrWhiteSpace(request.Name)) throw new BusinessRuleException("WebhookNameRequired", "Webhook name is required.");
        if (!Uri.TryCreate(request.TargetUrl, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            throw new BusinessRuleException("InvalidWebhookUrl", "Webhook target URL must be a valid HTTP/HTTPS URL.");

        var webhook = OrganizationWebhook.Create(orgId, request.Name, request.TargetUrl, request.EventsCsv);
        await _repo.AddWebhookAsync(webhook, ct);
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(orgId, userId, null, "Create", "OrganizationWebhook", webhook.Id.ToString(), $"Created webhook {webhook.Name}"), ct);
        await _uow.SaveChangesAsync(ct);

        return new OrganizationWebhookDto(webhook.Id, webhook.Name, webhook.TargetUrl, webhook.EventsCsv, webhook.IsActive, webhook.LastTriggeredAtUtc, webhook.CreatedAtUtc);
    }

    public async Task<OrganizationWebhookDto> SetWebhookStatusAsync(Guid id, bool active, CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var webhook = await _repo.GetWebhookByIdAsync(orgId, id, ct)
            ?? throw new NotFoundException(nameof(OrganizationWebhook), id);
        webhook.SetActive(active);
        await _uow.SaveChangesAsync(ct);
        return new OrganizationWebhookDto(webhook.Id, webhook.Name, webhook.TargetUrl, webhook.EventsCsv, webhook.IsActive, webhook.LastTriggeredAtUtc, webhook.CreatedAtUtc);
    }

    public async Task<OrganizationUsageDto> GetUsageSummaryAsync(CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var sub = await GetSubscriptionAsync(ct);
        var plan = await _repo.GetPlanByIdAsync(sub.PlanId, ct);
        var members = await _repo.GetMembersAsync(orgId, ct);
        var branches = await _repo.GetBranchesAsync(orgId, null, false, ct);
        int? trialDays = sub.TrialEndsAtUtc.HasValue
            ? Math.Max(0, (int)Math.Ceiling((sub.TrialEndsAtUtc.Value - DateTime.UtcNow).TotalDays))
            : null;

        return new OrganizationUsageDto(
            sub.PlanName,
            sub.Status,
            members.Count(m => m.IsActive),
            plan?.MaxUsers ?? 5,
            branches.Count,
            plan?.MaxBranches ?? 2,
            trialDays);
    }

    public async Task<IReadOnlyList<UserSessionLogDto>> GetSessionLogsAsync(CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var logs = await _repo.GetSessionLogsAsync(orgId, 50, ct);
        return logs.Select(s => new UserSessionLogDto(s.Id, s.UserId, s.UserEmail, s.IpAddress, s.UserAgent, s.Status, s.LoggedInAtUtc)).ToList();
    }

    public async Task<EmailDeliveryLogDto> SendTestEmailAsync(SendTestEmailRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.ToEmail))
            throw new BusinessRuleException("RecipientRequired", "Recipient email address is required.");

        return await SendOrganizationEmailAsync(new SendOrganizationEmailRequest(
            request.ToEmail,
            "BizFlow360 SMTP Test Email",
            "This is a test email sent from BizFlow360 Workspace Administration to verify your SMTP configuration.",
            "CoreSaas",
            null), ct);
    }

    public async Task<EmailDeliveryLogDto> SendOrganizationEmailAsync(SendOrganizationEmailRequest request, CancellationToken ct = default)
    {
        var (orgId, userId) = RequireOrgContext();
        if (string.IsNullOrWhiteSpace(request.ToEmail))
            throw new BusinessRuleException("RecipientRequired", "Recipient email address is required.");
        if (string.IsNullOrWhiteSpace(request.Subject))
            throw new BusinessRuleException("SubjectRequired", "Email subject is required.");

        var setting = await _repo.GetOrganizationSettingAsync(orgId, ct);
        if (setting is null || !setting.IsEmailConfigured || string.IsNullOrWhiteSpace(setting.SmtpHost) || string.IsNullOrWhiteSpace(setting.SenderEmail))
            throw new BusinessRuleException("SmtpNotConfigured", "SMTP is not configured. Please configure SMTP Host and Sender Email in Workspace Administration -> Settings & Comms.");

        if (_emailSender is null)
            throw new BusinessRuleException("EmailServiceUnavailable", "Email delivery service is not registered.");

        string? plainPassword = null;
        if (!string.IsNullOrWhiteSpace(setting.SmtpPasswordProtected))
        {
            plainPassword = _secretProtector is not null
                ? _secretProtector.Unprotect(setting.SmtpPasswordProtected)
                : setting.SmtpPasswordProtected;
        }

        var attachment = request.AttachmentBytes is not null && !string.IsNullOrWhiteSpace(request.AttachmentFileName)
            ? new SmtpAttachment(request.AttachmentFileName, request.AttachmentContentType ?? "application/octet-stream", request.AttachmentBytes)
            : null;

        bool sent = false;
        string? errorMsg = null;
        try
        {
            await _emailSender.SendAsync(new SmtpSendRequest(
                setting.SmtpHost,
                setting.SmtpPort ?? 587,
                setting.SmtpUseSsl,
                setting.SmtpUsername,
                plainPassword,
                setting.SenderEmail,
                setting.SenderName,
                request.ToEmail.Trim(),
                request.Subject.Trim(),
                request.BodyText ?? string.Empty,
                attachment), ct);
            sent = true;
        }
        catch (Exception ex)
        {
            errorMsg = ex.Message;
        }

        var log = EmailDeliveryLog.Create(
            orgId,
            request.ToEmail,
            request.Subject,
            request.BodyText ?? string.Empty,
            request.AttachmentFileName,
            request.RelatedModule,
            request.RelatedEntityId,
            sent,
            errorMsg);

        await _repo.AddEmailLogAsync(log, ct);
        await _repo.AddAuditLogAsync(AuditLogEntry.Create(
            orgId, userId, null, sent ? "EmailSent" : "EmailFailed", request.RelatedModule, request.RelatedEntityId,
            $"{(sent ? "Sent" : "Failed")} email '{request.Subject}' to {request.ToEmail}"), ct);
        await _uow.SaveChangesAsync(ct);

        if (!sent)
            throw new BusinessRuleException("EmailSendFailed", $"Failed to send email: {errorMsg}");

        return MapEmailLog(log);
    }

    public async Task<IReadOnlyList<EmailDeliveryLogDto>> GetEmailLogsAsync(CancellationToken ct = default)
    {
        var (orgId, _) = RequireOrgContext();
        var logs = await _repo.GetEmailLogsAsync(orgId, 50, ct);
        return logs.Select(MapEmailLog).ToList();
    }

    private static EmailDeliveryLogDto MapEmailLog(EmailDeliveryLog e) =>
        new(e.Id, e.RecipientEmail, e.Subject, e.BodyPreview, e.AttachmentName, e.RelatedModule, e.RelatedEntityId, e.Status, e.ErrorMessage, e.SentAtUtc);

    private static OrganizationSettingDto MapSetting(OrganizationSetting s) =>
        new(
            s.InvoicePrefix,
            s.FiscalYearStartMonth,
            s.AllowAutoNumbering,
            s.SmtpHost,
            s.SmtpPort,
            s.SmtpUsername,
            !string.IsNullOrWhiteSpace(s.SmtpPasswordProtected),
            s.SmtpUseSsl,
            s.SenderName,
            s.SenderEmail,
            s.IsEmailConfigured,
            s.SmsProvider,
            s.IsSmsConfigured,
            s.WhatsAppProvider,
            s.IsWhatsAppConfigured);

    private static BranchDto MapBranch(Branch b) =>
        new(b.Id, b.OrganizationId, b.Name, b.BranchCode, b.Status.ToString(), b.IsMainBranch, b.Address, b.PhoneNumber, b.Email, b.CreatedAtUtc);

    private static OrganizationProfileDto MapOrg(Organization o) =>
        new(o.Id, o.Name, o.Slug, o.BusinessType, o.Status.ToString(), o.Email, o.PhoneNumber, o.TaxNumber, o.Currency, o.TimeZone);
}
