using GeocodingService.Domain.Entities;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace GeocodingService.Infrastructure.Caching;

/// <summary>
/// Service de cache Redis pour le géocodage
/// </summary>
public class GeocodingCacheService
{
    private readonly IDistributedCache _cache;
    private readonly TimeSpan _defaultExpiration = TimeSpan.FromDays(30); // Les adresses changent rarement

    public GeocodingCacheService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<IEnumerable<Address>?> GetCachedAddressesAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        var cachedData = await _cache.GetStringAsync(cacheKey, cancellationToken);
        if (string.IsNullOrEmpty(cachedData))
            return null;

        return JsonSerializer.Deserialize<IEnumerable<Address>>(cachedData);
    }

    public async Task SetCachedAddressesAsync(
        string cacheKey,
        IEnumerable<Address> addresses,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        var serialized = JsonSerializer.Serialize(addresses);
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration ?? _defaultExpiration
        };

        await _cache.SetStringAsync(cacheKey, serialized, options, cancellationToken);
    }

    public async Task<Address?> GetCachedAddressAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        var cachedData = await _cache.GetStringAsync(cacheKey, cancellationToken);
        if (string.IsNullOrEmpty(cachedData))
            return null;

        return JsonSerializer.Deserialize<Address>(cachedData);
    }

    public async Task SetCachedAddressAsync(
        string cacheKey,
        Address address,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        var serialized = JsonSerializer.Serialize(address);
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration ?? _defaultExpiration
        };

        await _cache.SetStringAsync(cacheKey, serialized, options, cancellationToken);
    }

    public async Task<IEnumerable<Place>?> GetCachedPlacesAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        var cachedData = await _cache.GetStringAsync(cacheKey, cancellationToken);
        if (string.IsNullOrEmpty(cachedData))
            return null;

        return JsonSerializer.Deserialize<IEnumerable<Place>>(cachedData);
    }

    public async Task SetCachedPlacesAsync(
        string cacheKey,
        IEnumerable<Place> places,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        var serialized = JsonSerializer.Serialize(places);
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration ?? _defaultExpiration
        };

        await _cache.SetStringAsync(cacheKey, serialized, options, cancellationToken);
    }

    /// <summary>
    /// Génère une clé de cache pour une recherche d'adresse
    /// </summary>
    public string GenerateSearchCacheKey(string query, int limit)
    {
        return $"geocoding:search:{query.ToLowerInvariant().Replace(" ", "_")}:{limit}";
    }

    /// <summary>
    /// Génère une clé de cache pour un géocodage inverse
    /// </summary>
    public string GenerateReverseCacheKey(double lat, double lon)
    {
        // Arrondir à 6 décimales pour améliorer le hit rate
        var latRounded = Math.Round(lat, 6);
        var lonRounded = Math.Round(lon, 6);
        return $"geocoding:reverse:{latRounded}:{lonRounded}";
    }

    /// <summary>
    /// Génère une clé de cache pour une recherche de lieux
    /// </summary>
    public string GeneratePlaceSearchCacheKey(string query, string? category, int limit)
    {
        var categoryPart = category ?? "all";
        return $"geocoding:places:{query.ToLowerInvariant().Replace(" ", "_")}:{categoryPart}:{limit}";
    }
}
