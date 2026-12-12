BEGIN TRANSACTION;
ALTER TABLE [TuitionTeachers] ADD [UserId] nvarchar(max) NULL;

ALTER TABLE [TuitionStudents] ADD [AlternatePhone] nvarchar(max) NULL;

ALTER TABLE [TuitionStudents] ADD [EmergencyContact] nvarchar(max) NULL;

ALTER TABLE [TuitionStudents] ADD [Notes] nvarchar(max) NULL;

CREATE TABLE [TuitionCommunicationLogs] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [StudentId] uniqueidentifier NULL,
    [BatchId] uniqueidentifier NULL,
    [RecipientName] nvarchar(150) NOT NULL,
    [RecipientPhone] nvarchar(30) NOT NULL,
    [Channel] nvarchar(40) NOT NULL,
    [Category] nvarchar(40) NOT NULL,
    [MessagePreview] nvarchar(1000) NOT NULL,
    [ReferenceId] nvarchar(80) NULL,
    [SentAtUtc] datetime2 NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionCommunicationLogs] PRIMARY KEY ([Id])
);

CREATE TABLE [TuitionInstituteProfiles] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [InstituteName] nvarchar(160) NOT NULL,
    [LogoUrl] nvarchar(500) NULL,
    [Address] nvarchar(400) NULL,
    [PhoneNumber] nvarchar(30) NULL,
    [Email] nvarchar(200) NULL,
    [Website] nvarchar(200) NULL,
    [ReceiptHeader] nvarchar(300) NULL,
    [ReceiptFooter] nvarchar(300) NULL,
    [AuthorizedSignatureText] nvarchar(120) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionInstituteProfiles] PRIMARY KEY ([Id])
);

CREATE TABLE [TuitionNotices] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Title] nvarchar(180) NOT NULL,
    [Message] nvarchar(2000) NOT NULL,
    [NoticeType] nvarchar(40) NOT NULL,
    [TargetBatchId] uniqueidentifier NULL,
    [TargetClassId] uniqueidentifier NULL,
    [StartDate] date NOT NULL,
    [ExpiryDate] date NULL,
    [CreatedByUserId] nvarchar(100) NULL,
    [Status] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_TuitionNotices] PRIMARY KEY ([Id])
);

CREATE INDEX [IX_TuitionCommunicationLogs_OrganizationId_Category_SentAtUtc] ON [TuitionCommunicationLogs] ([OrganizationId], [Category], [SentAtUtc]);

CREATE UNIQUE INDEX [IX_TuitionInstituteProfiles_OrganizationId] ON [TuitionInstituteProfiles] ([OrganizationId]);

CREATE INDEX [IX_TuitionNotices_OrganizationId_Status_StartDate] ON [TuitionNotices] ([OrganizationId], [Status], [StartDate]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261211055357_AddTuitionCentreEnhancements', N'10.0.12');

COMMIT;
GO

