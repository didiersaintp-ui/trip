namespace RealtimeService.Domain.Entities;

/// <summary>
/// Represents a service alert (GTFS-RT Alert / SIRI SituationExchange)
/// </summary>
public class Alert
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// External alert ID from the provider
    /// </summary>
    public string? ExternalId { get; set; }

    /// <summary>
    /// Cause of the alert (UNKNOWN_CAUSE, OTHER_CAUSE, TECHNICAL_PROBLEM, STRIKE, DEMONSTRATION, ACCIDENT, etc.)
    /// </summary>
    public string? Cause { get; set; }

    /// <summary>
    /// Effect on service (NO_SERVICE, REDUCED_SERVICE, SIGNIFICANT_DELAYS, DETOUR, etc.)
    /// </summary>
    public string? Effect { get; set; }

    /// <summary>
    /// Severity level (INFO, WARNING, SEVERE)
    /// </summary>
    public string Severity { get; set; } = "INFO";

    /// <summary>
    /// Alert header/title in multiple languages
    /// </summary>
    public List<TranslatedString> HeaderText { get; set; } = new();

    /// <summary>
    /// Alert description in multiple languages
    /// </summary>
    public List<TranslatedString> DescriptionText { get; set; } = new();

    /// <summary>
    /// URL with more information
    /// </summary>
    public List<TranslatedString>? Url { get; set; }

    /// <summary>
    /// Active periods for this alert
    /// </summary>
    public List<TimeRange> ActivePeriods { get; set; } = new();

    /// <summary>
    /// Informed entities (routes, stops, trips affected)
    /// </summary>
    public List<EntitySelector> InformedEntities { get; set; } = new();

    /// <summary>
    /// Timestamp of this alert (Unix timestamp)
    /// </summary>
    public long Timestamp { get; set; }

    /// <summary>
    /// Source of the data (GTFS-RT or SIRI)
    /// </summary>
    public string Source { get; set; } = "GTFS-RT";

    /// <summary>
    /// When this record was created in our system
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// When this record was last updated
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// TTL for caching (in seconds)
    /// </summary>
    public int? TtlSeconds { get; set; } = 300;
}

/// <summary>
/// Represents a text in multiple languages
/// </summary>
public class TranslatedString
{
    /// <summary>
    /// Language code (ISO 639-1, e.g., 'en', 'fr')
    /// </summary>
    public string Language { get; set; } = "en";

    /// <summary>
    /// The actual text
    /// </summary>
    public string Text { get; set; } = string.Empty;
}

/// <summary>
/// Represents a time range
/// </summary>
public class TimeRange
{
    /// <summary>
    /// Start time (Unix timestamp, null = from now)
    /// </summary>
    public long? Start { get; set; }

    /// <summary>
    /// End time (Unix timestamp, null = indefinitely)
    /// </summary>
    public long? End { get; set; }
}

/// <summary>
/// Represents an entity affected by an alert
/// </summary>
public class EntitySelector
{
    /// <summary>
    /// Agency ID
    /// </summary>
    public string? AgencyId { get; set; }

    /// <summary>
    /// Route ID
    /// </summary>
    public string? RouteId { get; set; }

    /// <summary>
    /// Route type
    /// </summary>
    public int? RouteType { get; set; }

    /// <summary>
    /// Trip ID
    /// </summary>
    public string? TripId { get; set; }

    /// <summary>
    /// Stop ID
    /// </summary>
    public string? StopId { get; set; }

    /// <summary>
    /// Direction ID
    /// </summary>
    public int? DirectionId { get; set; }
}
