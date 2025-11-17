using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using RealtimeService.Domain.Services;
using StackExchange.Redis;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RealtimeService.Infrastructure.Clients;

/// <summary>
/// Complete implementation of GBFS (General Bikeshare Feed Specification) v2.3 client
/// Supports multi-operator systems with Redis caching
/// </summary>
public sealed class GbfsClient : IGbfsClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GbfsClient> _logger;
    private readonly GbfsOptions _options;
    private readonly IConnectionMultiplexer? _redis;
    private readonly IAsyncPolicy<HttpResponseMessage> _resiliencePolicy;
    private GbfsDiscovery? _discovery;
    private string? _discoveryUrl;

    public string DataSourceName => "GBFS";

    public GbfsClient(
        IHttpClientFactory httpClientFactory,
        ILogger<GbfsClient> logger,
        IOptions<GbfsOptions> options,
        IConnectionMultiplexer? redis = null)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _options = options.Value;
        _redis = redis;

        // Configure resilience policy
        var retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .Or<HttpRequestException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "GBFS request failed (attempt {Attempt}/3). Status: {Status}",
                        retryCount, outcome.Result?.StatusCode);
                });

        var circuitBreakerPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .Or<HttpRequestException>()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromSeconds(30),
                onBreak: (outcome, duration) =>
                {
                    _logger.LogError("GBFS circuit breaker opened for {Duration}s", duration.TotalSeconds);
                },
                onReset: () =>
                {
                    _logger.LogInformation("GBFS circuit breaker reset");
                });

        _resiliencePolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy);
    }

    public async Task InitializeAsync(string discoveryUrl, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Initializing GBFS client with discovery URL: {Url}", discoveryUrl);

        _discoveryUrl = discoveryUrl;

        try
        {
            var client = _httpClientFactory.CreateClient();

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(discoveryUrl, cancellationToken));

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var doc = JsonDocument.Parse(json);

            var dataElement = doc.RootElement.GetProperty("data");

            var feeds = new Dictionary<string, GbfsFeedInfo>();

            if (dataElement.TryGetProperty("feeds", out var feedsArray))
            {
                foreach (var feed in feedsArray.EnumerateArray())
                {
                    var name = feed.GetProperty("name").GetString() ?? "";
                    var url = feed.GetProperty("url").GetString() ?? "";

                    if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(url))
                    {
                        feeds[name] = new GbfsFeedInfo
                        {
                            Name = name,
                            Url = url
                        };
                    }
                }
            }

            var language = dataElement.TryGetProperty("language", out var lang)
                ? lang.GetString() ?? "en"
                : "en";

            _discovery = new GbfsDiscovery
            {
                Language = language,
                Feeds = feeds
            };

            _logger.LogInformation("GBFS client initialized with {Count} feeds", feeds.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error initializing GBFS client");
            throw;
        }
    }

    public async Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        if (_discovery == null || string.IsNullOrWhiteSpace(_discoveryUrl))
        {
            return false;
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            var response = await client.HeadAsync(_discoveryUrl, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GBFS health check failed");
            return false;
        }
    }

    public async Task<GbfsSystemInformation> GetSystemInformationAsync(CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        _logger.LogInformation("Fetching GBFS system information");

        try
        {
            // Try cache first
            if (_redis != null && _options.EnableCaching)
            {
                var cached = await GetFromCacheAsync<GbfsSystemInformation>("system_information");
                if (cached != null)
                {
                    return cached;
                }
            }

            var feedUrl = GetFeedUrl("system_information");
            var data = await FetchFeedAsync<SystemInformationData>(feedUrl, cancellationToken);

            var systemInfo = new GbfsSystemInformation
            {
                SystemId = data.SystemId,
                Name = data.Name,
                ShortName = data.ShortName,
                Language = data.Language,
                Operator = data.Operator,
                Url = data.Url,
                PurchaseUrl = data.PurchaseUrl,
                Email = data.Email,
                PhoneNumber = data.PhoneNumber,
                Timezone = data.Timezone
            };

            // Cache result
            if (_redis != null && _options.EnableCaching)
            {
                await CacheAsync("system_information", systemInfo, TimeSpan.FromHours(24));
            }

            return systemInfo;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching system information");
            throw;
        }
    }

    public async Task<IReadOnlyList<GbfsStation>> GetStationsAsync(CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        _logger.LogInformation("Fetching GBFS stations");

        try
        {
            // Try cache first
            if (_redis != null && _options.EnableCaching)
            {
                var cached = await GetFromCacheAsync<List<GbfsStation>>("stations");
                if (cached != null)
                {
                    return cached;
                }
            }

            var feedUrl = GetFeedUrl("station_information");
            var data = await FetchFeedAsync<StationInformationData>(feedUrl, cancellationToken);

            var stations = data.Stations.Select(s => new GbfsStation
            {
                StationId = s.StationId,
                Name = s.Name,
                Latitude = s.Lat,
                Longitude = s.Lon,
                Address = s.Address,
                Capacity = s.Capacity,
                RentalMethods = s.RentalMethods ?? Array.Empty<string>(),
                IsVirtualStation = s.IsVirtualStation ?? false,
                VehicleTypesAvailable = s.VehicleTypesAvailable ?? Array.Empty<string>()
            }).ToList();

            // Cache result
            if (_redis != null && _options.EnableCaching)
            {
                await CacheAsync("stations", stations, TimeSpan.FromMinutes(30));
            }

            _logger.LogInformation("Fetched {Count} stations", stations.Count);

            return stations;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching stations");
            throw;
        }
    }

    public async Task<IReadOnlyList<GbfsStationStatus>> GetStationStatusAsync(CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        _logger.LogInformation("Fetching GBFS station status");

        try
        {
            // Try cache first (short TTL for real-time data)
            if (_redis != null && _options.EnableCaching)
            {
                var cached = await GetFromCacheAsync<List<GbfsStationStatus>>("station_status");
                if (cached != null)
                {
                    return cached;
                }
            }

            var feedUrl = GetFeedUrl("station_status");
            var data = await FetchFeedAsync<StationStatusData>(feedUrl, cancellationToken);

            var statusList = data.Stations.Select(s => new GbfsStationStatus
            {
                StationId = s.StationId,
                NumBikesAvailable = s.NumBikesAvailable,
                NumDocksAvailable = s.NumDocksAvailable,
                IsInstalled = s.IsInstalled == 1,
                IsRenting = s.IsRenting == 1,
                IsReturning = s.IsReturning == 1,
                LastReported = DateTimeOffset.FromUnixTimeSeconds(s.LastReported).UtcDateTime,
                VehicleTypesAvailable = s.VehicleTypesAvailable
            }).ToList();

            // Cache result (30 seconds for real-time data)
            if (_redis != null && _options.EnableCaching)
            {
                await CacheAsync("station_status", statusList, TimeSpan.FromSeconds(30));
            }

            _logger.LogInformation("Fetched status for {Count} stations", statusList.Count);

            return statusList;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching station status");
            throw;
        }
    }

    public async Task<IReadOnlyList<GbfsFreeBike>> GetFreeBikesAsync(CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        _logger.LogInformation("Fetching GBFS free bikes");

        try
        {
            // Try cache first (short TTL for real-time data)
            if (_redis != null && _options.EnableCaching)
            {
                var cached = await GetFromCacheAsync<List<GbfsFreeBike>>("free_bikes");
                if (cached != null)
                {
                    return cached;
                }
            }

            var feedUrl = GetFeedUrl("free_bike_status");
            var data = await FetchFeedAsync<FreeBikeStatusData>(feedUrl, cancellationToken);

            var bikes = data.Bikes.Select(b => new GbfsFreeBike
            {
                BikeId = b.BikeId,
                Latitude = b.Lat,
                Longitude = b.Lon,
                IsReserved = b.IsReserved == 1,
                IsDisabled = b.IsDisabled == 1,
                VehicleTypeId = b.VehicleTypeId,
                LastReported = DateTimeOffset.FromUnixTimeSeconds(b.LastReported).UtcDateTime,
                CurrentRangeMeters = b.CurrentRangeMeters,
                PricingPlanId = b.PricingPlanId
            }).ToList();

            // Cache result (30 seconds for real-time data)
            if (_redis != null && _options.EnableCaching)
            {
                await CacheAsync("free_bikes", bikes, TimeSpan.FromSeconds(30));
            }

            _logger.LogInformation("Fetched {Count} free bikes", bikes.Count);

            return bikes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching free bikes");
            throw;
        }
    }

    public async Task<IReadOnlyList<GbfsVehicleType>> GetVehicleTypesAsync(CancellationToken cancellationToken = default)
    {
        EnsureInitialized();

        _logger.LogInformation("Fetching GBFS vehicle types");

        try
        {
            // Try cache first
            if (_redis != null && _options.EnableCaching)
            {
                var cached = await GetFromCacheAsync<List<GbfsVehicleType>>("vehicle_types");
                if (cached != null)
                {
                    return cached;
                }
            }

            var feedUrl = GetFeedUrl("vehicle_types");
            var data = await FetchFeedAsync<VehicleTypesData>(feedUrl, cancellationToken);

            var vehicleTypes = data.VehicleTypes.Select(v => new GbfsVehicleType
            {
                VehicleTypeId = v.VehicleTypeId,
                FormFactor = v.FormFactor,
                PropulsionType = v.PropulsionType,
                Name = v.Name,
                MaxRangeMeters = v.MaxRangeMeters,
                WheelCount = v.WheelCount,
                DefaultReserveTime = v.DefaultReserveTime,
                RiderCapacity = v.RiderCapacity,
                CargoVolumeCapacity = v.CargoVolumeCapacity
            }).ToList();

            // Cache result
            if (_redis != null && _options.EnableCaching)
            {
                await CacheAsync("vehicle_types", vehicleTypes, TimeSpan.FromHours(24));
            }

            _logger.LogInformation("Fetched {Count} vehicle types", vehicleTypes.Count);

            return vehicleTypes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching vehicle types");
            throw;
        }
    }

    private void EnsureInitialized()
    {
        if (_discovery == null)
        {
            throw new InvalidOperationException("GBFS client not initialized. Call InitializeAsync first.");
        }
    }

    private string GetFeedUrl(string feedName)
    {
        if (!_discovery!.Feeds.TryGetValue(feedName, out var feed))
        {
            throw new InvalidOperationException($"Feed '{feedName}' not found in GBFS discovery");
        }

        return feed.Url;
    }

    private async Task<T> FetchFeedAsync<T>(string url, CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();

        var response = await _resiliencePolicy.ExecuteAsync(
            () => client.GetAsync(url, cancellationToken));

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        var doc = JsonDocument.Parse(json);

        var dataElement = doc.RootElement.GetProperty("data");

        return JsonSerializer.Deserialize<T>(dataElement.GetRawText())
            ?? throw new InvalidOperationException($"Failed to deserialize {typeof(T).Name}");
    }

    private async Task<T?> GetFromCacheAsync<T>(string key) where T : class
    {
        if (_redis == null)
        {
            return null;
        }

        try
        {
            var db = _redis.GetDatabase();
            var cacheKey = $"gbfs:{key}";
            var cached = await db.StringGetAsync(cacheKey);

            if (!cached.HasValue)
            {
                return null;
            }

            return JsonSerializer.Deserialize<T>(cached.ToString());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error reading from cache");
            return null;
        }
    }

    private async Task CacheAsync<T>(string key, T value, TimeSpan ttl)
    {
        if (_redis == null)
        {
            return;
        }

        try
        {
            var db = _redis.GetDatabase();
            var cacheKey = $"gbfs:{key}";
            var json = JsonSerializer.Serialize(value);

            await db.StringSetAsync(cacheKey, json, ttl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error writing to cache");
        }
    }

    // Internal models for deserialization
    private class GbfsDiscovery
    {
        public required string Language { get; init; }
        public required Dictionary<string, GbfsFeedInfo> Feeds { get; init; }
    }

    private class GbfsFeedInfo
    {
        public required string Name { get; init; }
        public required string Url { get; init; }
    }

    private class SystemInformationData
    {
        [JsonPropertyName("system_id")]
        public required string SystemId { get; init; }

        [JsonPropertyName("name")]
        public required string Name { get; init; }

        [JsonPropertyName("short_name")]
        public string? ShortName { get; init; }

        [JsonPropertyName("language")]
        public required string Language { get; init; }

        [JsonPropertyName("operator")]
        public string? Operator { get; init; }

        [JsonPropertyName("url")]
        public string? Url { get; init; }

        [JsonPropertyName("purchase_url")]
        public string? PurchaseUrl { get; init; }

        [JsonPropertyName("email")]
        public string? Email { get; init; }

        [JsonPropertyName("phone_number")]
        public string? PhoneNumber { get; init; }

        [JsonPropertyName("timezone")]
        public string? Timezone { get; init; }
    }

    private class StationInformationData
    {
        [JsonPropertyName("stations")]
        public required List<StationData> Stations { get; init; }
    }

    private class StationData
    {
        [JsonPropertyName("station_id")]
        public required string StationId { get; init; }

        [JsonPropertyName("name")]
        public required string Name { get; init; }

        [JsonPropertyName("lat")]
        public double Lat { get; init; }

        [JsonPropertyName("lon")]
        public double Lon { get; init; }

        [JsonPropertyName("address")]
        public string? Address { get; init; }

        [JsonPropertyName("capacity")]
        public int? Capacity { get; init; }

        [JsonPropertyName("rental_methods")]
        public string[]? RentalMethods { get; init; }

        [JsonPropertyName("is_virtual_station")]
        public bool? IsVirtualStation { get; init; }

        [JsonPropertyName("vehicle_types_available")]
        public string[]? VehicleTypesAvailable { get; init; }
    }

    private class StationStatusData
    {
        [JsonPropertyName("stations")]
        public required List<StationStatusItemData> Stations { get; init; }
    }

    private class StationStatusItemData
    {
        [JsonPropertyName("station_id")]
        public required string StationId { get; init; }

        [JsonPropertyName("num_bikes_available")]
        public int NumBikesAvailable { get; init; }

        [JsonPropertyName("num_docks_available")]
        public int NumDocksAvailable { get; init; }

        [JsonPropertyName("is_installed")]
        public int IsInstalled { get; init; }

        [JsonPropertyName("is_renting")]
        public int IsRenting { get; init; }

        [JsonPropertyName("is_returning")]
        public int IsReturning { get; init; }

        [JsonPropertyName("last_reported")]
        public long LastReported { get; init; }

        [JsonPropertyName("vehicle_types_available")]
        public Dictionary<string, int>? VehicleTypesAvailable { get; init; }
    }

    private class FreeBikeStatusData
    {
        [JsonPropertyName("bikes")]
        public required List<FreeBikeData> Bikes { get; init; }
    }

    private class FreeBikeData
    {
        [JsonPropertyName("bike_id")]
        public required string BikeId { get; init; }

        [JsonPropertyName("lat")]
        public double Lat { get; init; }

        [JsonPropertyName("lon")]
        public double Lon { get; init; }

        [JsonPropertyName("is_reserved")]
        public int IsReserved { get; init; }

        [JsonPropertyName("is_disabled")]
        public int IsDisabled { get; init; }

        [JsonPropertyName("vehicle_type_id")]
        public string? VehicleTypeId { get; init; }

        [JsonPropertyName("last_reported")]
        public long LastReported { get; init; }

        [JsonPropertyName("current_range_meters")]
        public int? CurrentRangeMeters { get; init; }

        [JsonPropertyName("pricing_plan_id")]
        public string? PricingPlanId { get; init; }
    }

    private class VehicleTypesData
    {
        [JsonPropertyName("vehicle_types")]
        public required List<VehicleTypeData> VehicleTypes { get; init; }
    }

    private class VehicleTypeData
    {
        [JsonPropertyName("vehicle_type_id")]
        public required string VehicleTypeId { get; init; }

        [JsonPropertyName("form_factor")]
        public required string FormFactor { get; init; }

        [JsonPropertyName("propulsion_type")]
        public required string PropulsionType { get; init; }

        [JsonPropertyName("name")]
        public string? Name { get; init; }

        [JsonPropertyName("max_range_meters")]
        public int? MaxRangeMeters { get; init; }

        [JsonPropertyName("wheel_count")]
        public int? WheelCount { get; init; }

        [JsonPropertyName("default_reserve_time")]
        public int? DefaultReserveTime { get; init; }

        [JsonPropertyName("rider_capacity")]
        public bool? RiderCapacity { get; init; }

        [JsonPropertyName("cargo_volume_capacity")]
        public bool? CargoVolumeCapacity { get; init; }
    }
}

public class GbfsOptions
{
    public bool EnableCaching { get; set; } = true;
}
