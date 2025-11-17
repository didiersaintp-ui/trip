namespace GeocodingService.Application.DTOs;

public class PlaceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public CoordinatesDto Coordinates { get; set; } = null!;

    // Catégorie
    public string Category { get; set; } = string.Empty;
    public string? SubCategory { get; set; }

    // Adresse
    public string FormattedAddress { get; set; } = string.Empty;
    public string? Street { get; set; }
    public string? PostalCode { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }

    // Métadonnées
    public double Importance { get; set; }
    public Dictionary<string, string> Tags { get; set; } = new();
    public BoundingBoxDto? BoundingBox { get; set; }
    public long? OsmId { get; set; }
    public string? OsmType { get; set; }
    public string Source { get; set; } = string.Empty;
}
