namespace NotificationService.Domain.ValueObjects;

/// <summary>
/// Statut d'une notification
/// </summary>
public enum NotificationStatus
{
    /// <summary>
    /// En attente d'envoi
    /// </summary>
    Pending = 1,

    /// <summary>
    /// Envoyée au service de notification (FCM/APNS/SMTP)
    /// </summary>
    Sent = 2,

    /// <summary>
    /// Délivrée au device de l'utilisateur
    /// </summary>
    Delivered = 3,

    /// <summary>
    /// Échec d'envoi
    /// </summary>
    Failed = 4,

    /// <summary>
    /// Cliquée/ouverte par l'utilisateur
    /// </summary>
    Clicked = 5,

    /// <summary>
    /// Annulée avant envoi
    /// </summary>
    Cancelled = 6,

    /// <summary>
    /// Expirée (temps de validité dépassé)
    /// </summary>
    Expired = 7
}
