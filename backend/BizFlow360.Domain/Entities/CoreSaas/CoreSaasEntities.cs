using BizFlow360.Domain.Common;
using BizFlow360.Domain.Enums;

namespace BizFlow360.Domain.Entities.CoreSaas;

public sealed class SubscriptionPlan : AuditableEntity
{
    private SubscriptionPlan() { }

    public string Code { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public decimal MonthlyPrice { get; private set; }
    public decimal AnnualPrice { get; private set; }
    public int MaxUsers { get; private set; }
    public int MaxBranches { get; private set; }
    public string IncludedModulesCsv { get; private set; } = default!;
    public bool IsActive { get; private set; } = true;
    public int DisplayOrder { get; private set; }

    public static SubscriptionPlan Create(
        string code,
        string name,
        string? description,
        decimal monthlyPrice,
        decimal annualPrice,
        int maxUsers,
        int maxBranches,
        string includedModulesCsv,
        int displayOrder = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new SubscriptionPlan
        {
            Id = Guid.NewGuid(),
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Description = description?.Trim(),
            MonthlyPrice = monthlyPrice < 0 ? 0 : decimal.Round(monthlyPrice, 2),
            AnnualPrice = annualPrice < 0 ? 0 : decimal.Round(annualPrice, 2),
            MaxUsers = Math.Max(1, maxUsers),
            MaxBranches = Math.Max(1, maxBranches),
            IncludedModulesCsv = includedModulesCsv.Trim(),
            IsActive = true,
            DisplayOrder = displayOrder
        };
    }

    public IReadOnlyList<string> GetIncludedModules() =>
        IncludedModulesCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
}

public sealed class OrganizationSubscription : AuditableEntity, IOrganizationScoped
{
    private OrganizationSubscription() { }

    public Guid OrganizationId { get; private set; }
    public Guid PlanId { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public DateTime StartsAtUtc { get; private set; }
    public DateTime? EndsAtUtc { get; private set; }
    public DateTime? TrialEndsAtUtc { get; private set; }
    public bool AutoRenew { get; private set; }
    public string? ExternalReference { get; private set; }

    public SubscriptionPlan Plan { get; private set; } = default!;

    public static OrganizationSubscription Create(
        Guid organizationId,
        Guid planId,
        SubscriptionStatus status,
        DateTime startsAtUtc,
        DateTime? endsAtUtc = null,
        DateTime? trialEndsAtUtc = null,
        bool autoRenew = true,
        string? externalReference = null)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        if (planId == Guid.Empty) throw new ArgumentException("PlanId is required.", nameof(planId));

        return new OrganizationSubscription
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            PlanId = planId,
            Status = status,
            StartsAtUtc = startsAtUtc,
            EndsAtUtc = endsAtUtc,
            TrialEndsAtUtc = trialEndsAtUtc,
            AutoRenew = autoRenew,
            ExternalReference = externalReference?.Trim()
        };
    }

    public void SwitchPlan(Guid planId, SubscriptionStatus status, DateTime startsAtUtc, DateTime? endsAtUtc, bool autoRenew)
    {
        if (planId == Guid.Empty) throw new ArgumentException("PlanId is required.", nameof(planId));
        PlanId = planId;
        Status = status;
        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
        AutoRenew = autoRenew;
        SetUpdatedAt();
    }
}

public sealed class AuditLogEntry : AuditableEntity, IOrganizationScoped
{
    private AuditLogEntry() { }

    public Guid OrganizationId { get; private set; }
    public string UserId { get; private set; } = default!;
    public string? UserEmail { get; private set; }
    public string Action { get; private set; } = default!;
    public string EntityType { get; private set; } = default!;
    public string? EntityId { get; private set; }
    public string Summary { get; private set; } = default!;
    public DateTime TimestampUtc { get; private set; }

    public static AuditLogEntry Create(
        Guid organizationId,
        string userId,
        string? userEmail,
        string action,
        string entityType,
        string? entityId,
        string summary)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        ArgumentException.ThrowIfNullOrWhiteSpace(summary);

        return new AuditLogEntry
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            UserId = userId.Trim(),
            UserEmail = userEmail?.Trim(),
            Action = action.Trim(),
            EntityType = entityType.Trim(),
            EntityId = entityId?.Trim(),
            Summary = summary.Trim(),
            TimestampUtc = DateTime.UtcNow
        };
    }
}

public sealed class AppNotification : AuditableEntity, IOrganizationScoped
{
    private AppNotification() { }

    public Guid OrganizationId { get; private set; }
    public string? UserId { get; private set; }
    public string Title { get; private set; } = default!;
    public string Message { get; private set; } = default!;
    public NotificationCategory Category { get; private set; }
    public bool IsRead { get; private set; }
    public DateTime? ReadAtUtc { get; private set; }
    public string? LinkPath { get; private set; }

    public static AppNotification Create(
        Guid organizationId,
        string? userId,
        string title,
        string message,
        NotificationCategory category = NotificationCategory.Info,
        string? linkPath = null)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        return new AppNotification
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            UserId = string.IsNullOrWhiteSpace(userId) ? null : userId.Trim(),
            Title = title.Trim(),
            Message = message.Trim(),
            Category = category,
            IsRead = false,
            LinkPath = linkPath?.Trim()
        };
    }

    public void MarkRead()
    {
        if (!IsRead)
        {
            IsRead = true;
            ReadAtUtc = DateTime.UtcNow;
            SetUpdatedAt();
        }
    }
}

public sealed class NumberingSequence : AuditableEntity, IOrganizationScoped
{
    private NumberingSequence() { }

    public Guid OrganizationId { get; private set; }
    public string ModuleKey { get; private set; } = default!;
    public string Prefix { get; private set; } = default!;
    public int NextNumber { get; private set; }
    public int PaddingLength { get; private set; }

    public static NumberingSequence Create(Guid organizationId, string moduleKey, string prefix, int startNumber = 1, int paddingLength = 5)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(moduleKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        return new NumberingSequence
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            ModuleKey = moduleKey.Trim().ToUpperInvariant(),
            Prefix = prefix.Trim().ToUpperInvariant(),
            NextNumber = Math.Max(1, startNumber),
            PaddingLength = Math.Clamp(paddingLength, 3, 10)
        };
    }

    public string ConsumeNext()
    {
        var current = NextNumber;
        NextNumber = current + 1;
        SetUpdatedAt();
        return $"{Prefix}-{current.ToString().PadLeft(PaddingLength, '0')}";
    }
}

public sealed class OrganizationSetting : AuditableEntity, IOrganizationScoped
{
    private OrganizationSetting() { }

    public Guid OrganizationId { get; private set; }
    public string InvoicePrefix { get; private set; } = "INV";
    public int FiscalYearStartMonth { get; private set; } = 4;
    public bool AllowAutoNumbering { get; private set; } = true;
    public string? SmtpHost { get; private set; }
    public int? SmtpPort { get; private set; }
    public string? SmtpUsername { get; private set; }
    public string? SmtpPasswordProtected { get; private set; }
    public bool SmtpUseSsl { get; private set; } = true;
    public string? SenderName { get; private set; }
    public string? SenderEmail { get; private set; }
    public bool IsEmailConfigured { get; private set; }
    public string? SmsProvider { get; private set; }
    public bool IsSmsConfigured { get; private set; }
    public string? WhatsAppProvider { get; private set; }
    public bool IsWhatsAppConfigured { get; private set; }

    public static OrganizationSetting CreateDefault(Guid organizationId)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        return new OrganizationSetting
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId
        };
    }

    public void Update(
        string invoicePrefix,
        int fiscalYearStartMonth,
        bool allowAutoNumbering,
        string? smtpHost,
        int? smtpPort,
        string? smtpUsername,
        string? smtpPasswordProtected,
        bool smtpUseSsl,
        string? senderName,
        string? senderEmail,
        bool isEmailConfigured,
        string? smsProvider,
        bool isSmsConfigured,
        string? whatsAppProvider,
        bool isWhatsAppConfigured)
    {
        InvoicePrefix = string.IsNullOrWhiteSpace(invoicePrefix) ? "INV" : invoicePrefix.Trim().ToUpperInvariant();
        FiscalYearStartMonth = Math.Clamp(fiscalYearStartMonth, 1, 12);
        AllowAutoNumbering = allowAutoNumbering;
        SmtpHost = string.IsNullOrWhiteSpace(smtpHost) ? null : smtpHost.Trim();
        SmtpPort = smtpPort is > 0 and <= 65535 ? smtpPort : null;
        SmtpUsername = string.IsNullOrWhiteSpace(smtpUsername) ? null : smtpUsername.Trim();
        if (!string.IsNullOrWhiteSpace(smtpPasswordProtected))
            SmtpPasswordProtected = smtpPasswordProtected;
        SmtpUseSsl = smtpUseSsl;
        SenderName = string.IsNullOrWhiteSpace(senderName) ? null : senderName.Trim();
        SenderEmail = string.IsNullOrWhiteSpace(senderEmail) ? null : senderEmail.Trim();
        IsEmailConfigured = (isEmailConfigured || !string.IsNullOrWhiteSpace(SmtpHost)) && !string.IsNullOrWhiteSpace(SmtpHost) && !string.IsNullOrWhiteSpace(SenderEmail);
        SmsProvider = string.IsNullOrWhiteSpace(smsProvider) ? null : smsProvider.Trim();
        IsSmsConfigured = isSmsConfigured && !string.IsNullOrWhiteSpace(SmsProvider);
        WhatsAppProvider = string.IsNullOrWhiteSpace(whatsAppProvider) ? null : whatsAppProvider.Trim();
        IsWhatsAppConfigured = isWhatsAppConfigured && !string.IsNullOrWhiteSpace(WhatsAppProvider);
        SetUpdatedAt();
    }
}

public sealed class EmailDeliveryLog : AuditableEntity, IOrganizationScoped
{
    private EmailDeliveryLog() { }

    public Guid OrganizationId { get; private set; }
    public string RecipientEmail { get; private set; } = default!;
    public string Subject { get; private set; } = default!;
    public string BodyPreview { get; private set; } = default!;
    public string? AttachmentName { get; private set; }
    public string RelatedModule { get; private set; } = "CoreSaas";
    public string? RelatedEntityId { get; private set; }
    public string Status { get; private set; } = "Sent"; // Sent, Failed
    public string? ErrorMessage { get; private set; }
    public DateTime SentAtUtc { get; private set; }

    public static EmailDeliveryLog Create(
        Guid organizationId,
        string recipientEmail,
        string subject,
        string bodyPreview,
        string? attachmentName,
        string relatedModule,
        string? relatedEntityId,
        bool success,
        string? errorMessage = null)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);

        var preview = string.IsNullOrWhiteSpace(bodyPreview) ? string.Empty : bodyPreview.Trim();
        if (preview.Length > 500) preview = preview[..500];

        return new EmailDeliveryLog
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            RecipientEmail = recipientEmail.Trim(),
            Subject = subject.Trim(),
            BodyPreview = preview,
            AttachmentName = attachmentName?.Trim(),
            RelatedModule = string.IsNullOrWhiteSpace(relatedModule) ? "CoreSaas" : relatedModule.Trim(),
            RelatedEntityId = relatedEntityId?.Trim(),
            Status = success ? "Sent" : "Failed",
            ErrorMessage = errorMessage?.Trim(),
            SentAtUtc = DateTime.UtcNow
        };
    }
}

public sealed class NotificationTemplate : AuditableEntity, IOrganizationScoped
{
    private NotificationTemplate() { }

    public Guid OrganizationId { get; private set; }
    public string TemplateKey { get; private set; } = default!;
    public string Channel { get; private set; } = default!;
    public string Subject { get; private set; } = default!;
    public string BodyTemplate { get; private set; } = default!;
    public bool IsActive { get; private set; } = true;

    public static NotificationTemplate Create(Guid organizationId, string templateKey, string channel, string subject, string bodyTemplate)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(templateKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(channel);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(bodyTemplate);

        return new NotificationTemplate
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            TemplateKey = templateKey.Trim().ToUpperInvariant(),
            Channel = channel.Trim(),
            Subject = subject.Trim(),
            BodyTemplate = bodyTemplate.Trim(),
            IsActive = true
        };
    }

    public void Update(string subject, string bodyTemplate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(bodyTemplate);
        Subject = subject.Trim();
        BodyTemplate = bodyTemplate.Trim();
        SetUpdatedAt();
    }

    public void SetActive(bool active)
    {
        IsActive = active;
        SetUpdatedAt();
    }
}

public sealed class OrganizationApiKey : AuditableEntity, IOrganizationScoped
{
    private OrganizationApiKey() { }

    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string KeyPrefix { get; private set; } = default!;
    public string KeyHash { get; private set; } = default!;
    public string ScopesCsv { get; private set; } = default!;
    public bool IsActive { get; private set; } = true;
    public DateTime? ExpiresAtUtc { get; private set; }
    public DateTime? LastUsedAtUtc { get; private set; }

    public static OrganizationApiKey Create(Guid organizationId, string name, string keyPrefix, string keyHash, string scopesCsv, DateTime? expiresAtUtc = null)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyPrefix);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyHash);

        return new OrganizationApiKey
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = name.Trim(),
            KeyPrefix = keyPrefix.Trim(),
            KeyHash = keyHash.Trim(),
            ScopesCsv = string.IsNullOrWhiteSpace(scopesCsv) ? "read" : scopesCsv.Trim(),
            IsActive = true,
            ExpiresAtUtc = expiresAtUtc
        };
    }

    public void Revoke()
    {
        IsActive = false;
        SetUpdatedAt();
    }
}

public sealed class OrganizationWebhook : AuditableEntity, IOrganizationScoped
{
    private OrganizationWebhook() { }

    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = default!;
    public string TargetUrl { get; private set; } = default!;
    public string EventsCsv { get; private set; } = default!;
    public bool IsActive { get; private set; } = true;
    public DateTime? LastTriggeredAtUtc { get; private set; }

    public static OrganizationWebhook Create(Guid organizationId, string name, string targetUrl, string eventsCsv)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetUrl);

        return new OrganizationWebhook
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = name.Trim(),
            TargetUrl = targetUrl.Trim(),
            EventsCsv = string.IsNullOrWhiteSpace(eventsCsv) ? "invoice.created" : eventsCsv.Trim(),
            IsActive = true
        };
    }

    public void SetActive(bool active)
    {
        IsActive = active;
        SetUpdatedAt();
    }
}

public sealed class UserSessionLog : AuditableEntity, IOrganizationScoped
{
    private UserSessionLog() { }

    public Guid OrganizationId { get; private set; }
    public string UserId { get; private set; } = default!;
    public string UserEmail { get; private set; } = default!;
    public string IpAddress { get; private set; } = default!;
    public string UserAgent { get; private set; } = default!;
    public string Status { get; private set; } = "Active";
    public DateTime LoggedInAtUtc { get; private set; }

    public static UserSessionLog Create(Guid organizationId, string userId, string userEmail, string? ipAddress, string? userAgent)
    {
        if (organizationId == Guid.Empty) throw new ArgumentException("OrganizationId is required.", nameof(organizationId));
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        return new UserSessionLog
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            UserId = userId.Trim(),
            UserEmail = string.IsNullOrWhiteSpace(userEmail) ? "unknown" : userEmail.Trim(),
            IpAddress = string.IsNullOrWhiteSpace(ipAddress) ? "127.0.0.1" : ipAddress.Trim(),
            UserAgent = string.IsNullOrWhiteSpace(userAgent) ? "Unknown" : userAgent.Trim(),
            Status = "Active",
            LoggedInAtUtc = DateTime.UtcNow
        };
    }
}
