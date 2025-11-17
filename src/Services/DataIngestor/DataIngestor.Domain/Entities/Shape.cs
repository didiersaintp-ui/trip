using BuildingBlocks.Common.Entities;
using NetTopologySuite.Geometries;

namespace DataIngestor.Domain.Entities;

/// <summary>
/// Represents a shape point (for drawing trip paths on a map)
/// GTFS: shapes.txt
/// </summary>
public sealed class Shape : BaseEntity
{
    /// <summary>
    /// Network this shape belongs to
    /// </summary>
    public Guid NetworkId { get; private set; }

    /// <summary>
    /// GTFS shape_id (identifies a shape)
    /// </summary>
    public string ShapeId { get; private set; }

    /// <summary>
    /// Latitude of shape point
    /// </summary>
    public double Latitude { get; private set; }

    /// <summary>
    /// Longitude of shape point
    /// </summary>
    public double Longitude { get; private set; }

    /// <summary>
    /// Sequence in which the shape points connect
    /// </summary>
    public int Sequence { get; private set; }

    /// <summary>
    /// Distance traveled along the shape from the first point (in meters)
    /// </summary>
    public double? DistanceTraveled { get; private set; }

    /// <summary>
    /// PostGIS point geometry (SRID 4326)
    /// </summary>
    public Point? Geometry { get; private set; }

    private Shape() : base()
    {
        ShapeId = string.Empty;
    }

    private Shape(
        Guid networkId,
        string shapeId,
        double latitude,
        double longitude,
        int sequence,
        double? distanceTraveled = null) : base()
    {
        NetworkId = networkId;
        ShapeId = shapeId;
        Latitude = latitude;
        Longitude = longitude;
        Sequence = sequence;
        DistanceTraveled = distanceTraveled;

        // Create PostGIS point geometry (longitude, latitude - note the order!)
        Geometry = new Point(new Coordinate(longitude, latitude)) { SRID = 4326 };
    }

    /// <summary>
    /// Creates a new shape point
    /// </summary>
    public static Shape Create(
        Guid networkId,
        string shapeId,
        double latitude,
        double longitude,
        int sequence,
        double? distanceTraveled = null)
    {
        if (networkId == Guid.Empty)
            throw new ArgumentException("Network ID is required", nameof(networkId));

        if (string.IsNullOrWhiteSpace(shapeId))
            throw new ArgumentException("Shape ID is required", nameof(shapeId));

        if (latitude < -90 || latitude > 90)
            throw new ArgumentException("Latitude must be between -90 and 90", nameof(latitude));

        if (longitude < -180 || longitude > 180)
            throw new ArgumentException("Longitude must be between -180 and 180", nameof(longitude));

        if (sequence < 0)
            throw new ArgumentException("Sequence must be non-negative", nameof(sequence));

        return new Shape(networkId, shapeId, latitude, longitude, sequence, distanceTraveled);
    }
}
