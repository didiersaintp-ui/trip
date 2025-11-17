using DataIngestor.Domain.Services;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using System.Net.Http.Json;
using System.Text.Json;

namespace DataIngestor.Infrastructure.Services;

/// <summary>
/// Implementation of IGtfsDownloaderService
/// </summary>
public sealed class GtfsDownloaderService : IGtfsDownloaderService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GtfsDownloaderService> _logger;
    private readonly AsyncRetryPolicy<HttpResponseMessage> _retryPolicy;

    private const string TransportDataGouvApiUrl = "https://transport.data.gouv.fr/api/datasets";

    public GtfsDownloaderService(
        IHttpClientFactory httpClientFactory,
        ILogger<GtfsDownloaderService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;

        // Configure retry policy with exponential backoff
        _retryPolicy = Policy
            .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .Or<HttpRequestException>()
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (outcome, timespan, retryCount, context) =>
                {
                    _logger.LogWarning(
                        "Download attempt {RetryCount} failed. Waiting {Delay}ms before next retry",
                        retryCount,
                        timespan.TotalMilliseconds);
                });
    }

    public async Task<string> DownloadAsync(string feedUrl, string destinationPath, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Downloading GTFS feed from: {Url}", feedUrl);

        try
        {
            var httpClient = _httpClientFactory.CreateClient();

            // Download with retry policy
            var response = await _retryPolicy.ExecuteAsync(async () =>
                await httpClient.GetAsync(feedUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken));

            response.EnsureSuccessStatusCode();

            // Ensure destination directory exists
            var directory = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Download to file
            await using var fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
            await response.Content.CopyToAsync(fileStream, cancellationToken);

            _logger.LogInformation("GTFS feed downloaded successfully to: {Path}", destinationPath);

            return destinationPath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading GTFS feed from: {Url}", feedUrl);
            throw;
        }
    }

    public async Task<IReadOnlyList<DiscoveredFeed>> DiscoverFeedsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Discovering GTFS feeds from transport.data.gouv.fr");

        try
        {
            var httpClient = _httpClientFactory.CreateClient();

            // Get datasets from transport.data.gouv.fr API
            var response = await httpClient.GetAsync(TransportDataGouvApiUrl, cancellationToken);
            response.EnsureSuccessStatusCode();

            var jsonResponse = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);

            if (!jsonResponse.TryGetProperty("data", out var datasetsElement))
            {
                _logger.LogWarning("No 'data' property found in response");
                return Array.Empty<DiscoveredFeed>();
            }

            var feeds = new List<DiscoveredFeed>();

            foreach (var dataset in datasetsElement.EnumerateArray())
            {
                try
                {
                    // Check if dataset has GTFS resources
                    if (!dataset.TryGetProperty("resources", out var resources))
                        continue;

                    foreach (var resource in resources.EnumerateArray())
                    {
                        // Check if resource is GTFS format
                        if (!resource.TryGetProperty("format", out var format) ||
                            !format.GetString()?.Equals("GTFS", StringComparison.OrdinalIgnoreCase) == true)
                            continue;

                        if (!resource.TryGetProperty("url", out var url))
                            continue;

                        var feedUrl = url.GetString();
                        if (string.IsNullOrWhiteSpace(feedUrl))
                            continue;

                        // Extract metadata
                        var id = dataset.TryGetProperty("id", out var idProp) ? idProp.GetString() : null;
                        var title = dataset.TryGetProperty("title", out var titleProp) ? titleProp.GetString() : null;
                        var description = dataset.TryGetProperty("description", out var descProp) ? descProp.GetString() : null;

                        string? region = null;
                        if (dataset.TryGetProperty("regions", out var regions) && regions.GetArrayLength() > 0)
                        {
                            region = regions[0].GetString();
                        }

                        string? license = null;
                        if (dataset.TryGetProperty("license", out var licenseProp))
                        {
                            license = licenseProp.GetString();
                        }

                        DateTime? lastUpdated = null;
                        if (resource.TryGetProperty("last_modified", out var lastModified))
                        {
                            if (DateTime.TryParse(lastModified.GetString(), out var parsedDate))
                            {
                                lastUpdated = parsedDate;
                            }
                        }

                        feeds.Add(new DiscoveredFeed
                        {
                            ExternalId = id ?? Guid.NewGuid().ToString(),
                            Name = title ?? "Unknown",
                            Description = description,
                            FeedUrl = feedUrl,
                            CountryCode = "FR", // transport.data.gouv.fr is French
                            Region = region,
                            License = license,
                            LastUpdated = lastUpdated
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error parsing dataset, skipping");
                }
            }

            _logger.LogInformation("Discovered {Count} GTFS feeds", feeds.Count);

            return feeds;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error discovering GTFS feeds");
            throw;
        }
    }
}
