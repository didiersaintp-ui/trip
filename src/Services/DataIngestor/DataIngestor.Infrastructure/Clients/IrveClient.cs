using CsvHelper;
using CsvHelper.Configuration;
using DataIngestor.Domain.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace DataIngestor.Infrastructure.Clients;

/// <summary>
/// Complete implementation of IRVE (Infrastructure de Recharge pour Véhicules Électriques) client
/// Data from data.gouv.fr for electric vehicle charging stations
/// </summary>
public sealed class IrveClient : IIrveClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<IrveClient> _logger;
    private readonly IrveOptions _options;
    private readonly IAsyncPolicy<HttpResponseMessage> _resiliencePolicy;
    private List<ChargingStation>? _cachedStations;
    private DateTime _lastCacheUpdate = DateTime.MinValue;

    private const string DataGouvApiUrl = "https://www.data.gouv.fr/fr/datasets/r/54be9d81-6d10-45f3-88e4-5c327b0b3c39";
    private const string ConsolidatedDataUrl = "https://opendata.reseaux-energies.fr/api/records/1.0/search/?dataset=bornes-irve&rows=10000";

    public string DataSourceName => "IRVE (Charging Stations)";

    public IrveClient(
        IHttpClientFactory httpClientFactory,
        ILogger<IrveClient> logger,
        IOptions<IrveOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _options = options.Value;

        // Configure resilience policy
        var retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode && (int)r.StatusCode >= 500)
            .Or<HttpRequestException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "IRVE request failed (attempt {Attempt}/3). Status: {Status}",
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
                    _logger.LogError("IRVE circuit breaker opened for {Duration}s", duration.TotalSeconds);
                },
                onReset: () =>
                {
                    _logger.LogInformation("IRVE circuit breaker reset");
                });

        _resiliencePolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy);
    }

    public async Task<DataSourceHealthStatus> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var client = _httpClientFactory.CreateClient();
            var response = await client.HeadAsync(ConsolidatedDataUrl, cancellationToken);

            sw.Stop();

            return new DataSourceHealthStatus
            {
                IsHealthy = response.IsSuccessStatusCode,
                Message = response.IsSuccessStatusCode
                    ? "IRVE API accessible"
                    : $"IRVE API returned status {response.StatusCode}",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "IRVE health check failed");

            return new DataSourceHealthStatus
            {
                IsHealthy = false,
                Message = $"Health check failed: {ex.Message}",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
    }

    public async Task<IReadOnlyList<ChargingStation>> GetAllStationsAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching all IRVE charging stations");

        // Check cache
        if (_cachedStations != null &&
            DateTime.UtcNow - _lastCacheUpdate < TimeSpan.FromMinutes(_options.CacheExpirationMinutes))
        {
            _logger.LogInformation("Returning {Count} stations from cache", _cachedStations.Count);
            return _cachedStations;
        }

        try
        {
            var allStations = new List<ChargingStation>();
            var offset = 0;
            const int batchSize = 1000;
            var hasMore = true;

            while (hasMore)
            {
                var url = $"{ConsolidatedDataUrl}&start={offset}&rows={batchSize}";

                var client = _httpClientFactory.CreateClient();

                var response = await _resiliencePolicy.ExecuteAsync(
                    () => client.GetAsync(url, cancellationToken));

                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync(cancellationToken);
                var doc = JsonDocument.Parse(json);

                if (!doc.RootElement.TryGetProperty("records", out var records))
                {
                    break;
                }

                var recordsArray = records.EnumerateArray().ToList();
                hasMore = recordsArray.Count == batchSize;

                foreach (var record in recordsArray)
                {
                    if (!record.TryGetProperty("fields", out var fields))
                    {
                        continue;
                    }

                    var station = ParseStation(fields);
                    if (station != null)
                    {
                        allStations.Add(station);
                    }
                }

                offset += batchSize;

                _logger.LogInformation("Fetched {Count} stations (total so far: {Total})",
                    recordsArray.Count, allStations.Count);

                // Rate limiting
                if (hasMore)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
                }
            }

            // Group by station ID and consolidate charging points
            var consolidatedStations = allStations
                .GroupBy(s => s.Id)
                .Select(g => ConsolidateStation(g.ToList()))
                .ToList();

            _cachedStations = consolidatedStations;
            _lastCacheUpdate = DateTime.UtcNow;

            _logger.LogInformation("Fetched {Count} total charging stations", consolidatedStations.Count);

            return consolidatedStations;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching charging stations");
            throw;
        }
    }

    public async Task<IReadOnlyList<ChargingStation>> GetStationsNearAsync(
        double latitude,
        double longitude,
        double radiusKm = 5.0,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Searching charging stations near ({Lat}, {Lon}) within {Radius}km",
            latitude, longitude, radiusKm);

        try
        {
            // Use geo-filtered API
            var url = $"{ConsolidatedDataUrl}" +
                      $"&geofilter.distance={latitude},{longitude},{radiusKm * 1000}";

            var client = _httpClientFactory.CreateClient();

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var doc = JsonDocument.Parse(json);

            var stations = new List<ChargingStation>();

            if (doc.RootElement.TryGetProperty("records", out var records))
            {
                foreach (var record in records.EnumerateArray())
                {
                    if (record.TryGetProperty("fields", out var fields))
                    {
                        var station = ParseStation(fields);
                        if (station != null)
                        {
                            stations.Add(station);
                        }
                    }
                }
            }

            // Group by station ID
            var consolidatedStations = stations
                .GroupBy(s => s.Id)
                .Select(g => ConsolidateStation(g.ToList()))
                .ToList();

            _logger.LogInformation("Found {Count} stations near location", consolidatedStations.Count);

            return consolidatedStations;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching stations near location");
            throw;
        }
    }

    public async Task<IReadOnlyList<ChargingStation>> SearchStationsAsync(
        ChargingStationFilter filter,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Searching charging stations with filter");

        try
        {
            var allStations = await GetAllStationsAsync(cancellationToken);

            var filtered = allStations.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(filter.OperatorName))
            {
                filtered = filtered.Where(s =>
                    s.OperatorName.Contains(filter.OperatorName, StringComparison.OrdinalIgnoreCase));
            }

            if (filter.MinPowerKw.HasValue)
            {
                filtered = filtered.Where(s =>
                    s.ChargingPoints.Any(p => p.PowerKw >= filter.MinPowerKw.Value));
            }

            if (filter.MaxPowerKw.HasValue)
            {
                filtered = filtered.Where(s =>
                    s.ChargingPoints.Any(p => p.PowerKw <= filter.MaxPowerKw.Value));
            }

            if (filter.SocketTypes != null && filter.SocketTypes.Any())
            {
                filtered = filtered.Where(s =>
                    s.ChargingPoints.Any(p => filter.SocketTypes.Contains(p.SocketType)));
            }

            if (!string.IsNullOrWhiteSpace(filter.AccessType))
            {
                filtered = filtered.Where(s =>
                    s.AccessType.Equals(filter.AccessType, StringComparison.OrdinalIgnoreCase));
            }

            if (filter.IsAvailable.HasValue && filter.IsAvailable.Value)
            {
                filtered = filtered.Where(s => s.IsOperational);
            }

            var results = filtered.ToList();

            _logger.LogInformation("Found {Count} stations matching filter", results.Count);

            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching stations with filter");
            throw;
        }
    }

    public async Task<ChargingStationAvailability?> GetStationAvailabilityAsync(
        string stationId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching availability for station {StationId}", stationId);

        // Note: Real-time availability is not always available in the IRVE dataset
        // This would typically require integration with each operator's API
        // For now, we return static availability based on operational status

        try
        {
            var allStations = await GetAllStationsAsync(cancellationToken);
            var station = allStations.FirstOrDefault(s => s.Id == stationId);

            if (station == null)
            {
                _logger.LogWarning("Station not found: {StationId}", stationId);
                return null;
            }

            var pointsStatus = station.ChargingPoints.Select(p => new ChargingPointStatus
            {
                PointId = p.Id,
                Status = p.IsAvailable ? "Available" : "OutOfService",
                LastStatusChange = station.LastUpdate
            }).ToList();

            return new ChargingStationAvailability
            {
                StationId = stationId,
                LastUpdate = station.LastUpdate ?? DateTime.UtcNow,
                PointsStatus = pointsStatus
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching station availability");
            throw;
        }
    }

    private ChargingStation? ParseStation(JsonElement fields)
    {
        try
        {
            // Required fields
            if (!fields.TryGetProperty("id_station_itinerance", out var idProp))
            {
                return null;
            }

            var id = idProp.GetString();
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            var name = fields.TryGetProperty("n_station", out var nameProp)
                ? nameProp.GetString() ?? "Unknown"
                : "Unknown";

            var operatorName = fields.TryGetProperty("n_operateur", out var opProp)
                ? opProp.GetString() ?? "Unknown"
                : "Unknown";

            double latitude = 0;
            double longitude = 0;

            if (fields.TryGetProperty("coordonneesxy", out var coords))
            {
                var coordsArray = coords.EnumerateArray().ToList();
                if (coordsArray.Count == 2)
                {
                    latitude = coordsArray[0].GetDouble();
                    longitude = coordsArray[1].GetDouble();
                }
            }

            var address = fields.TryGetProperty("ad_station", out var addrProp)
                ? addrProp.GetString() ?? ""
                : "";

            var city = fields.TryGetProperty("commune", out var cityProp)
                ? cityProp.GetString() ?? ""
                : "";

            var postalCode = fields.TryGetProperty("code_postal", out var zipProp)
                ? zipProp.GetString() ?? ""
                : "";

            var accessType = fields.TryGetProperty("access", out var accessProp)
                ? accessProp.GetString() ?? "Public"
                : "Public";

            var accessCondition = fields.TryGetProperty("condition_acces", out var condProp)
                ? condProp.GetString()
                : null;

            var paymentMethods = new List<string>();
            if (fields.TryGetProperty("paiement", out var paymentProp))
            {
                var paymentStr = paymentProp.GetString();
                if (!string.IsNullOrWhiteSpace(paymentStr))
                {
                    paymentMethods = paymentStr.Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim())
                        .ToList();
                }
            }

            var schedule = fields.TryGetProperty("horaires", out var scheduleProp)
                ? scheduleProp.GetString()
                : null;

            var isOperational = true;
            if (fields.TryGetProperty("etat", out var stateProp))
            {
                var state = stateProp.GetString();
                isOperational = state?.Equals("En service", StringComparison.OrdinalIgnoreCase) ?? true;
            }

            DateTime? lastUpdate = null;
            if (fields.TryGetProperty("date_maj", out var dateProp))
            {
                if (DateTime.TryParse(dateProp.GetString(), out var date))
                {
                    lastUpdate = date;
                }
            }

            // Parse charging point
            var chargingPoints = new List<ChargingPoint>();

            var socketType = fields.TryGetProperty("type_prise", out var socketProp)
                ? socketProp.GetString() ?? "Unknown"
                : "Unknown";

            var powerKw = 0;
            if (fields.TryGetProperty("puissance_nominale", out var powerProp))
            {
                if (int.TryParse(powerProp.GetString(), out var power))
                {
                    powerKw = power;
                }
            }

            var current = fields.TryGetProperty("type_courant", out var currentProp)
                ? currentProp.GetString() ?? "AC"
                : "AC";

            var pointId = fields.TryGetProperty("id_pdc_itinerance", out var pointIdProp)
                ? pointIdProp.GetString() ?? $"{id}_point_1"
                : $"{id}_point_1";

            chargingPoints.Add(new ChargingPoint
            {
                Id = pointId,
                SocketType = socketType,
                PowerKw = powerKw,
                Current = current,
                IsAvailable = isOperational
            });

            return new ChargingStation
            {
                Id = id,
                Name = name,
                OperatorName = operatorName,
                Latitude = latitude,
                Longitude = longitude,
                Address = address,
                City = city,
                PostalCode = postalCode,
                ChargingPoints = chargingPoints,
                AccessType = accessType,
                AccessCondition = accessCondition,
                PaymentMethods = paymentMethods,
                Schedule = schedule,
                IsOperational = isOperational,
                LastUpdate = lastUpdate
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error parsing charging station");
            return null;
        }
    }

    private ChargingStation ConsolidateStation(List<ChargingStation> stations)
    {
        var first = stations.First();
        var allPoints = stations.SelectMany(s => s.ChargingPoints).ToList();

        return new ChargingStation
        {
            Id = first.Id,
            Name = first.Name,
            OperatorName = first.OperatorName,
            Latitude = first.Latitude,
            Longitude = first.Longitude,
            Address = first.Address,
            City = first.City,
            PostalCode = first.PostalCode,
            ChargingPoints = allPoints,
            AccessType = first.AccessType,
            AccessCondition = first.AccessCondition,
            PaymentMethods = first.PaymentMethods,
            Schedule = first.Schedule,
            IsOperational = first.IsOperational,
            LastUpdate = first.LastUpdate
        };
    }
}

public class IrveOptions
{
    public int CacheExpirationMinutes { get; set; } = 60;
}
