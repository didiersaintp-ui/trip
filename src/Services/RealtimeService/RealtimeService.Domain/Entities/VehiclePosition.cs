namespace RealtimeService.Domain.Entities;

/// <summary>
/// Represents the real-time position of a vehicle (GTFS-RT VehiclePosition)
/// </summary>
public class VehiclePosition
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    /// <summary>
    /// Vehicle identifier
    /// </summary>
    public string VehicleId { get; set; } = string.Empty;

    /// <summary>
    /// Vehicle label (visible to passengers)
    /// </summary>
    public string? VehicleLabel { get; set; }

    /// <summary>
    /// License plate of the vehicle
    /// </summary>
    public string? LicensePlate { get; set; }

    /// <summary>
    /// Trip ID this vehicle is serving
    /// </summary>
    public string? TripId { get; set; }

    /// <summary>
    /// Route ID this vehicle is serving
    /// </summary>
    public string? RouteId { get; set; }

    /// <summary>
    /// Direction ID (0 or 1)
    /// </summary>
    public int? DirectionId { get; set; }

    /// <summary>
    /// Start date of the trip (YYYYMMDD format)
    /// </summary>
    public string? StartDate { get; set; }

    /// <summary>
    /// Start time of the trip (HH:MM:SS format)
    /// </summary>
    public string? StartTime { get; set; }

    /// <summary>
    /// Geographic position
    /// </summary>
    public Position Position { get; set; } = new();

    /// <summary>
    /// Current stop sequence
    /// </summary>
    public int? CurrentStopSequence { get; set; }

    /// <summary>
    /// Current stop ID
    /// </summary>
    public string? CurrentStopId { get; set; }

    /// <summary>
    /// Current status (INCOMING_AT, STOPPED_AT, IN_TRANSIT_TO)
    /// </summary>
    public string? CurrentStatus { get; set; }

    /// <summary>
    /// Timestamp of the position (Unix timestamp)
    /// </summary>
    public long Timestamp { get; set; }

    /// <summary>
    /// Congestion level (UNKNOWN, RUNNING_SMOOTHLY, STOP_AND_GO, CONGESTION, SEVERE_CONGESTION)
    /// </summary>
    public string? CongestionLevel { get; set; }

    /// <summary>
    /// Occupancy status (EMPTY, MANY_SEATS_AVAILABLE, FEW_SEATS_AVAILABLE, STANDING_ROOM_ONLY, CRUSHED_STANDING_ROOM_ONLY, FULL, NOT_ACCEPTING_PASSENGERS)
    /// </summary>
    public string? OccupancyStatus { get; set; }

    /// <summary>
    /// Percentage of occupancy (0-100)
    /// </summary>
    public int? OccupancyPercentage { get; set; }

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
    public int? TtlSeconds { get; set; } = 30;
}

/// <summary>
/// Represents a geographic position
/// </summary>
public class Position
{
    /// <summary>
    /// Latitude in degrees (WGS84)
    /// </summary>
    public double Latitude { get; set; }

    /// <summary>
    /// Longitude in degrees (WGS84)
    /// </summary>
    public double Longitude { get; set; }

    /// <summary>
    /// Bearing in degrees (0-360, clockwise from North)
    /// </summary>
    public float? Bearing { get; set; }

    /// <summary>
    /// Odometer value in meters
    /// </summary>
    public double? Odometer { get; set; }

    /// <summary>
    /// Speed in meters per second
    /// </summary>
    public float? Speed { get; set; }
}
