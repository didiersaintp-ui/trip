using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents fare rules (applies fares to routes or zones)
/// GTFS: fare_rules.txt
/// </summary>
public sealed class FareRule : BaseEntity
{
    /// <summary>
    /// Network this fare rule belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// Fare attribute ID
    /// </summary>
    public Guid FareAttributeId { get; private set; }

    /// <summary>
    /// GTFS fare_id
    /// </summary>
    public string GtfsFareId { get; private set; }

    /// <summary>
    /// Route ID (optional)
    /// </summary>
    public Guid? RouteId { get; private set; }

    /// <summary>
    /// GTFS route_id (optional)
    /// </summary>
    public string? GtfsRouteId { get; private set; }

    /// <summary>
    /// Origin zone ID (optional)
    /// </summary>
    public string? OriginId { get; private set; }

    /// <summary>
    /// Destination zone ID (optional)
    /// </summary>
    public string? DestinationId { get; private set; }

    /// <summary>
    /// Contains zone ID (optional)
    /// </summary>
    public string? ContainsId { get; private set; }

    private FareRule() : base()
    {
        GtfsFareId = string.Empty;
    }

    private FareRule(
        Guid networkId,
        Guid fareAttributeId,
        string gtfsFareId,
        Guid? routeId = null,
        string? gtfsRouteId = null,
        string? originId = null,
        string? destinationId = null,
        string? containsId = null) : base()
    {
        NetworkId = networkId;
        FareAttributeId = fareAttributeId;
        GtfsFareId = gtfsFareId;
        RouteId = routeId;
        GtfsRouteId = gtfsRouteId;
        OriginId = originId;
        DestinationId = destinationId;
        ContainsId = containsId;
    }

    /// <summary>
    /// Creates a new fare rule
    /// </summary>
    public static FareRule Create(
        Guid networkId,
        Guid fareAttributeId,
        string gtfsFareId,
        Guid? routeId = null,
        string? gtfsRouteId = null,
        string? originId = null,
        string? destinationId = null,
        string? containsId = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (fareAttributeId == Guid.Empty)
            throw new ArgumentException("Fare attribute ID is required", nameof(fareAttributeId));

        if (string.IsNullOrWhiteSpace(gtfsFareId))
            throw new ArgumentException("GTFS fare ID is required", nameof(gtfsFareId));

        return new FareRule(networkId, fareAttributeId, gtfsFareId, routeId, gtfsRouteId, originId, destinationId, containsId);
    }
}
