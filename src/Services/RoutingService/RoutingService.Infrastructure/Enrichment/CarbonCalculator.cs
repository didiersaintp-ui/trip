using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Infrastructure.Enrichment;

/// <summary>
/// Calcule l'empreinte carbone d'un itinéraire avec facteurs d'ajustement scientifiques
/// Source: ADEME Base Carbone 2024
/// </summary>
public class CarbonCalculator
{
    private readonly ILogger<CarbonCalculator> _logger;

    // Facteurs d'ajustement pour le taux d'occupation moyen
    private static readonly Dictionary<TransportMode, double> OccupancyRates = new()
    {
        // Transport en commun (facteur > 1.0 = meilleur taux de remplissage que la moyenne de base)
        { TransportMode.Bus, 0.85 },              // Bus souvent peu remplis hors heures de pointe
        { TransportMode.BusElectric, 0.85 },
        { TransportMode.BusHybrid, 0.85 },
        { TransportMode.Metro, 1.2 },             // Métro bien rempli en milieu urbain
        { TransportMode.Tram, 1.1 },
        { TransportMode.RegionalRail, 0.75 },     // RER/S-Bahn variable
        { TransportMode.Train, 0.70 },            // TER souvent peu remplis
        { TransportMode.Intercity, 0.80 },        // Intercités
        { TransportMode.HighSpeedTrain, 0.90 },   // TGV bien rempli
        { TransportMode.Ferry, 0.65 },

        // Autres modes (facteur = 1.0 pour données déjà normalisées)
        { TransportMode.Walk, 1.0 },
        { TransportMode.Bike, 1.0 },
        { TransportMode.EBike, 1.0 },
        { TransportMode.Scooter, 1.0 },
        { TransportMode.EScooter, 1.0 },
        { TransportMode.Car, 1.0 },
        { TransportMode.CarElectric, 1.0 },
        { TransportMode.Carpool2, 1.0 },
        { TransportMode.Carpool3, 1.0 },
        { TransportMode.Carpool4, 1.0 },
        { TransportMode.Motorcycle, 1.0 },
        { TransportMode.Plane, 1.0 }
    };

    // Mix électrique par pays (g CO2/kWh)
    // France: 60g (nucléaire + renouvelables), Allemagne: 380g, Europe: 275g
    private const double ElectricityMixFrance = 60.0;
    private const double ElectricityMixEurope = 275.0;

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
            "Calculated carbon footprint: {Carbon:F2}g CO2 for itinerary {Id} " +
            "({CarbonPerKm:F1}g/km over {Distance:F1}km)",
            totalCarbon, itinerary.Id,
            totalCarbon / (itinerary.TotalDistanceMeters / 1000.0),
            itinerary.TotalDistanceMeters / 1000.0);
    }

    private static double CalculateLegCarbon(Leg leg)
    {
        var distanceKm = leg.DistanceMeters / 1000.0;
        var baseEmissionPerKm = leg.Mode.GetCarbonEmissionPerKm();

        // Appliquer le facteur d'ajustement du taux d'occupation
        var occupancyFactor = OccupancyRates.GetValueOrDefault(leg.Mode, 1.0);
        var adjustedEmissionPerKm = baseEmissionPerKm / occupancyFactor;

        // Appliquer un facteur d'affluence si disponible en temps réel
        var crowdingFactor = 1.0;
        if (leg.Transit?.CrowdingLevel.HasValue == true)
        {
            // Si très peu rempli (< 30%), pénalité x1.3
            // Si bien rempli (> 70%), bonus x0.8
            var crowding = leg.Transit.CrowdingLevel.Value / 100.0;
            crowdingFactor = crowding switch
            {
                < 0.3 => 1.3,   // Peu rempli = émissions par personne plus élevées
                > 0.7 => 0.8,   // Bien rempli = émissions par personne plus faibles
                _ => 1.0
            };
        }

        var totalEmission = distanceKm * adjustedEmissionPerKm * crowdingFactor;

        // Ajouter l'amortissement du matériel pour les modes partagés électriques
        var materialAmortization = CalculateMaterialAmortization(leg.Mode, distanceKm);
        totalEmission += materialAmortization;

        return totalEmission;
    }

    /// <summary>
    /// Calcule l'amortissement carbone du matériel (fabrication, transport, recyclage)
    /// </summary>
    private static double CalculateMaterialAmortization(TransportMode mode, double distanceKm)
    {
        // Émissions liées à la fabrication et au cycle de vie du matériel (g CO2/km)
        return mode switch
        {
            TransportMode.EBike => distanceKm * 1.0,           // Amortissement batterie
            TransportMode.EScooter => distanceKm * 3.0,        // Fabrication + repositionnement véhicules
            TransportMode.ScooterShare => distanceKm * 3.0,
            TransportMode.BikeShare => distanceKm * 0.5,       // Fabrication + redistribution
            TransportMode.CarElectric => distanceKm * 5.0,     // Fabrication batterie importante
            _ => 0.0
        };
    }

    /// <summary>
    /// Compare les émissions de cet itinéraire avec une référence (voiture seule)
    /// </summary>
    public static CarbonComparison CompareWithBaseline(Itinerary itinerary)
    {
        var distanceKm = itinerary.TotalDistanceMeters / 1000.0;
        var carEmissions = distanceKm * TransportMode.Car.GetCarbonEmissionPerKm();
        var itineraryEmissions = itinerary.Metrics.TotalCarbonGrams;

        var savingsGrams = carEmissions - itineraryEmissions;
        var savingsPercent = (savingsGrams / carEmissions) * 100.0;

        return new CarbonComparison
        {
            ItineraryEmissions = itineraryEmissions,
            CarEmissions = carEmissions,
            SavingsGrams = savingsGrams,
            SavingsPercent = savingsPercent,
            TreeEquivalent = savingsGrams / 25000.0  // Un arbre absorbe ~25kg CO2/an
        };
    }
}

/// <summary>
/// Résultat de comparaison carbone
/// </summary>
public class CarbonComparison
{
    public double ItineraryEmissions { get; set; }
    public double CarEmissions { get; set; }
    public double SavingsGrams { get; set; }
    public double SavingsPercent { get; set; }
    public double TreeEquivalent { get; set; }
}
