BEGIN TRANSACTION;
CREATE TABLE [AppointmentBookings] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [ServiceId] uniqueidentifier NOT NULL,
    [CustomerId] uniqueidentifier NULL,
    [BookingNumber] nvarchar(40) NOT NULL,
    [CustomerName] nvarchar(150) NOT NULL,
    [CustomerPhone] nvarchar(30) NULL,
    [StaffUserId] nvarchar(100) NULL,
    [StartAtUtc] datetime2 NOT NULL,
    [EndAtUtc] datetime2 NOT NULL,
    [Status] nvarchar(30) NOT NULL,
    [Notes] nvarchar(400) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_AppointmentBookings] PRIMARY KEY ([Id])
);

CREATE TABLE [BankAccounts] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [AccountName] nvarchar(120) NOT NULL,
    [BankName] nvarchar(120) NOT NULL,
    [AccountNumberMasked] nvarchar(40) NOT NULL,
    [LedgerAccountId] uniqueidentifier NOT NULL,
    [CurrentBalance] decimal(18,2) NOT NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_BankAccounts] PRIMARY KEY ([Id])
);

CREATE TABLE [BankTransactions] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BankAccountId] uniqueidentifier NOT NULL,
    [TransactionDate] date NOT NULL,
    [Description] nvarchar(250) NOT NULL,
    [AmountDelta] decimal(18,2) NOT NULL,
    [IsReconciled] bit NOT NULL,
    [ReconciledAtUtc] datetime2 NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_BankTransactions] PRIMARY KEY ([Id])
);

CREATE TABLE [CrmActivities] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [LeadId] uniqueidentifier NOT NULL,
    [ActivityType] nvarchar(40) NOT NULL,
    [Subject] nvarchar(200) NOT NULL,
    [Notes] nvarchar(500) NULL,
    [ScheduledAtUtc] datetime2 NOT NULL,
    [CompletedAtUtc] datetime2 NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_CrmActivities] PRIMARY KEY ([Id])
);

CREATE TABLE [CrmLeads] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [LeadNumber] nvarchar(40) NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [Company] nvarchar(150) NULL,
    [Phone] nvarchar(30) NULL,
    [Email] nvarchar(200) NULL,
    [Source] nvarchar(60) NOT NULL,
    [Stage] nvarchar(30) NOT NULL,
    [EstimatedValue] decimal(18,2) NOT NULL,
    [AssignedUserId] nvarchar(100) NULL,
    [LostReason] nvarchar(300) NULL,
    [ConvertedCustomerId] uniqueidentifier NULL,
    [Notes] nvarchar(500) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_CrmLeads] PRIMARY KEY ([Id])
);

CREATE TABLE [DocumentRecords] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Category] nvarchar(60) NOT NULL,
    [Title] nvarchar(180) NOT NULL,
    [FileName] nvarchar(260) NOT NULL,
    [ContentType] nvarchar(120) NOT NULL,
    [SizeBytes] bigint NOT NULL,
    [StorageKey] nvarchar(300) NOT NULL,
    [VersionNumber] int NOT NULL,
    [ExpiryDate] date NULL,
    [RelatedModule] nvarchar(60) NULL,
    [RelatedEntityId] nvarchar(80) NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_DocumentRecords] PRIMARY KEY ([Id])
);

CREATE TABLE [FinancialPeriods] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(80) NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NOT NULL,
    [IsClosed] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_FinancialPeriods] PRIMARY KEY ([Id])
);

CREATE TABLE [GoodsReceipts] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [WarehouseId] uniqueidentifier NOT NULL,
    [SupplierId] uniqueidentifier NOT NULL,
    [PurchaseOrderId] uniqueidentifier NOT NULL,
    [ReceiptNumber] nvarchar(50) NOT NULL,
    [ReceivedDate] date NOT NULL,
    [Notes] nvarchar(400) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_GoodsReceipts] PRIMARY KEY ([Id])
);

CREATE TABLE [HrDepartments] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(30) NOT NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_HrDepartments] PRIMARY KEY ([Id])
);

CREATE TABLE [HrDesignations] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(30) NOT NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_HrDesignations] PRIMARY KEY ([Id])
);

CREATE TABLE [HrEmployees] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [DepartmentId] uniqueidentifier NULL,
    [DesignationId] uniqueidentifier NULL,
    [EmployeeCode] nvarchar(40) NOT NULL,
    [FullName] nvarchar(150) NOT NULL,
    [Email] nvarchar(200) NULL,
    [Phone] nvarchar(30) NULL,
    [JoinDate] date NOT NULL,
    [BaseSalary] decimal(18,2) NOT NULL,
    [Allowances] decimal(18,2) NOT NULL,
    [Deductions] decimal(18,2) NOT NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_HrEmployees] PRIMARY KEY ([Id])
);

CREATE TABLE [HrLeaveRequests] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [EmployeeId] uniqueidentifier NOT NULL,
    [LeaveType] nvarchar(60) NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NOT NULL,
    [Days] int NOT NULL,
    [Reason] nvarchar(300) NULL,
    [Status] nvarchar(30) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_HrLeaveRequests] PRIMARY KEY ([Id])
);

CREATE TABLE [HrPayrollRuns] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Year] int NOT NULL,
    [Month] int NOT NULL,
    [RunNumber] nvarchar(50) NOT NULL,
    [Status] nvarchar(30) NOT NULL,
    [TotalGross] decimal(18,2) NOT NULL,
    [TotalDeductions] decimal(18,2) NOT NULL,
    [TotalNet] decimal(18,2) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_HrPayrollRuns] PRIMARY KEY ([Id])
);

CREATE TABLE [InventoryBrands] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_InventoryBrands] PRIMARY KEY ([Id])
);

CREATE TABLE [InventoryCategories] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_InventoryCategories] PRIMARY KEY ([Id])
);

CREATE TABLE [InventoryProducts] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [CategoryId] uniqueidentifier NULL,
    [BrandId] uniqueidentifier NULL,
    [UnitId] uniqueidentifier NULL,
    [Sku] nvarchar(60) NOT NULL,
    [Barcode] nvarchar(80) NULL,
    [Name] nvarchar(180) NOT NULL,
    [CostPrice] decimal(18,2) NOT NULL,
    [SellingPrice] decimal(18,2) NOT NULL,
    [TaxRate] decimal(5,2) NOT NULL,
    [ReorderLevel] decimal(18,2) NOT NULL,
    [TrackBatchExpiry] bit NOT NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_InventoryProducts] PRIMARY KEY ([Id])
);

CREATE TABLE [JournalEntries] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [EntryNumber] nvarchar(50) NOT NULL,
    [EntryDate] date NOT NULL,
    [Description] nvarchar(300) NOT NULL,
    [SourceModule] nvarchar(60) NULL,
    [SourceReferenceId] nvarchar(80) NULL,
    [Status] nvarchar(30) NOT NULL,
    [ReversedByEntryId] uniqueidentifier NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_JournalEntries] PRIMARY KEY ([Id])
);

CREATE TABLE [LedgerAccounts] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Code] nvarchar(30) NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [AccountType] nvarchar(30) NOT NULL,
    [CurrentBalance] decimal(18,2) NOT NULL,
    [IsSystemAccount] bit NOT NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_LedgerAccounts] PRIMARY KEY ([Id])
);

CREATE TABLE [Projects] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NULL,
    [Code] nvarchar(40) NOT NULL,
    [Name] nvarchar(160) NOT NULL,
    [Description] nvarchar(500) NULL,
    [StartDate] date NOT NULL,
    [DueDate] date NULL,
    [Status] nvarchar(30) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_Projects] PRIMARY KEY ([Id])
);

CREATE TABLE [PurchaseBills] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [SupplierId] uniqueidentifier NOT NULL,
    [GoodsReceiptId] uniqueidentifier NULL,
    [BillNumber] nvarchar(50) NOT NULL,
    [BillDate] date NOT NULL,
    [DueDate] date NOT NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    [PaidAmount] decimal(18,2) NOT NULL,
    [Status] nvarchar(30) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_PurchaseBills] PRIMARY KEY ([Id])
);

CREATE TABLE [PurchaseOrders] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [WarehouseId] uniqueidentifier NOT NULL,
    [SupplierId] uniqueidentifier NOT NULL,
    [OrderNumber] nvarchar(50) NOT NULL,
    [OrderDate] date NOT NULL,
    [ExpectedDate] date NULL,
    [Status] nvarchar(30) NOT NULL,
    [Subtotal] decimal(18,2) NOT NULL,
    [TaxTotal] decimal(18,2) NOT NULL,
    [GrandTotal] decimal(18,2) NOT NULL,
    [Notes] nvarchar(400) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_PurchaseOrders] PRIMARY KEY ([Id])
);

CREATE TABLE [SalesCustomers] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [Code] nvarchar(40) NOT NULL,
    [Phone] nvarchar(30) NULL,
    [Email] nvarchar(200) NULL,
    [Address] nvarchar(300) NULL,
    [TaxNumber] nvarchar(60) NULL,
    [CreditLimit] decimal(18,2) NOT NULL,
    [OutstandingBalance] decimal(18,2) NOT NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_SalesCustomers] PRIMARY KEY ([Id])
);

CREATE TABLE [SalesInvoices] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [WarehouseId] uniqueidentifier NOT NULL,
    [CustomerId] uniqueidentifier NOT NULL,
    [SalesOrderId] uniqueidentifier NULL,
    [InvoiceNumber] nvarchar(50) NOT NULL,
    [InvoiceDate] date NOT NULL,
    [DueDate] date NOT NULL,
    [Status] nvarchar(30) NOT NULL,
    [Subtotal] decimal(18,2) NOT NULL,
    [DiscountTotal] decimal(18,2) NOT NULL,
    [TaxTotal] decimal(18,2) NOT NULL,
    [GrandTotal] decimal(18,2) NOT NULL,
    [PaidAmount] decimal(18,2) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_SalesInvoices] PRIMARY KEY ([Id])
);

CREATE TABLE [SalesOrders] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [WarehouseId] uniqueidentifier NOT NULL,
    [CustomerId] uniqueidentifier NOT NULL,
    [OrderNumber] nvarchar(50) NOT NULL,
    [OrderDate] date NOT NULL,
    [IsPosSale] bit NOT NULL,
    [Status] nvarchar(30) NOT NULL,
    [Subtotal] decimal(18,2) NOT NULL,
    [DiscountTotal] decimal(18,2) NOT NULL,
    [TaxTotal] decimal(18,2) NOT NULL,
    [GrandTotal] decimal(18,2) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_SalesOrders] PRIMARY KEY ([Id])
);

CREATE TABLE [SalesPayments] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [CustomerId] uniqueidentifier NOT NULL,
    [SalesInvoiceId] uniqueidentifier NOT NULL,
    [PaymentNumber] nvarchar(50) NOT NULL,
    [PaymentDate] date NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [PaymentMethod] nvarchar(40) NOT NULL,
    [ReferenceNo] nvarchar(80) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_SalesPayments] PRIMARY KEY ([Id])
);

CREATE TABLE [ServiceCatalogItems] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [Code] nvarchar(40) NOT NULL,
    [DurationMinutes] int NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_ServiceCatalogItems] PRIMARY KEY ([Id])
);

CREATE TABLE [StockLedgerEntries] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [WarehouseId] uniqueidentifier NOT NULL,
    [ProductId] uniqueidentifier NOT NULL,
    [TransactionType] nvarchar(30) NOT NULL,
    [QuantityDelta] decimal(18,2) NOT NULL,
    [BalanceAfter] decimal(18,2) NOT NULL,
    [UnitCost] decimal(18,2) NOT NULL,
    [ReferenceType] nvarchar(50) NULL,
    [ReferenceId] nvarchar(80) NULL,
    [BatchNumber] nvarchar(60) NULL,
    [ExpiryDate] date NULL,
    [Notes] nvarchar(300) NULL,
    [TimestampUtc] datetime2 NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_StockLedgerEntries] PRIMARY KEY ([Id])
);

CREATE TABLE [SupplierPayments] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [SupplierId] uniqueidentifier NOT NULL,
    [PurchaseBillId] uniqueidentifier NOT NULL,
    [PaymentNumber] nvarchar(50) NOT NULL,
    [PaymentDate] date NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [PaymentMethod] nvarchar(40) NOT NULL,
    [ReferenceNo] nvarchar(80) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_SupplierPayments] PRIMARY KEY ([Id])
);

CREATE TABLE [Suppliers] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [Code] nvarchar(40) NOT NULL,
    [ContactPerson] nvarchar(120) NULL,
    [Phone] nvarchar(30) NULL,
    [Email] nvarchar(200) NULL,
    [Address] nvarchar(300) NULL,
    [TaxNumber] nvarchar(60) NULL,
    [OutstandingBalance] decimal(18,2) NOT NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_Suppliers] PRIMARY KEY ([Id])
);

CREATE TABLE [UnitsOfMeasure] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [Name] nvarchar(80) NOT NULL,
    [Symbol] nvarchar(20) NOT NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_UnitsOfMeasure] PRIMARY KEY ([Id])
);

CREATE TABLE [Warehouses] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [BranchId] uniqueidentifier NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [Code] nvarchar(40) NOT NULL,
    [IsDefault] bit NOT NULL,
    [AllowNegativeStock] bit NOT NULL,
    [Status] bit NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_Warehouses] PRIMARY KEY ([Id])
);

CREATE TABLE [WarehouseStocks] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [WarehouseId] uniqueidentifier NOT NULL,
    [ProductId] uniqueidentifier NOT NULL,
    [QuantityOnHand] decimal(18,2) NOT NULL,
    [ReservedQuantity] decimal(18,2) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_WarehouseStocks] PRIMARY KEY ([Id])
);

CREATE TABLE [GoodsReceiptItems] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [GoodsReceiptId] uniqueidentifier NOT NULL,
    [PurchaseOrderItemId] uniqueidentifier NOT NULL,
    [ProductId] uniqueidentifier NOT NULL,
    [ReceivedQty] decimal(18,2) NOT NULL,
    [RejectedQty] decimal(18,2) NOT NULL,
    [UnitCost] decimal(18,2) NOT NULL,
    [BatchNumber] nvarchar(60) NULL,
    [ExpiryDate] date NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_GoodsReceiptItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_GoodsReceiptItems_GoodsReceipts_GoodsReceiptId] FOREIGN KEY ([GoodsReceiptId]) REFERENCES [GoodsReceipts] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [HrPayslips] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [PayrollRunId] uniqueidentifier NOT NULL,
    [EmployeeId] uniqueidentifier NOT NULL,
    [BasicSalary] decimal(18,2) NOT NULL,
    [Allowances] decimal(18,2) NOT NULL,
    [Deductions] decimal(18,2) NOT NULL,
    [NetPay] decimal(18,2) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_HrPayslips] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_HrPayslips_HrPayrollRuns_PayrollRunId] FOREIGN KEY ([PayrollRunId]) REFERENCES [HrPayrollRuns] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [JournalEntryLines] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [JournalEntryId] uniqueidentifier NOT NULL,
    [AccountId] uniqueidentifier NOT NULL,
    [DebitAmount] decimal(18,2) NOT NULL,
    [CreditAmount] decimal(18,2) NOT NULL,
    [Memo] nvarchar(200) NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_JournalEntryLines] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_JournalEntryLines_JournalEntries_JournalEntryId] FOREIGN KEY ([JournalEntryId]) REFERENCES [JournalEntries] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [ProjectTasks] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [ProjectId] uniqueidentifier NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [Description] nvarchar(500) NULL,
    [Priority] nvarchar(20) NOT NULL,
    [Status] nvarchar(30) NOT NULL,
    [AssignedUserId] nvarchar(100) NULL,
    [DueDate] date NULL,
    [LoggedHours] decimal(10,2) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_ProjectTasks] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProjectTasks_Projects_ProjectId] FOREIGN KEY ([ProjectId]) REFERENCES [Projects] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [PurchaseOrderItems] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [PurchaseOrderId] uniqueidentifier NOT NULL,
    [ProductId] uniqueidentifier NOT NULL,
    [OrderedQty] decimal(18,2) NOT NULL,
    [ReceivedQty] decimal(18,2) NOT NULL,
    [UnitCost] decimal(18,2) NOT NULL,
    [TaxRate] decimal(5,2) NOT NULL,
    [LineTotal] decimal(18,2) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_PurchaseOrderItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PurchaseOrderItems_PurchaseOrders_PurchaseOrderId] FOREIGN KEY ([PurchaseOrderId]) REFERENCES [PurchaseOrders] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [SalesInvoiceItems] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [SalesInvoiceId] uniqueidentifier NOT NULL,
    [ProductId] uniqueidentifier NOT NULL,
    [Quantity] decimal(18,2) NOT NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    [DiscountAmount] decimal(18,2) NOT NULL,
    [TaxRate] decimal(5,2) NOT NULL,
    [LineTotal] decimal(18,2) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_SalesInvoiceItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_SalesInvoiceItems_SalesInvoices_SalesInvoiceId] FOREIGN KEY ([SalesInvoiceId]) REFERENCES [SalesInvoices] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [SalesOrderItems] (
    [Id] uniqueidentifier NOT NULL,
    [OrganizationId] uniqueidentifier NOT NULL,
    [SalesOrderId] uniqueidentifier NOT NULL,
    [ProductId] uniqueidentifier NOT NULL,
    [Quantity] decimal(18,2) NOT NULL,
    [UnitPrice] decimal(18,2) NOT NULL,
    [DiscountAmount] decimal(18,2) NOT NULL,
    [TaxRate] decimal(5,2) NOT NULL,
    [LineTotal] decimal(18,2) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL,
    [UpdatedAtUtc] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedBy] nvarchar(max) NULL,
    CONSTRAINT [PK_SalesOrderItems] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_SalesOrderItems_SalesOrders_SalesOrderId] FOREIGN KEY ([SalesOrderId]) REFERENCES [SalesOrders] ([Id]) ON DELETE CASCADE
);

CREATE UNIQUE INDEX [IX_AppointmentBookings_OrganizationId_BookingNumber] ON [AppointmentBookings] ([OrganizationId], [BookingNumber]);

CREATE INDEX [IX_AppointmentBookings_OrganizationId_StartAtUtc_EndAtUtc] ON [AppointmentBookings] ([OrganizationId], [StartAtUtc], [EndAtUtc]);

CREATE INDEX [IX_BankAccounts_OrganizationId] ON [BankAccounts] ([OrganizationId]);

CREATE INDEX [IX_BankTransactions_OrganizationId_BankAccountId] ON [BankTransactions] ([OrganizationId], [BankAccountId]);

CREATE INDEX [IX_CrmActivities_OrganizationId_LeadId] ON [CrmActivities] ([OrganizationId], [LeadId]);

CREATE UNIQUE INDEX [IX_CrmLeads_OrganizationId_LeadNumber] ON [CrmLeads] ([OrganizationId], [LeadNumber]);

CREATE INDEX [IX_DocumentRecords_OrganizationId_Category_Status] ON [DocumentRecords] ([OrganizationId], [Category], [Status]);

CREATE UNIQUE INDEX [IX_FinancialPeriods_OrganizationId_Name] ON [FinancialPeriods] ([OrganizationId], [Name]);

CREATE INDEX [IX_GoodsReceiptItems_GoodsReceiptId] ON [GoodsReceiptItems] ([GoodsReceiptId]);

CREATE INDEX [IX_GoodsReceiptItems_OrganizationId_GoodsReceiptId] ON [GoodsReceiptItems] ([OrganizationId], [GoodsReceiptId]);

CREATE UNIQUE INDEX [IX_GoodsReceipts_OrganizationId_ReceiptNumber] ON [GoodsReceipts] ([OrganizationId], [ReceiptNumber]);

CREATE UNIQUE INDEX [IX_HrDepartments_OrganizationId_Code] ON [HrDepartments] ([OrganizationId], [Code]);

CREATE UNIQUE INDEX [IX_HrDesignations_OrganizationId_Code] ON [HrDesignations] ([OrganizationId], [Code]);

CREATE UNIQUE INDEX [IX_HrEmployees_OrganizationId_EmployeeCode] ON [HrEmployees] ([OrganizationId], [EmployeeCode]);

CREATE INDEX [IX_HrLeaveRequests_OrganizationId_EmployeeId] ON [HrLeaveRequests] ([OrganizationId], [EmployeeId]);

CREATE UNIQUE INDEX [IX_HrPayrollRuns_OrganizationId_Year_Month] ON [HrPayrollRuns] ([OrganizationId], [Year], [Month]);

CREATE INDEX [IX_HrPayslips_OrganizationId_PayrollRunId] ON [HrPayslips] ([OrganizationId], [PayrollRunId]);

CREATE INDEX [IX_HrPayslips_PayrollRunId] ON [HrPayslips] ([PayrollRunId]);

CREATE UNIQUE INDEX [IX_InventoryBrands_OrganizationId_Name] ON [InventoryBrands] ([OrganizationId], [Name]);

CREATE UNIQUE INDEX [IX_InventoryCategories_OrganizationId_Name] ON [InventoryCategories] ([OrganizationId], [Name]);

CREATE UNIQUE INDEX [IX_InventoryProducts_OrganizationId_Sku] ON [InventoryProducts] ([OrganizationId], [Sku]);

CREATE UNIQUE INDEX [IX_JournalEntries_OrganizationId_EntryNumber] ON [JournalEntries] ([OrganizationId], [EntryNumber]);

CREATE INDEX [IX_JournalEntryLines_JournalEntryId] ON [JournalEntryLines] ([JournalEntryId]);

CREATE INDEX [IX_JournalEntryLines_OrganizationId_JournalEntryId] ON [JournalEntryLines] ([OrganizationId], [JournalEntryId]);

CREATE UNIQUE INDEX [IX_LedgerAccounts_OrganizationId_Code] ON [LedgerAccounts] ([OrganizationId], [Code]);

CREATE UNIQUE INDEX [IX_Projects_OrganizationId_Code] ON [Projects] ([OrganizationId], [Code]);

CREATE INDEX [IX_ProjectTasks_OrganizationId_ProjectId] ON [ProjectTasks] ([OrganizationId], [ProjectId]);

CREATE INDEX [IX_ProjectTasks_ProjectId] ON [ProjectTasks] ([ProjectId]);

CREATE UNIQUE INDEX [IX_PurchaseBills_OrganizationId_BillNumber] ON [PurchaseBills] ([OrganizationId], [BillNumber]);

CREATE INDEX [IX_PurchaseOrderItems_OrganizationId_PurchaseOrderId] ON [PurchaseOrderItems] ([OrganizationId], [PurchaseOrderId]);

CREATE INDEX [IX_PurchaseOrderItems_PurchaseOrderId] ON [PurchaseOrderItems] ([PurchaseOrderId]);

CREATE UNIQUE INDEX [IX_PurchaseOrders_OrganizationId_OrderNumber] ON [PurchaseOrders] ([OrganizationId], [OrderNumber]);

CREATE UNIQUE INDEX [IX_SalesCustomers_OrganizationId_Code] ON [SalesCustomers] ([OrganizationId], [Code]);

CREATE INDEX [IX_SalesInvoiceItems_OrganizationId_SalesInvoiceId] ON [SalesInvoiceItems] ([OrganizationId], [SalesInvoiceId]);

CREATE INDEX [IX_SalesInvoiceItems_SalesInvoiceId] ON [SalesInvoiceItems] ([SalesInvoiceId]);

CREATE UNIQUE INDEX [IX_SalesInvoices_OrganizationId_InvoiceNumber] ON [SalesInvoices] ([OrganizationId], [InvoiceNumber]);

CREATE INDEX [IX_SalesOrderItems_OrganizationId_SalesOrderId] ON [SalesOrderItems] ([OrganizationId], [SalesOrderId]);

CREATE INDEX [IX_SalesOrderItems_SalesOrderId] ON [SalesOrderItems] ([SalesOrderId]);

CREATE UNIQUE INDEX [IX_SalesOrders_OrganizationId_OrderNumber] ON [SalesOrders] ([OrganizationId], [OrderNumber]);

CREATE UNIQUE INDEX [IX_SalesPayments_OrganizationId_PaymentNumber] ON [SalesPayments] ([OrganizationId], [PaymentNumber]);

CREATE UNIQUE INDEX [IX_ServiceCatalogItems_OrganizationId_Code] ON [ServiceCatalogItems] ([OrganizationId], [Code]);

CREATE INDEX [IX_StockLedgerEntries_OrganizationId_ProductId_TimestampUtc] ON [StockLedgerEntries] ([OrganizationId], [ProductId], [TimestampUtc]);

CREATE UNIQUE INDEX [IX_SupplierPayments_OrganizationId_PaymentNumber] ON [SupplierPayments] ([OrganizationId], [PaymentNumber]);

CREATE UNIQUE INDEX [IX_Suppliers_OrganizationId_Code] ON [Suppliers] ([OrganizationId], [Code]);

CREATE UNIQUE INDEX [IX_UnitsOfMeasure_OrganizationId_Symbol] ON [UnitsOfMeasure] ([OrganizationId], [Symbol]);

CREATE UNIQUE INDEX [IX_Warehouses_OrganizationId_Code] ON [Warehouses] ([OrganizationId], [Code]);

CREATE UNIQUE INDEX [IX_WarehouseStocks_OrganizationId_WarehouseId_ProductId] ON [WarehouseStocks] ([OrganizationId], [WarehouseId], [ProductId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261209073255_AddOperationsSuiteModules', N'10.0.12');

COMMIT;
GO

