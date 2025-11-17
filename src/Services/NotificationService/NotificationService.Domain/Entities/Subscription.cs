namespace NotificationService.Domain.Entities;

/// <summary>
/// Abonnement d'un utilisateur à des notifications spécifiques
/// </summary>
public class Subscription
{
    public Guid Id { get; set; }

    /// <summary>
    /// ID de l'utilisateur abonné
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Type d'abonnement
    /// </summary>
    public SubscriptionType Type { get; set; }

    /// <summary>
    /// ID de la ressource concernée (ligne, zone, trajet, etc.)
    /// </summary>
    public string ResourceId { get; set; } = string.Empty;

    /// <summary>
    /// Nom de la ressource (pour affichage)
    /// </summary>
    public string ResourceName { get; set; } = string.Empty;

    /// <summary>
    /// Métadonnées de l'abonnement (JSON)
    /// </summary>
    public string? Metadata { get; set; }

    /// <summary>
    /// Actif ou non
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Date de création de l'abonnement
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Date de dernière modification
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Date d'expiration (optionnel)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Filtres de notification pour cet abonnement
    /// </summary>
    public SubscriptionFilters Filters { get; set; } = new();
}

/// <summary>
/// Type d'abonnement
/// </summary>
public enum SubscriptionType
{
    /// <summary>
    /// Abonnement à une ligne de transport
    /// </summary>
    TransitLine = 1,

    /// <summary>
    /// Abonnement à une station
    /// </summary>
    Station = 2,

    /// <summary>
    /// Abonnement à une zone géographique
    /// </summary>
    GeoZone = 3,

    /// <summary>
    /// Abonnement à un trajet favori
    /// </summary>
    FavoriteRoute = 4,

    /// <summary>
    /// Abonnement à un opérateur
    /// </summary>
    Operator = 5,

    /// <summary>
    /// Abonnement à un type de véhicule
    /// </summary>
    VehicleType = 6
}

/// <summary>
/// Filtres de notifications pour un abonnement
/// </summary>
public class SubscriptionFilters
{
    /// <summary>
    /// Recevoir les alertes de perturbation
    /// </summary>
    public bool ReceiveDisruptionAlerts { get; set; } = true;

    /// <summary>
    /// Recevoir les alertes de retard
    /// </summary>
    public bool ReceiveDelayAlerts { get; set; } = true;

    /// <summary>
    /// Seuil minimum de retard en minutes (ne notifier que si retard >= seuil)
    /// </summary>
    public int MinDelayThresholdMinutes { get; set; } = 5;

    /// <summary>
    /// Recevoir les notifications de changement d'horaire
    /// </summary>
    public bool ReceiveScheduleChanges { get; set; } = true;

    /// <summary>
    /// Recevoir les travaux programmés
    /// </summary>
    public bool ReceivePlannedWorks { get; set; } = false;

    /// <summary>
    /// Jours de la semaine actifs (1=Lundi, 7=Dimanche, vide=tous les jours)
    /// </summary>
    public List<int> ActiveDaysOfWeek { get; set; } = new();

    /// <summary>
    /// Heure de début de réception (ex: 7 pour 7h00, null=toujours)
    /// </summary>
    public int? ActiveHoursStart { get; set; }

    /// <summary>
    /// Heure de fin de réception (ex: 20 pour 20h00, null=toujours)
    /// </summary>
    public int? ActiveHoursEnd { get; set; }
}
