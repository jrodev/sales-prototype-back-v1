using System.Collections.Concurrent;
using System.Text.Json;
using Sales.BuildingBlocks.Application.Caching;
using Sales.BuildingBlocks.Application.Tenancy;
using Sales.Sample.Application.Abstractions;
using Sales.Sample.Application.Items;

namespace Sales.Sample.Tests.Caching;

/// <summary>
/// Requisito 1.4.5.4: al llegar un evento, la caché afectada se invalida.
/// Reproduce de forma determinista la condición de carrera encontrada en el grupo 7: el consumidor actualiza
/// MongoDB e invalida la caché JUSTO entre la lectura de MongoDB y la escritura en caché de una consulta.
/// Con el borrado de claves, la consulta guardaba la lista vieja durante 5 minutos; con la versión por tenant,
/// la lista vieja queda en una versión que nadie vuelve a leer.
/// </summary>
[Trait("Category", "Unit")]
public sealed class CacheInvalidationRaceTests
{
    private static readonly Guid Tenant = Guid.NewGuid();

    [Fact]
    public async Task Una_invalidacion_durante_la_consulta_no_deja_datos_viejos_en_cache()
    {
        var cache = new InMemoryCacheService();
        var repository = new RacingReadRepository();
        var handler = new GetSampleItemsHandler(repository, cache, TenantOf(Tenant));

        // Mientras la primera consulta lee MongoDB, "llega" el evento: se inserta el ítem nuevo y se invalida
        // la caché con el mismo código que usa el consumidor.
        var newItem = Document("Ítem nuevo");
        repository.DuringNextRead = async () =>
        {
            await repository.UpsertAsync(newItem);
            await cache.IncrementVersionAsync(
                CacheKeys.VersionKey(GetSampleItemsHandler.Service, Tenant, GetSampleItemsHandler.Resource));
        };

        var first = await handler.Handle(new GetSampleItems(), CancellationToken.None);
        Assert.DoesNotContain(first, i => i.Id == newItem.Id); // leyó antes del evento: esperado

        var second = await handler.Handle(new GetSampleItems(), CancellationToken.None);
        Assert.Contains(second, i => i.Id == newItem.Id); // con la corrección, la lista vieja no se reutiliza
    }

    [Fact]
    public async Task Sin_eventos_la_segunda_consulta_sale_de_la_cache()
    {
        var cache = new InMemoryCacheService();
        var repository = new RacingReadRepository();
        await repository.UpsertAsync(Document("Ítem existente"));
        var handler = new GetSampleItemsHandler(repository, cache, TenantOf(Tenant));

        await handler.Handle(new GetSampleItems(), CancellationToken.None);
        await handler.Handle(new GetSampleItems(), CancellationToken.None);

        Assert.Equal(1, repository.Reads);
    }

    [Fact]
    public void Las_claves_incluyen_tenant_y_version()
    {
        Assert.Equal(
            $"sample:{Tenant:N}:items:v3",
            CacheKeys.Versioned("sample", Tenant, "items", 3));
        Assert.Equal(
            $"sample:{Tenant:N}:items:version",
            CacheKeys.VersionKey("sample", Tenant, "items"));
    }

    private static ITenantContext TenantOf(Guid tenantId)
    {
        var context = new TenantContext();
        context.Set(tenantId);
        return context;
    }

    private static SampleItemReadModel Document(string name) =>
        new() { Id = Guid.NewGuid(), TenantId = Tenant, Name = name, Price = 1m, CreatedOn = DateTimeOffset.UtcNow };

    /// <summary>Repositorio en memoria que puede ejecutar una acción después de leer y antes de devolver.</summary>
    private sealed class RacingReadRepository : ISampleItemReadRepository
    {
        private readonly List<SampleItemReadModel> _documents = [];

        public Func<Task>? DuringNextRead { get; set; }

        public int Reads { get; private set; }

        public async Task<IReadOnlyList<SampleItemReadModel>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            Reads++;
            var snapshot = _documents.ToList();
            if (DuringNextRead is { } action)
            {
                DuringNextRead = null;
                await action();
            }

            return snapshot;
        }

        public Task UpsertAsync(SampleItemReadModel document, CancellationToken cancellationToken = default)
        {
            _documents.RemoveAll(d => d.Id == document.Id);
            _documents.Add(document);
            return Task.CompletedTask;
        }
    }

    /// <summary>Caché en memoria con la misma semántica que RedisCacheService (serializa a JSON).</summary>
    private sealed class InMemoryCacheService : ICacheService
    {
        private readonly ConcurrentDictionary<string, string> _values = new();

        public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) =>
            Task.FromResult(_values.TryGetValue(key, out var json) ? JsonSerializer.Deserialize<T>(json) : default);

        public Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default)
        {
            _values[key] = JsonSerializer.Serialize(value);
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            _values.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        public Task<long> GetVersionAsync(string versionKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(_values.TryGetValue(versionKey, out var v) ? long.Parse(v) : 0L);

        public Task<long> IncrementVersionAsync(string versionKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(long.Parse(_values.AddOrUpdate(versionKey, "1", (_, v) => (long.Parse(v) + 1).ToString())));
    }
}
