namespace NotificationService.Domain.ValueObjects;

/// <summary>
/// Types de notifications supportés
/// </summary>
public enum NotificationType
{
    /// <summary>
    /// Alerte de perturbation (ligne, station, incident)
    /// </summary>
    Alert = 1,

    /// <summary>
    /// Rappel (départ imminent, réservation à venir)
    /// </summary>
    Reminder = 2,

    /// <summary>
    /// Promotion ou offre commerciale
    /// </summary>
    Promotion = 3,

    /// <summary>
    /// Mise à jour (nouvelles fonctionnalités, modifications de service)
    /// </summary>
    Update = 4,

    /// <summary>
    /// Confirmation (réservation confirmée, paiement effectué)
    /// </summary>
    Confirmation = 5,

    /// <summary>
    /// Alerte de retard en temps réel
    /// </summary>
    DelayAlert = 6,

    /// <summary>
    /// Notification système
    /// </summary>
    System = 7
}
