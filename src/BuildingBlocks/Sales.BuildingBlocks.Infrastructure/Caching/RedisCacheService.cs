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

    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var pattern = EscapePattern(prefix) + "*";

        foreach (var endpoint in redis.GetEndPoints())
        {
            var server = redis.GetServer(endpoint);
            if (!server.IsConnected || server.IsReplica)
            {
                continue;
            }

            var keys = new List<RedisKey>();
            await foreach (var key in server.KeysAsync(pattern: pattern, pageSize: 250))
            {
                cancellationToken.ThrowIfCancellationRequested();
                keys.Add(key);
            }

            if (keys.Count > 0)
            {
                await Db.KeyDeleteAsync([.. keys]);
            }
        }
    }

    private static string EscapePattern(string value) =>
        value.Replace("\\", "\\\\").Replace("*", "\\*").Replace("?", "\\?").Replace("[", "\\[");
}
