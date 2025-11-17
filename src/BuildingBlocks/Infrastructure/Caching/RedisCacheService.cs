using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System.Text.Json;

namespace BuildingBlocks.Infrastructure.Caching;

/// <summary>
/// Redis implementation of cache service
/// </summary>
public class RedisCacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private readonly IConnectionMultiplexer _connectionMultiplexer;
    private readonly ILogger<RedisCacheService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public RedisCacheService(
        IDistributedCache cache,
        IConnectionMultiplexer connectionMultiplexer,
        ILogger<RedisCacheService> logger)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _connectionMultiplexer = connectionMultiplexer ?? throw new ArgumentNullException(nameof(connectionMultiplexer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var value = await _cache.GetStringAsync(key, cancellationToken);

            if (string.IsNullOrEmpty(value))
            {
                return default;
            }

            return JsonSerializer.Deserialize<T>(value, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting value from cache for key {Key}", key);
            return default;
        }
    }

    public async Task<string?> GetStringAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _cache.GetStringAsync(key, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting string value from cache for key {Key}", key);
            return null;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? absoluteExpiration = null,
        TimeSpan? slidingExpiration = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var serializedValue = JsonSerializer.Serialize(value, _jsonOptions);

            var options = CreateDistributedCacheEntryOptions(absoluteExpiration, slidingExpiration);

            await _cache.SetStringAsync(key, serializedValue, options, cancellationToken);

            _logger.LogDebug("Set cache key {Key} with value {Value}", key, serializedValue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting value in cache for key {Key}", key);
        }
    }

    public async Task SetStringAsync(
        string key,
        string value,
        TimeSpan? absoluteExpiration = null,
        TimeSpan? slidingExpiration = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var options = CreateDistributedCacheEntryOptions(absoluteExpiration, slidingExpiration);

            await _cache.SetStringAsync(key, value, options, cancellationToken);

            _logger.LogDebug("Set cache key {Key} with string value", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting string value in cache for key {Key}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.RemoveAsync(key, cancellationToken);

            _logger.LogDebug("Removed cache key {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing value from cache for key {Key}", key);
        }
    }

    public async Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default)
    {
        try
        {
            var database = _connectionMultiplexer.GetDatabase();
            var endpoints = _connectionMultiplexer.GetEndPoints();

            foreach (var endpoint in endpoints)
            {
                var server = _connectionMultiplexer.GetServer(endpoint);

                if (server.IsConnected)
                {
                    await foreach (var key in server.KeysAsync(pattern: pattern))
                    {
                        await database.KeyDeleteAsync(key);
                    }
                }
            }

            _logger.LogDebug("Removed cache keys matching pattern {Pattern}", pattern);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing values from cache by pattern {Pattern}", pattern);
        }
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var value = await _cache.GetStringAsync(key, cancellationToken);
            return !string.IsNullOrEmpty(value);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if key exists in cache for key {Key}", key);
            return false;
        }
    }

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<Task<T>> factory,
        TimeSpan? absoluteExpiration = null,
        TimeSpan? slidingExpiration = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var cachedValue = await GetAsync<T>(key, cancellationToken);

            if (cachedValue != null)
            {
                _logger.LogDebug("Cache hit for key {Key}", key);
                return cachedValue;
            }

            _logger.LogDebug("Cache miss for key {Key}, creating new value", key);

            var value = await factory();

            await SetAsync(key, value, absoluteExpiration, slidingExpiration, cancellationToken);

            return value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in GetOrCreateAsync for key {Key}", key);
            return await factory();
        }
    }

    public async Task RefreshAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.RefreshAsync(key, cancellationToken);

            _logger.LogDebug("Refreshed cache key {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing cache for key {Key}", key);
        }
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoints = _connectionMultiplexer.GetEndPoints();

            foreach (var endpoint in endpoints)
            {
                var server = _connectionMultiplexer.GetServer(endpoint);

                if (server.IsConnected)
                {
                    await server.FlushDatabaseAsync();
                }
            }

            _logger.LogInformation("Cleared all cache entries");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing cache");
        }
    }

    private static DistributedCacheEntryOptions CreateDistributedCacheEntryOptions(
        TimeSpan? absoluteExpiration,
        TimeSpan? slidingExpiration)
    {
        var options = new DistributedCacheEntryOptions();

        if (absoluteExpiration.HasValue)
        {
            options.AbsoluteExpirationRelativeToNow = absoluteExpiration.Value;
        }

        if (slidingExpiration.HasValue)
        {
            options.SlidingExpiration = slidingExpiration.Value;
        }

        // Default expiration if none provided
        if (!absoluteExpiration.HasValue && !slidingExpiration.HasValue)
        {
            options.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
        }

        return options;
    }
}

/// <summary>
/// Extension methods for cache service
/// </summary>
public static class CacheServiceExtensions
{
    /// <summary>
    /// Generate a cache key with prefix
    /// </summary>
    public static string GenerateCacheKey(string prefix, params object[] parts)
    {
        return $"{prefix}:{string.Join(":", parts)}";
    }

    /// <summary>
    /// Generate a cache key for an entity
    /// </summary>
    public static string GenerateEntityCacheKey<T>(Guid id)
    {
        return GenerateCacheKey(typeof(T).Name, id);
    }

    /// <summary>
    /// Generate a cache key for a list
    /// </summary>
    public static string GenerateListCacheKey<T>(string suffix = "all")
    {
        return GenerateCacheKey(typeof(T).Name, "list", suffix);
    }
}
