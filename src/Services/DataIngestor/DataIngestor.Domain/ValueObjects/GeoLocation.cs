using NetTopologySuite.Geometries;

namespace DataIngestor.Domain.ValueObjects;

/// <summary>
/// Value object representing a geographic location with latitude and longitude
/// </summary>
public sealed class GeoLocation : IEquatable<GeoLocation>
{
    private const int SRID = 4326; // WGS84 coordinate system

    /// <summary>
    /// Latitude in decimal degrees
    /// </summary>
    public double Latitude { get; }

    /// <summary>
    /// Longitude in decimal degrees
    /// </summary>
    public double Longitude { get; }

    /// <summary>
    /// NetTopologySuite Point representation for spatial operations
    /// </summary>
    public Point Point { get; }

    private GeoLocation(double latitude, double longitude)
    {
        Latitude = latitude;
        Longitude = longitude;

        var geometryFactory = new GeometryFactory(new PrecisionModel(), SRID);
        Point = geometryFactory.CreatePoint(new Coordinate(longitude, latitude));
    }

    /// <summary>
    /// Creates a new GeoLocation from latitude and longitude
    /// </summary>
    public static GeoLocation Create(double latitude, double longitude)
    {
        if (latitude < -90 || latitude > 90)
            throw new ArgumentException("Latitude must be between -90 and 90 degrees", nameof(latitude));

        if (longitude < -180 || longitude > 180)
            throw new ArgumentException("Longitude must be between -180 and 180 degrees", nameof(longitude));

        return new GeoLocation(latitude, longitude);
    }

    /// <summary>
    /// Calculates the distance in meters to another location using the Haversine formula
    /// </summary>
    public double DistanceTo(GeoLocation other)
    {
        const double earthRadiusKm = 6371.0;

        var dLat = DegreesToRadians(other.Latitude - Latitude);
        var dLon = DegreesToRadians(other.Longitude - Longitude);

        var lat1 = DegreesToRadians(Latitude);
        var lat2 = DegreesToRadians(other.Latitude);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2) * Math.Cos(lat1) * Math.Cos(lat2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return earthRadiusKm * c * 1000; // Convert to meters
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180;

    public bool Equals(GeoLocation? other)
    {
        if (other is null)
            return false;

        return Math.Abs(Latitude - other.Latitude) < 0.0000001 &&
               Math.Abs(Longitude - other.Longitude) < 0.0000001;
    }

    public override bool Equals(object? obj) => obj is GeoLocation other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Latitude, Longitude);

    public override string ToString() => $"({Latitude:F6}, {Longitude:F6})";

    public static bool operator ==(GeoLocation? left, GeoLocation? right)
    {
        if (left is null && right is null)
            return true;

        if (left is null || right is null)
            return false;

        return left.Equals(right);
    }

    public static bool operator !=(GeoLocation? left, GeoLocation? right) => !(left == right);
}
