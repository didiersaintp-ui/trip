using DataIngestor.Domain.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;
using System.Diagnostics;
using System.Text.Json;

namespace DataIngestor.Infrastructure.Clients;

/// <summary>
/// Complete implementation of Air Quality API client
/// Uses OpenWeatherMap Air Pollution API and can be extended with regional AASQA APIs
/// </summary>
public sealed class QualiteAirClient : IQualiteAirClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<QualiteAirClient> _logger;
    private readonly QualiteAirOptions _options;
    private readonly IDistributedCache? _cache;
    private readonly IAsyncPolicy<HttpResponseMessage> _resiliencePolicy;

    private const string BaseUrl = "https://api.openweathermap.org/data/2.5/air_pollution";
    private const string ForecastUrl = "https://api.openweathermap.org/data/2.5/air_pollution/forecast";

    public string DataSourceName => "Air Quality";

    public QualiteAirClient(
        IHttpClientFactory httpClientFactory,
        ILogger<QualiteAirClient> logger,
        IOptions<QualiteAirOptions> options,
        IDistributedCache? cache = null)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _options = options.Value;
        _cache = cache;

        // Configure resilience policy
        var retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode && r.StatusCode != System.Net.HttpStatusCode.Unauthorized)
            .Or<HttpRequestException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "Air Quality API request failed (attempt {Attempt}/3). Status: {Status}",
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
                    _logger.LogError("Air Quality API circuit breaker opened for {Duration}s", duration.TotalSeconds);
                },
                onReset: () =>
                {
                    _logger.LogInformation("Air Quality API circuit breaker reset");
                });

        _resiliencePolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy);
    }

    public async Task<DataSourceHealthStatus> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            // Test with Paris coordinates
            var response = await GetCurrentAirQualityAsync(48.8566, 2.3522, cancellationToken);

            sw.Stop();

            return new DataSourceHealthStatus
            {
                IsHealthy = true,
                Message = "Air Quality API accessible",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "Air Quality health check failed");

            return new DataSourceHealthStatus
            {
                IsHealthy = false,
                Message = $"Health check failed: {ex.Message}",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
    }

    public async Task<AirQuality> GetCurrentAirQualityAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching current air quality for ({Lat}, {Lon})", latitude, longitude);

        // Try cache first
        var cacheKey = $"airquality:current:{latitude:F4}:{longitude:F4}";
        if (_cache != null)
        {
            var cached = await _cache.GetStringAsync(cacheKey, cancellationToken);
            if (!string.IsNullOrWhiteSpace(cached))
            {
                var cachedAirQuality = JsonSerializer.Deserialize<AirQuality>(cached);
                if (cachedAirQuality != null)
                {
                    _logger.LogDebug("Returning cached air quality data");
                    return cachedAirQuality;
                }
            }
        }

        try
        {
            var url = $"{BaseUrl}?" +
                      $"lat={latitude}&lon={longitude}" +
                      $"&appid={_options.ApiKey}";

            var client = _httpClientFactory.CreateClient();

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var doc = JsonDocument.Parse(json);

            var airQuality = ParseAirQuality(doc.RootElement);

            // Cache for 1 hour
            if (_cache != null)
            {
                var cacheOptions = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
                };
                await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(airQuality), cacheOptions, cancellationToken);
            }

            return airQuality;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching current air quality");
            throw;
        }
    }

    public async Task<IReadOnlyList<AirQualityForecast>> GetForecastAsync(
        double latitude,
        double longitude,
        int days = 3,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching {Days}-day air quality forecast for ({Lat}, {Lon})",
            days, latitude, longitude);

        // Try cache first
        var cacheKey = $"airquality:forecast:{latitude:F4}:{longitude:F4}:{days}";
        if (_cache != null)
        {
            var cached = await _cache.GetStringAsync(cacheKey, cancellationToken);
            if (!string.IsNullOrWhiteSpace(cached))
            {
                var cachedForecast = JsonSerializer.Deserialize<List<AirQualityForecast>>(cached);
                if (cachedForecast != null)
                {
                    _logger.LogDebug("Returning cached air quality forecast");
                    return cachedForecast;
                }
            }
        }

        try
        {
            var url = $"{ForecastUrl}?" +
                      $"lat={latitude}&lon={longitude}" +
                      $"&appid={_options.ApiKey}";

            var client = _httpClientFactory.CreateClient();

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var doc = JsonDocument.Parse(json);

            var forecasts = new List<AirQualityForecast>();

            if (doc.RootElement.TryGetProperty("list", out var list))
            {
                // Group by day and take one forecast per day
                var dailyForecasts = list.EnumerateArray()
                    .Select(item => ParseAirQualityForecast(item))
                    .GroupBy(f => f.Date.Date)
                    .Select(g => g.First())
                    .Take(days)
                    .ToList();

                forecasts.AddRange(dailyForecasts);
            }

            // Cache for 6 hours
            if (_cache != null)
            {
                var cacheOptions = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(6)
                };
                await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(forecasts), cacheOptions, cancellationToken);
            }

            _logger.LogInformation("Fetched {Count}-day air quality forecast", forecasts.Count);

            return forecasts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching air quality forecast");
            throw;
        }
    }

    public async Task<IReadOnlyList<PollutionAlert>> GetAlertsAsync(
        string? region = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching pollution alerts for region: {Region}", region ?? "all");

        // Note: OpenWeatherMap doesn't provide alerts directly
        // In a production system, this would integrate with regional AASQA APIs
        // For now, we generate alerts based on current air quality in major cities

        try
        {
            var alerts = new List<PollutionAlert>();

            // Major French cities to check
            var cities = new[]
            {
                ("Paris", 48.8566, 2.3522),
                ("Lyon", 45.7640, 4.8357),
                ("Marseille", 43.2965, 5.3698),
                ("Toulouse", 43.6047, 1.4442),
                ("Nice", 43.7102, 7.2620),
                ("Nantes", 47.2184, -1.5536),
                ("Strasbourg", 48.5734, 7.7521),
                ("Montpellier", 43.6108, 3.8767),
                ("Bordeaux", 44.8378, -0.5792),
                ("Lille", 50.6292, 3.0573)
            };

            foreach (var (cityName, lat, lon) in cities)
            {
                try
                {
                    var airQuality = await GetCurrentAirQualityAsync(lat, lon, cancellationToken);

                    // Generate alert if AQI is unhealthy
                    if (airQuality.AirQualityIndex >= 101)
                    {
                        var level = airQuality.AirQualityIndex >= 201 ? "Critical" :
                                   airQuality.AirQualityIndex >= 151 ? "Alert" :
                                   "Information";

                        var recommendations = GenerateRecommendations(airQuality);

                        alerts.Add(new PollutionAlert
                        {
                            Id = $"alert_{cityName}_{DateTime.UtcNow:yyyyMMdd}",
                            Region = cityName,
                            Level = level,
                            Pollutant = airQuality.MainPollutant,
                            StartDate = DateTime.UtcNow,
                            EndDate = DateTime.UtcNow.AddDays(1),
                            Description = $"Qualité de l'air {airQuality.QualityLevel} à {cityName} (IQA: {airQuality.AirQualityIndex})",
                            Recommendations = recommendations
                        });
                    }

                    // Rate limiting
                    await Task.Delay(TimeSpan.FromMilliseconds(200), cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error fetching air quality for {City}", cityName);
                }
            }

            _logger.LogInformation("Found {Count} pollution alerts", alerts.Count);

            return alerts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching pollution alerts");
            throw;
        }
    }

    public async Task<AirQuality> GetAirQualityByCityAsync(
        string cityName,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching air quality for city: {City}", cityName);

        // In a production system, this would use a geocoding service
        // For now, we have hardcoded major French cities
        var cityCoordinates = cityName.ToLowerInvariant() switch
        {
            "paris" => (48.8566, 2.3522),
            "lyon" => (45.7640, 4.8357),
            "marseille" => (43.2965, 5.3698),
            "toulouse" => (43.6047, 1.4442),
            "nice" => (43.7102, 7.2620),
            "nantes" => (47.2184, -1.5536),
            "strasbourg" => (48.5734, 7.7521),
            "montpellier" => (43.6108, 3.8767),
            "bordeaux" => (44.8378, -0.5792),
            "lille" => (50.6292, 3.0573),
            _ => throw new ArgumentException($"City '{cityName}' not supported")
        };

        return await GetCurrentAirQualityAsync(cityCoordinates.Item1, cityCoordinates.Item2, cancellationToken);
    }

    private AirQuality ParseAirQuality(JsonElement root)
    {
        var listItem = root.GetProperty("list")[0];

        var timestamp = DateTimeOffset.FromUnixTimeSeconds(listItem.GetProperty("dt").GetInt64()).UtcDateTime;

        var main = listItem.GetProperty("main");
        var aqi = main.GetProperty("aqi").GetInt32();

        var components = listItem.GetProperty("components");

        var pollutants = new Dictionary<string, PollutantMeasurement>();

        // CO (Carbon Monoxide) - μg/m³
        if (components.TryGetProperty("co", out var co))
        {
            var value = co.GetDouble();
            pollutants["CO"] = new PollutantMeasurement
            {
                Pollutant = "CO",
                Concentration = value,
                Unit = "μg/m³",
                SubIndex = CalculateSubIndex("CO", value)
            };
        }

        // NO2 (Nitrogen Dioxide) - μg/m³
        if (components.TryGetProperty("no2", out var no2))
        {
            var value = no2.GetDouble();
            pollutants["NO2"] = new PollutantMeasurement
            {
                Pollutant = "NO2",
                Concentration = value,
                Unit = "μg/m³",
                SubIndex = CalculateSubIndex("NO2", value)
            };
        }

        // O3 (Ozone) - μg/m³
        if (components.TryGetProperty("o3", out var o3))
        {
            var value = o3.GetDouble();
            pollutants["O3"] = new PollutantMeasurement
            {
                Pollutant = "O3",
                Concentration = value,
                Unit = "μg/m³",
                SubIndex = CalculateSubIndex("O3", value)
            };
        }

        // PM2.5 (Fine Particulate Matter) - μg/m³
        if (components.TryGetProperty("pm2_5", out var pm25))
        {
            var value = pm25.GetDouble();
            pollutants["PM2.5"] = new PollutantMeasurement
            {
                Pollutant = "PM2.5",
                Concentration = value,
                Unit = "μg/m³",
                SubIndex = CalculateSubIndex("PM2.5", value)
            };
        }

        // PM10 (Coarse Particulate Matter) - μg/m³
        if (components.TryGetProperty("pm10", out var pm10))
        {
            var value = pm10.GetDouble();
            pollutants["PM10"] = new PollutantMeasurement
            {
                Pollutant = "PM10",
                Concentration = value,
                Unit = "μg/m³",
                SubIndex = CalculateSubIndex("PM10", value)
            };
        }

        // SO2 (Sulfur Dioxide) - μg/m³
        if (components.TryGetProperty("so2", out var so2))
        {
            var value = so2.GetDouble();
            pollutants["SO2"] = new PollutantMeasurement
            {
                Pollutant = "SO2",
                Concentration = value,
                Unit = "μg/m³",
                SubIndex = CalculateSubIndex("SO2", value)
            };
        }

        // Determine main pollutant (highest sub-index)
        var mainPollutant = pollutants.OrderByDescending(p => p.Value.SubIndex).First().Key;

        // Calculate overall AQI (convert from CAQI 1-5 to US EPA 0-500 scale)
        var aqiValue = ConvertCaqiToUsEpa(aqi);

        var qualityLevel = GetQualityLevel(aqiValue);
        var healthRecommendations = GetHealthRecommendations(aqiValue);

        return new AirQuality
        {
            Timestamp = timestamp,
            AirQualityIndex = aqiValue,
            QualityLevel = qualityLevel,
            MainPollutant = mainPollutant,
            Pollutants = pollutants,
            HealthRecommendations = healthRecommendations
        };
    }

    private AirQualityForecast ParseAirQualityForecast(JsonElement item)
    {
        var timestamp = DateTimeOffset.FromUnixTimeSeconds(item.GetProperty("dt").GetInt64()).UtcDateTime;

        var main = item.GetProperty("main");
        var aqi = main.GetProperty("aqi").GetInt32();

        var components = item.GetProperty("components");

        // Determine main pollutant
        var mainPollutant = "PM2.5"; // Default
        if (components.TryGetProperty("pm2_5", out var pm25) && pm25.GetDouble() > 35)
        {
            mainPollutant = "PM2.5";
        }
        else if (components.TryGetProperty("pm10", out var pm10) && pm10.GetDouble() > 50)
        {
            mainPollutant = "PM10";
        }
        else if (components.TryGetProperty("o3", out var o3) && o3.GetDouble() > 100)
        {
            mainPollutant = "O3";
        }
        else if (components.TryGetProperty("no2", out var no2) && no2.GetDouble() > 100)
        {
            mainPollutant = "NO2";
        }

        var aqiValue = ConvertCaqiToUsEpa(aqi);
        var qualityLevel = GetQualityLevel(aqiValue);

        return new AirQualityForecast
        {
            Date = timestamp,
            AirQualityIndex = aqiValue,
            QualityLevel = qualityLevel,
            MainPollutant = mainPollutant
        };
    }

    private int ConvertCaqiToUsEpa(int caqi)
    {
        // Convert CAQI (1-5) to US EPA AQI (0-500)
        return caqi switch
        {
            1 => 50,   // Good
            2 => 100,  // Moderate
            3 => 150,  // Unhealthy for Sensitive Groups
            4 => 200,  // Unhealthy
            5 => 300,  // Very Unhealthy
            _ => 0
        };
    }

    private int CalculateSubIndex(string pollutant, double concentration)
    {
        // Simplified sub-index calculation
        return pollutant switch
        {
            "PM2.5" => concentration switch
            {
                <= 12 => 50,
                <= 35.4 => 100,
                <= 55.4 => 150,
                <= 150.4 => 200,
                <= 250.4 => 300,
                _ => 500
            },
            "PM10" => concentration switch
            {
                <= 54 => 50,
                <= 154 => 100,
                <= 254 => 150,
                <= 354 => 200,
                <= 424 => 300,
                _ => 500
            },
            "O3" => concentration switch
            {
                <= 108 => 50,
                <= 140 => 100,
                <= 170 => 150,
                <= 210 => 200,
                <= 400 => 300,
                _ => 500
            },
            "NO2" => concentration switch
            {
                <= 53 => 50,
                <= 100 => 100,
                <= 360 => 150,
                <= 649 => 200,
                <= 1249 => 300,
                _ => 500
            },
            _ => 50
        };
    }

    private string GetQualityLevel(int aqi)
    {
        return aqi switch
        {
            <= 50 => "Good",
            <= 100 => "Moderate",
            <= 150 => "Unhealthy for Sensitive Groups",
            <= 200 => "Unhealthy",
            <= 300 => "Very Unhealthy",
            _ => "Hazardous"
        };
    }

    private string GetHealthRecommendations(int aqi)
    {
        return aqi switch
        {
            <= 50 => "La qualité de l'air est bonne. Profitez de vos activités en plein air.",
            <= 100 => "Qualité de l'air acceptable. Les personnes sensibles doivent limiter les efforts prolongés en extérieur.",
            <= 150 => "Les personnes sensibles peuvent ressentir des effets sur la santé. Limitez les activités extérieures intenses.",
            <= 200 => "Tout le monde peut commencer à ressentir des effets sur la santé. Évitez les activités extérieures prolongées.",
            <= 300 => "Alerte santé : risque accru d'effets sur la santé pour tous. Restez à l'intérieur.",
            _ => "Alerte sanitaire d'urgence : tous sont affectés. Restez à l'intérieur et fermez les fenêtres."
        };
    }

    private IReadOnlyList<string> GenerateRecommendations(AirQuality airQuality)
    {
        var recommendations = new List<string>();

        if (airQuality.AirQualityIndex >= 101)
        {
            recommendations.Add("Limitez les activités extérieures prolongées");
            recommendations.Add("Privilégiez les transports en commun");
        }

        if (airQuality.AirQualityIndex >= 151)
        {
            recommendations.Add("Évitez les efforts physiques intenses en extérieur");
            recommendations.Add("Les personnes sensibles doivent rester à l'intérieur");
        }

        if (airQuality.AirQualityIndex >= 201)
        {
            recommendations.Add("Restez à l'intérieur et fermez les fenêtres");
            recommendations.Add("Utilisez un purificateur d'air si disponible");
            recommendations.Add("Portez un masque FFP2 si vous devez sortir");
        }

        return recommendations;
    }
}

public class QualiteAirOptions
{
    public required string ApiKey { get; set; }
}
