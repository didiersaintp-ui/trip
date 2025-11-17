using NotificationService.Domain.ValueObjects;

namespace NotificationService.Domain.Entities;

/// <summary>
/// Device d'un utilisateur pour recevoir les notifications push
/// </summary>
public class Device
{
    public Guid Id { get; set; }

    /// <summary>
    /// ID de l'utilisateur propriétaire
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Token FCM/APNS pour les push notifications
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Plateforme du device
    /// </summary>
    public DevicePlatform Platform { get; set; }

    /// <summary>
    /// Modèle du device (ex: "iPhone 14 Pro", "Samsung Galaxy S23")
    /// </summary>
    public string? DeviceModel { get; set; }

    /// <summary>
    /// Version de l'OS (ex: "iOS 17.2", "Android 14")
    /// </summary>
    public string? OsVersion { get; set; }

    /// <summary>
    /// Version de l'application
    /// </summary>
    public string? AppVersion { get; set; }

    /// <summary>
    /// Langue préférée du device (ISO 639-1)
    /// </summary>
    public string Language { get; set; } = "fr";

    /// <summary>
    /// Timezone du device (ex: "Europe/Paris")
    /// </summary>
    public string? Timezone { get; set; }

    /// <summary>
    /// Indique si les notifications sont activées
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Date d'enregistrement du device
    /// </summary>
    public DateTime RegisteredAt { get; set; }

    /// <summary>
    /// Dernière activité du device
    /// </summary>
    public DateTime LastActiveAt { get; set; }

    /// <summary>
    /// Préférences de notifications par type
    /// </summary>
    public DevicePreferences Preferences { get; set; } = new();

    /// <summary>
    /// Métadonnées additionnelles (JSON)
    /// </summary>
    public string? Metadata { get; set; }
}

/// <summary>
/// Préférences de notifications pour un device
/// </summary>
public class DevicePreferences
{
    /// <summary>
    /// Activer les alertes
    /// </summary>
    public bool EnableAlerts { get; set; } = true;

    /// <summary>
    /// Activer les rappels
    /// </summary>
    public bool EnableReminders { get; set; } = true;

    /// <summary>
    /// Activer les promotions
    /// </summary>
    public bool EnablePromotions { get; set; } = true;

    /// <summary>
    /// Activer les updates
    /// </summary>
    public bool EnableUpdates { get; set; } = true;

    /// <summary>
    /// Activer les confirmations
    /// </summary>
    public bool EnableConfirmations { get; set; } = true;

    /// <summary>
    /// Activer les alertes de retard
    /// </summary>
    public bool EnableDelayAlerts { get; set; } = true;

    /// <summary>
    /// Recevoir notifications par email également
    /// </summary>
    public bool EnableEmailNotifications { get; set; } = false;

    /// <summary>
    /// Heure de début des quiet hours (ex: 22 pour 22h00)
    /// </summary>
    public int? QuietHoursStart { get; set; }

    /// <summary>
    /// Heure de fin des quiet hours (ex: 8 pour 8h00)
    /// </summary>
    public int? QuietHoursEnd { get; set; }

    /// <summary>
    /// Envoyer les notifications urgentes pendant quiet hours
    /// </summary>
    public bool AllowUrgentDuringQuietHours { get; set; } = true;
}
