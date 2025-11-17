using NotificationService.Domain.ValueObjects;

namespace NotificationService.Application.Templates;

/// <summary>
/// Templates de notifications localisés
/// </summary>
public static class NotificationTemplates
{
    /// <summary>
    /// Obtient un template de notification
    /// </summary>
    public static NotificationTemplate GetTemplate(NotificationType type, string language = "fr")
    {
        return type switch
        {
            NotificationType.Alert => GetAlertTemplate(language),
            NotificationType.DelayAlert => GetDelayAlertTemplate(language),
            NotificationType.Reminder => GetReminderTemplate(language),
            NotificationType.Confirmation => GetConfirmationTemplate(language),
            NotificationType.Promotion => GetPromotionTemplate(language),
            NotificationType.Update => GetUpdateTemplate(language),
            _ => GetDefaultTemplate(language)
        };
    }

    private static NotificationTemplate GetAlertTemplate(string language)
    {
        return language switch
        {
            "fr" => new NotificationTemplate
            {
                TitleFormat = "🚨 Alerte: {0}",
                BodyFormat = "{0}",
                Sound = "alert.mp3"
            },
            "en" => new NotificationTemplate
            {
                TitleFormat = "🚨 Alert: {0}",
                BodyFormat = "{0}",
                Sound = "alert.mp3"
            },
            _ => GetAlertTemplate("fr")
        };
    }

    private static NotificationTemplate GetDelayAlertTemplate(string language)
    {
        return language switch
        {
            "fr" => new NotificationTemplate
            {
                TitleFormat = "⏰ Retard détecté",
                BodyFormat = "{0} - Retard estimé: {1} minutes",
                Sound = "alert.mp3"
            },
            "en" => new NotificationTemplate
            {
                TitleFormat = "⏰ Delay detected",
                BodyFormat = "{0} - Estimated delay: {1} minutes",
                Sound = "alert.mp3"
            },
            _ => GetDelayAlertTemplate("fr")
        };
    }

    private static NotificationTemplate GetReminderTemplate(string language)
    {
        return language switch
        {
            "fr" => new NotificationTemplate
            {
                TitleFormat = "🔔 Rappel",
                BodyFormat = "{0}",
                Sound = "reminder.mp3"
            },
            "en" => new NotificationTemplate
            {
                TitleFormat = "🔔 Reminder",
                BodyFormat = "{0}",
                Sound = "reminder.mp3"
            },
            _ => GetReminderTemplate("fr")
        };
    }

    private static NotificationTemplate GetConfirmationTemplate(string language)
    {
        return language switch
        {
            "fr" => new NotificationTemplate
            {
                TitleFormat = "✅ {0}",
                BodyFormat = "{0}",
                Sound = "confirmation.mp3"
            },
            "en" => new NotificationTemplate
            {
                TitleFormat = "✅ {0}",
                BodyFormat = "{0}",
                Sound = "confirmation.mp3"
            },
            _ => GetConfirmationTemplate("fr")
        };
    }

    private static NotificationTemplate GetPromotionTemplate(string language)
    {
        return language switch
        {
            "fr" => new NotificationTemplate
            {
                TitleFormat = "🎁 {0}",
                BodyFormat = "{0}",
                Sound = "default"
            },
            "en" => new NotificationTemplate
            {
                TitleFormat = "🎁 {0}",
                BodyFormat = "{0}",
                Sound = "default"
            },
            _ => GetPromotionTemplate("fr")
        };
    }

    private static NotificationTemplate GetUpdateTemplate(string language)
    {
        return language switch
        {
            "fr" => new NotificationTemplate
            {
                TitleFormat = "ℹ️ Mise à jour",
                BodyFormat = "{0}",
                Sound = "default"
            },
            "en" => new NotificationTemplate
            {
                TitleFormat = "ℹ️ Update",
                BodyFormat = "{0}",
                Sound = "default"
            },
            _ => GetUpdateTemplate("fr")
        };
    }

    private static NotificationTemplate GetDefaultTemplate(string language)
    {
        return new NotificationTemplate
        {
            TitleFormat = "{0}",
            BodyFormat = "{0}",
            Sound = "default"
        };
    }
}

public class NotificationTemplate
{
    public string TitleFormat { get; set; } = string.Empty;
    public string BodyFormat { get; set; } = string.Empty;
    public string Sound { get; set; } = "default";
}
