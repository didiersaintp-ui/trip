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
/// Complete implementation of OpenWeatherMap API client
/// Provides weather data for contextual travel suggestions
/// </summary>
public sealed class MeteoClient : IMeteoClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<MeteoClient> _logger;
    private readonly MeteoOptions _options;
    private readonly IDistributedCache? _cache;
    private readonly IAsyncPolicy<HttpResponseMessage> _resiliencePolicy;

    private const string BaseUrl = "https://api.openweathermap.org/data/3.0";
    private const string CurrentWeatherUrl = "/onecall";

    public string DataSourceName => "OpenWeatherMap";

    public MeteoClient(
        IHttpClientFactory httpClientFactory,
        ILogger<MeteoClient> logger,
        IOptions<MeteoOptions> options,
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
                        "OpenWeatherMap request failed (attempt {Attempt}/3). Status: {Status}",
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
                    _logger.LogError("OpenWeatherMap circuit breaker opened for {Duration}s", duration.TotalSeconds);
                },
                onReset: () =>
                {
                    _logger.LogInformation("OpenWeatherMap circuit breaker reset");
                });

        _resiliencePolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy);
    }

    public async Task<DataSourceHealthStatus> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            // Test with Paris coordinates
            var response = await GetCurrentWeatherAsync(48.8566, 2.3522, cancellationToken);

            sw.Stop();

            return new DataSourceHealthStatus
            {
                IsHealthy = true,
                Message = "OpenWeatherMap API accessible",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "OpenWeatherMap health check failed");

            return new DataSourceHealthStatus
            {
                IsHealthy = false,
                Message = $"Health check failed: {ex.Message}",
                CheckedAt = DateTime.UtcNow,
                ResponseTime = sw.Elapsed
            };
        }
    }

    public async Task<CurrentWeather> GetCurrentWeatherAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching current weather for ({Lat}, {Lon})", latitude, longitude);

        // Try cache first
        var cacheKey = $"weather:current:{latitude:F4}:{longitude:F4}";
        if (_cache != null)
        {
            var cached = await _cache.GetStringAsync(cacheKey, cancellationToken);
            if (!string.IsNullOrWhiteSpace(cached))
            {
                var cachedWeather = JsonSerializer.Deserialize<CurrentWeather>(cached);
                if (cachedWeather != null)
                {
                    _logger.LogDebug("Returning cached weather data");
                    return cachedWeather;
                }
            }
        }

        try
        {
            var url = $"{BaseUrl}{CurrentWeatherUrl}?" +
                      $"lat={latitude}&lon={longitude}" +
                      $"&exclude=minutely,hourly,daily,alerts" +
                      $"&units=metric" +
                      $"&appid={_options.ApiKey}";

            var client = _httpClientFactory.CreateClient();

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var doc = JsonDocument.Parse(json);

            var current = doc.RootElement.GetProperty("current");

            var weather = ParseCurrentWeather(current);

            // Cache for 1 hour
            if (_cache != null)
            {
                var cacheOptions = new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1)
                };
                await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(weather), cacheOptions, cancellationToken);
            }

            return weather;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching current weather");
            throw;
        }
    }

    public async Task<IReadOnlyList<WeatherForecast>> GetForecastAsync(
        double latitude,
        double longitude,
        int days = 7,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching {Days}-day weather forecast for ({Lat}, {Lon})",
            days, latitude, longitude);

        // Try cache first
        var cacheKey = $"weather:forecast:{latitude:F4}:{longitude:F4}:{days}";
        if (_cache != null)
        {
            var cached = await _cache.GetStringAsync(cacheKey, cancellationToken);
            if (!string.IsNullOrWhiteSpace(cached))
            {
                var cachedForecast = JsonSerializer.Deserialize<List<WeatherForecast>>(cached);
                if (cachedForecast != null)
                {
                    _logger.LogDebug("Returning cached forecast data");
                    return cachedForecast;
                }
            }
        }

        try
        {
            var url = $"{BaseUrl}{CurrentWeatherUrl}?" +
                      $"lat={latitude}&lon={longitude}" +
                      $"&exclude=minutely,hourly,current,alerts" +
                      $"&units=metric" +
                      $"&appid={_options.ApiKey}";

            var client = _httpClientFactory.CreateClient();

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var doc = JsonDocument.Parse(json);

            var forecasts = new List<WeatherForecast>();

            if (doc.RootElement.TryGetProperty("daily", out var daily))
            {
                foreach (var day in daily.EnumerateArray().Take(days))
                {
                    forecasts.Add(ParseWeatherForecast(day));
                }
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

            _logger.LogInformation("Fetched {Count}-day forecast", forecasts.Count);

            return forecasts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching weather forecast");
            throw;
        }
    }

    public async Task<IReadOnlyList<WeatherAlert>> GetAlertsAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Fetching weather alerts for ({Lat}, {Lon})", latitude, longitude);

        try
        {
            var url = $"{BaseUrl}{CurrentWeatherUrl}?" +
                      $"lat={latitude}&lon={longitude}" +
                      $"&exclude=minutely,hourly,daily,current" +
                      $"&units=metric" +
                      $"&appid={_options.ApiKey}";

            var client = _httpClientFactory.CreateClient();

            var response = await _resiliencePolicy.ExecuteAsync(
                () => client.GetAsync(url, cancellationToken));

            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var doc = JsonDocument.Parse(json);

            var alerts = new List<WeatherAlert>();

            if (doc.RootElement.TryGetProperty("alerts", out var alertsArray))
            {
                foreach (var alert in alertsArray.EnumerateArray())
                {
                    alerts.Add(ParseWeatherAlert(alert));
                }
            }

            _logger.LogInformation("Found {Count} weather alerts", alerts.Count);

            return alerts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching weather alerts");
            throw;
        }
    }

    public async Task<TransportConditionAdvice> GetTransportConditionAdviceAsync(
        double latitude,
        double longitude,
        string transportMode,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Generating transport condition advice for {Mode} at ({Lat}, {Lon})",
            transportMode, latitude, longitude);

        try
        {
            var weather = await GetCurrentWeatherAsync(latitude, longitude, cancellationToken);

            return GenerateTransportAdvice(weather, transportMode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating transport advice");
            throw;
        }
    }

    private CurrentWeather ParseCurrentWeather(JsonElement current)
    {
        var timestamp = DateTimeOffset.FromUnixTimeSeconds(current.GetProperty("dt").GetInt64()).UtcDateTime;
        var temp = current.GetProperty("temp").GetDouble();
        var feelsLike = current.GetProperty("feels_like").GetDouble();
        var humidity = current.GetProperty("humidity").GetInt32();
        var windSpeed = current.GetProperty("wind_speed").GetDouble();

        var weatherArray = current.GetProperty("weather").EnumerateArray().First();
        var condition = weatherArray.GetProperty("main").GetString() ?? "";
        var description = weatherArray.GetProperty("description").GetString();

        double? rainVolume = null;
        if (current.TryGetProperty("rain", out var rain) && rain.TryGetProperty("1h", out var rain1h))
        {
            rainVolume = rain1h.GetDouble();
        }

        double? snowVolume = null;
        if (current.TryGetProperty("snow", out var snow) && snow.TryGetProperty("1h", out var snow1h))
        {
            snowVolume = snow1h.GetDouble();
        }

        return new CurrentWeather
        {
            Timestamp = timestamp,
            Temperature = temp,
            FeelsLike = feelsLike,
            Humidity = humidity,
            WindSpeed = windSpeed,
            WindDirection = current.TryGetProperty("wind_deg", out var windDeg) ? windDeg.GetInt32() : null,
            Condition = condition,
            Description = description,
            Visibility = current.TryGetProperty("visibility", out var vis) ? vis.GetInt32() : null,
            RainVolume1h = rainVolume,
            SnowVolume1h = snowVolume,
            CloudCover = current.GetProperty("clouds").GetInt32(),
            UvIndex = current.TryGetProperty("uvi", out var uvi) ? uvi.GetDouble() : null
        };
    }

    private WeatherForecast ParseWeatherForecast(JsonElement day)
    {
        var dateTime = DateTimeOffset.FromUnixTimeSeconds(day.GetProperty("dt").GetInt64()).UtcDateTime;

        var temp = day.GetProperty("temp");
        var tempMin = temp.GetProperty("min").GetDouble();
        var tempMax = temp.GetProperty("max").GetDouble();

        var weatherArray = day.GetProperty("weather").EnumerateArray().First();
        var condition = weatherArray.GetProperty("main").GetString() ?? "";
        var description = weatherArray.GetProperty("description").GetString();

        return new WeatherForecast
        {
            DateTime = dateTime,
            TempMin = tempMin,
            TempMax = tempMax,
            Condition = condition,
            Description = description,
            PrecipitationProbability = day.TryGetProperty("pop", out var pop) ? (int)(pop.GetDouble() * 100) : null,
            PrecipitationVolume = day.TryGetProperty("rain", out var rain) ? rain.GetDouble() : null,
            WindSpeed = day.GetProperty("wind_speed").GetDouble(),
            WindDirection = day.TryGetProperty("wind_deg", out var windDeg) ? windDeg.GetInt32() : null,
            Humidity = day.GetProperty("humidity").GetInt32()
        };
    }

    private WeatherAlert ParseWeatherAlert(JsonElement alert)
    {
        var eventName = alert.GetProperty("event").GetString() ?? "";
        var start = DateTimeOffset.FromUnixTimeSeconds(alert.GetProperty("start").GetInt64()).UtcDateTime;
        var end = DateTimeOffset.FromUnixTimeSeconds(alert.GetProperty("end").GetInt64()).UtcDateTime;
        var description = alert.GetProperty("description").GetString() ?? "";
        var senderName = alert.TryGetProperty("sender_name", out var sender) ? sender.GetString() : null;

        // Determine severity (OpenWeatherMap doesn't provide this, so we infer it)
        var severity = eventName.Contains("extreme", StringComparison.OrdinalIgnoreCase) ? "Extreme" :
                      eventName.Contains("severe", StringComparison.OrdinalIgnoreCase) ? "Severe" :
                      eventName.Contains("moderate", StringComparison.OrdinalIgnoreCase) ? "Moderate" :
                      "Minor";

        return new WeatherAlert
        {
            Event = eventName,
            StartTime = start,
            EndTime = end,
            Severity = severity,
            Description = description,
            SenderName = senderName
        };
    }

    private TransportConditionAdvice GenerateTransportAdvice(CurrentWeather weather, string transportMode)
    {
        var mode = transportMode.ToLowerInvariant();

        // Base comfort score
        var comfortScore = 100;
        var reasons = new List<string>();
        var isRecommended = true;

        // Temperature considerations
        if (weather.Temperature < 0 || weather.Temperature > 35)
        {
            comfortScore -= 30;
            reasons.Add($"Température extrême ({weather.Temperature:F1}°C)");
        }
        else if (weather.Temperature < 5 || weather.Temperature > 30)
        {
            comfortScore -= 15;
            reasons.Add($"Température inconfortable ({weather.Temperature:F1}°C)");
        }

        // Rain considerations
        if (weather.RainVolume1h.HasValue && weather.RainVolume1h.Value > 0)
        {
            if (mode == "walk" || mode == "bike")
            {
                comfortScore -= (int)(weather.RainVolume1h.Value * 10);
                reasons.Add($"Pluie ({weather.RainVolume1h.Value:F1}mm/h)");
            }
        }

        // Snow considerations
        if (weather.SnowVolume1h.HasValue && weather.SnowVolume1h.Value > 0)
        {
            if (mode == "walk" || mode == "bike")
            {
                comfortScore -= 40;
                reasons.Add("Neige");
                isRecommended = false;
            }
            else if (mode == "car")
            {
                comfortScore -= 20;
                reasons.Add("Neige - prudence sur la route");
            }
        }

        // Wind considerations (especially for bikes)
        if (weather.WindSpeed > 10 && mode == "bike")
        {
            comfortScore -= (int)(weather.WindSpeed * 2);
            reasons.Add($"Vent fort ({weather.WindSpeed:F1} m/s)");
        }

        // Visibility considerations
        if (weather.Visibility.HasValue && weather.Visibility.Value < 1000)
        {
            comfortScore -= 20;
            reasons.Add("Visibilité réduite");
        }

        comfortScore = Math.Max(0, Math.Min(100, comfortScore));

        var advice = comfortScore >= 80
            ? $"Conditions excellentes pour {GetModeLabel(mode)}"
            : comfortScore >= 60
            ? $"Conditions acceptables pour {GetModeLabel(mode)}"
            : comfortScore >= 40
            ? $"Conditions difficiles pour {GetModeLabel(mode)}"
            : $"Conditions défavorables pour {GetModeLabel(mode)}";

        if (comfortScore < 50)
        {
            isRecommended = false;
        }

        var reason = reasons.Any()
            ? string.Join(", ", reasons)
            : "Conditions météo favorables";

        return new TransportConditionAdvice
        {
            TransportMode = mode,
            IsRecommended = isRecommended,
            Advice = advice,
            Reason = reason,
            ComfortScore = comfortScore
        };
    }

    private string GetModeLabel(string mode)
    {
        return mode switch
        {
            "walk" => "la marche",
            "bike" => "le vélo",
            "publictransport" => "les transports en commun",
            "car" => "la voiture",
            _ => mode
        };
    }
}

public class MeteoOptions
{
    public required string ApiKey { get; set; }
}
