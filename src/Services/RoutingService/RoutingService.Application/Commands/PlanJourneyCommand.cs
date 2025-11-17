using MediatR;
using RoutingService.Application.DTOs;

namespace RoutingService.Application.Commands;

/// <summary>
/// Commande pour planifier un trajet
/// </summary>
public record PlanJourneyCommand : IRequest<PlanJourneyResponse>
{
    public required LocationDto Origin { get; init; }
    public required LocationDto Destination { get; init; }
    public DateTime? DepartureTime { get; init; }
    public DateTime? ArrivalTime { get; init; }
    public List<string>? AllowedModes { get; init; }
    public string Profile { get; init; } = "Fastest";
    public JourneyPreferencesDto? Preferences { get; init; }
    public string? UserId { get; init; }
}

/// <summary>
/// Réponse de la commande de planification
/// </summary>
public record PlanJourneyResponse
{
    public required List<ItineraryDto> Itineraries { get; init; }
    public DateTime SearchTime { get; init; } = DateTime.UtcNow;
    public int TotalResults { get; init; }
    public string? CacheKey { get; init; }
}
