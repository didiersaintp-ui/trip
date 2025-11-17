namespace DataIngestor.Domain.Services;

/// <summary>
/// Client for IRVE (Infrastructure de Recharge pour Véhicules Électriques)
/// Electric vehicle charging stations data from data.gouv.fr
/// </summary>
public interface IIrveClient : IDataSourceClient
{
    /// <summary>
    /// Get all charging stations
    /// </summary>
    Task<IReadOnlyList<ChargingStation>> GetAllStationsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get charging stations near a location
    /// </summary>
    Task<IReadOnlyList<ChargingStation>> GetStationsNearAsync(
        double latitude,
        double longitude,
        double radiusKm = 5.0,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get charging stations with specific criteria
    /// </summary>
    Task<IReadOnlyList<ChargingStation>> SearchStationsAsync(
        ChargingStationFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get real-time availability if available
    /// </summary>
    Task<ChargingStationAvailability?> GetStationAvailabilityAsync(
        string stationId,
        CancellationToken cancellationToken = default);
}

public record ChargingStationFilter
{
    public string? OperatorName { get; init; }
    public int? MinPowerKw { get; init; }
    public int? MaxPowerKw { get; init; }
    public IReadOnlyList<string>? SocketTypes { get; init; }
    public string? AccessType { get; init; } // Public, Private, etc.
    public string? PaymentType { get; init; }
    public bool? IsAvailable { get; init; }
}

public record ChargingStation
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string OperatorName { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public required string Address { get; init; }
    public required string City { get; init; }
    public required string PostalCode { get; init; }
    public IReadOnlyList<ChargingPoint> ChargingPoints { get; init; } = Array.Empty<ChargingPoint>();
    public required string AccessType { get; init; } // Public, Private, etc.
    public string? AccessCondition { get; init; }
    public IReadOnlyList<string> PaymentMethods { get; init; } = Array.Empty<string>();
    public string? Schedule { get; init; }
    public bool IsOperational { get; init; }
    public DateTime? LastUpdate { get; init; }
}

public record ChargingPoint
{
    public required string Id { get; init; }
    public required string SocketType { get; init; } // Type 2, CHAdeMO, CCS, etc.
    public required int PowerKw { get; init; }
    public required string Current { get; init; } // AC, DC
    public bool IsAvailable { get; init; }
}

public record ChargingStationAvailability
{
    public required string StationId { get; init; }
    public DateTime LastUpdate { get; init; }
    public IReadOnlyList<ChargingPointStatus> PointsStatus { get; init; } = Array.Empty<ChargingPointStatus>();
}

public record ChargingPointStatus
{
    public required string PointId { get; init; }
    public required string Status { get; init; } // Available, Occupied, OutOfService
    public DateTime? LastStatusChange { get; init; }
}
