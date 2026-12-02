namespace Sales.BuildingBlocks.Application.Caching;

/// <summary>Caché distribuida. Solo guarda datos que se pueden reconstruir.</summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default);

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Versión actual de un grupo de claves (0 si nunca se incrementó).</summary>
    Task<long> GetVersionAsync(string versionKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Incrementa de forma atómica la versión de un grupo de claves y devuelve la nueva.
    /// Las claves construidas con la versión anterior dejan de leerse y expiran solas.
    /// </summary>
    Task<long> IncrementVersionAsync(string versionKey, CancellationToken cancellationToken = default);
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

    /// <summary>
    /// Igual que <see cref="GetOrCreateAsync{T}"/>, pero la clave incluye la versión actual del recurso del tenant.
    /// Invalidar = <see cref="ICacheService.IncrementVersionAsync"/> con <see cref="CacheKeys.VersionKey"/>.
    /// <para>
    /// Evita la condición de carrera del borrado de claves: si una consulta lee datos viejos y los guarda
    /// después de una invalidación, los guarda con la versión anterior, que ya nadie vuelve a leer.
    /// </para>
    /// </summary>
    public static async Task<T> GetOrCreateVersionedAsync<T>(
        this ICacheService cache,
        string service,
        Guid tenantId,
        string resource,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan expiration,
        object? id = null,
        CancellationToken cancellationToken = default)
    {
        var version = await cache.GetVersionAsync(CacheKeys.VersionKey(service, tenantId, resource), cancellationToken);
        var key = CacheKeys.Versioned(service, tenantId, resource, version, id);
        return await cache.GetOrCreateAsync(key, factory, expiration, cancellationToken);
    }
}

/// <summary>
/// Construye claves de caché que siempre incluyen el tenant.
/// <list type="bullet">
/// <item>Datos: <c>{servicio}:{tenantId}:{recurso}:v{versión}[:{id}]</c></item>
/// <item>Versión: <c>{servicio}:{tenantId}:{recurso}:version</c></item>
/// </list>
/// </summary>
public static class CacheKeys
{
    /// <summary>Clave sin versión, para datos que se invalidan uno a uno con <see cref="ICacheService.RemoveAsync"/>.</summary>
    public static string For(string service, Guid tenantId, string resource, object? id = null) =>
        id is null
            ? $"{service}:{tenantId:N}:{resource}"
            : $"{service}:{tenantId:N}:{resource}:{id}";

    /// <summary>Clave del contador de versión de un recurso de un tenant. No expira.</summary>
    public static string VersionKey(string service, Guid tenantId, string resource) =>
        $"{service}:{tenantId:N}:{resource}:version";

    /// <summary>Clave de datos para una versión concreta.</summary>
    public static string Versioned(string service, Guid tenantId, string resource, long version, object? id = null) =>
        id is null
            ? $"{service}:{tenantId:N}:{resource}:v{version}"
            : $"{service}:{tenantId:N}:{resource}:v{version}:{id}";
}
