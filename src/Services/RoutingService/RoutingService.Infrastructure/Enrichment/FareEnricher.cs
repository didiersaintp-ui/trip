using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Infrastructure.Enrichment;

/// <summary>
/// Enrichit les itinéraires avec les informations tarifaires
/// </summary>
public class FareEnricher
{
    private readonly ILogger<FareEnricher> _logger;
    // TODO: Inject IFareService pour récupérer les vrais tarifs depuis Data-Ingestor

    public FareEnricher(ILogger<FareEnricher> logger)
    {
        _logger = logger;
    }

    public async Task EnrichItineraryAsync(Itinerary itinerary, CancellationToken cancellationToken = default)
    {
        decimal totalCost = 0;

        foreach (var leg in itinerary.Legs)
        {
            var cost = await CalculateLegCostAsync(leg, cancellationToken);
            leg.Metrics.Cost = cost;
            totalCost += cost;
        }

        itinerary.Metrics.TotalCost = totalCost;

        _logger.LogDebug(
            "Calculated total cost: {Cost:C} for itinerary {Id}",
            totalCost, itinerary.Id);
    }

    private async Task<decimal> CalculateLegCostAsync(Leg leg, CancellationToken cancellationToken)
    {
        // TODO: Appeler le Data-Ingestor pour récupérer les vrais tarifs
        // Pour l'instant, utiliser des estimations

        await Task.CompletedTask; // Placeholder pour appel async futur

        return leg.Mode switch
        {
            TransportMode.Walk => 0.00m,
            TransportMode.Bike => 0.00m,
            TransportMode.BikeShare => CalculateBikeShareCost(leg.DurationSeconds),
            TransportMode.EBike => 0.00m,
            TransportMode.ScooterShare => CalculateScooterShareCost(leg.DurationSeconds),
            TransportMode.Bus => 1.90m,
            TransportMode.Tram => 1.90m,
            TransportMode.Metro => 1.90m,
            TransportMode.Train => CalculateTrainCost(leg.DistanceMeters),
            TransportMode.RegionalTrain => CalculateTrainCost(leg.DistanceMeters),
            TransportMode.HighSpeedTrain => CalculateHighSpeedTrainCost(leg.DistanceMeters),
            TransportMode.Ferry => 3.00m,
            TransportMode.Car => CalculateCarCost(leg.DistanceMeters),
            TransportMode.Taxi => CalculateTaxiCost(leg.DistanceMeters, leg.DurationSeconds),
            TransportMode.Carpool => CalculateCarpoolCost(leg.DistanceMeters),
            TransportMode.RideShare => CalculateRideShareCost(leg.DistanceMeters),
            _ => 0.00m
        };
    }

    private static decimal CalculateBikeShareCost(int durationSeconds)
    {
        // Example: 1€ unlock + 0.10€/min
        var minutes = (decimal)durationSeconds / 60;
        return 1.00m + (minutes * 0.10m);
    }

    private static decimal CalculateScooterShareCost(int durationSeconds)
    {
        // Example: 1€ unlock + 0.15€/min
        var minutes = (decimal)durationSeconds / 60;
        return 1.00m + (minutes * 0.15m);
    }

    private static decimal CalculateTrainCost(double distanceMeters)
    {
        // Example: 0.15€/km
        var km = (decimal)(distanceMeters / 1000);
        return km * 0.15m;
    }

    private static decimal CalculateHighSpeedTrainCost(double distanceMeters)
    {
        // Example: 0.25€/km
        var km = (decimal)(distanceMeters / 1000);
        return km * 0.25m;
    }

    private static decimal CalculateCarCost(double distanceMeters)
    {
        // Example: fuel cost 0.10€/km + parking
        var km = (decimal)(distanceMeters / 1000);
        return (km * 0.10m) + 2.00m; // + parking
    }

    private static decimal CalculateTaxiCost(double distanceMeters, int durationSeconds)
    {
        // Example: 3€ base + 1€/km + 0.30€/min
        var km = (decimal)(distanceMeters / 1000);
        var minutes = (decimal)durationSeconds / 60;
        return 3.00m + (km * 1.00m) + (minutes * 0.30m);
    }

    private static decimal CalculateCarpoolCost(double distanceMeters)
    {
        // Example: car cost / 2
        return CalculateCarCost(distanceMeters) / 2;
    }

    private static decimal CalculateRideShareCost(double distanceMeters)
    {
        // Example: similar to taxi but slightly cheaper
        var km = (decimal)(distanceMeters / 1000);
        return 2.50m + (km * 0.80m);
    }
}
