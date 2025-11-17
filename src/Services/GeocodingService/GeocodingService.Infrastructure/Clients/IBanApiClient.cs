using Refit;

namespace GeocodingService.Infrastructure.Clients;

/// <summary>
/// Client Refit pour l'API Base Adresse Nationale (BAN)
/// </summary>
public interface IBanApiClient
{
    /// <summary>
    /// Recherche d'adresse
    /// </summary>
    [Get("/search/")]
    Task<BanSearchResponse> SearchAsync(
        [Query] string q,
        [Query] int limit = 10,
        [Query] double? lat = null,
        [Query] double? lon = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Géocodage inverse
    /// </summary>
    [Get("/reverse/")]
    Task<BanSearchResponse> ReverseAsync(
        [Query] double lat,
        [Query] double lon,
        CancellationToken cancellationToken = default);
}
