using NetTopologySuite.Geometries;

namespace GeocodingService.Domain.ValueObjects;

/// <summary>
/// Représente des coordonnées géographiques (latitude, longitude)
/// </summary>
public class Coordinates
{
    public double Latitude { get; private set; }
    public double Longitude { get; private set; }

    public Coordinates(double latitude, double longitude)
    {
        if (latitude < -90 || latitude > 90)
            throw new ArgumentException("Latitude must be between -90 and 90", nameof(latitude));

        if (longitude < -180 || longitude > 180)
            throw new ArgumentException("Longitude must be between -180 and 180", nameof(longitude));

        Latitude = latitude;
        Longitude = longitude;
    }

    /// <summary>
    /// Convertit les coordonnées en Point NetTopologySuite (pour PostGIS)
    /// </summary>
    public Point ToPoint()
    {
        // SRID 4326 = WGS84 (coordonnées GPS standard)
        var geometryFactory = new GeometryFactory(new PrecisionModel(), 4326);
        return geometryFactory.CreatePoint(new Coordinate(Longitude, Latitude));
    }

    /// <summary>
    /// Crée des coordonnées depuis un Point NetTopologySuite
    /// </summary>
    public static Coordinates FromPoint(Point point)
    {
        return new Coordinates(point.Y, point.X);
    }

    /// <summary>
    /// Calcule la distance en mètres entre deux coordonnées
    /// </summary>
    public double DistanceTo(Coordinates other)
    {
        const double earthRadiusKm = 6371;

        var dLat = DegreesToRadians(other.Latitude - Latitude);
        var dLon = DegreesToRadians(other.Longitude - Longitude);

        var lat1 = DegreesToRadians(Latitude);
        var lat2 = DegreesToRadians(other.Latitude);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2) * Math.Cos(lat1) * Math.Cos(lat2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

        return earthRadiusKm * c * 1000; // Convertir en mètres
    }

    private static double DegreesToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }

    public override string ToString()
    {
        return $"{Latitude:F6}, {Longitude:F6}";
    }

    public override bool Equals(object? obj)
    {
        if (obj is not Coordinates other)
            return false;

        return Math.Abs(Latitude - other.Latitude) < 0.000001 &&
               Math.Abs(Longitude - other.Longitude) < 0.000001;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Latitude, Longitude);
    }
}
