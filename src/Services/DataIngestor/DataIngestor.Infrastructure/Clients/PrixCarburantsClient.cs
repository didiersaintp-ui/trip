using DataIngestor.Domain.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using System.Diagnostics;
using System.Xml.Linq;

namespace DataIngestor.Infrastructure.Clients;

/// <summary>
/// Complete implementation of prix-carburants.gouv.fr client
/// Fuel prices for gas stations in France
/// </summary>
public sealed class PrixCarburantsClient : IPrixCarburantsClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<PrixCarburantsClient> _logger;
    private readonly PrixCarburantsOptions _options;
    private readonly IAsyncPolicy<HttpResponseMessage> _resiliencePolicy;
    private List<GasStation>? _cachedStations;
    private DateTime _lastCacheUpdate = DateTime.MinValue;

    private const string InstantDataUrl = "https://donnees.roulez-eco.fr/opendata/instantane";
    private const string ArchiveDataUrl = "https://donnees.roulez-eco.fr/opendata/jour";

    public string DataSourceName => "Prix Carburants";

    public PrixCarburantsClient(
        IHttpClientFactory httpClientFactory,
        ILogger<PrixCarburantsClient> logger,
        IOptions<PrixCarburantsOptions> options)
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
                        "Prix Carburants request failed (attempt {Attempt}/3). Status: {Status}",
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
                    _logger.LogError("Prix Carburants circuit breaker opened for {Duration}s", duration.TotalSeconds);
                },
                onReset: () =>
                {
                    _logger.LogInformation("Prix Carburants circuit breaker reset");
                });

        _resiliencePolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy);
    }

    public async Task<DataSourceHealthStatus> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var client = _httpClientFactory.CreateClient();
            var response = await client.HeadAsync(InstantDataUrl, cancellationToken);

            sw.Stop();

            return new DataSourceHealthStatus
            {
                IsHealthy = response.IsSuccessStatusCode,
                Message = response.IsSuccessStatusCode
                    ? "Prix Carburants API accessible"
                    : $"Prix Carburants API returned status {response.StatusCode}",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "Prix Carburants health check failed");

            return new DataSourceHealthStatus
            {
                IsHealthy = false,
                Message = $"Health check failed: {ex.Message}",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
    }

    public async Task<IReadOnlyList<GasStation>> GetAllStationsAsync(
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching all gas stations with fuel prices");

        // Check cache
        if (_cachedStations != null &&
            DateTime.UtcNow - _lastCacheUpdate < TimeSpan.FromMinutes(_options.CacheExpirationMinutes))
        {
            _logger.LogInformation("Returning {Count} stations from cache", _cachedStations.Count);
            return _cachedStations;
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromMinutes(5); // Large file

            _logger.LogInformation("Downloading fuel prices data (this may take a while)...");

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(InstantDataUrl, cancellationToken));

            response.EnsureSuccessStatusCode();

            var xmlContent = await response.Content.ReadAsStringAsync(cancellationToken);

            _logger.LogInformation("Parsing fuel prices XML data...");

            var stations = ParseGasStations(xmlContent);

            _cachedStations = stations;
            _lastCacheUpdate = DateTime.UtcNow;

            _logger.LogInformation("Fetched {Count} gas stations", stations.Count);

            return stations;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching gas stations");
            throw;
        }
    }

    public async Task<IReadOnlyList<GasStation>> GetStationsNearAsync(
        double latitude,
        double longitude,
        double radiusKm = 5.0,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Searching gas stations near ({Lat}, {Lon}) within {Radius}km",
            latitude, longitude, radiusKm);

        try
        {
            var allStations = await GetAllStationsAsync(cancellationToken);

            var nearbyStations = allStations
                .Select(station => new
                {
                    Station = station,
                    Distance = CalculateDistance(latitude, longitude, station.Latitude, station.Longitude)
                })
                .Where(x => x.Distance <= radiusKm)
                .OrderBy(x => x.Distance)
                .Select(x => x.Station)
                .ToList();

            _logger.LogInformation("Found {Count} stations near location", nearbyStations.Count);

            return nearbyStations;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching stations near location");
            throw;
        }
    }

    public async Task<IReadOnlyList<GasStation>> SearchStationsAsync(
        GasStationFilter filter,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Searching gas stations with filter");

        try
        {
            var allStations = await GetAllStationsAsync(cancellationToken);

            var filtered = allStations.AsEnumerable();

            if (filter.FuelTypes != null && filter.FuelTypes.Any())
            {
                filtered = filtered.Where(s =>
                    s.Prices.Any(p => filter.FuelTypes.Contains(p.FuelType)));
            }

            if (filter.MaxPricePerLiter.HasValue)
            {
                filtered = filtered.Where(s =>
                    s.Prices.Any(p => p.PricePerLiter <= filter.MaxPricePerLiter.Value));
            }

            if (filter.IsOpen24h.HasValue && filter.IsOpen24h.Value)
            {
                filtered = filtered.Where(s => s.IsOpen24h);
            }

            if (filter.HasAutomat.HasValue && filter.HasAutomat.Value)
            {
                filtered = filtered.Where(s => s.HasAutomat);
            }

            if (filter.Services != null && filter.Services.Any())
            {
                filtered = filtered.Where(s =>
                    filter.Services.All(service =>
                        s.Services.Any(ss => ss.Contains(service, StringComparison.OrdinalIgnoreCase))));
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

    public async Task<IReadOnlyList<BestFuelPrice>> GetBestPricesAsync(
        double latitude,
        double longitude,
        string fuelType,
        double radiusKm = 10.0,
        int maxResults = 10,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Finding best {FuelType} prices near ({Lat}, {Lon}) within {Radius}km",
            fuelType, latitude, longitude, radiusKm);

        try
        {
            var allStations = await GetAllStationsAsync(cancellationToken);

            var bestPrices = allStations
                .Select(station => new
                {
                    Station = station,
                    Distance = CalculateDistance(latitude, longitude, station.Latitude, station.Longitude),
                    Price = station.Prices.FirstOrDefault(p =>
                        p.FuelType.Equals(fuelType, StringComparison.OrdinalIgnoreCase))
                })
                .Where(x => x.Distance <= radiusKm && x.Price != null)
                .OrderBy(x => x.Price!.PricePerLiter)
                .Take(maxResults)
                .Select(x => new BestFuelPrice
                {
                    Station = x.Station,
                    Price = x.Price!,
                    DistanceKm = x.Distance
                })
                .ToList();

            _logger.LogInformation("Found {Count} best prices for {FuelType}",
                bestPrices.Count, fuelType);

            return bestPrices;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error finding best prices");
            throw;
        }
    }

    private List<GasStation> ParseGasStations(string xmlContent)
    {
        var stations = new List<GasStation>();

        try
        {
            var doc = XDocument.Parse(xmlContent);
            var pdvElements = doc.Descendants("pdv");

            foreach (var pdv in pdvElements)
            {
                try
                {
                    var station = ParseGasStation(pdv);
                    if (station != null)
                    {
                        stations.Add(station);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error parsing gas station, skipping");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing gas stations XML");
        }

        return stations;
    }

    private GasStation? ParseGasStation(XElement pdv)
    {
        var id = pdv.Attribute("id")?.Value;
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        // Parse coordinates
        var latStr = pdv.Attribute("latitude")?.Value;
        var lonStr = pdv.Attribute("longitude")?.Value;

        if (!double.TryParse(latStr?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var latitude) ||
            !double.TryParse(lonStr?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var longitude))
        {
            return null;
        }

        // Parse address
        var address = pdv.Element("adresse")?.Value ?? "";
        var city = pdv.Element("ville")?.Value ?? "";
        var postalCode = pdv.Attribute("cp")?.Value ?? "";

        // Parse brand/name
        var brand = pdv.Attribute("pop")?.Value ?? "Unknown";
        var name = !string.IsNullOrWhiteSpace(brand) ? brand : "Station sans nom";

        // Parse services
        var services = new List<string>();
        var servicesElement = pdv.Element("services");
        if (servicesElement != null)
        {
            foreach (var service in servicesElement.Elements("service"))
            {
                var serviceName = service.Value;
                if (!string.IsNullOrWhiteSpace(serviceName))
                {
                    services.Add(serviceName);
                }
            }
        }

        // Parse opening hours
        var horairesElement = pdv.Element("horaires");
        var isOpen24h = horairesElement?.Attribute("automate-24-24")?.Value == "1";

        // Parse prices
        var prices = new List<FuelPrice>();
        var prixElements = pdv.Elements("prix");

        foreach (var prix in prixElements)
        {
            var fuelType = prix.Attribute("nom")?.Value;
            var priceStr = prix.Attribute("valeur")?.Value;
            var dateStr = prix.Attribute("maj")?.Value;

            if (string.IsNullOrWhiteSpace(fuelType) || string.IsNullOrWhiteSpace(priceStr))
            {
                continue;
            }

            if (!decimal.TryParse(priceStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var priceValue))
            {
                continue;
            }

            // Convert from cents to euros per liter
            priceValue /= 1000m;

            DateTime updateDate = DateTime.UtcNow;
            if (!string.IsNullOrWhiteSpace(dateStr))
            {
                DateTime.TryParse(dateStr, out updateDate);
            }

            // Map fuel type names
            var normalizedFuelType = NormalizeFuelType(fuelType);

            prices.Add(new FuelPrice
            {
                FuelType = normalizedFuelType,
                PricePerLiter = priceValue,
                UpdateDate = updateDate
            });
        }

        // Determine if has automat
        var hasAutomat = services.Any(s =>
            s.Contains("Automate", StringComparison.OrdinalIgnoreCase) ||
            s.Contains("24/24", StringComparison.OrdinalIgnoreCase)) ||
            isOpen24h;

        // Get last update date
        DateTime? lastUpdate = null;
        if (prices.Any())
        {
            lastUpdate = prices.Max(p => p.UpdateDate);
        }

        return new GasStation
        {
            Id = id,
            Name = name,
            Brand = brand,
            Latitude = latitude,
            Longitude = longitude,
            Address = address,
            City = city,
            PostalCode = postalCode,
            Prices = prices,
            Services = services,
            IsOpen24h = isOpen24h,
            HasAutomat = hasAutomat,
            LastUpdate = lastUpdate
        };
    }

    private string NormalizeFuelType(string fuelType)
    {
        return fuelType.ToUpperInvariant() switch
        {
            "GAZOLE" => "Gazole",
            "SP95" => "SP95",
            "SP98" => "SP98",
            "E10" => "E10",
            "E85" => "E85",
            "GPLC" => "GPL",
            _ => fuelType
        };
    }

    private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        // Haversine formula
        const double R = 6371; // Earth radius in km

        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return R * c;
    }

    private double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }
}

public class PrixCarburantsOptions
{
    public int CacheExpirationMinutes { get; set; } = 1440; // 24 hours
}
