namespace RealtimeService.Domain.Entities;

/// <summary>
/// Represents a real-time update for a scheduled trip (GTFS-RT TripUpdate)
/// </summary>
public class TripUpdate
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Trip ID from GTFS static data
    /// </summary>
    public string TripId { get; set; } = string.Empty;

    /// <summary>
    /// Route ID from GTFS static data
    /// </summary>
    public string RouteId { get; set; } = string.Empty;

    /// <summary>
    /// Direction ID (0 or 1)
    /// </summary>
    public int? DirectionId { get; set; }

    /// <summary>
    /// Start date of the trip (YYYYMMDD format)
    /// </summary>
    public string StartDate { get; set; } = string.Empty;

    /// <summary>
    /// Start time of the trip (HH:MM:SS format)
    /// </summary>
    public string? StartTime { get; set; }

    /// <summary>
    /// Schedule relationship (SCHEDULED, ADDED, UNSCHEDULED, CANCELED)
    /// </summary>
    public string ScheduleRelationship { get; set; } = "SCHEDULED";

    /// <summary>
    /// Vehicle ID providing this trip
    /// </summary>
    public string? VehicleId { get; set; }

    /// <summary>
    /// Stop time updates for this trip
    /// </summary>
    public List<StopTimeUpdate> StopTimeUpdates { get; set; } = new();

    /// <summary>
    /// Timestamp of this update (Unix timestamp)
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
    public int? TtlSeconds { get; set; } = 90;
}

/// <summary>
/// Represents a real-time update for a specific stop in a trip
/// </summary>
public class StopTimeUpdate
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Stop sequence number
    /// </summary>
    public int StopSequence { get; set; }

    /// <summary>
    /// Stop ID from GTFS static data
    /// </summary>
    public string StopId { get; set; } = string.Empty;

    /// <summary>
    /// Arrival information
    /// </summary>
    public StopTimeEvent? Arrival { get; set; }

    /// <summary>
    /// Departure information
    /// </summary>
    public StopTimeEvent? Departure { get; set; }

    /// <summary>
    /// Schedule relationship for this stop (SCHEDULED, SKIPPED, NO_DATA)
    /// </summary>
    public string ScheduleRelationship { get; set; } = "SCHEDULED";
}

/// <summary>
/// Represents arrival or departure time information
/// </summary>
public class StopTimeEvent
{
    /// <summary>
    /// Delay in seconds (positive = late, negative = early)
    /// </summary>
    public int? Delay { get; set; }

    /// <summary>
    /// Estimated/actual time (Unix timestamp)
    /// </summary>
    public long? Time { get; set; }

    /// <summary>
    /// Uncertainty in seconds
    /// </summary>
    public int? Uncertainty { get; set; }
}
