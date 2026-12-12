using System.Reflection;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Entities.Accounting;
using BizFlow360.Domain.Entities.Appointments;
using BizFlow360.Domain.Entities.CoreSaas;
using BizFlow360.Domain.Entities.Crm;
using BizFlow360.Domain.Entities.Garage;
using BizFlow360.Domain.Entities.Hr;
using BizFlow360.Domain.Entities.Inventory;
using BizFlow360.Domain.Entities.Projects;
using BizFlow360.Domain.Entities.Purchase;
using BizFlow360.Domain.Entities.Sales;
using BizFlow360.Domain.Entities.Tuition;
using BizFlow360.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BizFlow360.Infrastructure.Persistence;

/// <summary>
/// The central EF Core DbContext for BizFlow 360 using Microsoft SQL Server 2022 Express.
/// Integrates ASP.NET Core Identity tables and multi-tenant domain aggregates.
/// Enforces:
///  - UTF8MB4 character set across tables
///  - Global decimal precision conventions (18, 2)
///  - Automatic UTC audit timestamps (CreatedAtUtc, UpdatedAtUtc)
///  - Secure Multi-Tenancy: Global Query Filters & automatic tenant isolation on SaveChanges
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly ICurrentOrganizationService? _currentOrgService;
    private readonly ITenantContext? _tenantContext;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentOrganizationService? currentOrgService = null,
        ITenantContext? tenantContext = null)
        : base(options)
    {
        _currentOrgService = currentOrgService;
        _tenantContext = tenantContext;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TenantUser> TenantUsers => Set<TenantUser>();

    // Common Multi-Tenant SaaS Aggregates
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationMember> OrganizationMembers => Set<OrganizationMember>();
    public DbSet<Branch> Branches => Set<Branch>();

    // Authentication & Session Persistence
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    // Garage MVP Module
    public DbSet<GarageCustomer> GarageCustomers => Set<GarageCustomer>();
    public DbSet<GarageVehicle> GarageVehicles => Set<GarageVehicle>();
    public DbSet<GarageJobCard> GarageJobCards => Set<GarageJobCard>();
    public DbSet<GarageJobCardItem> GarageJobCardItems => Set<GarageJobCardItem>();
    public DbSet<GarageJobCardStatusHistory> GarageJobCardStatusHistories => Set<GarageJobCardStatusHistory>();
    public DbSet<GaragePayment> GaragePayments => Set<GaragePayment>();
    public DbSet<GarageServicePackage> GarageServicePackages => Set<GarageServicePackage>();
    public DbSet<GarageVehicleInspection> GarageVehicleInspections => Set<GarageVehicleInspection>();
    public DbSet<GarageInspectionItem> GarageInspectionItems => Set<GarageInspectionItem>();
    public DbSet<GarageEstimate> GarageEstimates => Set<GarageEstimate>();
    public DbSet<GarageServiceReminder> GarageServiceReminders => Set<GarageServiceReminder>();

    // Tuition Centre Module (Phase 1)
    public DbSet<TuitionCourseCategory> TuitionCourseCategories => Set<TuitionCourseCategory>();
    public DbSet<TuitionCourseLevel> TuitionCourseLevels => Set<TuitionCourseLevel>();
    public DbSet<TuitionClassGrade> TuitionClassGrades => Set<TuitionClassGrade>();
    public DbSet<TuitionAcademicYear> TuitionAcademicYears => Set<TuitionAcademicYear>();
    public DbSet<TuitionBatchType> TuitionBatchTypes => Set<TuitionBatchType>();
    public DbSet<TuitionFeeType> TuitionFeeTypes => Set<TuitionFeeType>();
    public DbSet<TuitionPaymentMethod> TuitionPaymentMethods => Set<TuitionPaymentMethod>();
    public DbSet<TuitionExamType> TuitionExamTypes => Set<TuitionExamType>();
    public DbSet<TuitionGradeScale> TuitionGradeScales => Set<TuitionGradeScale>();
    public DbSet<TuitionGuardianRelationship> TuitionGuardianRelationships => Set<TuitionGuardianRelationship>();
    public DbSet<TuitionStudentType> TuitionStudentTypes => Set<TuitionStudentType>();
    public DbSet<TuitionAttendanceStatus> TuitionAttendanceStatuses => Set<TuitionAttendanceStatus>();
    public DbSet<TuitionSubject> TuitionSubjects => Set<TuitionSubject>();
    public DbSet<TuitionStudent> TuitionStudents => Set<TuitionStudent>();
    public DbSet<TuitionGuardian> TuitionGuardians => Set<TuitionGuardian>();
    public DbSet<TuitionStudentGuardian> TuitionStudentGuardians => Set<TuitionStudentGuardian>();
    public DbSet<TuitionCourse> TuitionCourses => Set<TuitionCourse>();
    public DbSet<TuitionCourseSubject> TuitionCourseSubjects => Set<TuitionCourseSubject>();
    public DbSet<TuitionTeacher> TuitionTeachers => Set<TuitionTeacher>();
    public DbSet<TuitionBatch> TuitionBatches => Set<TuitionBatch>();
    public DbSet<TuitionBatchSubject> TuitionBatchSubjects => Set<TuitionBatchSubject>();
    public DbSet<TuitionEnrollment> TuitionEnrollments => Set<TuitionEnrollment>();

    // Tuition Centre Module (Phase 2 — Sessions & Attendance)
    public DbSet<TuitionBatchSession> TuitionBatchSessions => Set<TuitionBatchSession>();
    public DbSet<TuitionAttendance> TuitionAttendances => Set<TuitionAttendance>();
    public DbSet<TuitionAttendanceAudit> TuitionAttendanceAudits => Set<TuitionAttendanceAudit>();

    // Tuition Centre Module (Phase 3 — Fees, Invoices & Payments)
    public DbSet<TuitionFeePlan> TuitionFeePlans => Set<TuitionFeePlan>();
    public DbSet<TuitionInvoice> TuitionInvoices => Set<TuitionInvoice>();
    public DbSet<TuitionInvoiceItem> TuitionInvoiceItems => Set<TuitionInvoiceItem>();
    public DbSet<TuitionPayment> TuitionPayments => Set<TuitionPayment>();
    public DbSet<TuitionPaymentAllocation> TuitionPaymentAllocations => Set<TuitionPaymentAllocation>();

    // Tuition Centre Module (Phase 4 — Exams & Results)
    public DbSet<TuitionExam> TuitionExams => Set<TuitionExam>();
    public DbSet<TuitionExamResult> TuitionExamResults => Set<TuitionExamResult>();
    public DbSet<TuitionInstituteProfile> TuitionInstituteProfiles => Set<TuitionInstituteProfile>();
    public DbSet<TuitionNotice> TuitionNotices => Set<TuitionNotice>();
    public DbSet<TuitionCommunicationLog> TuitionCommunicationLogs => Set<TuitionCommunicationLog>();
    public DbSet<TuitionBatchTransfer> TuitionBatchTransfers => Set<TuitionBatchTransfer>();
    public DbSet<TuitionScholarship> TuitionScholarships => Set<TuitionScholarship>();

    // Core SaaS Expansion
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<OrganizationSubscription> OrganizationSubscriptions => Set<OrganizationSubscription>();
    public DbSet<AuditLogEntry> AuditLogEntries => Set<AuditLogEntry>();
    public DbSet<AppNotification> AppNotifications => Set<AppNotification>();
    public DbSet<NumberingSequence> NumberingSequences => Set<NumberingSequence>();
    public DbSet<OrganizationSetting> OrganizationSettings => Set<OrganizationSetting>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<OrganizationApiKey> OrganizationApiKeys => Set<OrganizationApiKey>();
    public DbSet<OrganizationWebhook> OrganizationWebhooks => Set<OrganizationWebhook>();
    public DbSet<UserSessionLog> UserSessionLogs => Set<UserSessionLog>();
    public DbSet<EmailDeliveryLog> EmailDeliveryLogs => Set<EmailDeliveryLog>();

    // Module A & B: Inventory & Purchase
    public DbSet<InventoryCategory> InventoryCategories => Set<InventoryCategory>();
    public DbSet<InventoryBrand> InventoryBrands => Set<InventoryBrand>();
    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<InventoryProduct> InventoryProducts => Set<InventoryProduct>();
    public DbSet<WarehouseStock> WarehouseStocks => Set<WarehouseStock>();
    public DbSet<StockLedgerEntry> StockLedgerEntries => Set<StockLedgerEntry>();
    public DbSet<InventoryStockCount> InventoryStockCounts => Set<InventoryStockCount>();
    public DbSet<InventoryBatchLot> InventoryBatchLots => Set<InventoryBatchLot>();
    public DbSet<PurchaseRequisition> PurchaseRequisitions => Set<PurchaseRequisition>();
    public DbSet<PurchaseReturn> PurchaseReturns => Set<PurchaseReturn>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptItem> GoodsReceiptItems => Set<GoodsReceiptItem>();
    public DbSet<PurchaseBill> PurchaseBills => Set<PurchaseBill>();
    public DbSet<SupplierPayment> SupplierPayments => Set<SupplierPayment>();

    // Module C, D, E: Sales & POS, CRM, Appointments
    public DbSet<SalesCustomer> SalesCustomers => Set<SalesCustomer>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderItem> SalesOrderItems => Set<SalesOrderItem>();
    public DbSet<SalesInvoice> SalesInvoices => Set<SalesInvoice>();
    public DbSet<SalesInvoiceItem> SalesInvoiceItems => Set<SalesInvoiceItem>();
    public DbSet<SalesPayment> SalesPayments => Set<SalesPayment>();
    public DbSet<CrmLead> CrmLeads => Set<CrmLead>();
    public DbSet<CrmActivity> CrmActivities => Set<CrmActivity>();
    public DbSet<ServiceCatalogItem> ServiceCatalogItems => Set<ServiceCatalogItem>();
    public DbSet<AppointmentBooking> AppointmentBookings => Set<AppointmentBooking>();
    public DbSet<PosCashierShift> PosCashierShifts => Set<PosCashierShift>();
    public DbSet<SalesQuotation> SalesQuotations => Set<SalesQuotation>();
    public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
    public DbSet<CrmDeal> CrmDeals => Set<CrmDeal>();
    public DbSet<AppointmentStaffSchedule> AppointmentStaffSchedules => Set<AppointmentStaffSchedule>();
    public DbSet<AppointmentHoliday> AppointmentHolidays => Set<AppointmentHoliday>();

    // Module F & G: Accounting & HR/Payroll
    public DbSet<LedgerAccount> LedgerAccounts => Set<LedgerAccount>();
    public DbSet<FinancialPeriod> FinancialPeriods => Set<FinancialPeriod>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalEntryLine> JournalEntryLines => Set<JournalEntryLine>();
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<BankTransaction> BankTransactions => Set<BankTransaction>();
    public DbSet<Department> HrDepartments => Set<Department>();
    public DbSet<Designation> HrDesignations => Set<Designation>();
    public DbSet<Employee> HrEmployees => Set<Employee>();
    public DbSet<LeaveRequest> HrLeaveRequests => Set<LeaveRequest>();
    public DbSet<PayrollRun> HrPayrollRuns => Set<PayrollRun>();
    public DbSet<Payslip> HrPayslips => Set<Payslip>();

    // Module H & I: Projects & Documents
    public DbSet<ProjectItem> Projects => Set<ProjectItem>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<DocumentRecord> DocumentRecords => Set<DocumentRecord>();
    public DbSet<ExpenseClaim> ExpenseClaims => Set<ExpenseClaim>();
    public DbSet<HrAttendanceLog> HrAttendanceLogs => Set<HrAttendanceLog>();
    public DbSet<HrEmployeeLoan> HrEmployeeLoans => Set<HrEmployeeLoan>();
    public DbSet<ProjectMilestone> ProjectMilestones => Set<ProjectMilestone>();
    public DbSet<ProjectTimesheet> ProjectTimesheets => Set<ProjectTimesheet>();
    public DbSet<DocumentFolder> DocumentFolders => Set<DocumentFolder>();
    public DbSet<DocumentMetadata> DocumentMetadatas => Set<DocumentMetadata>();

    /// <summary>
    /// Current tenant organization ID evaluated per query for EF Core Global Query Filters.
    /// Returns Guid.Empty when no tenant context is present, ensuring safe evaluation without nullable unboxing errors.
    /// </summary>
    public Guid CurrentOrganizationId => _currentOrgService?.OrganizationId ?? Guid.Empty;

    /// <summary>
    /// Current tenant ID evaluated per query for EF Core Global Query Filters on ITenantScoped entities.
    /// Resolves through ITenantContext if available; falls back to ICurrentOrganizationService.OrganizationId.
    /// Returns Guid.Empty when no tenant context is present, ensuring safe evaluation without nullable unboxing errors.
    /// </summary>
    public Guid CurrentTenantId
    {
        get
        {
            if (_tenantContext?.TryGetTenantId(out var tenantId) == true && tenantId != Guid.Empty)
            {
                return tenantId;
            }

            return _currentOrgService?.OrganizationId ?? Guid.Empty;
        }
    }

    /// <summary>
    /// Whether the current principal is an authorized platform-level administrator.
    /// </summary>
    public bool IsPlatformAdmin => _currentOrgService?.IsPlatformAdmin ?? false;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // Global convention: all decimal properties across all entities default to precision 18, scale 2
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // Configures ASP.NET Core Identity tables

        modelBuilder.Ignore<DomainEvent>();

        // Auto-discover and apply all IEntityTypeConfiguration<T> implementations in this assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Apply secure Global Query Filters to all tenant-owned entities (IOrganizationScoped)
        ApplyTenantQueryFilters(modelBuilder);
    }

    /// <summary>
    /// Dynamically applies EF Core Global Query Filters to every entity type implementing:
    ///  - IOrganizationScoped: evaluates dynamically against CurrentOrganizationId and IsPlatformAdmin.
    ///  - ITenantScoped: evaluates dynamically against CurrentTenantId and IsPlatformAdmin.
    /// </summary>
    private void ApplyTenantQueryFilters(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IOrganizationScoped).IsAssignableFrom(entityType.ClrType))
            {
                var method = typeof(ApplicationDbContext)
                    .GetMethod(nameof(ConfigureOrganizationFilter), BindingFlags.NonPublic | BindingFlags.Instance)?
                    .MakeGenericMethod(entityType.ClrType);

                method?.Invoke(this, [modelBuilder]);
            }
            else if (typeof(ITenantScoped).IsAssignableFrom(entityType.ClrType))
            {
                var method = typeof(ApplicationDbContext)
                    .GetMethod(nameof(ConfigureTenantScopedFilter), BindingFlags.NonPublic | BindingFlags.Instance)?
                    .MakeGenericMethod(entityType.ClrType);

                method?.Invoke(this, [modelBuilder]);
            }
        }
    }

    /// <summary>
    /// Helper method invoked via reflection to register typed query filter for IOrganizationScoped entities.
    /// </summary>
    private void ConfigureOrganizationFilter<TEntity>(ModelBuilder modelBuilder) where TEntity : class, IOrganizationScoped
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e =>
            IsPlatformAdmin || (CurrentOrganizationId != Guid.Empty && e.OrganizationId == CurrentOrganizationId));
    }

    /// <summary>
    /// Helper method invoked via reflection to register typed query filter for ITenantScoped entities.
    /// </summary>
    private void ConfigureTenantScopedFilter<TEntity>(ModelBuilder modelBuilder) where TEntity : class, ITenantScoped
    {
        modelBuilder.Entity<TEntity>().HasQueryFilter(e =>
            IsPlatformAdmin || (CurrentTenantId != Guid.Empty && e.TenantId == CurrentTenantId));
    }

    public override int SaveChanges()
    {
        ApplyAuditInformation();
        ApplyTenantScope();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditInformation();
        ApplyTenantScope();
        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Intercepts entity state changes to ensure CreatedAtUtc and UpdatedAtUtc are always recorded in UTC.
    /// </summary>
    private void ApplyAuditInformation()
    {
        var entries = ChangeTracker.Entries<AuditableEntity>();
        var utcNow = DateTime.UtcNow;

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(nameof(AuditableEntity.CreatedAtUtc)).CurrentValue = utcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(AuditableEntity.UpdatedAtUtc)).CurrentValue = utcNow;
            }
        }
    }

    /// <summary>
    /// Enforces multi-tenant data isolation on write operations across both IOrganizationScoped and ITenantScoped entities:
    /// 1. Added: Automatically assigns authenticated tenant/organization ID. Rejects mismatched cross-tenant inserts.
    /// 2. Modified: Strictly forbids mutating tenant/organization ID and prevents modifying cross-tenant entities.
    /// 3. Deleted: Strictly prevents deleting cross-tenant entities.
    /// </summary>
    private void ApplyTenantScope()
    {
        ApplyOrganizationScope();
        ApplyTenantScoped();
    }

    /// <summary>
    /// Enforces multi-tenant data isolation on write operations for IOrganizationScoped entities.
    /// </summary>
    private void ApplyOrganizationScope()
    {
        var entries = ChangeTracker.Entries<IOrganizationScoped>();

        foreach (var entry in entries)
        {
            var orgIdProp = entry.Property(nameof(IOrganizationScoped.OrganizationId));

            if (entry.State == EntityState.Added)
            {
                var entityOrgId = (Guid)(orgIdProp.CurrentValue ?? Guid.Empty);

                if (IsPlatformAdmin)
                {
                    // Platform admin can specify OrganizationId or default to CurrentOrganizationId
                    if (entityOrgId == Guid.Empty && CurrentOrganizationId != Guid.Empty)
                    {
                        orgIdProp.CurrentValue = CurrentOrganizationId;
                    }
                }
                else
                {
                    var currentOrgId = CurrentOrganizationId;
                    if (currentOrgId == Guid.Empty)
                    {
                        throw new ForbiddenException(
                            $"Cannot create tenant-scoped entity '{entry.Entity.GetType().Name}' without an active organization context.");
                    }

                    if (entityOrgId == Guid.Empty)
                    {
                        // Automatic server-side stamping of authenticated OrganizationId
                        orgIdProp.CurrentValue = currentOrgId;
                    }
                    else if (entityOrgId != currentOrgId)
                    {
                        // Cross-tenant insertion attempt blocked
                        throw new ForbiddenException(
                            $"Cross-tenant insert rejected. Attempted to create entity '{entry.Entity.GetType().Name}' for Organization '{entityOrgId}', but active tenant is '{currentOrgId}'.");
                    }
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                // Never allow mutating OrganizationId on existing records
                if (orgIdProp.IsModified && !Equals(orgIdProp.OriginalValue, orgIdProp.CurrentValue))
                {
                    throw new ForbiddenException(
                        $"Modifying the OrganizationId of an existing '{entry.Entity.GetType().Name}' is strictly prohibited.");
                }

                if (!IsPlatformAdmin)
                {
                    var currentOrgId = CurrentOrganizationId;
                    var existingOrgId = (Guid)(orgIdProp.OriginalValue ?? Guid.Empty);

                    if (currentOrgId == Guid.Empty || existingOrgId != currentOrgId)
                    {
                        throw new ForbiddenException(
                            $"Cross-tenant update rejected. Cannot modify entity '{entry.Entity.GetType().Name}' belonging to Organization '{existingOrgId}'.");
                    }
                }
            }
            else if (entry.State == EntityState.Deleted)
            {
                if (!IsPlatformAdmin)
                {
                    var currentOrgId = CurrentOrganizationId;
                    var existingOrgId = (Guid)(orgIdProp.CurrentValue ?? orgIdProp.OriginalValue ?? Guid.Empty);

                    if (currentOrgId == Guid.Empty || existingOrgId != currentOrgId)
                    {
                        throw new ForbiddenException(
                            $"Cross-tenant delete rejected. Cannot delete entity '{entry.Entity.GetType().Name}' belonging to Organization '{existingOrgId}'.");
                    }
                }
            }
        }
    }

    /// <summary>
    /// Enforces multi-tenant data isolation on write operations for ITenantScoped entities.
    /// </summary>
    private void ApplyTenantScoped()
    {
        var entries = ChangeTracker.Entries<ITenantScoped>();

        foreach (var entry in entries)
        {
            var tenantIdProp = entry.Property(nameof(ITenantScoped.TenantId));

            if (entry.State == EntityState.Added)
            {
                var entityTenantId = (Guid)(tenantIdProp.CurrentValue ?? Guid.Empty);

                if (IsPlatformAdmin)
                {
                    // Platform admin can specify TenantId or default to CurrentTenantId
                    if (entityTenantId == Guid.Empty && CurrentTenantId != Guid.Empty)
                    {
                        tenantIdProp.CurrentValue = CurrentTenantId;
                    }
                }
                else
                {
                    var currentTenantId = CurrentTenantId;
                    if (currentTenantId == Guid.Empty)
                    {
                        throw new ForbiddenException(
                            $"Cannot create tenant-scoped entity '{entry.Entity.GetType().Name}' without an active tenant context.");
                    }

                    if (entityTenantId == Guid.Empty)
                    {
                        // Automatic server-side stamping of authenticated TenantId
                        tenantIdProp.CurrentValue = currentTenantId;
                    }
                    else if (entityTenantId != currentTenantId)
                    {
                        // Cross-tenant insertion attempt blocked
                        throw new ForbiddenException(
                            $"Cross-tenant insert rejected. Attempted to create entity '{entry.Entity.GetType().Name}' for Tenant '{entityTenantId}', but active tenant is '{currentTenantId}'.");
                    }
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                // Never allow mutating TenantId on existing records
                if (tenantIdProp.IsModified && !Equals(tenantIdProp.OriginalValue, tenantIdProp.CurrentValue))
                {
                    throw new ForbiddenException(
                        $"Modifying the TenantId of an existing '{entry.Entity.GetType().Name}' is strictly prohibited.");
                }

                if (!IsPlatformAdmin)
                {
                    var currentTenantId = CurrentTenantId;
                    var existingTenantId = (Guid)(tenantIdProp.OriginalValue ?? Guid.Empty);

                    if (currentTenantId == Guid.Empty || existingTenantId != currentTenantId)
                    {
                        throw new ForbiddenException(
                            $"Cross-tenant update rejected. Cannot modify entity '{entry.Entity.GetType().Name}' belonging to Tenant '{existingTenantId}'.");
                    }
                }
            }
            else if (entry.State == EntityState.Deleted)
            {
                if (!IsPlatformAdmin)
                {
                    var currentTenantId = CurrentTenantId;
                    var existingTenantId = (Guid)(tenantIdProp.CurrentValue ?? tenantIdProp.OriginalValue ?? Guid.Empty);

                    if (currentTenantId == Guid.Empty || existingTenantId != currentTenantId)
                    {
                        throw new ForbiddenException(
                            $"Cross-tenant delete rejected. Cannot delete entity '{entry.Entity.GetType().Name}' belonging to Tenant '{existingTenantId}'.");
                    }
                }
            }
        }
    }
}
