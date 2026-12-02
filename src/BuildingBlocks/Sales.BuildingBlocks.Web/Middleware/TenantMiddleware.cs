using Microsoft.AspNetCore.Http;
using Sales.BuildingBlocks.Application.Tenancy;
using Serilog.Context;
using HeaderNames = Sales.BuildingBlocks.Application.Tenancy.HeaderNames;

namespace Sales.BuildingBlocks.Web.Middleware;

/// <summary>
/// Resuelve el tenant desde la cabecera <c>X-Tenant-Id</c> y lo deja en <see cref="ITenantContext"/>.
/// Rechaza con 400 las peticiones sin tenant válido. Los endpoints <c>/health</c> quedan exentos.
/// Mecanismo provisional: el Spec 1 lo reemplaza por el claim <c>tenant_id</c> del JWT.
/// </summary>
public sealed class TenantMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ITenantContextSetter tenantSetter)
    {
        if (context.Request.Path.StartsWithSegments("/health"))
        {
            await next(context);
            return;
        }

        var header = context.Request.Headers[HeaderNames.TenantId].FirstOrDefault();
        if (!Guid.TryParse(header, out var tenantId) || tenantId == Guid.Empty)
        {
            await Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Tenant no válido",
                    detail: $"La cabecera '{HeaderNames.TenantId}' es obligatoria y debe ser un GUID válido.")
                .ExecuteAsync(context);
            return;
        }

        tenantSetter.Set(tenantId);

        using (LogContext.PushProperty("TenantId", tenantId))
        {
            await next(context);
        }
    }
}
