using BizFlow360.Application.Common.Interfaces;
using BizFlow360.Infrastructure.Identity;
using BizFlow360.Infrastructure.Persistence;
using BizFlow360.Infrastructure.Persistence.Repositories;
using BizFlow360.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace BizFlow360.Infrastructure;

/// <summary>
/// DI extension for the Infrastructure layer.
/// Configures Microsoft SQL Server 2022 EF Core 10 provider, ASP.NET Identity, and database health checks.
/// </summary>
public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── SQL Server Database with Microsoft.EntityFrameworkCore.SqlServer Provider ─────
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseSqlServer(connectionString, sqlServerOptions =>
            {
                sqlServerOptions.CommandTimeout(60);
                sqlServerOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(5),
                    errorNumbersToAdd: null);
                sqlServerOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
            });
        });

        // ── Database Health Check ───────────────────────────────────────────
        services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>(
                name: "sqlserver-database",
                tags: ["database", "ready"]);

        // ── ASP.NET Core Identity ───────────────────────────────────────────
        services.AddIdentity<ApplicationUser, IdentityRole>(opts =>
        {
            opts.Password.RequiredLength = 8;
            opts.Password.RequireNonAlphanumeric = false;
            opts.User.RequireUniqueEmail = true;
            opts.Lockout.MaxFailedAccessAttempts = 5;
            opts.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        // ── Repositories & Unit of Work ─────────────────────────────────────
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<ICoreSaasRepository, CoreSaasRepository>();
        services.AddScoped<IInventoryPurchaseRepository, InventoryPurchaseRepository>();
        services.AddScoped<IInventoryPurchaseProRepository, InventoryPurchaseProRepository>();
        services.AddScoped<ISalesCrmBookingRepository, SalesCrmBookingRepository>();
        services.AddScoped<ISalesCrmBookingProRepository, SalesCrmBookingProRepository>();
        services.AddScoped<IAccountingHrRepository, AccountingHrRepository>();
        services.AddScoped<IProjectDocumentDashboardRepository, ProjectDocumentDashboardRepository>();
        services.AddScoped<IFinanceHrProjectsDocsProRepository, FinanceHrProjectsDocsProRepository>();
        services.AddDataProtection();
        services.AddSingleton<BizFlow360.Application.Common.Interfaces.ISecretProtector, BizFlow360.Infrastructure.Services.DataProtectionSecretProtector>();
        services.AddScoped<BizFlow360.Application.Common.Interfaces.IEmailSenderService, BizFlow360.Infrastructure.Services.SmtpEmailSenderService>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IGarageRepository, GarageRepository>();
        services.AddScoped<IGarageEnhancementRepository, GarageEnhancementRepository>();
        services.AddScoped<ITuitionPhase1Repository, TuitionPhase1Repository>();
        services.AddScoped<ITuitionPhase2Repository, TuitionPhase2Repository>();
        services.AddScoped<ITuitionPhase3Repository, TuitionPhase3Repository>();
        services.AddScoped<ITuitionPhase4Repository, TuitionPhase4Repository>();
        services.AddScoped<ITuitionEnhancementRepository, TuitionEnhancementRepository>();
        services.AddScoped<ITuitionMasterSeeder, TuitionMasterSeeder>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── Multi-Tenancy & Service Implementations ────────────────────────
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentOrganizationService, CurrentOrganizationService>();
        services.AddScoped<ITenantContext, HttpTenantContext>();
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IIdentityService, IdentityService>();

        return services;
    }
}
