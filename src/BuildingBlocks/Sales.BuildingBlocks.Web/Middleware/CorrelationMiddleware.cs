using Microsoft.AspNetCore.Http;
using Sales.BuildingBlocks.Application.Tenancy;
using Serilog.Context;
using HeaderNames = Sales.BuildingBlocks.Application.Tenancy.HeaderNames;

namespace Sales.BuildingBlocks.Web.Middleware;

/// <summary>
/// Toma <c>X-Correlation-Id</c> de la petición (o genera uno), lo deja en el contexto,
/// lo devuelve en la respuesta y lo agrega a los logs.
/// </summary>
public sealed class CorrelationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ICorrelationContextSetter correlationSetter, ICorrelationContext correlation)
    {
        var incoming = context.Request.Headers[HeaderNames.CorrelationId].FirstOrDefault();
        correlationSetter.Set(string.IsNullOrWhiteSpace(incoming) || incoming.Length > 100 ? Guid.NewGuid().ToString("N") : incoming);

        var correlationId = correlation.CorrelationId;
        context.Response.Headers[HeaderNames.CorrelationId] = correlationId;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }
}
