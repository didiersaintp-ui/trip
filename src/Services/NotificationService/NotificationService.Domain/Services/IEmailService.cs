using NotificationService.Domain.Entities;

namespace NotificationService.Domain.Services;

/// <summary>
/// Service pour l'envoi d'emails
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Envoie un email de notification
    /// </summary>
    Task<EmailResult> SendNotificationEmailAsync(string toEmail, Notification notification, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envoie un email personnalisé
    /// </summary>
    Task<EmailResult> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true, CancellationToken cancellationToken = default);

    /// <summary>
    /// Envoie un email avec template
    /// </summary>
    Task<EmailResult> SendTemplatedEmailAsync(string toEmail, string templateName, Dictionary<string, string> parameters, CancellationToken cancellationToken = default);
}

/// <summary>
/// Résultat d'envoi d'email
/// </summary>
public class EmailResult
{
    public bool IsSuccess { get; set; }
    public string? MessageId { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime SentAt { get; set; }
}
