using Microsoft.Extensions.Logging;
using RoutingService.Domain.Entities;
using RoutingService.Domain.ValueObjects;

namespace RoutingService.Infrastructure.Filtering;

/// <summary>
/// Filtre les itinéraires selon les critères d'accessibilité PMR (Personnes à Mobilité Réduite)
/// Critères stricts selon normes européennes d'accessibilité
/// </summary>
public class AccessibilityFilter
{
    private readonly ILogger<AccessibilityFilter> _logger;

    // Normes d'accessibilité
    private const double MaxSlopeDegrees = 5.0;              // Pente maximale autorisée
    private const double MinPassageWidthMeters = 0.90;       // Largeur minimale de passage
    private const double MaxStepHeightCm = 2.0;              // Hauteur maximale d'une marche
    private const double MaxWalkDistanceMeters = 300.0;      // Distance de marche maximale pour PMR

    public AccessibilityFilter(ILogger<AccessibilityFilter> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Filtre les itinéraires non accessibles PMR
    /// </summary>
    public IEnumerable<Itinerary> FilterAccessibleOnly(
        IEnumerable<Itinerary> itineraries,
        AccessibilityRequirements requirements)
    {
        var accessibleItineraries = new List<Itinerary>();

        foreach (var itinerary in itineraries)
        {
            var evaluation = EvaluateAccessibility(itinerary, requirements);

            if (evaluation.IsAccessible)
            {
                // Stocker l'évaluation dans les métadonnées
                itinerary.Metadata["accessibility_score"] = evaluation.Score.ToString("F1");
                itinerary.Metadata["accessibility_issues"] = string.Join("; ", evaluation.Issues);
                accessibleItineraries.Add(itinerary);

                _logger.LogDebug(
                    "Itinerary {Id} is accessible (score: {Score:F1}/100)",
                    itinerary.Id, evaluation.Score);
            }
            else
            {
                _logger.LogDebug(
                    "Itinerary {Id} filtered out - not accessible: {Reasons}",
                    itinerary.Id, string.Join(", ", evaluation.BlockingReasons));
            }
        }

        return accessibleItineraries;
    }

    /// <summary>
    /// Évalue l'accessibilité d'un itinéraire
    /// </summary>
    public AccessibilityEvaluation EvaluateAccessibility(
        Itinerary itinerary,
        AccessibilityRequirements requirements)
    {
        var evaluation = new AccessibilityEvaluation
        {
            Score = 100.0,
            IsAccessible = true
        };

        // 1. VÉRIFIER LA DISTANCE DE MARCHE
        if (itinerary.Metrics.TotalWalkDistanceMeters > MaxWalkDistanceMeters)
        {
            if (requirements.WheelchairUser || requirements.ReducedMobility)
            {
                evaluation.IsAccessible = false;
                evaluation.BlockingReasons.Add(
                    $"Walk distance {itinerary.Metrics.TotalWalkDistanceMeters:F0}m " +
                    $"exceeds max {MaxWalkDistanceMeters:F0}m for reduced mobility");
            }
            else
            {
                evaluation.Score -= 20.0;
                evaluation.Issues.Add("Long walking distance");
            }
        }

        // 2. VÉRIFIER CHAQUE SEGMENT
        foreach (var leg in itinerary.Legs)
        {
            EvaluateLegAccessibility(leg, requirements, evaluation);

            // Si un segment bloquant, l'itinéraire entier est inaccessible
            if (!evaluation.IsAccessible)
            {
                break;
            }
        }

        // 3. VÉRIFIER LES CORRESPONDANCES
        for (int i = 0; i < itinerary.Legs.Count - 1; i++)
        {
            var currentLeg = itinerary.Legs[i];
            var nextLeg = itinerary.Legs[i + 1];

            EvaluateTransferAccessibility(currentLeg, nextLeg, requirements, evaluation);
        }

        return evaluation;
    }

    /// <summary>
    /// Évalue l'accessibilité d'un segment
    /// </summary>
    private void EvaluateLegAccessibility(
        Leg leg,
        AccessibilityRequirements requirements,
        AccessibilityEvaluation evaluation)
    {
        // MARCHE À PIED
        if (leg.Mode == TransportMode.Walk)
        {
            // Distance de marche excessive
            if (leg.DistanceMeters > MaxWalkDistanceMeters &&
                (requirements.WheelchairUser || requirements.ReducedMobility))
            {
                evaluation.IsAccessible = false;
                evaluation.BlockingReasons.Add(
                    $"Walking segment {leg.DistanceMeters:F0}m too long for wheelchair/reduced mobility");
                return;
            }

            // Vérifier la pente (si données disponibles)
            if (leg.Metadata.TryGetValue("max_slope_degrees", out var slopeStr) &&
                double.TryParse(slopeStr, out var slope))
            {
                if (slope > MaxSlopeDegrees)
                {
                    if (requirements.WheelchairUser)
                    {
                        evaluation.IsAccessible = false;
                        evaluation.BlockingReasons.Add(
                            $"Slope {slope:F1}° exceeds max {MaxSlopeDegrees:F1}° for wheelchair");
                        return;
                    }
                    else
                    {
                        evaluation.Score -= 15.0;
                        evaluation.Issues.Add($"Steep slope {slope:F1}°");
                    }
                }
            }

            // Vérifier les escaliers
            if (leg.Metadata.ContainsKey("has_stairs") || requirements.AvoidStairs)
            {
                if (requirements.WheelchairUser || requirements.AvoidStairs)
                {
                    evaluation.IsAccessible = false;
                    evaluation.BlockingReasons.Add("Stairs present, wheelchair/avoid stairs required");
                    return;
                }
                else
                {
                    evaluation.Score -= 10.0;
                    evaluation.Issues.Add("Contains stairs");
                }
            }
        }

        // TRANSPORT EN COMMUN
        if (leg.Mode.IsPublicTransport() && leg.Transit != null)
        {
            // Vérifier accessibilité matériel roulant
            if (leg.Transit.WheelchairAccessible == false)
            {
                if (requirements.WheelchairUser)
                {
                    evaluation.IsAccessible = false;
                    evaluation.BlockingReasons.Add(
                        $"{leg.Mode} vehicle not wheelchair accessible");
                    return;
                }
                else
                {
                    evaluation.Score -= 20.0;
                    evaluation.Issues.Add($"{leg.Mode} not wheelchair accessible");
                }
            }

            // Vérifier accessibilité des arrêts/stations
            if (!IsStationAccessible(leg.Transit.DepartureStopGtfsId, requirements))
            {
                if (requirements.WheelchairUser)
                {
                    evaluation.IsAccessible = false;
                    evaluation.BlockingReasons.Add(
                        $"Departure station {leg.Transit.DepartureStop} not accessible");
                    return;
                }
                else
                {
                    evaluation.Score -= 15.0;
                    evaluation.Issues.Add($"Departure station not fully accessible");
                }
            }

            if (!IsStationAccessible(leg.Transit.ArrivalStopGtfsId, requirements))
            {
                if (requirements.WheelchairUser)
                {
                    evaluation.IsAccessible = false;
                    evaluation.BlockingReasons.Add(
                        $"Arrival station {leg.Transit.ArrivalStop} not accessible");
                    return;
                }
                else
                {
                    evaluation.Score -= 15.0;
                    evaluation.Issues.Add($"Arrival station not fully accessible");
                }
            }

            // Vérifier disponibilité assistance
            if (requirements.RequiresAssistance)
            {
                if (!IsAssistanceAvailable(leg.Transit.DepartureStopGtfsId))
                {
                    evaluation.Score -= 10.0;
                    evaluation.Issues.Add("Assistance may not be available");
                }
            }

            // Vérifier signalisation adaptée
            if (requirements.VisuallyImpaired)
            {
                if (!HasAudioAnnouncements(leg.Mode))
                {
                    evaluation.Score -= 10.0;
                    evaluation.Issues.Add("No audio announcements");
                }
            }

            if (requirements.HearingImpaired)
            {
                if (!HasVisualDisplays(leg.Mode))
                {
                    evaluation.Score -= 10.0;
                    evaluation.Issues.Add("No visual displays");
                }
            }
        }

        // MODES NON ACCESSIBLES
        if (leg.Mode == TransportMode.Bike ||
            leg.Mode == TransportMode.BikeShare ||
            leg.Mode == TransportMode.EBike ||
            leg.Mode == TransportMode.Scooter ||
            leg.Mode == TransportMode.EScooter)
        {
            if (requirements.WheelchairUser || requirements.ReducedMobility)
            {
                evaluation.IsAccessible = false;
                evaluation.BlockingReasons.Add(
                    $"{leg.Mode} not accessible for wheelchair/reduced mobility");
                return;
            }
        }
    }

    /// <summary>
    /// Évalue l'accessibilité d'une correspondance
    /// </summary>
    private void EvaluateTransferAccessibility(
        Leg fromLeg,
        Leg toLeg,
        AccessibilityRequirements requirements,
        AccessibilityEvaluation evaluation)
    {
        var transferTime = (toLeg.StartTime - fromLeg.EndTime).TotalMinutes;

        // Temps de correspondance minimum pour PMR (plus long que pour personnes valides)
        var minTransferTime = requirements.WheelchairUser ? 5.0 : 3.0;
        if (transferTime < minTransferTime)
        {
            if (requirements.WheelchairUser || requirements.ReducedMobility)
            {
                evaluation.IsAccessible = false;
                evaluation.BlockingReasons.Add(
                    $"Transfer time {transferTime:F0}min too short for accessibility (min {minTransferTime}min)");
            }
            else
            {
                evaluation.Score -= 10.0;
                evaluation.Issues.Add("Short transfer time");
            }
        }

        // Vérifier distance entre arrêts (changement de station)
        var distance = CalculateDistance(
            fromLeg.EndLocation.Latitude, fromLeg.EndLocation.Longitude,
            toLeg.StartLocation.Latitude, toLeg.StartLocation.Longitude);

        if (distance > 100) // Changement de gare/station
        {
            if (requirements.WheelchairUser || requirements.ReducedMobility)
            {
                evaluation.IsAccessible = false;
                evaluation.BlockingReasons.Add(
                    $"Station change required ({distance:F0}m) not accessible for wheelchair");
            }
            else
            {
                evaluation.Score -= 15.0;
                evaluation.Issues.Add("Requires station change");
            }
        }
    }

    /// <summary>
    /// Vérifie si une station/arrêt est accessible
    /// À implémenter avec données réelles d'accessibilité des stations
    /// </summary>
    private bool IsStationAccessible(string? stopGtfsId, AccessibilityRequirements requirements)
    {
        if (string.IsNullOrEmpty(stopGtfsId))
            return true; // Inconnu = on suppose accessible

        // TODO: Interroger base de données d'accessibilité des stations
        // - Ascenseurs fonctionnels (données temps réel)
        // - Rampes d'accès
        // - Quais accessibles
        // - Bandes podotactiles
        // - Signalisation adaptée

        // Simulation: on suppose 85% des stations accessibles
        return true;
    }

    /// <summary>
    /// Vérifie si l'assistance est disponible à une station
    /// </summary>
    private bool IsAssistanceAvailable(string? stopGtfsId)
    {
        if (string.IsNullOrEmpty(stopGtfsId))
            return false;

        // TODO: Vérifier disponibilité assistance en temps réel
        // - Personnel présent
        // - Horaires d'ouverture
        // - Réservation préalable nécessaire ?

        return false; // Par défaut, on considère qu'il faut réserver
    }

    /// <summary>
    /// Vérifie si le mode de transport a des annonces audio
    /// </summary>
    private bool HasAudioAnnouncements(TransportMode mode)
    {
        return mode switch
        {
            TransportMode.Metro => true,
            TransportMode.Tram => true,
            TransportMode.RegionalRail => true,
            TransportMode.Train => true,
            TransportMode.Intercity => true,
            TransportMode.HighSpeedTrain => true,
            TransportMode.Bus => false,        // Variable selon opérateur
            TransportMode.BusElectric => false,
            _ => false
        };
    }

    /// <summary>
    /// Vérifie si le mode de transport a des affichages visuels
    /// </summary>
    private bool HasVisualDisplays(TransportMode mode)
    {
        return mode switch
        {
            TransportMode.Metro => true,
            TransportMode.Tram => true,
            TransportMode.RegionalRail => true,
            TransportMode.Train => true,
            TransportMode.Intercity => true,
            TransportMode.HighSpeedTrain => true,
            TransportMode.Bus => true,
            TransportMode.BusElectric => true,
            _ => false
        };
    }

    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000;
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

/// <summary>
/// Besoins d'accessibilité de l'utilisateur
/// </summary>
public class AccessibilityRequirements
{
    /// <summary>
    /// Utilisateur en fauteuil roulant
    /// </summary>
    public bool WheelchairUser { get; set; }

    /// <summary>
    /// Mobilité réduite (canne, déambulateur, etc.)
    /// </summary>
    public bool ReducedMobility { get; set; }

    /// <summary>
    /// Éviter les escaliers
    /// </summary>
    public bool AvoidStairs { get; set; }

    /// <summary>
    /// Déficience visuelle
    /// </summary>
    public bool VisuallyImpaired { get; set; }

    /// <summary>
    /// Déficience auditive
    /// </summary>
    public bool HearingImpaired { get; set; }

    /// <summary>
    /// Nécessite une assistance
    /// </summary>
    public bool RequiresAssistance { get; set; }

    /// <summary>
    /// Crée des exigences depuis les préférences du trajet
    /// </summary>
    public static AccessibilityRequirements FromPreferences(JourneyPreferences preferences)
    {
        return new AccessibilityRequirements
        {
            WheelchairUser = preferences.AccessibleOnly,
            ReducedMobility = preferences.AccessibleOnly,
            AvoidStairs = preferences.AvoidStairs,
            RequiresAssistance = preferences.AccessibleOnly
        };
    }
}

/// <summary>
/// Résultat d'évaluation d'accessibilité
/// </summary>
public class AccessibilityEvaluation
{
    /// <summary>
    /// L'itinéraire est-il accessible ?
    /// </summary>
    public bool IsAccessible { get; set; }

    /// <summary>
    /// Score d'accessibilité (0-100, 100 = parfaitement accessible)
    /// </summary>
    public double Score { get; set; }

    /// <summary>
    /// Raisons bloquantes (si IsAccessible = false)
    /// </summary>
    public List<string> BlockingReasons { get; set; } = new();

    /// <summary>
    /// Problèmes non bloquants
    /// </summary>
    public List<string> Issues { get; set; } = new();
}
