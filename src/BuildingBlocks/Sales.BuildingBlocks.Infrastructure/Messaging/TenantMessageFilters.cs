using MassTransit;
using Microsoft.Extensions.Logging;
using Sales.BuildingBlocks.Application.Tenancy;

namespace Sales.BuildingBlocks.Infrastructure.Messaging;

/// <summary>Al publicar, copia el tenant y la correlación del contexto actual a las cabeceras del mensaje.</summary>
public sealed class TenantPublishFilter<T>(ITenantContext tenantContext, ICorrelationContext correlationContext)
    : IFilter<PublishContext<T>>
    where T : class
{
    public Task Send(PublishContext<T> context, IPipe<PublishContext<T>> next)
    {
        if (tenantContext.HasTenant)
        {
            context.Headers.Set(HeaderNames.TenantId, tenantContext.TenantId.ToString());
        }

        context.Headers.Set(HeaderNames.CorrelationId, correlationContext.CorrelationId);
        return next.Send(context);
    }

    public void Probe(ProbeContext context) => context.CreateFilterScope("tenantPublish");
}

/// <summary>
/// Al consumir, restaura el tenant y la correlación desde las cabeceras antes de ejecutar el consumidor.
/// Si el mensaje no trae un tenant válido, falla y el mensaje sigue la política de reintentos y cola de errores.
/// </summary>
public sealed class TenantConsumeFilter<T>(
    ITenantContextSetter tenantSetter,
    ICorrelationContextSetter correlationSetter,
    ILogger<TenantConsumeFilter<T>> logger)
    : IFilter<ConsumeContext<T>>
    where T : class
{
    public async Task Send(ConsumeContext<T> context, IPipe<ConsumeContext<T>> next)
    {
        var tenantHeader = context.Headers.Get<string>(HeaderNames.TenantId);
        if (!Guid.TryParse(tenantHeader, out var tenantId) || tenantId == Guid.Empty)
        {
            throw new InvalidOperationException(
                $"El mensaje {typeof(T).Name} no incluye una cabecera '{HeaderNames.TenantId}' válida.");
        }

        tenantSetter.Set(tenantId);

        var correlationId = context.Headers.Get<string>(HeaderNames.CorrelationId)
            ?? context.CorrelationId?.ToString("N")
            ?? context.MessageId?.ToString("N")
            ?? Guid.NewGuid().ToString("N");
        correlationSetter.Set(correlationId);

        using (logger.BeginScope(new Dictionary<string, object>
               {
                   ["TenantId"] = tenantId,
                   ["CorrelationId"] = correlationId,
               }))
        {
            await next.Send(context);
        }
    }

    public void Probe(ProbeContext context) => context.CreateFilterScope("tenantConsume");
}
