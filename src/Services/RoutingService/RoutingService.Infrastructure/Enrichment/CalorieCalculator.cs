using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Infrastructure.Enrichment;

/// <summary>
/// Calcule les calories brûlées pour un itinéraire
/// </summary>
public class CalorieCalculator
{
    private readonly ILogger<CalorieCalculator> _logger;

    public CalorieCalculator(ILogger<CalorieCalculator> logger)
    {
        _logger = logger;
    }

    public void EnrichItinerary(Itinerary itinerary)
    {
        double totalCalories = 0;

        foreach (var leg in itinerary.Legs)
        {
            var calories = CalculateLegCalories(leg);
            leg.Metrics.CaloriesBurned = calories;
            totalCalories += calories;
        }

        itinerary.Metrics.TotalCaloriesBurned = totalCalories;

        _logger.LogDebug(
            "Calculated calories burned: {Calories:F2} for itinerary {Id}",
            totalCalories, itinerary.Id);
    }

    private static double CalculateLegCalories(Leg leg)
    {
        var durationHours = leg.DurationSeconds / 3600.0;
        var caloriesPerHour = leg.Mode.GetCaloriesPerHour();
        return durationHours * caloriesPerHour;
    }
}
