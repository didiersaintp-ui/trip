namespace RealtimeService.Domain.Services;

/// <summary>
/// Client for GBFS (General Bikeshare Feed Specification) v2.3
/// </summary>
public interface IGbfsClient
{
    /// <summary>
    /// Name of the data source
    /// </summary>
    string DataSourceName { get; }

    /// <summary>
    /// Initialize the client with a GBFS discovery URL
    /// </summary>
    Task InitializeAsync(string discoveryUrl, CancellationToken cancellationToken = default);

    /// <summary>
    /// Get system information
    /// </summary>
    Task<GbfsSystemInformation> GetSystemInformationAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get all station information
    /// </summary>
    Task<IReadOnlyList<GbfsStation>> GetStationsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get real-time station status
    /// </summary>
    Task<IReadOnlyList<GbfsStationStatus>> GetStationStatusAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get free-floating bikes (dockless systems)
    /// </summary>
    Task<IReadOnlyList<GbfsFreeBike>> GetFreeBikesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Get vehicle types
    /// </summary>
    Task<IReadOnlyList<GbfsVehicleType>> GetVehicleTypesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Health check
    /// </summary>
    Task<bool> CheckHealthAsync(CancellationToken cancellationToken = default);
}

public record GbfsSystemInformation
{
    public required string SystemId { get; init; }
    public required string Name { get; init; }
    public string? ShortName { get; init; }
    public required string Language { get; init; }
    public string? Operator { get; init; }
    public string? Url { get; init; }
    public string? PurchaseUrl { get; init; }
    public string? Email { get; init; }
    public string? PhoneNumber { get; init; }
    public string? Timezone { get; init; }
}

public record GbfsStation
{
    public required string StationId { get; init; }
    public required string Name { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public string? Address { get; init; }
    public int? Capacity { get; init; }
    public IReadOnlyList<string> RentalMethods { get; init; } = Array.Empty<string>(); // KEY, CREDITCARD, etc.
    public bool IsVirtualStation { get; init; }
    public IReadOnlyList<string> VehicleTypesAvailable { get; init; } = Array.Empty<string>();
}

public record GbfsStationStatus
{
    public required string StationId { get; init; }
    public int NumBikesAvailable { get; init; }
    public int NumDocksAvailable { get; init; }
    public bool IsInstalled { get; init; }
    public bool IsRenting { get; init; }
    public bool IsReturning { get; init; }
    public DateTime LastReported { get; init; }
    public Dictionary<string, int>? VehicleTypesAvailable { get; init; } // vehicleTypeId -> count
}

public record GbfsFreeBike
{
    public required string BikeId { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public bool IsReserved { get; init; }
    public bool IsDisabled { get; init; }
    public string? VehicleTypeId { get; init; }
    public DateTime LastReported { get; init; }
    public int? CurrentRangeMeters { get; init; }
    public string? PricingPlanId { get; init; }
}

public record GbfsVehicleType
{
    public required string VehicleTypeId { get; init; }
    public required string FormFactor { get; init; } // bicycle, scooter, car, moped, other
    public required string PropulsionType { get; init; } // human, electric_assist, electric, combustion
    public string? Name { get; init; }
    public int? MaxRangeMeters { get; init; }
    public int? WheelCount { get; init; }
    public int? DefaultReserveTime { get; init; }
    public bool? RiderCapacity { get; init; }
    public bool? CargoVolumeCapacity { get; init; }
}
