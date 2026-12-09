using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Grievance.Infrastructure.Caching;

public sealed class HybridCacheService(
    IDistributedCache distributedCache,
    IMemoryCache memoryCache,
    AppOptions options,
    ILogger<HybridCacheService> logger) : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        if (memoryCache.TryGetValue<T>(key, out var memoryValue)) return memoryValue;
        if (!options.CacheEnabled) return default;

        try
        {
            var payload = await distributedCache.GetStringAsync(key, cancellationToken);
            if (string.IsNullOrWhiteSpace(payload)) return default;
            var value = JsonSerializer.Deserialize<T>(payload, JsonOptions);
            if (value is not null) memoryCache.Set(key, value, TimeSpan.FromSeconds(Math.Min(options.CacheDefaultSeconds, 60)));
            return value;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Redis cache read failed for {CacheKey}; continuing without distributed cache.", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? lifetime = null, CancellationToken cancellationToken = default)
    {
        var duration = lifetime ?? TimeSpan.FromSeconds(options.CacheDefaultSeconds);
        memoryCache.Set(key, value, duration);
        if (!options.CacheEnabled) return;

        try
        {
            await distributedCache.SetStringAsync(
                key,
                JsonSerializer.Serialize(value, JsonOptions),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = duration },
                cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Redis cache write failed for {CacheKey}; the in-memory fallback remains active.", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        memoryCache.Remove(key);
        if (!options.CacheEnabled) return;
        try { await distributedCache.RemoveAsync(key, cancellationToken); }
        catch (Exception exception) { logger.LogWarning(exception, "Redis cache invalidation failed for {CacheKey}.", key); }
    }

    public async Task<T> GetOrCreateAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan? lifetime = null, CancellationToken cancellationToken = default)
    {
        var cached = await GetAsync<T>(key, cancellationToken);
        if (cached is not null) return cached;
        var created = await factory(cancellationToken);
        await SetAsync(key, created, lifetime, cancellationToken);
        return created;
    }
}
