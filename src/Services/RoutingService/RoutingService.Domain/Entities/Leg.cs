using RoutingService.Domain.ValueObjects;

namespace RoutingService.Domain.Entities;

/// <summary>
/// Représente un segment d'itinéraire utilisant un seul mode de transport
/// </summary>
public class Leg
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ItineraryId { get; set; }
    public int SequenceNumber { get; set; }

    /// <summary>
    /// Mode de transport utilisé pour ce segment
    /// </summary>
    public TransportMode Mode { get; set; }

    /// <summary>
    /// Point de départ
    /// </summary>
    public required Location StartLocation { get; set; }

    /// <summary>
    /// Point d'arrivée
    /// </summary>
    public required Location EndLocation { get; set; }

    /// <summary>
    /// Heure de départ
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Heure d'arrivée
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Durée en secondes
    /// </summary>
    public int DurationSeconds { get; set; }

    /// <summary>
    /// Distance en mètres
    /// </summary>
    public double DistanceMeters { get; set; }

    /// <summary>
    /// Liste des étapes de navigation
    /// </summary>
    public List<Step> Steps { get; set; } = new();

    // Informations spécifiques au transport public
    public TransitInfo? Transit { get; set; }

    // Métriques enrichies
    public LegMetrics Metrics { get; set; } = new();
}

/// <summary>
/// Informations sur le transport public
/// </summary>
public class TransitInfo
{
    /// <summary>
    /// Nom de la ligne (ex: "12", "A", "TER 56")
    /// </summary>
    public required string LineName { get; set; }

    /// <summary>
    /// Numéro court de la ligne
    /// </summary>
    public string? LineShortName { get; set; }

    /// <summary>
    /// Couleur de la ligne (hex)
    /// </summary>
    public string? LineColor { get; set; }

    /// <summary>
    /// Identifiant GTFS de la ligne
    /// </summary>
    public string? LineGtfsId { get; set; }

    /// <summary>
    /// Nom de l'arrêt de départ
    /// </summary>
    public required string DepartureStop { get; set; }

    /// <summary>
    /// Nom de l'arrêt d'arrivée
    /// </summary>
    public required string ArrivalStop { get; set; }

    /// <summary>
    /// Identifiant GTFS de l'arrêt de départ
    /// </summary>
    public string? DepartureStopGtfsId { get; set; }

    /// <summary>
    /// Identifiant GTFS de l'arrêt d'arrivée
    /// </summary>
    public string? ArrivalStopGtfsId { get; set; }

    /// <summary>
    /// Direction/Destination affichée
    /// </summary>
    public string? Headsign { get; set; }

    /// <summary>
    /// Nombre d'arrêts entre départ et arrivée
    /// </summary>
    public int NumberOfStops { get; set; }

    /// <summary>
    /// Retard en temps réel (en secondes, peut être négatif si en avance)
    /// </summary>
    public int? RealtimeDelay { get; set; }

    /// <summary>
    /// Indique si le véhicule est accessible PMR
    /// </summary>
    public bool? WheelchairAccessible { get; set; }

    /// <summary>
    /// Niveau d'affluence estimé (0-100)
    /// </summary>
    public int? CrowdingLevel { get; set; }
}

/// <summary>
/// Métriques calculées pour un segment
/// </summary>
public class LegMetrics
{
    /// <summary>
    /// Coût estimé en euros
    /// </summary>
    public decimal Cost { get; set; }

    /// <summary>
    /// Émission de CO2 en grammes
    /// </summary>
    public double CarbonGrams { get; set; }

    /// <summary>
    /// Calories brûlées
    /// </summary>
    public double CaloriesBurned { get; set; }

    /// <summary>
    /// Score de confort (0-100, 100 = très confortable)
    /// </summary>
    public double ComfortScore { get; set; }
}
