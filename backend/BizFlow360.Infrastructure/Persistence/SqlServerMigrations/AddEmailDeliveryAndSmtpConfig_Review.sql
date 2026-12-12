BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212114749_AddEmailDeliveryAndSmtpConfig'
)
BEGIN
    ALTER TABLE [OrganizationSettings] ADD [SmtpPasswordProtected] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212114749_AddEmailDeliveryAndSmtpConfig'
)
BEGIN
    ALTER TABLE [OrganizationSettings] ADD [SmtpUseSsl] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212114749_AddEmailDeliveryAndSmtpConfig'
)
BEGIN
    ALTER TABLE [OrganizationSettings] ADD [SmtpUsername] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212114749_AddEmailDeliveryAndSmtpConfig'
)
BEGIN
    CREATE TABLE [EmailDeliveryLogs] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [RecipientEmail] nvarchar(256) NOT NULL,
        [Subject] nvarchar(250) NOT NULL,
        [BodyPreview] nvarchar(500) NOT NULL,
        [AttachmentName] nvarchar(260) NULL,
        [RelatedModule] nvarchar(60) NOT NULL,
        [RelatedEntityId] nvarchar(100) NULL,
        [Status] nvarchar(20) NOT NULL,
        [ErrorMessage] nvarchar(500) NULL,
        [SentAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_EmailDeliveryLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212114749_AddEmailDeliveryAndSmtpConfig'
)
BEGIN
    CREATE INDEX [IX_EmailDeliveryLogs_OrgId_SentAt] ON [EmailDeliveryLogs] ([OrganizationId], [SentAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212114749_AddEmailDeliveryAndSmtpConfig'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212114749_AddEmailDeliveryAndSmtpConfig', N'10.0.12');
END;

COMMIT;
GO

