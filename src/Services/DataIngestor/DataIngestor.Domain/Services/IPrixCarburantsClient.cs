namespace DataIngestor.Domain.Services;

/// <summary>
/// Client for prix-carburants.gouv.fr
/// Fuel prices for gas stations in France
/// </summary>
public interface IPrixCarburantsClient : IDataSourceClient
{
    /// <summary>
    /// Get all gas stations with fuel prices
    /// </summary>
    Task<IReadOnlyList<GasStation>> GetAllStationsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get gas stations near a location
    /// </summary>
    Task<IReadOnlyList<GasStation>> GetStationsNearAsync(
        double latitude,
        double longitude,
        double radiusKm = 5.0,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Search gas stations with filters
    /// </summary>
    Task<IReadOnlyList<GasStation>> SearchStationsAsync(
        GasStationFilter filter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get best fuel prices in an area
    /// </summary>
    Task<IReadOnlyList<BestFuelPrice>> GetBestPricesAsync(
        double latitude,
        double longitude,
        string fuelType,
        double radiusKm = 10.0,
        int maxResults = 10,
        CancellationToken cancellationToken = default);
}

public record GasStationFilter
{
    public IReadOnlyList<string>? FuelTypes { get; init; }
    public decimal? MaxPricePerLiter { get; init; }
    public bool? IsOpen24h { get; init; }
    public bool? HasAutomat { get; init; }
    public IReadOnlyList<string>? Services { get; init; }
}

public record GasStation
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Brand { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }
    public required string Address { get; init; }
    public required string City { get; init; }
    public required string PostalCode { get; init; }
    public IReadOnlyList<FuelPrice> Prices { get; init; } = Array.Empty<FuelPrice>();
    public IReadOnlyList<string> Services { get; init; } = Array.Empty<string>(); // Car wash, Shop, etc.
    public bool IsOpen24h { get; init; }
    public bool HasAutomat { get; init; }
    public DateTime? LastUpdate { get; init; }
}

public record FuelPrice
{
    public required string FuelType { get; init; } // Gazole, SP95, SP98, E10, E85, GPL
    public required decimal PricePerLiter { get; init; }
    public required DateTime UpdateDate { get; init; }
}

public record BestFuelPrice
{
    public required GasStation Station { get; init; }
    public required FuelPrice Price { get; init; }
    public double DistanceKm { get; init; }
}
