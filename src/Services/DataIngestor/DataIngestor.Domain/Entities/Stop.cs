using BuildingBlocks.Common.Entities;
using DataIngestor.Domain.Enums;
using DataIngestor.Domain.ValueObjects;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a transit stop or station
/// </summary>
public sealed class Stop : BaseEntity
{
    /// <summary>
    /// Network this stop belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// GTFS stop_id
    /// </summary>
    public string StopId { get; private set; }

    /// <summary>
    /// Stop code (short text or number for riders)
    /// </summary>
    public string? StopCode { get; private set; }

    /// <summary>
    /// Name of the stop
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Description of the stop
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// Geographic location of the stop
    /// </summary>
    public GeoLocation? Location { get; private set; }

    /// <summary>
    /// URL for this stop
    /// </summary>
    public string? Url { get; private set; }

    /// <summary>
    /// Type of location
    /// </summary>
    public LocationType LocationType { get; private set; }

    /// <summary>
    /// Parent station ID (if this is a platform or entrance)
    /// </summary>
    public Guid? ParentStationId { get; private set; }

    /// <summary>
    /// Timezone of the stop
    /// </summary>
    public string? Timezone { get; private set; }

    /// <summary>
    /// Wheelchair accessibility (0 = unknown, 1 = accessible, 2 = not accessible)
    /// </summary>
    public int? WheelchairBoarding { get; private set; }

    /// <summary>
    /// Platform code (for stops that are platforms)
    /// </summary>
    public string? PlatformCode { get; private set; }

    /// <summary>
    /// Zone ID for fare calculation
    /// </summary>
    public string? ZoneId { get; private set; }

    private Stop() : base()
    {
        StopId = string.Empty;
        Name = string.Empty;
    }

    private Stop(
        Guid networkId,
        string stopId,
        string name,
        GeoLocation? location = null,
        string? stopCode = null,
        string? description = null,
        string? url = null,
        LocationType locationType = LocationType.StopOrPlatform,
        Guid? parentStationId = null,
        string? timezone = null,
        int? wheelchairBoarding = null,
        string? platformCode = null,
        string? zoneId = null) : base()
    {
        NetworkId = networkId;
        StopId = stopId;
        StopCode = stopCode;
        Name = name;
        Description = description;
        Location = location;
        Url = url;
        LocationType = locationType;
        ParentStationId = parentStationId;
        Timezone = timezone;
        WheelchairBoarding = wheelchairBoarding;
        PlatformCode = platformCode;
        ZoneId = zoneId;
    }

    /// <summary>
    /// Creates a new stop
    /// </summary>
    public static Stop Create(
        Guid networkId,
        string stopId,
        string name,
        GeoLocation? location = null,
        string? stopCode = null,
        string? description = null,
        string? url = null,
        LocationType locationType = LocationType.StopOrPlatform,
        Guid? parentStationId = null,
        string? timezone = null,
        int? wheelchairBoarding = null,
        string? platformCode = null,
        string? zoneId = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(stopId))
            throw new ArgumentException("Stop ID is required", nameof(stopId));

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Stop name is required", nameof(name));

        return new Stop(networkId, stopId, name, location, stopCode, description, url, locationType,
            parentStationId, timezone, wheelchairBoarding, platformCode, zoneId);
    }

    /// <summary>
    /// Updates stop information
    /// </summary>
    public void Update(
        string? name = null,
        string? stopCode = null,
        string? description = null,
        GeoLocation? location = null,
        string? url = null,
        LocationType? locationType = null,
        Guid? parentStationId = null,
        string? timezone = null,
        int? wheelchairBoarding = null,
        string? platformCode = null,
        string? zoneId = null)
    {
        if (!string.IsNullOrWhiteSpace(name))
            Name = name;

        StopCode = stopCode;
        Description = description;

        if (location is not null)
            Location = location;

        Url = url;

        if (locationType.HasValue)
            LocationType = locationType.Value;

        ParentStationId = parentStationId;
        Timezone = timezone;
        WheelchairBoarding = wheelchairBoarding;
        PlatformCode = platformCode;
        ZoneId = zoneId;

        MarkAsModified();
    }

    /// <summary>
    /// Sets the geographic location
    /// </summary>
    public void SetLocation(double latitude, double longitude)
    {
        Location = GeoLocation.Create(latitude, longitude);
        MarkAsModified();
    }
}
