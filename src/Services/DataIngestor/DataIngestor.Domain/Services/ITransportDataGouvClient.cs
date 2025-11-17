namespace DataIngestor.Domain.Services;

/// <summary>
/// Client for transport.data.gouv.fr API
/// </summary>
public interface ITransportDataGouvClient : IDataSourceClient
{
    /// <summary>
    /// Get all datasets with optional filtering
    /// </summary>
    Task<TransportDataGouvResponse> GetDatasetsAsync(
        DatasetFilter? filter = null,
        int page = 1,
        int pageSize = 100,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get a specific dataset by ID
    /// </summary>
    Task<TransportDataset?> GetDatasetByIdAsync(
        string datasetId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Download a GTFS file
    /// </summary>
    Task<DownloadResult> DownloadGtfsAsync(
        string downloadUrl,
        string destinationPath,
        DownloadOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Discover all GTFS feeds for France
    /// </summary>
    Task<IReadOnlyList<DiscoveredFeed>> DiscoverAllFeedsAsync(
        string? region = null,
        CancellationToken cancellationToken = default);
}

public record DatasetFilter
{
    public string? Type { get; init; } // GTFS, GTFS-RT, NeTEx
    public string? Region { get; init; }
    public string? SearchQuery { get; init; }
}

public record TransportDataGouvResponse
{
    public IReadOnlyList<TransportDataset> Datasets { get; init; } = Array.Empty<TransportDataset>();
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public bool HasMorePages { get; init; }
}

public record TransportDataset
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public string? Slug { get; init; }
    public string? License { get; init; }
    public IReadOnlyList<string> Regions { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Types { get; init; } = Array.Empty<string>();
    public IReadOnlyList<DatasetResource> Resources { get; init; } = Array.Empty<DatasetResource>();
    public DateTime? CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public DatasetOrganization? Organization { get; init; }
}

public record DatasetResource
{
    public required string Id { get; init; }
    public required string Url { get; init; }
    public required string Format { get; init; } // GTFS, GTFS-RT, NeTEx
    public string? Title { get; init; }
    public long? FileSize { get; init; }
    public string? Checksum { get; init; }
    public string? ChecksumType { get; init; } // md5, sha256
    public DateTime? LastModified { get; init; }
}

public record DatasetOrganization
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Logo { get; init; }
}

public record DownloadOptions
{
    public bool VerifyChecksum { get; init; } = true;
    public bool AutoDecompress { get; init; } = true;
    public int MaxRetries { get; init; } = 3;
    public int TimeoutSeconds { get; init; } = 300;
    public bool ResumeSupported { get; init; } = true;
}

public record DownloadResult
{
    public required string FilePath { get; init; }
    public long FileSize { get; init; }
    public bool ChecksumVerified { get; init; }
    public bool WasDecompressed { get; init; }
    public TimeSpan DownloadDuration { get; init; }
    public int RetryCount { get; init; }
}

public record DiscoveredFeed
{
    public required string ExternalId { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
    public required string FeedUrl { get; init; }
    public required string CountryCode { get; init; }
    public string? Region { get; init; }
    public string? License { get; init; }
    public DateTime? LastUpdated { get; init; }
}
