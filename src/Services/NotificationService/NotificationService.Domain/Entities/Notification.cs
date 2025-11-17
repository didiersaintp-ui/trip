using NotificationService.Domain.ValueObjects;

namespace NotificationService.Domain.Entities;

/// <summary>
/// Notification envoyée à un utilisateur (Aggregate Root)
/// </summary>
public class Notification
{
    public Guid Id { get; set; }

    /// <summary>
    /// ID de l'utilisateur destinataire
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// ID du device (optionnel, null = tous les devices de l'utilisateur)
    /// </summary>
    public Guid? DeviceId { get; set; }

    /// <summary>
    /// Type de notification
    /// </summary>
    public NotificationType Type { get; set; }

    /// <summary>
    /// Priorité
    /// </summary>
    public Priority Priority { get; set; }

    /// <summary>
    /// Titre de la notification
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Corps du message
    /// </summary>
    public string Body { get; set; } = string.Empty;

    /// <summary>
    /// Données additionnelles (JSON)
    /// </summary>
    public string? Data { get; set; }

    /// <summary>
    /// URL de l'image (optionnel)
    /// </summary>
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Action à effectuer au clic (deep link)
    /// </summary>
    public string? ActionUrl { get; set; }

    /// <summary>
    /// Statut de la notification
    /// </summary>
    public NotificationStatus Status { get; set; }

    /// <summary>
    /// Message d'erreur en cas d'échec
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Nombre de tentatives d'envoi
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// Date de création
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Date d'envoi effectif
    /// </summary>
    public DateTime? SentAt { get; set; }

    /// <summary>
    /// Date de délivrance
    /// </summary>
    public DateTime? DeliveredAt { get; set; }

    /// <summary>
    /// Date de clic
    /// </summary>
    public DateTime? ClickedAt { get; set; }

    /// <summary>
    /// Date d'expiration (après laquelle on n'envoie plus)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// ID externe du provider (FCM message ID, etc.)
    /// </summary>
    public string? ExternalId { get; set; }

    /// <summary>
    /// Langue de la notification (ISO 639-1)
    /// </summary>
    public string Language { get; set; } = "fr";

    /// <summary>
    /// Indique si c'est une notification silencieuse (data-only)
    /// </summary>
    public bool IsSilent { get; set; }

    /// <summary>
    /// Badge count pour iOS
    /// </summary>
    public int? BadgeCount { get; set; }

    /// <summary>
    /// Son personnalisé
    /// </summary>
    public string? Sound { get; set; }

    /// <summary>
    /// ID de la campagne (pour regroupement/analytics)
    /// </summary>
    public string? CampaignId { get; set; }

    /// <summary>
    /// Tags pour filtrage/recherche
    /// </summary>
    public List<string> Tags { get; set; } = new();
}
