using GeocodingService.Domain.ValueObjects;
using NetTopologySuite.Geometries;

namespace GeocodingService.Domain.Entities;

/// <summary>
/// Représente un lieu d'intérêt (POI) géocodé
/// </summary>
public class Place
{
    public Guid Id { get; private set; }

    // Informations de base
    public string Name { get; private set; } = string.Empty;
    public string? DisplayName { get; private set; }

    // Catégorie du lieu (restaurant, hotel, station, etc.)
    public string Category { get; private set; } = string.Empty;
    public string? SubCategory { get; private set; }

    // Tags OSM (stockés comme JSON)
    public Dictionary<string, string> Tags { get; private set; } = new();

    // Coordonnées géographiques
    public Point Location { get; private set; } = null!;

    // BoundingBox du lieu
    public Polygon? BoundingBox { get; private set; }

    // Adresse associée
    public string? Street { get; private set; }
    public string? PostalCode { get; private set; }
    public string? City { get; private set; }
    public string? Country { get; private set; }
    public string FormattedAddress { get; private set; } = string.Empty;

    // Score d'importance (pour le ranking)
    public double Importance { get; private set; }

    // Identifiant OSM
    public long? OsmId { get; private set; }
    public string? OsmType { get; private set; } // node, way, relation

    // Source des données
    public string Source { get; private set; } = string.Empty;

    // Métadonnées
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Place()
    {
        // EF Core constructor
    }

    public Place(
        string name,
        string category,
        Coordinates coordinates,
        double importance,
        string source)
    {
        Id = Guid.NewGuid();
        Name = name;
        Category = category;
        Location = coordinates.ToPoint();
        Importance = importance;
        Source = source;
        CreatedAt = DateTime.UtcNow;
    }

    public void SetAddressComponents(
        string? street = null,
        string? postalCode = null,
        string? city = null,
        string? country = null,
        string? formattedAddress = null)
    {
        Street = street;
        PostalCode = postalCode;
        City = city;
        Country = country;
        FormattedAddress = formattedAddress ?? FormattedAddress;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetDisplayName(string displayName)
    {
        DisplayName = displayName;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetSubCategory(string subCategory)
    {
        SubCategory = subCategory;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetBoundingBox(BoundingBox boundingBox)
    {
        BoundingBox = boundingBox.ToPolygon();
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetOsmInfo(long osmId, string osmType)
    {
        OsmId = osmId;
        OsmType = osmType;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddTag(string key, string value)
    {
        Tags[key] = value;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetTags(Dictionary<string, string> tags)
    {
        Tags = tags;
        UpdatedAt = DateTime.UtcNow;
    }

    public Coordinates GetCoordinates()
    {
        return Coordinates.FromPoint(Location);
    }

    /// <summary>
    /// Vérifie si le lieu correspond à une catégorie donnée
    /// </summary>
    public bool IsOfCategory(string category)
    {
        return Category.Equals(category, StringComparison.OrdinalIgnoreCase) ||
               SubCategory?.Equals(category, StringComparison.OrdinalIgnoreCase) == true;
    }
}
