using Refit;

namespace GeocodingService.Infrastructure.Clients;

/// <summary>
/// Client Refit pour l'API Nominatim (OpenStreetMap)
/// </summary>
public interface INominatimClient
{
    /// <summary>
    /// Recherche d'adresse/lieu
    /// </summary>
    [Get("/search")]
    Task<List<NominatimSearchResult>> SearchAsync(
        [Query] string q,
        [Query] int limit = 10,
        [Query] string format = "json",
        [Query] int addressdetails = 1,
        [Query] string? viewbox = null,
        [Query] int bounded = 0,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Géocodage inverse
    /// </summary>
    [Get("/reverse")]
    Task<NominatimSearchResult> ReverseAsync(
        [Query] double lat,
        [Query] double lon,
        [Query] string format = "json",
        [Query] int addressdetails = 1,
        CancellationToken cancellationToken = default);
}
