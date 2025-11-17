using BuildingBlocks.Common.Entities;
using DataIngestor.Domain.Enums;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a transit route
/// </summary>
public sealed class Route : BaseEntity
{
    private readonly List<Trip> _trips = new();

    /// <summary>
    /// Network this route belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// Agency that operates this route
    /// </summary>
    public Guid? AgencyId { get; private set; }

    /// <summary>
    /// GTFS route_id
    /// </summary>
    public string RouteId { get; private set; }

    /// <summary>
    /// Short name of the route (e.g., "14", "RER A")
    /// </summary>
    public string? ShortName { get; private set; }

    /// <summary>
    /// Full name of the route
    /// </summary>
    public string? LongName { get; private set; }

    /// <summary>
    /// Description of the route
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// Type of transportation used on the route
    /// </summary>
    public RouteType Type { get; private set; }

    /// <summary>
    /// URL for this route
    /// </summary>
    public string? Url { get; private set; }

    /// <summary>
    /// Route color (hexadecimal without #)
    /// </summary>
    public string? Color { get; private set; }

    /// <summary>
    /// Route text color (hexadecimal without #)
    /// </summary>
    public string? TextColor { get; private set; }

    /// <summary>
    /// Order in which routes should be displayed
    /// </summary>
    public int? SortOrder { get; private set; }

    /// <summary>
    /// Indicates if route is continuous pickup
    /// </summary>
    public bool ContinuousPickup { get; private set; }

    /// <summary>
    /// Indicates if route is continuous drop off
    /// </summary>
    public bool ContinuousDropOff { get; private set; }

    /// <summary>
    /// Trips on this route
    /// </summary>
    public IReadOnlyCollection<Trip> Trips => _trips.AsReadOnly();

    private Route() : base()
    {
        RouteId = string.Empty;
    }

    private Route(
        Guid networkId,
        string routeId,
        RouteType type,
        Guid? agencyId = null,
        string? shortName = null,
        string? longName = null,
        string? description = null,
        string? url = null,
        string? color = null,
        string? textColor = null,
        int? sortOrder = null) : base()
    {
        NetworkId = networkId;
        RouteId = routeId;
        AgencyId = agencyId;
        ShortName = shortName;
        LongName = longName;
        Description = description;
        Type = type;
        Url = url;
        Color = color;
        TextColor = textColor;
        SortOrder = sortOrder;
    }

    /// <summary>
    /// Creates a new route
    /// </summary>
    public static Route Create(
        Guid networkId,
        string routeId,
        RouteType type,
        Guid? agencyId = null,
        string? shortName = null,
        string? longName = null,
        string? description = null,
        string? url = null,
        string? color = null,
        string? textColor = null,
        int? sortOrder = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(routeId))
            throw new ArgumentException("Route ID is required", nameof(routeId));

        if (string.IsNullOrWhiteSpace(shortName) && string.IsNullOrWhiteSpace(longName))
            throw new ArgumentException("Either short name or long name must be provided");

        return new Route(networkId, routeId, type, agencyId, shortName, longName, description, url, color, textColor, sortOrder);
    }

    /// <summary>
    /// Updates route information
    /// </summary>
    public void Update(
        string? shortName = null,
        string? longName = null,
        string? description = null,
        RouteType? type = null,
        string? url = null,
        string? color = null,
        string? textColor = null,
        int? sortOrder = null,
        bool? continuousPickup = null,
        bool? continuousDropOff = null)
    {
        ShortName = shortName;
        LongName = longName;
        Description = description;

        if (type.HasValue)
            Type = type.Value;

        Url = url;
        Color = color;
        TextColor = textColor;
        SortOrder = sortOrder;

        if (continuousPickup.HasValue)
            ContinuousPickup = continuousPickup.Value;

        if (continuousDropOff.HasValue)
            ContinuousDropOff = continuousDropOff.Value;

        MarkAsModified();
    }

    /// <summary>
    /// Adds a trip to this route
    /// </summary>
    public void AddTrip(Trip trip)
    {
        if (!_trips.Contains(trip))
        {
            _trips.Add(trip);
            MarkAsModified();
        }
    }
}
