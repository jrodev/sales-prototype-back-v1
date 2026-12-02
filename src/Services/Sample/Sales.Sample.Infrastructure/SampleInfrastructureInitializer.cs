using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using Sales.BuildingBlocks.Infrastructure.Mongo;
using Sales.Sample.Application.Abstractions;
using Sales.Sample.Infrastructure.Mongo;
using Sales.Sample.Infrastructure.Persistence;

namespace Sales.Sample.Infrastructure;

/// <summary>Tareas de arranque: migraciones de SQL Server e índice de MongoDB.</summary>
public static class SampleInfrastructureInitializer
{
    private const int MaxAttempts = 12;
    private static readonly TimeSpan WaitBetweenAttempts = TimeSpan.FromSeconds(5);

    /// <param name="applyMigrations">Si es verdadero, aplica las migraciones pendientes de SQL Server.</param>
    public static async Task InitializeAsync(
        IServiceProvider services,
        bool applyMigrations,
        CancellationToken cancellationToken = default)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(SampleInfrastructureInitializer));

        // Al iniciar con contenedores, las bases de datos pueden tardar en estar listas: se reintenta.
        await RetryAsync("migraciones de SQL Server", logger, async () =>
        {
            if (!applyMigrations)
            {
                return;
            }

            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
            await db.Database.MigrateAsync(cancellationToken);
        }, cancellationToken);

        await RetryAsync("índice de MongoDB", logger, async () =>
        {
            var database = services.GetRequiredService<IMongoDatabase>();
            await database
                .GetCollection<SampleItemReadModel>(SampleItemReadRepository.ItemsCollectionName)
                .EnsureTenantIndexAsync(cancellationToken: cancellationToken);
        }, cancellationToken);
    }

    private static async Task RetryAsync(string operation, ILogger logger, Func<Task> action, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await action();
                return;
            }
            catch (Exception ex) when (attempt < MaxAttempts && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(
                    ex,
                    "No se pudo completar {Operation} (intento {Attempt} de {MaxAttempts}). Se reintentará en {Seconds} s.",
                    operation,
                    attempt,
                    MaxAttempts,
                    WaitBetweenAttempts.TotalSeconds);
                await Task.Delay(WaitBetweenAttempts, cancellationToken);
            }
        }
    }
}
