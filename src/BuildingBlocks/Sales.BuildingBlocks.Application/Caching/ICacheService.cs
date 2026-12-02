namespace Sales.BuildingBlocks.Application.Caching;

/// <summary>Caché distribuida. Solo guarda datos que se pueden reconstruir.</summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default);

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Elimina todas las claves que empiezan con el prefijo indicado.</summary>
    Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
}

public static class CacheServiceExtensions
{
    /// <summary>Devuelve el valor en caché o lo crea, lo guarda y lo devuelve.</summary>
    public static async Task<T> GetOrCreateAsync<T>(
        this ICacheService cache,
        string key,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan expiration,
        CancellationToken cancellationToken = default)
    {
        var cached = await cache.GetAsync<T>(key, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var value = await factory(cancellationToken);
        if (value is not null)
        {
            await cache.SetAsync(key, value, expiration, cancellationToken);
        }

        return value;
    }
}

/// <summary>Construye claves de caché que siempre incluyen el tenant: {servicio}:{tenantId}:{recurso}[:{id}].</summary>
public static class CacheKeys
{
    public static string For(string service, Guid tenantId, string resource, object? id = null) =>
        id is null
            ? $"{service}:{tenantId:N}:{resource}"
            : $"{service}:{tenantId:N}:{resource}:{id}";

    /// <summary>Prefijo para invalidar todos los recursos de un tipo en un tenant.</summary>
    public static string PrefixFor(string service, Guid tenantId, string resource) =>
        $"{service}:{tenantId:N}:{resource}";
}
