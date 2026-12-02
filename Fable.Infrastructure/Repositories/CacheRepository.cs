using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace Fable.Infrastructure.Repositories;

public interface ICacheRepository
{
    Task<T?> GetAsync<T>(string id, CancellationToken cancellationToken = default)
        where T: class;
    Task SetAsync<T>(string id, T item, TimeSpan? expiration, CancellationToken cancellationToken = default)
        where T: class;
    Task RemoveAsync<T>(string id, CancellationToken cancellationToken = default);
}

public class CacheRepository(IDistributedCache cache): ICacheRepository
{
    private static readonly TimeSpan DefaultExpiration = TimeSpan.FromMinutes(10);

    private static string GetCacheKey<T>(string id) => $"{typeof(T).Name}:{id}";
    
    public async Task<T?> GetAsync<T>(string id, CancellationToken cancellationToken = default) where T : class
    {
        string key = GetCacheKey<T>(id);
        string? cachedJson = await cache.GetStringAsync(key, cancellationToken);
        
        return cachedJson is null ? null : JsonSerializer.Deserialize<T>(cachedJson);
    }

    public async Task SetAsync<T>(
        string id,
        T item,
        TimeSpan? expiration,
        CancellationToken cancellationToken = default) where T : class
    {
        string key = GetCacheKey<T>(id);
        string json = JsonSerializer.Serialize(item);
        
        var options = new DistributedCacheEntryOptions()
            .SetAbsoluteExpiration(expiration ?? DefaultExpiration);
        
        await cache.SetStringAsync(key, json, options, cancellationToken);
    }

    public Task RemoveAsync<T>(string id, CancellationToken cancellationToken = default)
    {
        string key = GetCacheKey<T>(id);
        return cache.RemoveAsync(key, cancellationToken);
    }
}