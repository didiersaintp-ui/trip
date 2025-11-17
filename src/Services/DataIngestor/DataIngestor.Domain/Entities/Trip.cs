using BuildingBlocks.Common.Entities;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a trip (a sequence of stops at specific times)
/// </summary>
public sealed class Trip : BaseEntity
{
    private readonly List<StopTime> _stopTimes = new();

    /// <summary>
    /// Network this trip belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// Route this trip belongs to
    /// </summary>
    public Guid RouteId { get; private set; }

    /// <summary>
    /// GTFS trip_id
    /// </summary>
    public string TripId { get; private set; }

    /// <summary>
    /// Service ID (references calendar or calendar_dates)
    /// </summary>
    public string ServiceId { get; private set; }

    /// <summary>
    /// Text that appears on signage identifying the trip to riders
    /// </summary>
    public string? Headsign { get; private set; }

    /// <summary>
    /// Short name of the trip
    /// </summary>
    public string? ShortName { get; private set; }

    /// <summary>
    /// Direction of travel (0 or 1)
    /// </summary>
    public int? DirectionId { get; private set; }

    /// <summary>
    /// Block ID (trips with same block_id are operated by same vehicle)
    /// </summary>
    public string? BlockId { get; private set; }

    /// <summary>
    /// Shape ID for the trip's path
    /// </summary>
    public string? ShapeId { get; private set; }

    /// <summary>
    /// Wheelchair accessibility (0 = unknown, 1 = accessible, 2 = not accessible)
    /// </summary>
    public int? WheelchairAccessible { get; private set; }

    /// <summary>
    /// Bikes allowed (0 = unknown, 1 = allowed, 2 = not allowed)
    /// </summary>
    public int? BikesAllowed { get; private set; }

    /// <summary>
    /// Stop times for this trip
    /// </summary>
    public IReadOnlyCollection<StopTime> StopTimes => _stopTimes.AsReadOnly();

    private Trip() : base()
    {
        TripId = string.Empty;
        ServiceId = string.Empty;
    }

    private Trip(
        Guid networkId,
        Guid routeId,
        string tripId,
        string serviceId,
        string? headsign = null,
        string? shortName = null,
        int? directionId = null,
        string? blockId = null,
        string? shapeId = null,
        int? wheelchairAccessible = null,
        int? bikesAllowed = null) : base()
    {
        NetworkId = networkId;
        RouteId = routeId;
        TripId = tripId;
        ServiceId = serviceId;
        Headsign = headsign;
        ShortName = shortName;
        DirectionId = directionId;
        BlockId = blockId;
        ShapeId = shapeId;
        WheelchairAccessible = wheelchairAccessible;
        BikesAllowed = bikesAllowed;
    }

    /// <summary>
    /// Creates a new trip
    /// </summary>
    public static Trip Create(
        Guid networkId,
        Guid routeId,
        string tripId,
        string serviceId,
        string? headsign = null,
        string? shortName = null,
        int? directionId = null,
        string? blockId = null,
        string? shapeId = null,
        int? wheelchairAccessible = null,
        int? bikesAllowed = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (routeId == Guid.Empty)
            throw new ArgumentException("Route ID is required", nameof(routeId));

        if (string.IsNullOrWhiteSpace(tripId))
            throw new ArgumentException("Trip ID is required", nameof(tripId));

        if (string.IsNullOrWhiteSpace(serviceId))
            throw new ArgumentException("Service ID is required", nameof(serviceId));

        return new Trip(networkId, routeId, tripId, serviceId, headsign, shortName,
            directionId, blockId, shapeId, wheelchairAccessible, bikesAllowed);
    }

    /// <summary>
    /// Updates trip information
    /// </summary>
    public void Update(
        string? headsign = null,
        string? shortName = null,
        int? directionId = null,
        string? blockId = null,
        string? shapeId = null,
        int? wheelchairAccessible = null,
        int? bikesAllowed = null)
    {
        Headsign = headsign;
        ShortName = shortName;
        DirectionId = directionId;
        BlockId = blockId;
        ShapeId = shapeId;
        WheelchairAccessible = wheelchairAccessible;
        BikesAllowed = bikesAllowed;

        MarkAsModified();
    }

    /// <summary>
    /// Adds a stop time to this trip
    /// </summary>
    public void AddStopTime(StopTime stopTime)
    {
        if (!_stopTimes.Contains(stopTime))
        {
            _stopTimes.Add(stopTime);
            MarkAsModified();
        }
    }

    /// <summary>
    /// Removes a stop time from this trip
    /// </summary>
    public void RemoveStopTime(StopTime stopTime)
    {
        if (_stopTimes.Remove(stopTime))
        {
            MarkAsModified();
        }
    }
}
