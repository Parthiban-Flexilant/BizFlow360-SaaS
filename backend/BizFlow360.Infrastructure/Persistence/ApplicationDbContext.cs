using System.Reflection;
using BizFlow360.Application.Common.Exceptions;
using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Domain.Common;
using BizFlow360.Domain.Entities;
using BizFlow360.Domain.Entities.Garage;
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
