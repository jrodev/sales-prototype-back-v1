using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Sales.BuildingBlocks.Application.Behaviors;
using Sales.BuildingBlocks.Application.Tenancy;

namespace Sales.BuildingBlocks.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registra MediatR con sus comportamientos (validación y logging), los validadores de los
    /// ensamblados indicados y el contexto de tenant y de correlación.
    /// </summary>
    public static IServiceCollection AddApplicationBuildingBlocks(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblies(assemblies);
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssemblies(assemblies, includeInternalTypes: true);

        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<ITenantContextSetter>(sp => sp.GetRequiredService<TenantContext>());

        services.AddScoped<CorrelationContext>();
        services.AddScoped<ICorrelationContext>(sp => sp.GetRequiredService<CorrelationContext>());
        services.AddScoped<ICorrelationContextSetter>(sp => sp.GetRequiredService<CorrelationContext>());

        return services;
    }
}
