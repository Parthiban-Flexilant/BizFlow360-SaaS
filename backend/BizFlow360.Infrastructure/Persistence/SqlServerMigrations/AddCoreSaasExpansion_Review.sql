BEGIN TRANSACTION;
CREATE TABLE [AppNotifications] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [UserId] nvarchar(100) NULL,
    [Title] nvarchar(150) NOT NULL,
    [Message] nvarchar(500) NOT NULL,
    [Category] nvarchar(30) NOT NULL,
    [IsRead] bit NOT NULL,
    [ReadAtUtc] datetime2 NULL,
    [LinkPath] nvarchar(250) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_AppNotifications] PRIMARY KEY ([Id])
);

CREATE TABLE [AuditLogEntries] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [UserId] nvarchar(100) NOT NULL,
    [UserEmail] nvarchar(256) NULL,
    [Action] nvarchar(80) NOT NULL,
    [EntityType] nvarchar(80) NOT NULL,
    [EntityId] nvarchar(100) NULL,
    [Summary] nvarchar(500) NOT NULL,
    [TimestampUtc] datetime2 NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_AuditLogEntries] PRIMARY KEY ([Id])
);

CREATE TABLE [NumberingSequences] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [ModuleKey] nvarchar(60) NOT NULL,
    [Prefix] nvarchar(20) NOT NULL,
    [NextNumber] int NOT NULL,
    [PaddingLength] int NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_NumberingSequences] PRIMARY KEY ([Id])
);

CREATE TABLE [SubscriptionPlans] (
    [Id] uniqueidentifier NOT NULL,
    [Code] nvarchar(40) NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Description] nvarchar(500) NULL,
    [MonthlyPrice] decimal(18,2) NOT NULL,
    [AnnualPrice] decimal(18,2) NOT NULL,
    [MaxUsers] int NOT NULL,
    [MaxBranches] int NOT NULL,
    [IncludedModulesCsv] nvarchar(500) NOT NULL,
    [IsActive] bit NOT NULL,
    [DisplayOrder] int NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_SubscriptionPlans] PRIMARY KEY ([Id])
);

CREATE TABLE [OrganizationSubscriptions] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [PlanId] uniqueidentifier NOT NULL,
    [Status] nvarchar(30) NOT NULL,
    [StartsAtUtc] datetime2 NOT NULL,
    [EndsAtUtc] datetime2 NULL,
    [TrialEndsAtUtc] datetime2 NULL,
    [AutoRenew] bit NOT NULL,
    [ExternalReference] nvarchar(150) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_OrganizationSubscriptions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_OrganizationSubscriptions_SubscriptionPlans_PlanId] FOREIGN KEY ([PlanId]) REFERENCES [SubscriptionPlans] ([Id]) ON DELETE NO ACTION
);

CREATE INDEX [IX_AppNotifications_OrgId_Unread] ON [AppNotifications] ([OrganizationId], [IsRead], [CreatedAtUtc]);

CREATE INDEX [IX_AuditLogEntries_OrgId_Timestamp] ON [AuditLogEntries] ([OrganizationId], [TimestampUtc]);

CREATE UNIQUE INDEX [IX_NumberingSequences_OrgId_Module] ON [NumberingSequences] ([OrganizationId], [ModuleKey]);

CREATE INDEX [IX_OrganizationSubscriptions_OrgId] ON [OrganizationSubscriptions] ([OrganizationId]);

CREATE INDEX [IX_OrganizationSubscriptions_PlanId] ON [OrganizationSubscriptions] ([PlanId]);

CREATE UNIQUE INDEX [IX_SubscriptionPlans_Code] ON [SubscriptionPlans] ([Code]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261209072046_AddCoreSaasExpansion', N'10.0.12');

COMMIT;
GO

