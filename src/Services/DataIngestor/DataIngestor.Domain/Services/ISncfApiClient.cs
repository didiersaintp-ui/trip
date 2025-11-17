namespace DataIngestor.Domain.Services;

/// <summary>
/// Client for SNCF APIs (Transilien, TER, Gares & Connexions)
/// </summary>
public interface ISncfApiClient : IDataSourceClient
{
    /// <summary>
    /// Get real-time departures for Transilien (Île-de-France)
    /// </summary>
    Task<IReadOnlyList<Departure>> GetTransilienDeparturesAsync(
        string stationCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get TER regional train schedules
    /// </summary>
    Task<IReadOnlyList<TrainSchedule>> GetTerSchedulesAsync(
        string originStationCode,
        string? destinationStationCode = null,
        DateTime? dateTime = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get station information from Gares & Connexions
    /// </summary>
    Task<StationInfo?> GetStationInfoAsync(
        string stationCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Search for stations
    /// </summary>
    Task<IReadOnlyList<StationInfo>> SearchStationsAsync(
        string searchQuery,
        int maxResults = 10,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get disruptions and alerts
    /// </summary>
    Task<IReadOnlyList<SncfAlert>> GetAlertsAsync(
        string? lineCode = null,
        CancellationToken cancellationToken = default);
}

public record Departure
{
    public required string TrainNumber { get; init; }
    public required string LineCode { get; init; }
    public required string LineName { get; init; }
    public required string Destination { get; init; }
    public required DateTime ScheduledDepartureTime { get; init; }
    public DateTime? ExpectedDepartureTime { get; init; }
    public TimeSpan? Delay { get; init; }
    public required string Platform { get; init; }
    public string? State { get; init; } // On time, Delayed, Cancelled
    public string? Mission { get; init; }
}

public record TrainSchedule
{
    public required string TrainNumber { get; init; }
    public required string OriginStation { get; init; }
    public required string DestinationStation { get; init; }
    public required DateTime DepartureTime { get; init; }
    public required DateTime ArrivalTime { get; init; }
    public IReadOnlyList<TrainStop> Stops { get; init; } = Array.Empty<TrainStop>();
    public string? TrainType { get; init; } // TER, TGV, etc.
}

public record TrainStop
{
    public required string StationCode { get; init; }
    public required string StationName { get; init; }
    public DateTime? ArrivalTime { get; init; }
    public DateTime? DepartureTime { get; init; }
    public string? Platform { get; init; }
}

public record StationInfo
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public string? Address { get; init; }
    public string? City { get; init; }
    public string? ZipCode { get; init; }
    public IReadOnlyList<string> Services { get; init; } = Array.Empty<string>(); // WiFi, PMR Access, etc.
    public bool HasParking { get; init; }
    public bool HasBikeParking { get; init; }
}

public record SncfAlert
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string Severity { get; init; } // Info, Warning, Critical
    public DateTime StartDate { get; init; }
    public DateTime? EndDate { get; init; }
    public IReadOnlyList<string> AffectedLines { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> AffectedStations { get; init; } = Array.Empty<string>();
}
