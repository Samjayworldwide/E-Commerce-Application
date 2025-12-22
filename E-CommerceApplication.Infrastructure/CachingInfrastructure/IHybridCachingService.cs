namespace E_CommerceApplication.Infrastructure.CachingInfrastructure;

public interface IHybridCachingService
{
    Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null, List<string>? tags = null);

    Task RemoveAsync(string key);
    
    Task RemoveByTagAsync(List<string> tag);

    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
}