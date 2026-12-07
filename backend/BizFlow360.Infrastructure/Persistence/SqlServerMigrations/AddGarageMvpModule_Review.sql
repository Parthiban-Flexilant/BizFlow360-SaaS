BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE TABLE [GarageCustomers] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Phone] nvarchar(30) NOT NULL,
        [Email] nvarchar(256) NULL,
        [Address] nvarchar(350) NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_GarageCustomers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE TABLE [GarageVehicles] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [RegistrationNumber] nvarchar(30) NOT NULL,
        [Make] nvarchar(80) NOT NULL,
        [Model] nvarchar(80) NOT NULL,
        [Year] int NULL,
        [FuelType] nvarchar(40) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_GarageVehicles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GarageVehicles_GarageCustomers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [GarageCustomers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE TABLE [GarageJobCards] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [VehicleId] uniqueidentifier NOT NULL,
        [JobNumber] nvarchar(40) NOT NULL,
        [Complaint] nvarchar(1000) NOT NULL,
        [Diagnosis] nvarchar(2000) NULL,
        [TechnicianName] nvarchar(120) NULL,
        [ExpectedDeliveryUtc] datetime2 NULL,
        [Status] int NOT NULL,
        [LabourTotal] decimal(18,2) NOT NULL,
        [PartsTotal] decimal(18,2) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [GrandTotal] decimal(18,2) NOT NULL,
        [InvoiceNumber] nvarchar(40) NULL,
        [InvoicedAtUtc] datetime2 NULL,
        [PaidAmount] decimal(18,2) NOT NULL,
        [BalanceAmount] decimal(18,2) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_GarageJobCards] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GarageJobCards_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GarageJobCards_GarageCustomers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [GarageCustomers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GarageJobCards_GarageVehicles_VehicleId] FOREIGN KEY ([VehicleId]) REFERENCES [GarageVehicles] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE TABLE [GarageJobCardItems] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [JobCardId] uniqueidentifier NOT NULL,
        [ItemType] int NOT NULL,
        [Description] nvarchar(250) NOT NULL,
        [Quantity] decimal(18,2) NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_GarageJobCardItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GarageJobCardItems_GarageJobCards_JobCardId] FOREIGN KEY ([JobCardId]) REFERENCES [GarageJobCards] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE TABLE [GarageJobCardStatusHistories] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [JobCardId] uniqueidentifier NOT NULL,
        [FromStatus] int NULL,
        [ToStatus] int NOT NULL,
        [Note] nvarchar(500) NULL,
        [ChangedByUserId] nvarchar(128) NOT NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_GarageJobCardStatusHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GarageJobCardStatusHistories_GarageJobCards_JobCardId] FOREIGN KEY ([JobCardId]) REFERENCES [GarageJobCards] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE TABLE [GaragePayments] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [JobCardId] uniqueidentifier NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Method] int NOT NULL,
        [Reference] nvarchar(120) NULL,
        [PaidAtUtc] datetime2 NOT NULL,
        [RecordedByUserId] nvarchar(128) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_GaragePayments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GaragePayments_GarageJobCards_JobCardId] FOREIGN KEY ([JobCardId]) REFERENCES [GarageJobCards] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageCustomers_OrgId_Name] ON [GarageCustomers] ([OrganizationId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageCustomers_OrgId_Phone] ON [GarageCustomers] ([OrganizationId], [Phone]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageJobCardItems_JobCardId] ON [GarageJobCardItems] ([JobCardId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageJobCardItems_OrgId_JobCardId] ON [GarageJobCardItems] ([OrganizationId], [JobCardId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageJobCards_BranchId] ON [GarageJobCards] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageJobCards_CustomerId] ON [GarageJobCards] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_GarageJobCards_OrgId_InvoiceNumber] ON [GarageJobCards] ([OrganizationId], [InvoiceNumber]) WHERE [InvoiceNumber] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GarageJobCards_OrgId_JobNumber] ON [GarageJobCards] ([OrganizationId], [JobNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageJobCards_OrgId_Status] ON [GarageJobCards] ([OrganizationId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageJobCards_OrgId_VehicleId] ON [GarageJobCards] ([OrganizationId], [VehicleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageJobCards_VehicleId] ON [GarageJobCards] ([VehicleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageJobCardStatusHistories_JobCardId] ON [GarageJobCardStatusHistories] ([JobCardId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageJobCardStatusHistories_OrgId_JobCardId] ON [GarageJobCardStatusHistories] ([OrganizationId], [JobCardId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GaragePayments_JobCardId] ON [GaragePayments] ([JobCardId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GaragePayments_OrgId_JobCardId] ON [GaragePayments] ([OrganizationId], [JobCardId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageVehicles_CustomerId] ON [GarageVehicles] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE INDEX [IX_GarageVehicles_OrgId_CustomerId] ON [GarageVehicles] ([OrganizationId], [CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GarageVehicles_OrgId_RegNumber] ON [GarageVehicles] ([OrganizationId], [RegistrationNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204064006_AddGarageMvpModule'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204064006_AddGarageMvpModule', N'10.0.12');
END;

COMMIT;
GO

