using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using RealtimeService.Infrastructure.Parsers;
using RealtimeService.Infrastructure.Redis;

namespace RealtimeService.Infrastructure.GtfsRealtime;

/// <summary>
/// Service for consuming GTFS-Realtime feeds from various transit agencies
/// </summary>
public class GtfsRtConsumerService
{
    private readonly HttpClient _httpClient;
    private readonly GtfsRtParser _parser;
    private readonly RealtimeRedisService _redisService;
    private readonly ILogger<GtfsRtConsumerService> _logger;
    private readonly AsyncRetryPolicy _retryPolicy;

    public GtfsRtConsumerService(
        HttpClient httpClient,
        GtfsRtParser parser,
        RealtimeRedisService redisService,
        ILogger<GtfsRtConsumerService> logger)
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
                        "GTFS-RT feed fetch failed. Retry {RetryCount} after {RetryDelay}s. Error: {Error}",
                        retryCount, timeSpan.TotalSeconds, exception.Message);
                });
    }

    /// <summary>
    /// Fetches and processes a GTFS-RT feed from a URL
    /// </summary>
    public async Task<FeedFetchResult> FetchAndProcessFeedAsync(
        string feedUrl,
        FeedType feedType,
        CancellationToken cancellationToken = default)
    {
        var result = new FeedFetchResult { FeedUrl = feedUrl, FeedType = feedType };

        try
        {
            _logger.LogInformation("Fetching GTFS-RT {FeedType} feed from {FeedUrl}", feedType, feedUrl);

            var feedData = await _retryPolicy.ExecuteAsync(async () =>
            {
                var response = await _httpClient.GetAsync(feedUrl, cancellationToken);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsByteArrayAsync(cancellationToken);
            });

            _logger.LogDebug("GTFS-RT feed fetched successfully. Size: {Size} bytes", feedData.Length);

            // Parse the feed
            var parsedData = _parser.ParseFeedMessage(feedData);
            result.Success = true;
            result.Timestamp = parsedData.Timestamp;

            // Store data in Redis based on feed type
            if (feedType == FeedType.TripUpdates || feedType == FeedType.All)
            {
                if (parsedData.TripUpdates.Any())
                {
                    await _redisService.SaveTripUpdatesAsync(parsedData.TripUpdates, cancellationToken);
                    result.TripUpdatesCount = parsedData.TripUpdates.Count;
                    _logger.LogInformation("Stored {Count} trip updates in Redis", result.TripUpdatesCount);
                }
            }

            if (feedType == FeedType.VehiclePositions || feedType == FeedType.All)
            {
                if (parsedData.VehiclePositions.Any())
                {
                    await _redisService.SaveVehiclePositionsAsync(parsedData.VehiclePositions, cancellationToken);
                    result.VehiclePositionsCount = parsedData.VehiclePositions.Count;
                    _logger.LogInformation("Stored {Count} vehicle positions in Redis", result.VehiclePositionsCount);
                }
            }

            if (feedType == FeedType.Alerts || feedType == FeedType.All)
            {
                if (parsedData.Alerts.Any())
                {
                    await _redisService.SaveAlertsAsync(parsedData.Alerts, cancellationToken);
                    result.AlertsCount = parsedData.Alerts.Count;
                    _logger.LogInformation("Stored {Count} alerts in Redis", result.AlertsCount);
                }
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = ex.Message;
            _logger.LogError(ex, "Error fetching or processing GTFS-RT feed from {FeedUrl}", feedUrl);
        }

        return result;
    }

    /// <summary>
    /// Fetches multiple feeds in parallel
    /// </summary>
    public async Task<List<FeedFetchResult>> FetchMultipleFeedsAsync(
        List<FeedConfig> feedConfigs,
        CancellationToken cancellationToken = default)
    {
        var tasks = feedConfigs.Select(config =>
            FetchAndProcessFeedAsync(config.Url, config.Type, cancellationToken));

        var results = await Task.WhenAll(tasks);
        return results.ToList();
    }
}

/// <summary>
/// Configuration for a GTFS-RT feed
/// </summary>
public class FeedConfig
{
    public string Url { get; set; } = string.Empty;
    public FeedType Type { get; set; }
    public string? ApiKey { get; set; }
    public Dictionary<string, string>? Headers { get; set; }
}

/// <summary>
/// Type of GTFS-RT feed
/// </summary>
public enum FeedType
{
    TripUpdates,
    VehiclePositions,
    Alerts,
    All
}

/// <summary>
/// Result of fetching a GTFS-RT feed
/// </summary>
public class FeedFetchResult
{
    public string FeedUrl { get; set; } = string.Empty;
    public FeedType FeedType { get; set; }
    public bool Success { get; set; }
    public ulong Timestamp { get; set; }
    public int TripUpdatesCount { get; set; }
    public int VehiclePositionsCount { get; set; }
    public int AlertsCount { get; set; }
    public string? ErrorMessage { get; set; }
}
