using System.Text.Json;
using Sales.BuildingBlocks.Application.Caching;
using StackExchange.Redis;

namespace Sales.BuildingBlocks.Infrastructure.Caching;

/// <summary>Implementación de <see cref="ICacheService"/> sobre Redis con serialización JSON.</summary>
public sealed class RedisCacheService(IConnectionMultiplexer redis) : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private IDatabase Db => redis.GetDatabase();

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var value = await Db.StringGetAsync(key);
        return value.IsNullOrEmpty ? default : JsonSerializer.Deserialize<T>((string)value!, JsonOptions);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default) =>
        Db.StringSetAsync(key, JsonSerializer.Serialize(value, JsonOptions), expiration);

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default) =>
        Db.KeyDeleteAsync(key);

    public async Task<long> GetVersionAsync(string versionKey, CancellationToken cancellationToken = default)
    {
        var value = await Db.StringGetAsync(versionKey);
        return value.TryParse(out long version) ? version : 0;
    }

    /// <summary>
    /// INCR es atómico en Redis: dos invalidaciones simultáneas producen dos versiones distintas.
    /// La clave de versión no tiene expiración; Redis se configura con <c>volatile-lru</c> para no expulsarla.
    /// </summary>
    public Task<long> IncrementVersionAsync(string versionKey, CancellationToken cancellationToken = default) =>
        Db.StringIncrementAsync(versionKey);
}
