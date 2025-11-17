using GeocodingService.Domain.Entities;
using GeocodingService.Domain.Services;
using GeocodingService.Domain.ValueObjects;
using GeocodingService.Infrastructure.Caching;
using GeocodingService.Infrastructure.Clients;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;

namespace GeocodingService.Infrastructure.Services;

/// <summary>
/// Service de géocodage avec stratégie BAN -> Nominatim -> PostGIS
/// </summary>
public class GeocodingService : IGeocodingService
{
    private readonly IBanApiClient _banClient;
    private readonly INominatimClient _nominatimClient;
    private readonly GeocodingCacheService _cacheService;
    private readonly ILogger<GeocodingService> _logger;
    private readonly AsyncRetryPolicy _retryPolicy;

    public GeocodingService(
        IBanApiClient banClient,
        INominatimClient nominatimClient,
        GeocodingCacheService cacheService,
        ILogger<GeocodingService> logger)
    {
        _banClient = banClient;
        _nominatimClient = nominatimClient;
        _cacheService = cacheService;
        _logger = logger;

        // Politique de retry avec backoff exponentiel
        _retryPolicy = Policy
            .Handle<Exception>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (exception, timeSpan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "Retry {RetryCount} after {TimeSpan}s due to: {Exception}",
                        retryCount, timeSpan.TotalSeconds, exception.Message);
                });
    }

    public async Task<IEnumerable<Address>> SearchAddressAsync(
        string query,
        int limit = 10,
        BoundingBox? boundingBox = null,
        CancellationToken cancellationToken = default)
    {
        // Vérifier le cache
        var cacheKey = _cacheService.GenerateSearchCacheKey(query, limit);
        var cachedResult = await _cacheService.GetCachedAddressesAsync(cacheKey, cancellationToken);
        if (cachedResult != null)
        {
            _logger.LogInformation("Cache hit for search query: {Query}", query);
            return cachedResult;
        }

        try
        {
            // Essayer BAN d'abord (API officielle française)
            _logger.LogInformation("Searching address with BAN API: {Query}", query);
            var banResult = await _retryPolicy.ExecuteAsync(async () =>
                await _banClient.SearchAsync(query, limit, cancellationToken: cancellationToken));

            if (banResult?.Features?.Any() == true)
            {
                var addresses = ConvertBanResultsToAddresses(banResult);
                await _cacheService.SetCachedAddressesAsync(cacheKey, addresses, cancellationToken: cancellationToken);
                return addresses;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "BAN API failed, falling back to Nominatim");
        }

        try
        {
            // Fallback sur Nominatim
            _logger.LogInformation("Searching address with Nominatim: {Query}", query);
            var nominatimResult = await _retryPolicy.ExecuteAsync(async () =>
                await _nominatimClient.SearchAsync(query, limit, cancellationToken: cancellationToken));

            if (nominatimResult?.Any() == true)
            {
                var addresses = ConvertNominatimResultsToAddresses(nominatimResult);
                await _cacheService.SetCachedAddressesAsync(cacheKey, addresses, cancellationToken: cancellationToken);
                return addresses;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Both BAN and Nominatim failed for query: {Query}", query);
        }

        return Enumerable.Empty<Address>();
    }

    public async Task<Address?> ReverseGeocodeAsync(
        Coordinates coordinates,
        CancellationToken cancellationToken = default)
    {
        // Vérifier le cache
        var cacheKey = _cacheService.GenerateReverseCacheKey(coordinates.Latitude, coordinates.Longitude);
        var cachedResult = await _cacheService.GetCachedAddressAsync(cacheKey, cancellationToken);
        if (cachedResult != null)
        {
            _logger.LogInformation("Cache hit for reverse geocode: {Coordinates}", coordinates);
            return cachedResult;
        }

        try
        {
            // Essayer BAN d'abord
            _logger.LogInformation("Reverse geocoding with BAN API: {Coordinates}", coordinates);
            var banResult = await _retryPolicy.ExecuteAsync(async () =>
                await _banClient.ReverseAsync(coordinates.Latitude, coordinates.Longitude, cancellationToken));

            if (banResult?.Features?.FirstOrDefault() is { } banFeature)
            {
                var address = ConvertBanFeatureToAddress(banFeature);
                await _cacheService.SetCachedAddressAsync(cacheKey, address, cancellationToken: cancellationToken);
                return address;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "BAN reverse geocode failed, falling back to Nominatim");
        }

        try
        {
            // Fallback sur Nominatim
            _logger.LogInformation("Reverse geocoding with Nominatim: {Coordinates}", coordinates);
            var nominatimResult = await _retryPolicy.ExecuteAsync(async () =>
                await _nominatimClient.ReverseAsync(coordinates.Latitude, coordinates.Longitude, cancellationToken: cancellationToken));

            if (nominatimResult != null)
            {
                var address = ConvertNominatimResultToAddress(nominatimResult);
                await _cacheService.SetCachedAddressAsync(cacheKey, address, cancellationToken: cancellationToken);
                return address;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Both BAN and Nominatim reverse geocode failed for: {Coordinates}", coordinates);
        }

        return null;
    }

    public async Task<IEnumerable<Address>> AutocompleteAsync(
        string query,
        int limit = 5,
        Coordinates? proximity = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Pour l'autocomplétion, on utilise BAN avec proximity si disponible
            var banResult = await _banClient.SearchAsync(
                query,
                limit,
                proximity?.Latitude,
                proximity?.Longitude,
                cancellationToken);

            if (banResult?.Features?.Any() == true)
            {
                return ConvertBanResultsToAddresses(banResult);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Autocomplete failed for query: {Query}", query);
        }

        return Enumerable.Empty<Address>();
    }

    public Task<IEnumerable<Place>> SearchPlacesAsync(
        string query,
        string? category = null,
        BoundingBox? boundingBox = null,
        int limit = 10,
        CancellationToken cancellationToken = default)
    {
        // TODO: Implémenter la recherche de lieux dans PostGIS
        // Pour l'instant, utiliser Nominatim comme source
        _logger.LogWarning("SearchPlacesAsync not yet implemented");
        return Task.FromResult(Enumerable.Empty<Place>());
    }

    public Task<IEnumerable<Place>> SearchNearbyPlacesAsync(
        Coordinates coordinates,
        double radiusMeters,
        string? category = null,
        int limit = 10,
        CancellationToken cancellationToken = default)
    {
        // TODO: Implémenter la recherche spatiale dans PostGIS
        _logger.LogWarning("SearchNearbyPlacesAsync not yet implemented");
        return Task.FromResult(Enumerable.Empty<Place>());
    }

    #region Conversion Methods

    private IEnumerable<Address> ConvertBanResultsToAddresses(BanSearchResponse response)
    {
        return response.Features.Select(ConvertBanFeatureToAddress);
    }

    private Address ConvertBanFeatureToAddress(BanFeature feature)
    {
        var props = feature.Properties;
        var coords = new Coordinates(feature.Geometry.Coordinates[1], feature.Geometry.Coordinates[0]);

        var address = new Address(
            formattedAddress: props.Label,
            coordinates: coords,
            confidence: props.Score,
            source: "BAN",
            type: props.Type
        );

        address.SetAddressComponents(
            houseNumber: props.HouseNumber,
            street: props.Street ?? props.Name,
            postalCode: props.PostCode,
            city: props.City,
            district: props.District,
            country: "France",
            countryCode: "FR"
        );

        if (props.Importance.HasValue)
        {
            address.SetImportance(props.Importance.Value);
        }

        address.SetExternalId(props.Id);

        return address;
    }

    private IEnumerable<Address> ConvertNominatimResultsToAddresses(List<NominatimSearchResult> results)
    {
        return results.Select(ConvertNominatimResultToAddress);
    }

    private Address ConvertNominatimResultToAddress(NominatimSearchResult result)
    {
        var coords = new Coordinates(
            double.Parse(result.Lat),
            double.Parse(result.Lon)
        );

        var address = new Address(
            formattedAddress: result.DisplayName,
            coordinates: coords,
            confidence: result.Importance ?? 0.5,
            source: "Nominatim",
            type: result.Type ?? "unknown"
        );

        if (result.Address != null)
        {
            address.SetAddressComponents(
                houseNumber: result.Address.HouseNumber,
                street: result.Address.Road,
                postalCode: result.Address.PostCode,
                city: result.Address.City ?? result.Address.Town ?? result.Address.Village,
                district: result.Address.Suburb,
                county: result.Address.County,
                state: result.Address.State,
                country: result.Address.Country,
                countryCode: result.Address.CountryCode?.ToUpperInvariant()
            );
        }

        if (result.Importance.HasValue)
        {
            address.SetImportance(result.Importance.Value);
        }

        address.SetExternalId($"osm:{result.OsmType}:{result.OsmId}");

        // Convertir la bounding box si disponible
        if (result.BoundingBox?.Length == 4)
        {
            try
            {
                var bbox = BoundingBox.FromArray(new[]
                {
                    double.Parse(result.BoundingBox[2]), // minLon
                    double.Parse(result.BoundingBox[0]), // minLat
                    double.Parse(result.BoundingBox[3]), // maxLon
                    double.Parse(result.BoundingBox[1])  // maxLat
                });
                address.SetBoundingBox(bbox);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse bounding box for result: {PlaceId}", result.PlaceId);
            }
        }

        return address;
    }

    #endregion
}
