using Microsoft.Extensions.Logging;
using RoutingService.Application.Handlers;
using RoutingService.Domain.Entities;
using RoutingService.Domain.Services;
using RoutingService.Domain.ValueObjects;
using RoutingService.Infrastructure.Enrichment;

namespace RoutingService.Infrastructure.Services;

/// <summary>
/// Orchestre le calcul d'itinéraires en combinant plusieurs moteurs et enrichissements
/// </summary>
public class RoutingOrchestrator : IRoutingOrchestrator
{
    private readonly IEnumerable<IRoutingEngine> _engines;
    private readonly IMultiCriteriaOptimizer _optimizer;
    private readonly CarbonCalculator _carbonCalculator;
    private readonly CalorieCalculator _calorieCalculator;
    private readonly ComfortScorer _comfortScorer;
    private readonly FareEnricher _fareEnricher;
    private readonly RealtimeEnricher _realtimeEnricher;
    private readonly ILogger<RoutingOrchestrator> _logger;

    public RoutingOrchestrator(
        IEnumerable<IRoutingEngine> engines,
        IMultiCriteriaOptimizer optimizer,
        CarbonCalculator carbonCalculator,
        CalorieCalculator calorieCalculator,
        ComfortScorer comfortScorer,
        FareEnricher fareEnricher,
        RealtimeEnricher realtimeEnricher,
        ILogger<RoutingOrchestrator> logger)
    {
        _engines = engines;
        _optimizer = optimizer;
        _carbonCalculator = carbonCalculator;
        _calorieCalculator = calorieCalculator;
        _comfortScorer = comfortScorer;
        _fareEnricher = fareEnricher;
        _realtimeEnricher = realtimeEnricher;
        _logger = logger;
    }

    public async Task<IEnumerable<Itinerary>> PlanJourneyAsync(
        Journey journey,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Planning journey from ({FromLat},{FromLon}) to ({ToLat},{ToLon}) with profile {Profile}",
            journey.Origin.Latitude, journey.Origin.Longitude,
            journey.Destination.Latitude, journey.Destination.Longitude,
            journey.Profile);

        // 1. Appeler tous les moteurs capables de traiter cette demande
        var engineTasks = _engines
            .Where(e => e.CanHandle(journey))
            .Select(async engine =>
            {
                try
                {
                    _logger.LogDebug("Calling routing engine: {Engine}", engine.EngineName);
                    return await engine.CalculateRoutesAsync(journey, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error calling routing engine {Engine}", engine.EngineName);
                    return Enumerable.Empty<Itinerary>();
                }
            });

        var engineResults = await Task.WhenAll(engineTasks);
        var allItineraries = engineResults.SelectMany(r => r).ToList();

        if (!allItineraries.Any())
        {
            _logger.LogWarning("No itineraries found");
            return Enumerable.Empty<Itinerary>();
        }

        _logger.LogInformation("Found {Count} raw itineraries from routing engines", allItineraries.Count);

        // 2. Enrichir tous les itinéraires en parallèle
        var enrichmentTasks = allItineraries.Select(itinerary =>
            EnrichItineraryAsync(itinerary, cancellationToken));

        await Task.WhenAll(enrichmentTasks);

        // 3. Optimiser et trier selon le profil
        var rankedItineraries = _optimizer.RankItineraries(
            allItineraries,
            journey.Profile,
            journey.Preferences.CustomWeights);

        // 4. Retourner les meilleurs résultats (max 5)
        var topItineraries = rankedItineraries.Take(5).ToList();

        _logger.LogInformation(
            "Returning {Count} optimized itineraries (top scores: {Scores})",
            topItineraries.Count,
            string.Join(", ", topItineraries.Select(i => $"{i.OverallScore:F2}")));

        return topItineraries;
    }

    private async Task EnrichItineraryAsync(Itinerary itinerary, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogDebug("Enriching itinerary {Id}", itinerary.Id);

            // Enrichir avec les données temps réel
            await _realtimeEnricher.EnrichItineraryAsync(itinerary, cancellationToken);

            // Enrichir avec les tarifs
            await _fareEnricher.EnrichItineraryAsync(itinerary, cancellationToken);

            // Calculer l'empreinte carbone
            _carbonCalculator.EnrichItinerary(itinerary);

            // Calculer les calories brûlées
            _calorieCalculator.EnrichItinerary(itinerary);

            // Calculer le score de confort
            _comfortScorer.EnrichItinerary(itinerary);

            _logger.LogDebug(
                "Enriched itinerary {Id}: Cost={Cost:C}, Carbon={Carbon:F0}g, Calories={Calories:F0}, Comfort={Comfort:F0}",
                itinerary.Id,
                itinerary.Metrics.TotalCost,
                itinerary.Metrics.TotalCarbonGrams,
                itinerary.Metrics.TotalCaloriesBurned,
                itinerary.Metrics.ComfortScore);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enriching itinerary {Id}", itinerary.Id);
        }
    }
}
