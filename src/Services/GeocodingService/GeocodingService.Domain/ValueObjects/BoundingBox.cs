using NetTopologySuite.Geometries;

namespace GeocodingService.Domain.ValueObjects;

/// <summary>
/// Représente une boîte englobante (bounding box) pour délimiter une zone géographique
/// </summary>
public class BoundingBox
{
    public Coordinates SouthWest { get; private set; }
    public Coordinates NorthEast { get; private set; }

    public BoundingBox(Coordinates southWest, Coordinates northEast)
    {
        if (southWest.Latitude >= northEast.Latitude)
            throw new ArgumentException("SouthWest latitude must be less than NorthEast latitude");

        if (southWest.Longitude >= northEast.Longitude)
            throw new ArgumentException("SouthWest longitude must be less than NorthEast longitude");

        SouthWest = southWest;
        NorthEast = northEast;
    }

    /// <summary>
    /// Crée une BoundingBox depuis un tableau [minLon, minLat, maxLon, maxLat]
    /// </summary>
    public static BoundingBox FromArray(double[] bbox)
    {
        if (bbox.Length != 4)
            throw new ArgumentException("BoundingBox array must have 4 elements");

        return new BoundingBox(
            new Coordinates(bbox[1], bbox[0]),
            new Coordinates(bbox[3], bbox[2])
        );
    }

    /// <summary>
    /// Convertit la BoundingBox en Polygon NetTopologySuite
    /// </summary>
    public Polygon ToPolygon()
    {
        var geometryFactory = new GeometryFactory(new PrecisionModel(), 4326);
        var coordinates = new[]
        {
            new Coordinate(SouthWest.Longitude, SouthWest.Latitude),
            new Coordinate(NorthEast.Longitude, SouthWest.Latitude),
            new Coordinate(NorthEast.Longitude, NorthEast.Latitude),
            new Coordinate(SouthWest.Longitude, NorthEast.Latitude),
            new Coordinate(SouthWest.Longitude, SouthWest.Latitude) // Fermeture du polygon
        };

        return geometryFactory.CreatePolygon(coordinates);
    }

    /// <summary>
    /// Vérifie si un point est contenu dans la BoundingBox
    /// </summary>
    public bool Contains(Coordinates point)
    {
        return point.Latitude >= SouthWest.Latitude &&
               point.Latitude <= NorthEast.Latitude &&
               point.Longitude >= SouthWest.Longitude &&
               point.Longitude <= NorthEast.Longitude;
    }

    /// <summary>
    /// Crée une BoundingBox autour d'un point avec un rayon en mètres
    /// </summary>
    public static BoundingBox CreateAround(Coordinates center, double radiusMeters)
    {
        const double earthRadiusKm = 6371;
        var radiusKm = radiusMeters / 1000;

        // Calcul approximatif de la bbox
        var latDelta = (radiusKm / earthRadiusKm) * (180 / Math.PI);
        var lonDelta = (radiusKm / earthRadiusKm) * (180 / Math.PI) / Math.Cos(center.Latitude * Math.PI / 180);

        var southWest = new Coordinates(
            Math.Max(-90, center.Latitude - latDelta),
            Math.Max(-180, center.Longitude - lonDelta)
        );

        var northEast = new Coordinates(
            Math.Min(90, center.Latitude + latDelta),
            Math.Min(180, center.Longitude + lonDelta)
        );

        return new BoundingBox(southWest, northEast);
    }

    public override string ToString()
    {
        return $"[{SouthWest.Longitude:F6},{SouthWest.Latitude:F6},{NorthEast.Longitude:F6},{NorthEast.Latitude:F6}]";
    }
}
