using Refit;
using RoutingService.Infrastructure.Engines.Models;

namespace RoutingService.Infrastructure.Engines;

/// <summary>
/// Interface Refit pour l'API OpenTripPlanner
/// </summary>
public interface IOpenTripPlannerApi
{
    [Get("/otp/routers/default/plan")]
    Task<OtpPlanResponse> PlanAsync(
        [Query] double fromLat,
        [Query] double fromLon,
        [Query] double toLat,
        [Query] double toLon,
        [Query] string date,
        [Query] string time,
        [Query] string mode,
        [Query] int numItineraries = 3,
        [Query] bool? wheelchair = null,
        [Query] int? maxWalkDistance = null,
        [Query] double? walkSpeed = null,
        CancellationToken cancellationToken = default);
}
