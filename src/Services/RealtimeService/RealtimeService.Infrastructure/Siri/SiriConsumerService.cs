using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using RealtimeService.Infrastructure.Parsers;
using RealtimeService.Infrastructure.Redis;

namespace RealtimeService.Infrastructure.Siri;

/// <summary>
/// Service for consuming SIRI XML feeds (IDFM, etc.)
/// </summary>
public class SiriConsumerService
{
    private readonly HttpClient _httpClient;
    private readonly SiriParser _parser;
    private readonly RealtimeRedisService _redisService;
    private readonly ILogger<SiriConsumerService> _logger;
    private readonly AsyncRetryPolicy _retryPolicy;

    public SiriConsumerService(
        HttpClient httpClient,
        SiriParser parser,
        RealtimeRedisService redisService,
        ILogger<SiriConsumerService> logger)
    {
        _httpClient = httpClient;
        _parser = parser;
        _redisService = redisService;
        _logger = logger;

        // Configure retry policy with exponential backoff
        _retryPolicy = Policy
            .Handle<HttpRequestException>()
            .Or<TaskCanceledException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (exception, timeSpan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "SIRI feed fetch failed. Retry {RetryCount} after {RetryDelay}s. Error: {Error}",
                        retryCount, timeSpan.TotalSeconds, exception.Message);
                });
    }

    /// <summary>
    /// Fetches and processes a SIRI feed from a URL
    /// </summary>
    public async Task<SiriFeedFetchResult> FetchAndProcessFeedAsync(
        string feedUrl,
        SiriFeedType feedType,
        CancellationToken cancellationToken = default)
    {
        var result = new SiriFeedFetchResult { FeedUrl = feedUrl, FeedType = feedType };

        try
        {
            _logger.LogInformation("Fetching SIRI {FeedType} feed from {FeedUrl}", feedType, feedUrl);

            var xmlContent = await _retryPolicy.ExecuteAsync(async () =>
            {
                var response = await _httpClient.GetAsync(feedUrl, cancellationToken);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync(cancellationToken);
            });

            _logger.LogDebug("SIRI feed fetched successfully. Size: {Size} bytes", xmlContent.Length);

            // Parse the SIRI XML feed
            var parsedData = _parser.ParseSiriXml(xmlContent);
            result.Success = true;
            result.Timestamp = parsedData.Timestamp;

            // Store data in Redis
            if (parsedData.TripUpdates.Any())
            {
                await _redisService.SaveTripUpdatesAsync(parsedData.TripUpdates, cancellationToken);
                result.TripUpdatesCount = parsedData.TripUpdates.Count;
                _logger.LogInformation("Stored {Count} SIRI trip updates in Redis", result.TripUpdatesCount);
            }

            if (parsedData.VehiclePositions.Any())
            {
                await _redisService.SaveVehiclePositionsAsync(parsedData.VehiclePositions, cancellationToken);
                result.VehiclePositionsCount = parsedData.VehiclePositions.Count;
                _logger.LogInformation("Stored {Count} SIRI vehicle positions in Redis", result.VehiclePositionsCount);
            }

            if (parsedData.Alerts.Any())
            {
                await _redisService.SaveAlertsAsync(parsedData.Alerts, cancellationToken);
                result.AlertsCount = parsedData.Alerts.Count;
                _logger.LogInformation("Stored {Count} SIRI alerts in Redis", result.AlertsCount);
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
            _logger.LogError(ex, "Error fetching or processing SIRI feed from {FeedUrl}", feedUrl);
        }

        return result;
    }

    /// <summary>
    /// Fetches multiple SIRI feeds in parallel
    /// </summary>
    public async Task<List<SiriFeedFetchResult>> FetchMultipleFeedsAsync(
        List<SiriFeedConfig> feedConfigs,
        CancellationToken cancellationToken = default)
    {
        var tasks = feedConfigs.Select(config =>
            FetchAndProcessFeedAsync(config.Url, config.Type, cancellationToken));

        var results = await Task.WhenAll(tasks);
        return results.ToList();
    }
}

/// <summary>
/// Configuration for a SIRI feed
/// </summary>
public class SiriFeedConfig
{
    public string Url { get; set; } = string.Empty;
    public SiriFeedType Type { get; set; }
    public string? ApiKey { get; set; }
    public Dictionary<string, string>? Headers { get; set; }
}

/// <summary>
/// Type of SIRI feed
/// </summary>
public enum SiriFeedType
{
    EstimatedTimetable,
    VehicleMonitoring,
    GeneralMessage,
    SituationExchange,
    All
}

/// <summary>
/// Result of fetching a SIRI feed
/// </summary>
public class SiriFeedFetchResult
{
    public string FeedUrl { get; set; } = string.Empty;
    public SiriFeedType FeedType { get; set; }
    public bool Success { get; set; }
    public ulong Timestamp { get; set; }
    public int TripUpdatesCount { get; set; }
    public int VehiclePositionsCount { get; set; }
    public int AlertsCount { get; set; }
    public string? ErrorMessage { get; set; }
}
