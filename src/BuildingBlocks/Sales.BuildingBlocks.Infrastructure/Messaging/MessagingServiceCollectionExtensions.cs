using System.Reflection;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Sales.BuildingBlocks.Infrastructure.Messaging;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Configura MassTransit con RabbitMQ para un servicio:
    /// outbox transaccional (publicación) e inbox (idempotencia al consumir) sobre EF Core,
    /// reintento exponencial, cola de errores (<c>_error</c>) y propagación de tenant y correlación.
    /// Lee <c>RabbitMq:Host</c>, <c>RabbitMq:Port</c> (5672 por defecto), <c>RabbitMq:VirtualHost</c>,
    /// <c>RabbitMq:Username</c> y <c>RabbitMq:Password</c>.
    /// </summary>
    /// <typeparam name="TDbContext">
    /// Contexto del servicio. Debe mapear las tablas de outbox e inbox
    /// (<c>modelBuilder.AddInboxStateEntity()</c>, <c>AddOutboxMessageEntity()</c>, <c>AddOutboxStateEntity()</c>).
    /// </typeparam>
    public static IServiceCollection AddMessaging<TDbContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName,
        params Assembly[] consumerAssemblies)
        where TDbContext : DbContext
    {
        var host = configuration["RabbitMq:Host"]
            ?? throw new InvalidOperationException("Falta la configuración 'RabbitMq:Host'.");
        var port = configuration.GetValue<ushort?>("RabbitMq:Port") ?? 5672;
        var virtualHost = configuration["RabbitMq:VirtualHost"] ?? "/";
        var username = configuration["RabbitMq:Username"] ?? "guest";
        var password = configuration["RabbitMq:Password"] ?? "guest";

        services.AddScoped<Application.Messaging.IEventBus, MassTransitEventBus>();

        services.AddMassTransit(x =>
        {
            x.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(serviceName, includeNamespace: false));
            x.AddConsumers(consumerAssemblies);

            x.AddEntityFrameworkOutbox<TDbContext>(o =>
            {
                o.UseSqlServer();
                o.UseBusOutbox();
                o.DuplicateDetectionWindow = TimeSpan.FromMinutes(30);
            });

            // Por endpoint: reintento exponencial primero y luego el inbox/outbox de EF.
            x.AddConfigureEndpointsCallback((context, _, cfg) =>
            {
                cfg.UseMessageRetry(r => r.Exponential(
                    retryLimit: 5,
                    minInterval: TimeSpan.FromSeconds(1),
                    maxInterval: TimeSpan.FromSeconds(30),
                    intervalDelta: TimeSpan.FromSeconds(2)));
                cfg.UseEntityFrameworkOutbox<TDbContext>(context);
            });

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(host, port, virtualHost, h =>
                {
                    h.Username(username);
                    h.Password(password);
                });

                cfg.UsePublishFilter(typeof(TenantPublishFilter<>), context);
                cfg.UseConsumeFilter(typeof(TenantConsumeFilter<>), context);

                cfg.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}
