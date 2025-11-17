using RoutingService.Domain.ValueObjects;

namespace RoutingService.Domain.Entities;

/// <summary>
/// Représente une instruction de navigation (ex: "Tourner à gauche", "Prendre le bus 12")
/// </summary>
public class Step
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid LegId { get; set; }
    public int SequenceNumber { get; set; }

    /// <summary>
    /// Instruction textuelle (ex: "Marcher 200m vers le nord")
    /// </summary>
    public required string Instruction { get; set; }

    /// <summary>
    /// Distance de cette étape en mètres
    /// </summary>
    public double DistanceMeters { get; set; }

    /// <summary>
    /// Durée estimée en secondes
    /// </summary>
    public int DurationSeconds { get; set; }

    /// <summary>
    /// Coordonnées de départ
    /// </summary>
    public required Location StartLocation { get; set; }

    /// <summary>
    /// Coordonnées d'arrivée
    /// </summary>
    public required Location EndLocation { get; set; }

    /// <summary>
    /// Polyline encodée du tracé (format Google Polyline)
    /// </summary>
    public string? EncodedPolyline { get; set; }

    /// <summary>
    /// Type de manœuvre (ex: "turn-left", "depart", "arrive")
    /// </summary>
    public string? ManeuverType { get; set; }

    /// <summary>
    /// Nom de la rue/voie
    /// </summary>
    public string? StreetName { get; set; }
}
