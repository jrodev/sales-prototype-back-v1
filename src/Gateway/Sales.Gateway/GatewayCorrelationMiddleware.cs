using Serilog.Context;
using HeaderNames = Sales.BuildingBlocks.Application.Tenancy.HeaderNames;

namespace Sales.Gateway;

/// <summary>
/// Garantiza que toda petición tenga <c>X-Correlation-Id</c> antes de reenviarla.
/// Si el cliente no lo envía (o es inválido), lo genera. YARP reenvía las cabeceras de la petición,
/// así que el valor llega al microservicio. También se devuelve en la respuesta y se agrega a los logs.
/// </summary>
public sealed class GatewayCorrelationMiddleware(RequestDelegate next)
{
    private const int MaxLength = 100;

    public async Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[HeaderNames.CorrelationId].FirstOrDefault();
        var correlationId = string.IsNullOrWhiteSpace(incoming) || incoming.Length > MaxLength
            ? Guid.NewGuid().ToString("N")
            : incoming;

        context.Request.Headers[HeaderNames.CorrelationId] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderNames.CorrelationId] = correlationId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await next(context);
        }
    }
}
