using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Sales.BuildingBlocks.Web.Errors;
using Sales.BuildingBlocks.Web.Middleware;

namespace Sales.BuildingBlocks.Web;

public static class WebBuildingBlocksExtensions
{
    /// <summary>Registra el manejo de errores (ProblemDetails).</summary>
    public static IServiceCollection AddWebBuildingBlocks(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        return services;
    }

    /// <summary>
    /// Agrega, en este orden: manejador de errores, correlación y tenant.
    /// Debe llamarse antes de mapear los endpoints.
    /// </summary>
    public static IApplicationBuilder UseWebBuildingBlocks(this IApplicationBuilder app)
    {
        app.UseExceptionHandler();
        app.UseMiddleware<CorrelationMiddleware>();
        app.UseMiddleware<TenantMiddleware>();
        return app;
    }
}
