namespace DataIngestor.Domain.Services;

/// <summary>
/// Service interface for downloading GTFS feeds
/// </summary>
public interface IGtfsDownloaderService
{
    /// <summary>
    /// Downloads a GTFS feed from a URL
    /// </summary>
    /// <param name="feedUrl">URL of the GTFS feed</param>
    /// <param name="destinationPath">Destination path for the downloaded file</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Path to the downloaded file</returns>
    Task<string> DownloadAsync(string feedUrl, string destinationPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Discovers available GTFS feeds from transport.data.gouv.fr
    /// </summary>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>List of discovered feed URLs with metadata</returns>
    Task<IReadOnlyList<DiscoveredFeed>> DiscoverFeedsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents a discovered GTFS feed
/// </summary>
public sealed class DiscoveredFeed
{
    /// <summary>
    /// External ID from the data source
    /// </summary>
    public required string ExternalId { get; init; }

    /// <summary>
    /// Name of the feed
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Description of the feed
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// URL to download the feed
    /// </summary>
    public required string FeedUrl { get; init; }

    /// <summary>
    /// Country code
    /// </summary>
    public string? CountryCode { get; init; }

    /// <summary>
    /// Region or area name
    /// </summary>
    public string? Region { get; init; }

    /// <summary>
    /// License information
    /// </summary>
    public string? License { get; init; }

    /// <summary>
    /// Last update timestamp from the source
    /// </summary>
    public DateTime? LastUpdated { get; init; }
}
