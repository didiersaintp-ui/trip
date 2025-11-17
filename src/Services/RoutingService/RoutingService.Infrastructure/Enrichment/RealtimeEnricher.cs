using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;

namespace RoutingService.Infrastructure.Enrichment;

/// <summary>
/// Enrichit les itinéraires avec les données temps réel
/// </summary>
public class RealtimeEnricher
{
    private readonly ILogger<RealtimeEnricher> _logger;
    // TODO: Inject IRealtimeService pour récupérer les vraies données depuis Realtime-Service

    public RealtimeEnricher(ILogger<RealtimeEnricher> logger)
    {
        _logger = logger;
    }

    public async Task EnrichItineraryAsync(Itinerary itinerary, CancellationToken cancellationToken = default)
    {
        foreach (var leg in itinerary.Legs)
        {
            if (leg.Transit != null)
            {
                await EnrichTransitLegAsync(leg, cancellationToken);
            }
        }

        _logger.LogDebug("Enriched itinerary {Id} with realtime data", itinerary.Id);
    }

    private async Task EnrichTransitLegAsync(Leg leg, CancellationToken cancellationToken)
    {
        // TODO: Appeler le Realtime-Service pour récupérer les retards en temps réel
        // Pour l'instant, simuler avec les données déjà présentes

        await Task.CompletedTask; // Placeholder pour appel async futur

        if (leg.Transit?.RealtimeDelay.HasValue == true)
        {
            var delay = leg.Transit.RealtimeDelay.Value;

            // Ajuster les heures de départ et d'arrivée
            leg.StartTime = leg.StartTime.AddSeconds(delay);
            leg.EndTime = leg.EndTime.AddSeconds(delay);

            _logger.LogDebug(
                "Applied realtime delay of {Delay}s to leg {LegId} on line {Line}",
                delay, leg.Id, leg.Transit.LineName);
        }

        // TODO: Enrichir avec le niveau d'affluence en temps réel
        // Pour l'instant, utiliser une valeur par défaut ou aléatoire
        if (leg.Transit != null && !leg.Transit.CrowdingLevel.HasValue)
        {
            // Simuler un niveau d'affluence basé sur l'heure
            var hour = leg.StartTime.Hour;
            leg.Transit.CrowdingLevel = hour switch
            {
                >= 7 and <= 9 => 80,  // Rush hour morning
                >= 17 and <= 19 => 85, // Rush hour evening
                >= 12 and <= 14 => 60, // Lunch time
                _ => 40 // Off-peak
            };
        }
    }
}
