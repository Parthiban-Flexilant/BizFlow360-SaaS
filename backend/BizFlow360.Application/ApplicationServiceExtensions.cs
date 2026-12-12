using BizFlow360.Application.Common.Behaviours;
using BizFlow360.Application.CoreSaas;
using BizFlow360.Application.Garage;
using BizFlow360.Application.Operations;
using BizFlow360.Application.Tuition;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace BizFlow360.Application;

/// <summary>
/// DI extension for the Application layer.
/// Called once from BizFlow360.API → Program.cs.
/// Registers MediatR, pipeline behaviours, and FluentValidation validators.
/// </summary>
public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(ApplicationServiceExtensions).Assembly;

        // MediatR — auto-discovers all IRequestHandler<,> in this assembly
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);

            // Pipeline: Logging → Validation → Handler
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
        });

        // FluentValidation — auto-discovers all validators in this assembly
        foreach (var scanResult in AssemblyScanner.FindValidatorsInAssembly(assembly))
        {
            services.AddTransient(scanResult.InterfaceType, scanResult.ValidatorType);
        }

        services.AddScoped<ICoreSaasService, CoreSaasService>();
        services.AddScoped<IInventoryPurchaseService, InventoryPurchaseService>();
        services.AddScoped<IInventoryPurchaseProService, InventoryPurchaseProService>();
        services.AddScoped<ISalesCrmBookingService, SalesCrmBookingService>();
        services.AddScoped<ISalesCrmBookingProService, SalesCrmBookingProService>();
        services.AddScoped<IAccountingHrService, AccountingHrService>();
        services.AddScoped<IProjectDocumentDashboardService, ProjectDocumentDashboardService>();
        services.AddScoped<IFinanceHrProjectsDocsProService, FinanceHrProjectsDocsProService>();
        services.AddScoped<IGarageService, GarageService>();
        services.AddScoped<IGarageEnhancementService, GarageEnhancementService>();
        services.AddScoped<ITuitionPhase1Service, TuitionPhase1Service>();
        services.AddScoped<ITuitionPhase2Service, TuitionPhase2Service>();
        services.AddScoped<ITuitionPhase3Service, TuitionPhase3Service>();
        services.AddScoped<ITuitionPhase4Service, TuitionPhase4Service>();
        services.AddScoped<ITuitionEnhancementService, TuitionEnhancementService>();

        return services;
    }
}
