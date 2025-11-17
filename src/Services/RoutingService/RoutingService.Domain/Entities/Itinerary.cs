using RoutingService.Domain.ValueObjects;

namespace RoutingService.Domain.Entities;

/// <summary>
/// Représente un itinéraire complet de A à B, composé de plusieurs segments (Legs)
/// </summary>
public class Itinerary
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Point de départ
    /// </summary>
    public required Location Origin { get; set; }

    /// <summary>
    /// Point d'arrivée
    /// </summary>
    public required Location Destination { get; set; }

    /// <summary>
    /// Heure de départ
    /// </summary>
    public DateTime DepartureTime { get; set; }

    /// <summary>
    /// Heure d'arrivée
    /// </summary>
    public DateTime ArrivalTime { get; set; }

    /// <summary>
    /// Durée totale en secondes
    /// </summary>
    public int TotalDurationSeconds { get; set; }

    /// <summary>
    /// Distance totale en mètres
    /// </summary>
    public double TotalDistanceMeters { get; set; }

    /// <summary>
    /// Nombre de correspondances
    /// </summary>
    public int NumberOfTransfers { get; set; }

    /// <summary>
    /// Liste des segments composant l'itinéraire
    /// </summary>
    public List<Leg> Legs { get; set; } = new();

    /// <summary>
    /// Profil d'optimisation utilisé
    /// </summary>
    public OptimizationProfile Profile { get; set; }

    /// <summary>
    /// Métriques globales de l'itinéraire
    /// </summary>
    public ItineraryMetrics Metrics { get; set; } = new();

    /// <summary>
    /// Score multi-critères (0-100, plus élevé = meilleur)
    /// </summary>
    public double OverallScore { get; set; }

    /// <summary>
    /// Date de création de l'itinéraire
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Identifiant de l'utilisateur ayant demandé l'itinéraire (optionnel)
    /// </summary>
    public string? UserId { get; set; }

    /// <summary>
    /// Métadonnées additionnelles
    /// </summary>
    public Dictionary<string, string> Metadata { get; set; } = new();
}

/// <summary>
/// Métriques globales de l'itinéraire
/// </summary>
public class ItineraryMetrics
{
    /// <summary>
    /// Coût total en euros
    /// </summary>
    public decimal TotalCost { get; set; }

    /// <summary>
    /// Émission totale de CO2 en grammes
    /// </summary>
    public double TotalCarbonGrams { get; set; }

    /// <summary>
    /// Calories totales brûlées
    /// </summary>
    public double TotalCaloriesBurned { get; set; }

    /// <summary>
    /// Score de confort global (0-100)
    /// </summary>
    public double ComfortScore { get; set; }

    /// <summary>
    /// Distance de marche totale en mètres
    /// </summary>
    public double TotalWalkDistanceMeters { get; set; }

    /// <summary>
    /// Durée de marche totale en secondes
    /// </summary>
    public int TotalWalkDurationSeconds { get; set; }

    /// <summary>
    /// Temps d'attente total (correspondances) en secondes
    /// </summary>
    public int TotalWaitingTimeSeconds { get; set; }

    /// <summary>
    /// Score détaillé par critère
    /// </summary>
    public CriteriaScores DetailedScores { get; set; } = new();
}

/// <summary>
/// Scores normalisés par critère (0-100)
/// </summary>
public class CriteriaScores
{
    public double TimeScore { get; set; }
    public double CostScore { get; set; }
    public double CarbonScore { get; set; }
    public double ComfortScore { get; set; }
    public double CaloriesScore { get; set; }
}
