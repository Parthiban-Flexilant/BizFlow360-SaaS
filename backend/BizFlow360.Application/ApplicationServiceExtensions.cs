using BizFlow360.Application.Common.Behaviours;
using BizFlow360.Application.Garage;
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

        services.AddScoped<IGarageService, GarageService>();

        return services;
    }
}
