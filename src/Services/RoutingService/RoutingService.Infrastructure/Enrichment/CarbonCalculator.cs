using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Infrastructure.Enrichment;

/// <summary>
/// Calcule l'empreinte carbone d'un itinéraire
/// </summary>
public class CarbonCalculator
{
    private readonly ILogger<CarbonCalculator> _logger;

    public CarbonCalculator(ILogger<CarbonCalculator> logger)
    {
        _logger = logger;
    }

    public void EnrichItinerary(Itinerary itinerary)
    {
        double totalCarbon = 0;

        foreach (var leg in itinerary.Legs)
        {
            var carbonGrams = CalculateLegCarbon(leg);
            leg.Metrics.CarbonGrams = carbonGrams;
            totalCarbon += carbonGrams;
        }

        itinerary.Metrics.TotalCarbonGrams = totalCarbon;

        _logger.LogDebug(
            "Calculated carbon footprint: {Carbon:F2}g CO2 for itinerary {Id}",
            totalCarbon, itinerary.Id);
    }

    private static double CalculateLegCarbon(Leg leg)
    {
        var distanceKm = leg.DistanceMeters / 1000.0;
        var emissionPerKm = leg.Mode.GetCarbonEmissionPerKm();
        return distanceKm * emissionPerKm;
    }
}
