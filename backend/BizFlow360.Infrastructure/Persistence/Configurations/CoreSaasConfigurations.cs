using BizFlow360.Domain.Entities.CoreSaas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BizFlow360.Infrastructure.Persistence.Configurations;

public sealed class SubscriptionPlanConfiguration : IEntityTypeConfiguration<SubscriptionPlan>
{
    public void Configure(EntityTypeBuilder<SubscriptionPlan> builder)
    {
        builder.ToTable("SubscriptionPlans");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.MonthlyPrice).HasPrecision(18, 2);
        builder.Property(x => x.AnnualPrice).HasPrecision(18, 2);
        builder.Property(x => x.IncludedModulesCsv).IsRequired().HasMaxLength(500);
        builder.HasIndex(x => x.Code).IsUnique();
    }
}

public sealed class OrganizationSubscriptionConfiguration : IEntityTypeConfiguration<OrganizationSubscription>
{
    public void Configure(EntityTypeBuilder<OrganizationSubscription> builder)
    {
        builder.ToTable("OrganizationSubscriptions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.ExternalReference).HasMaxLength(150);

        builder.HasOne(x => x.Plan)
            .WithMany()
            .HasForeignKey(x => x.PlanId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.OrganizationId).HasDatabaseName("IX_OrganizationSubscriptions_OrgId");
    }
}

public sealed class AuditLogEntryConfiguration : IEntityTypeConfiguration<AuditLogEntry>
{
    public void Configure(EntityTypeBuilder<AuditLogEntry> builder)
    {
        builder.ToTable("AuditLogEntries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UserId).IsRequired().HasMaxLength(100);
        builder.Property(x => x.UserEmail).HasMaxLength(256);
        builder.Property(x => x.Action).IsRequired().HasMaxLength(80);
        builder.Property(x => x.EntityType).IsRequired().HasMaxLength(80);
        builder.Property(x => x.EntityId).HasMaxLength(100);
        builder.Property(x => x.Summary).IsRequired().HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.TimestampUtc }).HasDatabaseName("IX_AuditLogEntries_OrgId_Timestamp");
    }
}

public sealed class AppNotificationConfiguration : IEntityTypeConfiguration<AppNotification>
{
    public void Configure(EntityTypeBuilder<AppNotification> builder)
    {
        builder.ToTable("AppNotifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UserId).HasMaxLength(100);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Message).IsRequired().HasMaxLength(500);
        builder.Property(x => x.Category).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.LinkPath).HasMaxLength(250);
        builder.HasIndex(x => new { x.OrganizationId, x.IsRead, x.CreatedAtUtc }).HasDatabaseName("IX_AppNotifications_OrgId_Unread");
    }
}

public sealed class NumberingSequenceConfiguration : IEntityTypeConfiguration<NumberingSequence>
{
    public void Configure(EntityTypeBuilder<NumberingSequence> builder)
    {
        builder.ToTable("NumberingSequences");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ModuleKey).IsRequired().HasMaxLength(60);
        builder.Property(x => x.Prefix).IsRequired().HasMaxLength(20);
        builder.HasIndex(x => new { x.OrganizationId, x.ModuleKey }).IsUnique().HasDatabaseName("IX_NumberingSequences_OrgId_Module");
    }
}

public sealed class OrganizationSettingConfiguration : IEntityTypeConfiguration<OrganizationSetting>
{
    public void Configure(EntityTypeBuilder<OrganizationSetting> builder)
    {
        builder.ToTable("OrganizationSettings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.InvoicePrefix).IsRequired().HasMaxLength(20);
        builder.Property(x => x.SmtpHost).HasMaxLength(150);
        builder.Property(x => x.SmtpUsername).HasMaxLength(200);
        builder.Property(x => x.SmtpPasswordProtected).HasMaxLength(1000);
        builder.Property(x => x.SenderName).HasMaxLength(120);
        builder.Property(x => x.SenderEmail).HasMaxLength(256);
        builder.Property(x => x.SmsProvider).HasMaxLength(80);
        builder.Property(x => x.WhatsAppProvider).HasMaxLength(80);
        builder.HasIndex(x => x.OrganizationId).IsUnique().HasDatabaseName("IX_OrganizationSettings_OrgId");
    }
}

public sealed class EmailDeliveryLogConfiguration : IEntityTypeConfiguration<EmailDeliveryLog>
{
    public void Configure(EntityTypeBuilder<EmailDeliveryLog> builder)
    {
        builder.ToTable("EmailDeliveryLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RecipientEmail).IsRequired().HasMaxLength(256);
        builder.Property(x => x.Subject).IsRequired().HasMaxLength(250);
        builder.Property(x => x.BodyPreview).IsRequired().HasMaxLength(500);
        builder.Property(x => x.AttachmentName).HasMaxLength(260);
        builder.Property(x => x.RelatedModule).IsRequired().HasMaxLength(60);
        builder.Property(x => x.RelatedEntityId).HasMaxLength(100);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(20);
        builder.Property(x => x.ErrorMessage).HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.SentAtUtc }).HasDatabaseName("IX_EmailDeliveryLogs_OrgId_SentAt");
    }
}

public sealed class NotificationTemplateConfiguration : IEntityTypeConfiguration<NotificationTemplate>
{
    public void Configure(EntityTypeBuilder<NotificationTemplate> builder)
    {
        builder.ToTable("NotificationTemplates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TemplateKey).IsRequired().HasMaxLength(80);
        builder.Property(x => x.Channel).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Subject).IsRequired().HasMaxLength(200);
        builder.Property(x => x.BodyTemplate).IsRequired().HasMaxLength(2000);
        builder.HasIndex(x => new { x.OrganizationId, x.TemplateKey, x.Channel }).IsUnique().HasDatabaseName("IX_NotificationTemplates_OrgId_Key_Channel");
    }
}

public sealed class OrganizationApiKeyConfiguration : IEntityTypeConfiguration<OrganizationApiKey>
{
    public void Configure(EntityTypeBuilder<OrganizationApiKey> builder)
    {
        builder.ToTable("OrganizationApiKeys");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
        builder.Property(x => x.KeyPrefix).IsRequired().HasMaxLength(20);
        builder.Property(x => x.KeyHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.ScopesCsv).IsRequired().HasMaxLength(250);
        builder.HasIndex(x => new { x.OrganizationId, x.IsActive }).HasDatabaseName("IX_OrganizationApiKeys_OrgId_Active");
    }
}

public sealed class OrganizationWebhookConfiguration : IEntityTypeConfiguration<OrganizationWebhook>
{
    public void Configure(EntityTypeBuilder<OrganizationWebhook> builder)
    {
        builder.ToTable("OrganizationWebhooks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(120);
        builder.Property(x => x.TargetUrl).IsRequired().HasMaxLength(500);
        builder.Property(x => x.EventsCsv).IsRequired().HasMaxLength(400);
        builder.HasIndex(x => new { x.OrganizationId, x.IsActive }).HasDatabaseName("IX_OrganizationWebhooks_OrgId_Active");
    }
}

public sealed class UserSessionLogConfiguration : IEntityTypeConfiguration<UserSessionLog>
{
    public void Configure(EntityTypeBuilder<UserSessionLog> builder)
    {
        builder.ToTable("UserSessionLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UserId).IsRequired().HasMaxLength(100);
        builder.Property(x => x.UserEmail).IsRequired().HasMaxLength(256);
        builder.Property(x => x.IpAddress).IsRequired().HasMaxLength(64);
        builder.Property(x => x.UserAgent).IsRequired().HasMaxLength(300);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.HasIndex(x => new { x.OrganizationId, x.LoggedInAtUtc }).HasDatabaseName("IX_UserSessionLogs_OrgId_LoggedIn");
    }
}
