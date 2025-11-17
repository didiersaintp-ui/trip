namespace GeocodingService.Application.DTOs;

public class AddressDto
{
    public Guid Id { get; set; }
    public string FormattedAddress { get; set; } = string.Empty;
    public CoordinatesDto Coordinates { get; set; } = null!;

    // Composants de l'adresse
    public string? HouseNumber { get; set; }
    public string? Street { get; set; }
    public string? PostalCode { get; set; }
    public string? City { get; set; }
    public string? District { get; set; }
    public string? County { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? CountryCode { get; set; }

    // Métadonnées
    public double Confidence { get; set; }
    public string Source { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public double? Importance { get; set; }
    public BoundingBoxDto? BoundingBox { get; set; }
}
