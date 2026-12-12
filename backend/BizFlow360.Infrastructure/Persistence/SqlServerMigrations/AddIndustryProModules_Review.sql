BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [AppointmentHolidays] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [HolidayDate] date NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [Notes] nvarchar(400) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_AppointmentHolidays] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [AppointmentStaffSchedules] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [StaffName] nvarchar(120) NOT NULL,
        [DayOfWeek] int NOT NULL,
        [StartTime] time NOT NULL,
        [EndTime] time NOT NULL,
        [IsAvailable] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_AppointmentStaffSchedules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [CrmDeals] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [DealNumber] nvarchar(40) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [LeadId] uniqueidentifier NULL,
        [CustomerId] uniqueidentifier NULL,
        [Stage] nvarchar(30) NOT NULL,
        [ExpectedValue] decimal(18,2) NOT NULL,
        [ProbabilityPercent] int NOT NULL,
        [ExpectedCloseDate] date NULL,
        [OwnerName] nvarchar(120) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_CrmDeals] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [DocumentFolders] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [ParentFolderId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_DocumentFolders] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [DocumentMetadatas] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [DocumentId] uniqueidentifier NOT NULL,
        [FolderId] uniqueidentifier NULL,
        [TagsCsv] nvarchar(400) NOT NULL,
        [VersionNumber] int NOT NULL,
        [ExpiryDate] date NULL,
        [AccessScope] nvarchar(30) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_DocumentMetadatas] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [ExpenseClaims] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [ClaimNumber] nvarchar(40) NOT NULL,
        [EmployeeName] nvarchar(120) NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [ExpenseDate] date NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_ExpenseClaims] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [GarageEstimates] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [EstimateNumber] nvarchar(40) NOT NULL,
        [JobCardId] uniqueidentifier NOT NULL,
        [EstimatedLabour] decimal(18,2) NOT NULL,
        [EstimatedParts] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [ValidUntilUtc] datetime2 NULL,
        [RespondedAtUtc] datetime2 NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_GarageEstimates] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [GarageServicePackages] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [Description] nvarchar(500) NULL,
        [DefaultLabourAmount] decimal(18,2) NOT NULL,
        [DefaultPartsAmount] decimal(18,2) NOT NULL,
        [EstimatedHours] decimal(6,2) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_GarageServicePackages] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [GarageServiceReminders] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [VehicleId] uniqueidentifier NOT NULL,
        [ReminderType] nvarchar(100) NOT NULL,
        [DueDateUtc] datetime2 NOT NULL,
        [DueOdometerKm] int NULL,
        [Status] nvarchar(30) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_GarageServiceReminders] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [GarageVehicleInspections] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [JobCardId] uniqueidentifier NOT NULL,
        [InspectorName] nvarchar(120) NOT NULL,
        [OdometerKm] int NULL,
        [FuelLevel] nvarchar(30) NOT NULL,
        [OverallCondition] nvarchar(40) NOT NULL,
        [SummaryNotes] nvarchar(1000) NULL,
        [InspectedAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_GarageVehicleInspections] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [HrAttendanceLogs] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [EmployeeId] uniqueidentifier NOT NULL,
        [WorkDate] date NOT NULL,
        [ShiftName] nvarchar(60) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [OvertimeHours] decimal(6,2) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_HrAttendanceLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [HrEmployeeLoans] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [EmployeeId] uniqueidentifier NOT NULL,
        [LoanNumber] nvarchar(40) NOT NULL,
        [PrincipalAmount] decimal(18,2) NOT NULL,
        [BalanceRemaining] decimal(18,2) NOT NULL,
        [MonthlyDeduction] decimal(18,2) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_HrEmployeeLoans] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [InventoryBatchLots] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [WarehouseId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [BatchNumber] nvarchar(60) NOT NULL,
        [ExpiryDate] date NULL,
        [QuantityRemaining] decimal(18,3) NOT NULL,
        [UnitCost] decimal(18,2) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_InventoryBatchLots] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [InventoryStockCounts] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [WarehouseId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [SystemQuantity] decimal(18,3) NOT NULL,
        [CountedQuantity] decimal(18,3) NOT NULL,
        [Variance] decimal(18,3) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CountedAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_InventoryStockCounts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [NotificationTemplates] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [TemplateKey] nvarchar(80) NOT NULL,
        [Channel] nvarchar(30) NOT NULL,
        [Subject] nvarchar(200) NOT NULL,
        [BodyTemplate] nvarchar(2000) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_NotificationTemplates] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [OrganizationApiKeys] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [KeyPrefix] nvarchar(20) NOT NULL,
        [KeyHash] nvarchar(128) NOT NULL,
        [ScopesCsv] nvarchar(250) NOT NULL,
        [IsActive] bit NOT NULL,
        [ExpiresAtUtc] datetime2 NULL,
        [LastUsedAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_OrganizationApiKeys] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [OrganizationSettings] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [InvoicePrefix] nvarchar(20) NOT NULL,
        [FiscalYearStartMonth] int NOT NULL,
        [AllowAutoNumbering] bit NOT NULL,
        [SmtpHost] nvarchar(150) NULL,
        [SmtpPort] int NULL,
        [SenderName] nvarchar(120) NULL,
        [SenderEmail] nvarchar(256) NULL,
        [IsEmailConfigured] bit NOT NULL,
        [SmsProvider] nvarchar(80) NULL,
        [IsSmsConfigured] bit NOT NULL,
        [WhatsAppProvider] nvarchar(80) NULL,
        [IsWhatsAppConfigured] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_OrganizationSettings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [OrganizationWebhooks] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [TargetUrl] nvarchar(500) NOT NULL,
        [EventsCsv] nvarchar(400) NOT NULL,
        [IsActive] bit NOT NULL,
        [LastTriggeredAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_OrganizationWebhooks] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [PosCashierShifts] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [CashierName] nvarchar(120) NOT NULL,
        [OpeningFloat] decimal(18,2) NOT NULL,
        [ClosingCashCount] decimal(18,2) NULL,
        [ExpectedCash] decimal(18,2) NULL,
        [Variance] decimal(18,2) NULL,
        [Status] nvarchar(20) NOT NULL,
        [OpenedAtUtc] datetime2 NOT NULL,
        [ClosedAtUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_PosCashierShifts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [ProjectMilestones] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [ProjectId] uniqueidentifier NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [DueDate] date NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_ProjectMilestones] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [ProjectTimesheets] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [ProjectId] uniqueidentifier NOT NULL,
        [TaskId] uniqueidentifier NULL,
        [EmployeeName] nvarchar(120) NOT NULL,
        [WorkDate] date NOT NULL,
        [Hours] decimal(6,2) NOT NULL,
        [Billable] bit NOT NULL,
        [Notes] nvarchar(400) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_ProjectTimesheets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [PurchaseRequisitions] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [RequisitionNumber] nvarchar(40) NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [RequestedQuantity] decimal(18,3) NOT NULL,
        [RequiredByDate] date NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_PurchaseRequisitions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [PurchaseReturns] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [ReturnNumber] nvarchar(40) NOT NULL,
        [SupplierId] uniqueidentifier NOT NULL,
        [WarehouseId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [UnitCost] decimal(18,2) NOT NULL,
        [TotalCreditAmount] decimal(18,2) NOT NULL,
        [Reason] nvarchar(400) NOT NULL,
        [ReturnDate] date NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_PurchaseReturns] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [SalesQuotations] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [QuoteNumber] nvarchar(40) NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [QuoteDate] date NOT NULL,
        [ValidUntil] date NULL,
        [GrandTotal] decimal(18,2) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_SalesQuotations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [SalesReturns] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [ReturnNumber] nvarchar(40) NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [WarehouseId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [RefundAmount] decimal(18,2) NOT NULL,
        [Reason] nvarchar(400) NOT NULL,
        [ReturnDate] date NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_SalesReturns] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [TuitionBatchTransfers] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [EnrollmentId] uniqueidentifier NOT NULL,
        [StudentId] uniqueidentifier NOT NULL,
        [FromBatchId] uniqueidentifier NOT NULL,
        [ToBatchId] uniqueidentifier NOT NULL,
        [EffectiveDate] date NOT NULL,
        [Reason] nvarchar(400) NOT NULL,
        [TransferredByUserId] nvarchar(100) NULL,
        [TransferredAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_TuitionBatchTransfers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [TuitionScholarships] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        [DiscountType] nvarchar(20) NOT NULL,
        [DiscountValue] decimal(18,2) NOT NULL,
        [Criteria] nvarchar(400) NULL,
        [Status] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_TuitionScholarships] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [UserSessionLogs] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [UserId] nvarchar(100) NOT NULL,
        [UserEmail] nvarchar(256) NOT NULL,
        [IpAddress] nvarchar(64) NOT NULL,
        [UserAgent] nvarchar(300) NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [LoggedInAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_UserSessionLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE TABLE [GarageInspectionItems] (
        [Id] uniqueidentifier NOT NULL,
        [OrganizationId] uniqueidentifier NOT NULL,
        [InspectionId] uniqueidentifier NOT NULL,
        [CheckPoint] nvarchar(150) NOT NULL,
        [Rating] nvarchar(30) NOT NULL,
        [Notes] nvarchar(400) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [CreatedBy] nvarchar(max) NOT NULL,
        [UpdatedBy] nvarchar(max) NULL,
        CONSTRAINT [PK_GarageInspectionItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GarageInspectionItems_GarageVehicleInspections_InspectionId] FOREIGN KEY ([InspectionId]) REFERENCES [GarageVehicleInspections] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_AppointmentHolidays_OrganizationId_HolidayDate] ON [AppointmentHolidays] ([OrganizationId], [HolidayDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_AppointmentStaffSchedules_OrganizationId_StaffName_DayOfWeek] ON [AppointmentStaffSchedules] ([OrganizationId], [StaffName], [DayOfWeek]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrmDeals_OrganizationId_DealNumber] ON [CrmDeals] ([OrganizationId], [DealNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_DocumentFolders_OrganizationId_ParentFolderId] ON [DocumentFolders] ([OrganizationId], [ParentFolderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DocumentMetadatas_OrganizationId_DocumentId] ON [DocumentMetadatas] ([OrganizationId], [DocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ExpenseClaims_OrganizationId_ClaimNumber] ON [ExpenseClaims] ([OrganizationId], [ClaimNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_GarageEstimates_Org_JobCard] ON [GarageEstimates] ([OrganizationId], [JobCardId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GarageEstimates_Org_Number] ON [GarageEstimates] ([OrganizationId], [EstimateNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_GarageInspectionItems_InspectionId] ON [GarageInspectionItems] ([InspectionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_GarageInspectionItems_Org_Insp] ON [GarageInspectionItems] ([OrganizationId], [InspectionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GarageServicePackages_Org_Code] ON [GarageServicePackages] ([OrganizationId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_GarageServiceReminders_Org_Status_Due] ON [GarageServiceReminders] ([OrganizationId], [Status], [DueDateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_GarageVehicleInspections_Org_JobCard] ON [GarageVehicleInspections] ([OrganizationId], [JobCardId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HrAttendanceLogs_OrganizationId_EmployeeId_WorkDate] ON [HrAttendanceLogs] ([OrganizationId], [EmployeeId], [WorkDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_HrEmployeeLoans_OrganizationId_LoanNumber] ON [HrEmployeeLoans] ([OrganizationId], [LoanNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_InventoryBatchLots_OrganizationId_ProductId_BatchNumber] ON [InventoryBatchLots] ([OrganizationId], [ProductId], [BatchNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_InventoryStockCounts_OrganizationId_CountedAtUtc] ON [InventoryStockCounts] ([OrganizationId], [CountedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_NotificationTemplates_OrgId_Key_Channel] ON [NotificationTemplates] ([OrganizationId], [TemplateKey], [Channel]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_OrganizationApiKeys_OrgId_Active] ON [OrganizationApiKeys] ([OrganizationId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OrganizationSettings_OrgId] ON [OrganizationSettings] ([OrganizationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_OrganizationWebhooks_OrgId_Active] ON [OrganizationWebhooks] ([OrganizationId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_PosCashierShifts_OrganizationId_OpenedAtUtc] ON [PosCashierShifts] ([OrganizationId], [OpenedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_ProjectMilestones_OrganizationId_ProjectId] ON [ProjectMilestones] ([OrganizationId], [ProjectId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_ProjectTimesheets_OrganizationId_ProjectId_WorkDate] ON [ProjectTimesheets] ([OrganizationId], [ProjectId], [WorkDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PurchaseRequisitions_OrganizationId_RequisitionNumber] ON [PurchaseRequisitions] ([OrganizationId], [RequisitionNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PurchaseReturns_OrganizationId_ReturnNumber] ON [PurchaseReturns] ([OrganizationId], [ReturnNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SalesQuotations_OrganizationId_QuoteNumber] ON [SalesQuotations] ([OrganizationId], [QuoteNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SalesReturns_OrganizationId_ReturnNumber] ON [SalesReturns] ([OrganizationId], [ReturnNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_TuitionBatchTransfers_OrganizationId_StudentId_EffectiveDate] ON [TuitionBatchTransfers] ([OrganizationId], [StudentId], [EffectiveDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TuitionScholarships_OrganizationId_Code] ON [TuitionScholarships] ([OrganizationId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    CREATE INDEX [IX_UserSessionLogs_OrgId_LoggedIn] ON [UserSessionLogs] ([OrganizationId], [LoggedInAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211124224_AddIndustryProModules'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211124224_AddIndustryProModules', N'10.0.12');
END;

COMMIT;
GO

