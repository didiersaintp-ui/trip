using Refit;
using RoutingService.Infrastructure.Engines.Models;

namespace RoutingService.Infrastructure.Engines;

/// <summary>
/// Interface Refit pour l'API OSRM (Open Source Routing Machine)
/// </summary>
public interface IOsrmApi
{
    [Get("/route/v1/{profile}/{coordinates}")]
    Task<OsrmRouteResponse> RouteAsync(
        string profile,
        string coordinates,
        [Query] bool steps = true,
        [Query] bool overview = true,
        [Query] string? geometries = "polyline",
        [Query] bool alternatives = true,
        CancellationToken cancellationToken = default);
}
