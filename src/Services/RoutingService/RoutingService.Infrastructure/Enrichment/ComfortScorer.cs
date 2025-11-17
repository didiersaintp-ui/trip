using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Infrastructure.Enrichment;

/// <summary>
/// Calcule un score de confort pour un itinéraire (0-100)
/// Score de base: 100
/// Facteurs: correspondances, temps d'attente, marche, affluence, accessibilité, horaires, météo
/// </summary>
public class ComfortScorer
{
    private readonly ILogger<ComfortScorer> _logger;

    // Pénalités pour correspondances
    private const double TransferPenalty = 8.0;
    private const double RiskyTransferPenalty = 15.0;      // < 3 minutes
    private const double LongWaitPenalty = 5.0;             // > 15 minutes
    private const double StationChangePenalty = 12.0;       // Changement de gare/station

    // Pénalités pour temps d'attente
    private const double InitialWaitThresholdMinutes = 10.0;
    private const double InitialWaitPenaltyPer5Min = 1.0;

    // Pénalités pour marche
    private const double WalkThresholdMeters = 500.0;
    private const double WalkPenaltyPer100m = 1.0;

    // Pénalités pour affluence
    private const double HighCrowdingPenalty = 10.0;        // 75-90%
    private const double VeryHighCrowdingPenalty = 20.0;    // > 90%
    private const double SaturatedPenalty = 35.0;           // 100%

    // Pénalités pour accessibilité
    private const double NoElevatorPMRPenalty = 50.0;       // Escaliers obligatoires pour PMR
    private const double StairsPenalty = 5.0;                // Escaliers pour personnes valides

    // Pénalités pour retards
    private const double DelayPenaltyPer5Min = 2.0;

    // Pénalités horaires
    private const double NightTimePenalty = 5.0;            // 22h-6h

    // Bonus
    private const double WifiBonus = 5.0;
    private const double PowerOutletBonus = 5.0;
    private const double GuaranteedSeatBonus = 10.0;
    private const double AirConditioningBonus = 3.0;
    private const double FullAccessibilityBonus = 5.0;

    public ComfortScorer(ILogger<ComfortScorer> logger)
    {
        _logger = logger;
    }

    public void EnrichItinerary(Itinerary itinerary, JourneyPreferences? preferences = null)
    {
        double comfortScore = 100.0;
        var penalties = new List<string>();
        var bonuses = new List<string>();

        // 1. CORRESPONDANCES
        if (itinerary.NumberOfTransfers > 0)
        {
            comfortScore -= itinerary.NumberOfTransfers * TransferPenalty;
            penalties.Add($"{itinerary.NumberOfTransfers} transfers (-{itinerary.NumberOfTransfers * TransferPenalty}pts)");

            // Analyser chaque correspondance
            for (int i = 0; i < itinerary.Legs.Count - 1; i++)
            {
                var currentLeg = itinerary.Legs[i];
                var nextLeg = itinerary.Legs[i + 1];
                var transferTime = (nextLeg.StartTime - currentLeg.EndTime).TotalMinutes;

                // Correspondance risquée (< 3 min)
                if (transferTime < 3)
                {
                    comfortScore -= RiskyTransferPenalty;
                    penalties.Add($"Risky transfer {transferTime:F0}min (-{RiskyTransferPenalty}pts)");
                }
                // Longue attente (> 15 min)
                else if (transferTime > 15)
                {
                    comfortScore -= LongWaitPenalty;
                    penalties.Add($"Long wait {transferTime:F0}min (-{LongWaitPenalty}pts)");
                }

                // Changement de station/gare (différentes localisations)
                var distance = CalculateDistance(
                    currentLeg.EndLocation.Latitude, currentLeg.EndLocation.Longitude,
                    nextLeg.StartLocation.Latitude, nextLeg.StartLocation.Longitude);
                if (distance > 100) // Plus de 100m entre les arrêts
                {
                    comfortScore -= StationChangePenalty;
                    penalties.Add($"Station change {distance:F0}m (-{StationChangePenalty}pts)");
                }
            }
        }

        // 2. TEMPS D'ATTENTE INITIAL
        var firstLeg = itinerary.Legs.FirstOrDefault();
        if (firstLeg != null)
        {
            var initialWaitMinutes = (firstLeg.StartTime - itinerary.DepartureTime).TotalMinutes;
            if (initialWaitMinutes > InitialWaitThresholdMinutes)
            {
                var excessMinutes = initialWaitMinutes - InitialWaitThresholdMinutes;
                var penalty = (excessMinutes / 5.0) * InitialWaitPenaltyPer5Min;
                comfortScore -= penalty;
                penalties.Add($"Initial wait {initialWaitMinutes:F0}min (-{penalty:F1}pts)");
            }
        }

        // 3. DISTANCE DE MARCHE
        if (itinerary.Metrics.TotalWalkDistanceMeters > WalkThresholdMeters)
        {
            var excessMeters = itinerary.Metrics.TotalWalkDistanceMeters - WalkThresholdMeters;
            var penalty = (excessMeters / 100.0) * WalkPenaltyPer100m;
            comfortScore -= penalty;
            penalties.Add($"Long walk {itinerary.Metrics.TotalWalkDistanceMeters:F0}m (-{penalty:F1}pts)");
        }

        // 4. AFFLUENCE GLOBALE (moyenne)
        var legsWithCrowding = itinerary.Legs
            .Where(l => l.Transit?.CrowdingLevel.HasValue == true)
            .ToList();
        if (legsWithCrowding.Any())
        {
            var avgCrowding = legsWithCrowding.Average(l => l.Transit!.CrowdingLevel!.Value);
            if (avgCrowding >= 100)
            {
                comfortScore -= SaturatedPenalty;
                penalties.Add($"Saturated ({avgCrowding:F0}%) (-{SaturatedPenalty}pts)");
            }
            else if (avgCrowding >= 90)
            {
                comfortScore -= VeryHighCrowdingPenalty;
                penalties.Add($"Very crowded ({avgCrowding:F0}%) (-{VeryHighCrowdingPenalty}pts)");
            }
            else if (avgCrowding >= 75)
            {
                comfortScore -= HighCrowdingPenalty;
                penalties.Add($"Crowded ({avgCrowding:F0}%) (-{HighCrowdingPenalty}pts)");
            }
        }

        // 5. ACCESSIBILITÉ PMR
        if (preferences?.AccessibleOnly == true || preferences?.AvoidStairs == true)
        {
            var hasInaccessibleLeg = itinerary.Legs.Any(l =>
                l.Transit?.WheelchairAccessible == false);
            if (hasInaccessibleLeg)
            {
                comfortScore -= NoElevatorPMRPenalty;
                penalties.Add($"Not wheelchair accessible (-{NoElevatorPMRPenalty}pts)");
            }
        }

        // 6. RETARDS EN TEMPS RÉEL
        var totalDelayMinutes = itinerary.Legs
            .Where(l => l.Transit?.RealtimeDelay.HasValue == true)
            .Sum(l => l.Transit!.RealtimeDelay!.Value / 60.0);
        if (totalDelayMinutes > 0)
        {
            var penalty = (totalDelayMinutes / 5.0) * DelayPenaltyPer5Min;
            comfortScore -= penalty;
            penalties.Add($"Delays {totalDelayMinutes:F0}min (-{penalty:F1}pts)");
        }

        // 7. HORAIRE DE NUIT
        var departureHour = itinerary.DepartureTime.Hour;
        if (departureHour >= 22 || departureHour < 6)
        {
            comfortScore -= NightTimePenalty;
            penalties.Add($"Night travel (-{NightTimePenalty}pts)");
        }

        // 8. BONUS (simulés - à intégrer avec données réelles)
        // Note: Ces bonus seraient idéalement basés sur des données de l'API transport
        var hasLongDistanceTrain = itinerary.Legs.Any(l =>
            l.Mode == TransportMode.HighSpeedTrain ||
            l.Mode == TransportMode.Intercity);
        if (hasLongDistanceTrain)
        {
            // TGV/Intercités ont souvent WiFi, prises, etc.
            comfortScore += WifiBonus;
            comfortScore += PowerOutletBonus;
            comfortScore += GuaranteedSeatBonus;
            bonuses.Add($"High-speed train amenities (+{WifiBonus + PowerOutletBonus + GuaranteedSeatBonus}pts)");
        }

        var hasMetroOrTram = itinerary.Legs.Any(l =>
            l.Mode == TransportMode.Metro ||
            l.Mode == TransportMode.Tram);
        if (hasMetroOrTram)
        {
            comfortScore += AirConditioningBonus;
            bonuses.Add($"Air conditioning (+{AirConditioningBonus}pts)");
        }

        var allAccessible = itinerary.Legs
            .Where(l => l.Transit != null)
            .All(l => l.Transit!.WheelchairAccessible == true);
        if (allAccessible && itinerary.Legs.Any(l => l.Transit != null))
        {
            comfortScore += FullAccessibilityBonus;
            bonuses.Add($"Fully accessible (+{FullAccessibilityBonus}pts)");
        }

        // Calculer le score de confort par leg
        foreach (var leg in itinerary.Legs)
        {
            leg.Metrics.ComfortScore = CalculateLegComfort(leg);
        }

        // Clamp entre 0 et 100
        comfortScore = Math.Max(0, Math.Min(100, comfortScore));
        itinerary.Metrics.ComfortScore = comfortScore;

        _logger.LogDebug(
            "Calculated comfort score: {Score:F1}/100 for itinerary {Id}\n" +
            "Penalties: {Penalties}\n" +
            "Bonuses: {Bonuses}",
            comfortScore, itinerary.Id,
            string.Join(", ", penalties),
            string.Join(", ", bonuses));
    }

    private static double CalculateLegComfort(Leg leg)
    {
        double score = 75.0; // Score de base neutre

        // Bonus par mode de transport (confort intrinsèque)
        score += leg.Mode switch
        {
            TransportMode.HighSpeedTrain => 20.0,       // TGV très confortable
            TransportMode.Intercity => 15.0,             // Intercités confortable
            TransportMode.Train => 10.0,                 // TER correct
            TransportMode.Metro => 8.0,                  // Métro acceptable
            TransportMode.Tram => 10.0,                  // Tramway agréable
            TransportMode.RegionalRail => 8.0,           // RER acceptable
            TransportMode.Bus => 5.0,                    // Bus variable
            TransportMode.BusElectric => 7.0,            // Bus électrique plus silencieux
            TransportMode.Ferry => 12.0,                 // Ferry agréable
            TransportMode.Walk => -2.0,                  // Marche fatigante
            TransportMode.Bike => -3.0,                  // Vélo effort
            TransportMode.EBike => 0.0,                  // Vélo électrique neutre
            _ => 0.0
        };

        // Pénalité pour longue marche
        if (leg.Mode == TransportMode.Walk && leg.DistanceMeters > 500)
        {
            score -= (leg.DistanceMeters - 500) / 100.0;
        }

        // Pénalité/Bonus pour affluence
        if (leg.Transit?.CrowdingLevel.HasValue == true)
        {
            var crowding = leg.Transit.CrowdingLevel.Value;
            score -= crowding switch
            {
                >= 100 => 40.0,  // Saturé
                >= 90 => 25.0,   // Très bondé
                >= 75 => 15.0,   // Bondé
                >= 50 => 5.0,    // Moyennement rempli
                < 30 => 0.0,     // Peu rempli (pas de pénalité)
                _ => 0.0
            };
        }

        // Bonus pour accessibilité
        if (leg.Transit?.WheelchairAccessible == true)
        {
            score += 5.0;
        }

        // Pénalité pour retard
        if (leg.Transit?.RealtimeDelay.HasValue == true && leg.Transit.RealtimeDelay.Value > 0)
        {
            var delayMinutes = leg.Transit.RealtimeDelay.Value / 60.0;
            score -= delayMinutes / 2.0;  // -0.5 point par minute de retard
        }

        return Math.Max(0, Math.Min(100, score));
    }

    /// <summary>
    /// Calcule la distance entre deux points géographiques (formule de Haversine)
    /// </summary>
    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000; // Rayon de la Terre en mètres
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
}
