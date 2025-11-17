using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System.Text.Json;
using RoutingService.Domain.Entities;

namespace RoutingService.Infrastructure.Caching;

/// <summary>
/// Service de cache Redis pour les itinéraires fréquemment demandés
/// </summary>
public class RoutingCacheService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RoutingCacheService> _logger;
    private readonly TimeSpan _defaultExpiration = TimeSpan.FromMinutes(15);

    public RoutingCacheService(
        IConnectionMultiplexer redis,
        ILogger<RoutingCacheService> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task<IEnumerable<Itinerary>?> GetCachedItinerariesAsync(
        string cacheKey,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var cached = await db.StringGetAsync(cacheKey);

            if (cached.HasValue)
            {
                _logger.LogInformation("Cache hit for key: {CacheKey}", cacheKey);
                var itineraries = JsonSerializer.Deserialize<List<Itinerary>>(cached.ToString());
                return itineraries;
            }

            _logger.LogDebug("Cache miss for key: {CacheKey}", cacheKey);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving from cache: {CacheKey}", cacheKey);
            return null;
        }
    }

    public async Task SetCachedItinerariesAsync(
        string cacheKey,
        IEnumerable<Itinerary> itineraries,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var json = JsonSerializer.Serialize(itineraries);
            var exp = expiration ?? _defaultExpiration;

            await db.StringSetAsync(cacheKey, json, exp);

            _logger.LogInformation(
                "Cached {Count} itineraries with key: {CacheKey} (expires in {Expiration})",
                itineraries.Count(), cacheKey, exp);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error caching itineraries: {CacheKey}", cacheKey);
        }
    }

    public string GenerateCacheKey(
        double fromLat,
        double fromLon,
        double toLat,
        double toLon,
        DateTime departureTime,
        string profile,
        IEnumerable<string> modes)
    {
        // Round coordinates to 4 decimal places (~11m precision)
        var fromLatRounded = Math.Round(fromLat, 4);
        var fromLonRounded = Math.Round(fromLon, 4);
        var toLatRounded = Math.Round(toLat, 4);
        var toLonRounded = Math.Round(toLon, 4);

        // Round departure time to nearest 5 minutes
        var roundedMinutes = (departureTime.Minute / 5) * 5;
        var roundedTime = new DateTime(
            departureTime.Year,
            departureTime.Month,
            departureTime.Day,
            departureTime.Hour,
            roundedMinutes,
            0);

        var modesString = string.Join("-", modes.OrderBy(m => m));

        return $"routing:{fromLatRounded}:{fromLonRounded}:{toLatRounded}:{toLonRounded}:" +
               $"{roundedTime:yyyyMMddHHmm}:{profile}:{modesString}";
    }

    public async Task InvalidateCacheAsync(string pattern, CancellationToken cancellationToken = default)
    {
        try
        {
            var server = _redis.GetServer(_redis.GetEndPoints().First());
            var keys = server.Keys(pattern: pattern);

            var db = _redis.GetDatabase();
            foreach (var key in keys)
            {
                await db.KeyDeleteAsync(key);
            }

            _logger.LogInformation("Invalidated cache keys matching pattern: {Pattern}", pattern);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error invalidating cache: {Pattern}", pattern);
        }
    }
}
