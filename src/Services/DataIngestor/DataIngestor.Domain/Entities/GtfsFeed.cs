using BuildingBlocks.Common.Entities;
using DataIngestor.Domain.Enums;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a GTFS feed source (aggregate root)
/// </summary>
public sealed class GtfsFeed : AggregateRoot
{
    private readonly List<Network> _networks = new();

    /// <summary>
    /// Name of the GTFS feed
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Description of the feed
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// URL to download the GTFS feed
    /// </summary>
    public string FeedUrl { get; private set; }

    /// <summary>
    /// Current status of the feed
    /// </summary>
    public FeedStatus Status { get; private set; }

    /// <summary>
    /// ISO 3166-1 alpha-2 country code
    /// </summary>
    public string? CountryCode { get; private set; }

    /// <summary>
    /// Region or area name
    /// </summary>
    public string? Region { get; private set; }

    /// <summary>
    /// External ID from transport.data.gouv.fr or other source
    /// </summary>
    public string? ExternalId { get; private set; }

    /// <summary>
    /// License information for the feed
    /// </summary>
    public string? License { get; private set; }

    /// <summary>
    /// Last successful import timestamp
    /// </summary>
    public DateTime? LastImportedAt { get; private set; }

    /// <summary>
    /// Last import attempt timestamp
    /// </summary>
    public DateTime? LastImportAttemptAt { get; private set; }

    /// <summary>
    /// Error message from last failed import
    /// </summary>
    public string? LastImportError { get; private set; }

    /// <summary>
    /// Number of consecutive import failures
    /// </summary>
    public int FailureCount { get; private set; }

    /// <summary>
    /// Whether automatic synchronization is enabled
    /// </summary>
    public bool AutoSyncEnabled { get; private set; }

    /// <summary>
    /// Networks associated with this feed
    /// </summary>
    public IReadOnlyCollection<Network> Networks => _networks.AsReadOnly();

    private GtfsFeed() : base()
    {
        Name = string.Empty;
        FeedUrl = string.Empty;
    }

    private GtfsFeed(
        string name,
        string feedUrl,
        string? description = null,
        string? countryCode = null,
        string? region = null,
        string? externalId = null,
        string? license = null) : base()
    {
        Name = name;
        FeedUrl = feedUrl;
        Description = description;
        CountryCode = countryCode;
        Region = region;
        ExternalId = externalId;
        License = license;
        Status = FeedStatus.Pending;
        AutoSyncEnabled = true;
        FailureCount = 0;
    }

    /// <summary>
    /// Creates a new GTFS feed
    /// </summary>
    public static GtfsFeed Create(
        string name,
        string feedUrl,
        string? description = null,
        string? countryCode = null,
        string? region = null,
        string? externalId = null,
        string? license = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Feed name is required", nameof(name));

        if (string.IsNullOrWhiteSpace(feedUrl))
            throw new ArgumentException("Feed URL is required", nameof(feedUrl));

        if (!Uri.TryCreate(feedUrl, UriKind.Absolute, out _))
            throw new ArgumentException("Feed URL must be a valid absolute URL", nameof(feedUrl));

        return new GtfsFeed(name, feedUrl, description, countryCode, region, externalId, license);
    }

    /// <summary>
    /// Updates feed information
    /// </summary>
    public void Update(
        string? name = null,
        string? description = null,
        string? feedUrl = null,
        string? countryCode = null,
        string? region = null,
        string? license = null)
    {
        if (!string.IsNullOrWhiteSpace(name))
            Name = name;

        if (description is not null)
            Description = description;

        if (!string.IsNullOrWhiteSpace(feedUrl))
        {
            if (!Uri.TryCreate(feedUrl, UriKind.Absolute, out _))
                throw new ArgumentException("Feed URL must be a valid absolute URL", nameof(feedUrl));

            FeedUrl = feedUrl;
        }

        CountryCode = countryCode;
        Region = region;
        License = license;

        MarkAsModified();
    }

    /// <summary>
    /// Marks the feed as downloading
    /// </summary>
    public void MarkAsDownloading()
    {
        Status = FeedStatus.Downloading;
        LastImportAttemptAt = DateTime.UtcNow;
        MarkAsModified();
    }

    /// <summary>
    /// Marks the feed as importing
    /// </summary>
    public void MarkAsImporting()
    {
        Status = FeedStatus.Importing;
        MarkAsModified();
    }

    /// <summary>
    /// Marks the feed import as successful
    /// </summary>
    public void MarkImportSuccess()
    {
        Status = FeedStatus.Active;
        LastImportedAt = DateTime.UtcNow;
        LastImportError = null;
        FailureCount = 0;
        MarkAsModified();
    }

    /// <summary>
    /// Marks the feed import as failed
    /// </summary>
    public void MarkImportFailed(string errorMessage)
    {
        Status = FeedStatus.Failed;
        LastImportError = errorMessage;
        FailureCount++;
        MarkAsModified();
    }

    /// <summary>
    /// Enables automatic synchronization
    /// </summary>
    public void EnableAutoSync()
    {
        AutoSyncEnabled = true;
        MarkAsModified();
    }

    /// <summary>
    /// Disables automatic synchronization
    /// </summary>
    public void DisableAutoSync()
    {
        AutoSyncEnabled = false;
        MarkAsModified();
    }

    /// <summary>
    /// Activates the feed
    /// </summary>
    public void Activate()
    {
        if (Status == FeedStatus.Failed || Status == FeedStatus.Inactive)
        {
            Status = FeedStatus.Pending;
            FailureCount = 0;
            LastImportError = null;
            MarkAsModified();
        }
    }

    /// <summary>
    /// Deactivates the feed
    /// </summary>
    public void Deactivate()
    {
        Status = FeedStatus.Inactive;
        MarkAsModified();
    }
}
