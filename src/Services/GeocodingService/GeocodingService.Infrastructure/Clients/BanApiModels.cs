using System.Text.Json.Serialization;

namespace GeocodingService.Infrastructure.Clients;

// Modèles pour l'API Base Adresse Nationale (BAN)
// Documentation: https://adresse.data.gouv.fr/api-doc/adresse

public class BanSearchResponse
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    [JsonPropertyName("features")]
    public List<BanFeature> Features { get; set; } = new();

    [JsonPropertyName("attribution")]
    public string? Attribution { get; set; }

    [JsonPropertyName("query")]
    public string? Query { get; set; }

    [JsonPropertyName("limit")]
    public int? Limit { get; set; }
}

public class BanFeature
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("geometry")]
    public BanGeometry Geometry { get; set; } = null!;

    [JsonPropertyName("properties")]
    public BanProperties Properties { get; set; } = null!;
}

public class BanGeometry
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("coordinates")]
    public double[] Coordinates { get; set; } = Array.Empty<double>();
}

public class BanProperties
{
    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("score")]
    public double Score { get; set; }

    [JsonPropertyName("housenumber")]
    public string? HouseNumber { get; set; }

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("postcode")]
    public string? PostCode { get; set; }

    [JsonPropertyName("citycode")]
    public string? CityCode { get; set; }

    [JsonPropertyName("city")]
    public string? City { get; set; }

    [JsonPropertyName("district")]
    public string? District { get; set; }

    [JsonPropertyName("context")]
    public string? Context { get; set; }

    [JsonPropertyName("street")]
    public string? Street { get; set; }

    [JsonPropertyName("importance")]
    public double? Importance { get; set; }
}
