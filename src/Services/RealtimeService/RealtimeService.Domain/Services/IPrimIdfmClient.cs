namespace RealtimeService.Domain.Services;

/// <summary>
/// Client for PRIM IDFM API (Île-de-France Mobilités)
/// </summary>
public interface IPrimIdfmClient
{
    /// <summary>
    /// Name of the data source
    /// </summary>
    string DataSourceName { get; }

    /// <summary>
    /// Get real-time vehicle positions via GTFS-RT
    /// </summary>
    Task<IReadOnlyList<VehiclePositionInfo>> GetVehiclePositionsAsync(
        string? lineId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get trip updates via GTFS-RT
    /// </summary>
    Task<IReadOnlyList<TripUpdateInfo>> GetTripUpdatesAsync(
        string? lineId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get service alerts via GTFS-RT
    /// </summary>
    Task<IReadOnlyList<ServiceAlertInfo>> GetServiceAlertsAsync(
        string? lineId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get real-time data via SIRI protocol
    /// </summary>
    Task<SiriResponse> GetSiriStopMonitoringAsync(
        string stopId,
        int maxResults = 10,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Health check
    /// </summary>
    Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default);
}

public record VehiclePositionInfo
{
    public required string VehicleId { get; init; }
    public required string TripId { get; init; }
    public required string RouteId { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public float? Bearing { get; init; }
    public float? Speed { get; init; }
    public DateTime Timestamp { get; init; }
    public string? CurrentStopId { get; init; }
    public string? CurrentStatus { get; init; } // IN_TRANSIT_TO, STOPPED_AT, etc.
}

public record TripUpdateInfo
{
    public required string TripId { get; init; }
    public required string RouteId { get; init; }
    public DateTime Timestamp { get; init; }
    public IReadOnlyList<StopTimeUpdateInfo> StopTimeUpdates { get; init; } = Array.Empty<StopTimeUpdateInfo>();
}

public record StopTimeUpdateInfo
{
    public required string StopId { get; init; }
    public int StopSequence { get; init; }
    public DateTime? ScheduledArrival { get; init; }
    public DateTime? ExpectedArrival { get; init; }
    public DateTime? ScheduledDeparture { get; init; }
    public DateTime? ExpectedDeparture { get; init; }
    public int? ArrivalDelay { get; init; } // seconds
    public int? DepartureDelay { get; init; } // seconds
}

public record ServiceAlertInfo
{
    public required string Id { get; init; }
    public required string HeaderText { get; init; }
    public required string DescriptionText { get; init; }
    public string? Severity { get; init; }
    public DateTime? StartTime { get; init; }
    public DateTime? EndTime { get; init; }
    public IReadOnlyList<string> AffectedRoutes { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> AffectedStops { get; init; } = Array.Empty<string>();
}

public record SiriResponse
{
    public required string StopId { get; init; }
    public required string StopName { get; init; }
    public DateTime ResponseTimestamp { get; init; }
    public IReadOnlyList<SiriMonitoredCall> MonitoredCalls { get; init; } = Array.Empty<SiriMonitoredCall>();
}

public record SiriMonitoredCall
{
    public required string LineRef { get; init; }
    public required string DirectionRef { get; init; }
    public required string DestinationName { get; init; }
    public required string VehicleRef { get; init; }
    public DateTime? AimedArrivalTime { get; init; }
    public DateTime? ExpectedArrivalTime { get; init; }
    public DateTime? AimedDepartureTime { get; init; }
    public DateTime? ExpectedDepartureTime { get; init; }
    public int? ArrivalProximityText { get; init; } // minutes
    public string? DepartureStatus { get; init; } // onTime, early, delayed, cancelled
}
