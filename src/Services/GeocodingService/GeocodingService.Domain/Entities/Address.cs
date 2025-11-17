using GeocodingService.Domain.ValueObjects;
using NetTopologySuite.Geometries;

namespace GeocodingService.Domain.Entities;

/// <summary>
/// Représente une adresse géocodée avec ses coordonnées
/// </summary>
public class Address
{
    public Guid Id { get; private set; }

    // Composants de l'adresse
    public string? HouseNumber { get; private set; }
    public string? Street { get; private set; }
    public string? PostalCode { get; private set; }
    public string? City { get; private set; }
    public string? District { get; private set; } // Quartier/Arrondissement
    public string? County { get; private set; } // Département
    public string? State { get; private set; } // Région
    public string? Country { get; private set; }
    public string? CountryCode { get; private set; } // ISO 3166-1 alpha-2 (ex: "FR")

    // Adresse complète formatée
    public string FormattedAddress { get; private set; } = string.Empty;

    // Coordonnées géographiques (stockées comme Point PostGIS)
    public Point Location { get; private set; } = null!;

    // Score de confiance (0.0 à 1.0)
    public double Confidence { get; private set; }

    // Source du géocodage (BAN, Nominatim, etc.)
    public string Source { get; private set; } = string.Empty;

    // Type d'adresse (housenumber, street, locality, etc.)
    public string Type { get; private set; } = string.Empty;

    // Importance du lieu (pour le ranking)
    public double? Importance { get; private set; }

    // Identifiant externe (OSM ID, BAN ID, etc.)
    public string? ExternalId { get; private set; }

    // BoundingBox optionnelle
    public Polygon? BoundingBox { get; private set; }

    // Métadonnées
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private Address()
    {
        // EF Core constructor
    }

    public Address(
        string formattedAddress,
        Coordinates coordinates,
        double confidence,
        string source,
        string type)
    {
        Id = Guid.NewGuid();
        FormattedAddress = formattedAddress;
        Location = coordinates.ToPoint();
        Confidence = confidence;
        Source = source;
        Type = type;
        CreatedAt = DateTime.UtcNow;
    }

    public void SetAddressComponents(
        string? houseNumber = null,
        string? street = null,
        string? postalCode = null,
        string? city = null,
        string? district = null,
        string? county = null,
        string? state = null,
        string? country = null,
        string? countryCode = null)
    {
        HouseNumber = houseNumber;
        Street = street;
        PostalCode = postalCode;
        City = city;
        District = district;
        County = county;
        State = state;
        Country = country;
        CountryCode = countryCode;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetBoundingBox(BoundingBox boundingBox)
    {
        BoundingBox = boundingBox.ToPolygon();
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetImportance(double importance)
    {
        Importance = importance;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetExternalId(string externalId)
    {
        ExternalId = externalId;
        UpdatedAt = DateTime.UtcNow;
    }

    public Coordinates GetCoordinates()
    {
        return Coordinates.FromPoint(Location);
    }

    /// <summary>
    /// Génère une clé de cache basée sur les composants de l'adresse
    /// </summary>
    public string GenerateCacheKey()
    {
        var parts = new[] { HouseNumber, Street, PostalCode, City, Country }
            .Where(p => !string.IsNullOrWhiteSpace(p));

        return string.Join("_", parts).ToLowerInvariant()
            .Replace(" ", "_")
            .Replace(",", "");
    }
}
