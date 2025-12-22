using Microsoft.Extensions.Caching.Hybrid;

namespace E_CommerceApplication.Infrastructure.CachingInfrastructure;

public class HybridCachingService(HybridCache hybridCache) : IHybridCachingService
{
    public async Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null,
        List<string>? tags = null)
    {
        return await hybridCache.GetOrCreateAsync(key, async _ => await factory(), options:
            new HybridCacheEntryOptions
            {
                Expiration = expiration ?? TimeSpan.FromMinutes(20),
                LocalCacheExpiration = TimeSpan.FromMinutes(20)
            }, tags: tags);
    }

    public async Task RemoveAsync(string key)
    {
        await hybridCache.RemoveAsync(key);
    }

    public async Task RemoveByTagAsync(List<string> tag)
    {
        await hybridCache.RemoveByTagAsync(tag);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
    {
        await hybridCache.SetAsync(key, value,
            new HybridCacheEntryOptions
            {
                Expiration = expiration ?? TimeSpan.FromMinutes(20),
                LocalCacheExpiration = TimeSpan.FromMinutes(20)
            });
    }
}