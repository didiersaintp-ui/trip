using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents metadata about the GTFS feed
/// GTFS: feed_info.txt
/// </summary>
public sealed class FeedInfo : BaseEntity
{
    /// <summary>
    /// Network this feed info belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// Publisher name
    /// </summary>
    public string PublisherName { get; private set; }

    /// <summary>
    /// Publisher URL
    /// </summary>
    public string PublisherUrl { get; private set; }

    /// <summary>
    /// Feed language (ISO 639-1)
    /// </summary>
    public string FeedLang { get; private set; }

    /// <summary>
    /// Default language (optional, ISO 639-1)
    /// </summary>
    public string? DefaultLang { get; private set; }

    /// <summary>
    /// Start date of feed validity
    /// </summary>
    public DateOnly? FeedStartDate { get; private set; }

    /// <summary>
    /// End date of feed validity
    /// </summary>
    public DateOnly? FeedEndDate { get; private set; }

    /// <summary>
    /// Feed version
    /// </summary>
    public string? FeedVersion { get; private set; }

    /// <summary>
    /// Contact email for feed
    /// </summary>
    public string? FeedContactEmail { get; private set; }

    /// <summary>
    /// Contact URL for feed
    /// </summary>
    public string? FeedContactUrl { get; private set; }

    private FeedInfo() : base()
    {
        PublisherName = string.Empty;
        PublisherUrl = string.Empty;
        FeedLang = string.Empty;
    }

    private FeedInfo(
        Guid networkId,
        string publisherName,
        string publisherUrl,
        string feedLang,
        string? defaultLang = null,
        DateOnly? feedStartDate = null,
        DateOnly? feedEndDate = null,
        string? feedVersion = null,
        string? feedContactEmail = null,
        string? feedContactUrl = null) : base()
    {
        NetworkId = networkId;
        PublisherName = publisherName;
        PublisherUrl = publisherUrl;
        FeedLang = feedLang;
        DefaultLang = defaultLang;
        FeedStartDate = feedStartDate;
        FeedEndDate = feedEndDate;
        FeedVersion = feedVersion;
        FeedContactEmail = feedContactEmail;
        FeedContactUrl = feedContactUrl;
    }

    /// <summary>
    /// Creates new feed info
    /// </summary>
    public static FeedInfo Create(
        Guid networkId,
        string publisherName,
        string publisherUrl,
        string feedLang,
        string? defaultLang = null,
        DateOnly? feedStartDate = null,
        DateOnly? feedEndDate = null,
        string? feedVersion = null,
        string? feedContactEmail = null,
        string? feedContactUrl = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(publisherName))
            throw new ArgumentException("Publisher name is required", nameof(publisherName));

        if (string.IsNullOrWhiteSpace(publisherUrl))
            throw new ArgumentException("Publisher URL is required", nameof(publisherUrl));

        if (string.IsNullOrWhiteSpace(feedLang))
            throw new ArgumentException("Feed language is required", nameof(feedLang));

        return new FeedInfo(networkId, publisherName, publisherUrl, feedLang, defaultLang,
            feedStartDate, feedEndDate, feedVersion, feedContactEmail, feedContactUrl);
    }

    /// <summary>
    /// Updates feed info
    /// </summary>
    public void Update(
        DateOnly? feedStartDate = null,
        DateOnly? feedEndDate = null,
        string? feedVersion = null)
    {
        FeedStartDate = feedStartDate;
        FeedEndDate = feedEndDate;
        FeedVersion = feedVersion;
        MarkAsModified();
    }
}
