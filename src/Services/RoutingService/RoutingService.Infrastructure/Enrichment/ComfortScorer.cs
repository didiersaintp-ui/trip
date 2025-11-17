using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Infrastructure.Enrichment;

/// <summary>
/// Calcule un score de confort pour un itinéraire
/// Facteurs : nombre de correspondances, temps d'attente, affluence, accessibilité
/// </summary>
public class ComfortScorer
{
    private readonly ILogger<ComfortScorer> _logger;

    public ComfortScorer(ILogger<ComfortScorer> logger)
    {
        _logger = logger;
    }

    public void EnrichItinerary(Itinerary itinerary)
    {
        double comfortScore = 100.0;

        // Pénalité pour les correspondances (chaque correspondance = -10 points)
        var transferPenalty = itinerary.NumberOfTransfers * 10.0;
        comfortScore -= transferPenalty;

        // Pénalité pour le temps d'attente (chaque 5 minutes = -5 points)
        var waitingMinutes = itinerary.Metrics.TotalWaitingTimeSeconds / 60.0;
        var waitingPenalty = (waitingMinutes / 5.0) * 5.0;
        comfortScore -= waitingPenalty;

        // Pénalité pour longue marche (plus de 500m = -1 point par 100m supplémentaires)
        var excessWalkMeters = Math.Max(0, itinerary.Metrics.TotalWalkDistanceMeters - 500);
        var walkPenalty = (excessWalkMeters / 100.0);
        comfortScore -= walkPenalty;

        // Bonus pour modes actifs (santé)
        var activeLegs = itinerary.Legs.Count(l => l.Mode.IsActive());
        var activeBonus = activeLegs * 5.0;
        comfortScore += activeBonus;

        // Calculer le score de confort par leg
        foreach (var leg in itinerary.Legs)
        {
            leg.Metrics.ComfortScore = CalculateLegComfort(leg);
        }

        // Clamp entre 0 et 100
        comfortScore = Math.Max(0, Math.Min(100, comfortScore));
        itinerary.Metrics.ComfortScore = comfortScore;

        _logger.LogDebug(
            "Calculated comfort score: {Score:F2} for itinerary {Id} (Transfers:{Transfers}, Wait:{Wait}s, Walk:{Walk}m)",
            comfortScore, itinerary.Id, itinerary.NumberOfTransfers,
            itinerary.Metrics.TotalWaitingTimeSeconds, itinerary.Metrics.TotalWalkDistanceMeters);
    }

    private static double CalculateLegComfort(Leg leg)
    {
        double score = 80.0; // Score de base

        // Bonus pour modes confortables
        if (leg.Mode == TransportMode.Train || leg.Mode == TransportMode.HighSpeedTrain)
        {
            score += 15.0;
        }
        else if (leg.Mode == TransportMode.Metro || leg.Mode == TransportMode.Tram)
        {
            score += 10.0;
        }
        else if (leg.Mode == TransportMode.Bus)
        {
            score += 5.0;
        }
        else if (leg.Mode == TransportMode.Walk)
        {
            // Pénalité pour longue marche
            if (leg.DistanceMeters > 500)
            {
                score -= (leg.DistanceMeters - 500) / 100.0;
            }
        }

        // Pénalité pour affluence (si disponible)
        if (leg.Transit?.CrowdingLevel.HasValue == true)
        {
            var crowding = leg.Transit.CrowdingLevel.Value;
            score -= crowding / 5.0; // Crowding 0-100, max penalty 20 points
        }

        // Bonus pour accessibilité PMR
        if (leg.Transit?.WheelchairAccessible == true)
        {
            score += 5.0;
        }

        return Math.Max(0, Math.Min(100, score));
    }
}
