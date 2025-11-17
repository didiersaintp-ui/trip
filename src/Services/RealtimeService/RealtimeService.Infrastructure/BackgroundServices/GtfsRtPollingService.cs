using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RealtimeService.Infrastructure.GtfsRealtime;

namespace RealtimeService.Infrastructure.BackgroundServices;

/// <summary>
/// Background service for polling GTFS-RT feeds at regular intervals
/// </summary>
public class GtfsRtPollingService : BackgroundService
{
    private readonly GtfsRtConsumerService _consumerService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GtfsRtPollingService> _logger;
    private readonly TimeSpan _pollingInterval;
    private readonly List<FeedConfig> _feedConfigs;

    public GtfsRtPollingService(
        GtfsRtConsumerService consumerService,
        IConfiguration configuration,
        ILogger<GtfsRtPollingService> logger)
    {
        _consumerService = consumerService;
        _configuration = configuration;
        _logger = logger;

        // Get polling interval from configuration (default: 30 seconds)
        var intervalSeconds = _configuration.GetValue<int>("GtfsRealtime:PollingIntervalSeconds", 30);
        _pollingInterval = TimeSpan.FromSeconds(intervalSeconds);

        // Load feed configurations
        _feedConfigs = LoadFeedConfigs();

        _logger.LogInformation(
            "GTFS-RT Polling Service initialized. Interval: {Interval}s, Feeds: {FeedCount}",
            _pollingInterval.TotalSeconds, _feedConfigs.Count);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("GTFS-RT Polling Service started");

        // Wait a bit before starting to let the application initialize
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var startTime = DateTime.UtcNow;
                _logger.LogInformation("Starting GTFS-RT feed polling cycle");

                // Fetch all configured feeds
                var results = await _consumerService.FetchMultipleFeedsAsync(_feedConfigs, stoppingToken);

                // Log results
                var successCount = results.Count(r => r.Success);
                var totalTrips = results.Sum(r => r.TripUpdatesCount);
                var totalVehicles = results.Sum(r => r.VehiclePositionsCount);
                var totalAlerts = results.Sum(r => r.AlertsCount);

                var elapsed = DateTime.UtcNow - startTime;
                _logger.LogInformation(
                    "GTFS-RT polling cycle completed in {Elapsed}ms. Success: {Success}/{Total}. " +
                    "Trips: {Trips}, Vehicles: {Vehicles}, Alerts: {Alerts}",
                    elapsed.TotalMilliseconds, successCount, results.Count,
                    totalTrips, totalVehicles, totalAlerts);

                // Log errors
                foreach (var result in results.Where(r => !r.Success))
                {
                    _logger.LogError(
                        "Failed to fetch {FeedType} feed from {Url}: {Error}",
                        result.FeedType, result.FeedUrl, result.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GTFS-RT polling cycle");
            }

            // Wait for next polling interval
            try
            {
                await Task.Delay(_pollingInterval, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                // Service is stopping
                break;
            }
        }

        _logger.LogInformation("GTFS-RT Polling Service stopped");
    }

    private List<FeedConfig> LoadFeedConfigs()
    {
        var configs = new List<FeedConfig>();

        // Load from configuration
        var feedsSection = _configuration.GetSection("GtfsRealtime:Feeds");
        if (feedsSection.Exists())
        {
            var feedsConfig = feedsSection.Get<List<FeedConfigDto>>();
            if (feedsConfig != null)
            {
                foreach (var feed in feedsConfig)
                {
                    if (string.IsNullOrEmpty(feed.Url))
                    {
                        _logger.LogWarning("Skipping GTFS-RT feed with empty URL");
                        continue;
                    }

                    configs.Add(new FeedConfig
                    {
                        Url = feed.Url,
                        Type = Enum.Parse<FeedType>(feed.Type, ignoreCase: true),
                        ApiKey = feed.ApiKey,
                        Headers = feed.Headers
                    });

                    _logger.LogInformation(
                        "Loaded GTFS-RT feed configuration: {Type} - {Url}",
                        feed.Type, feed.Url);
                }
            }
        }

        if (configs.Count == 0)
        {
            _logger.LogWarning("No GTFS-RT feeds configured. Service will run but fetch no data.");
        }

        return configs;
    }

    private class FeedConfigDto
    {
        public string Url { get; set; } = string.Empty;
        public string Type { get; set; } = "All";
        public string? ApiKey { get; set; }
        public Dictionary<string, string>? Headers { get; set; }
    }
}
