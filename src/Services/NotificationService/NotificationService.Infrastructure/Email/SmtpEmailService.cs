using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Services;

namespace NotificationService.Infrastructure.Email;

/// <summary>
/// Service d'envoi d'emails via SMTP
/// </summary>
public class SmtpEmailService : IEmailService
{
    private readonly ILogger<SmtpEmailService> _logger;
    private readonly IConfiguration _configuration;

    public SmtpEmailService(ILogger<SmtpEmailService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<EmailResult> SendNotificationEmailAsync(string toEmail, Notification notification, CancellationToken cancellationToken = default)
    {
        var subject = notification.Title;
        var body = BuildNotificationEmailBody(notification);

        return await SendEmailAsync(toEmail, subject, body, isHtml: true, cancellationToken);
    }

    public async Task<EmailResult> SendEmailAsync(string toEmail, string subject, string body, bool isHtml = true, CancellationToken cancellationToken = default)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(
                _configuration["Email:FromName"] ?? "MaaS Notifications",
                _configuration["Email:FromAddress"] ?? "noreply@maas.fr"));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder();
            if (isHtml)
                bodyBuilder.HtmlBody = body;
            else
                bodyBuilder.TextBody = body;

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();

            // Configuration SMTP
            var host = _configuration["Email:SmtpHost"] ?? "localhost";
            var port = int.Parse(_configuration["Email:SmtpPort"] ?? "587");
            var useSsl = bool.Parse(_configuration["Email:UseSsl"] ?? "true");
            var username = _configuration["Email:Username"];
            var password = _configuration["Email:Password"];

            await client.ConnectAsync(host, port, useSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None, cancellationToken);

            if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
            {
                await client.AuthenticateAsync(username, password, cancellationToken);
            }

            var messageId = await client.SendAsync(message, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Email sent successfully to {Email}. Subject: {Subject}", toEmail, subject);

            return new EmailResult
            {
                IsSuccess = true,
                MessageId = messageId,
                SentAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending email to {Email}", toEmail);

            return new EmailResult
            {
                IsSuccess = false,
                ErrorMessage = ex.Message,
                SentAt = DateTime.UtcNow
            };
        }
    }

    public async Task<EmailResult> SendTemplatedEmailAsync(string toEmail, string templateName, Dictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        var template = EmailTemplateLoader.LoadTemplate(templateName);
        if (template == null)
        {
            return new EmailResult
            {
                IsSuccess = false,
                ErrorMessage = $"Template '{templateName}' not found",
                SentAt = DateTime.UtcNow
            };
        }

        var subject = ReplaceParameters(template.Subject, parameters);
        var body = ReplaceParameters(template.Body, parameters);

        return await SendEmailAsync(toEmail, subject, body, isHtml: true, cancellationToken);
    }

    private string BuildNotificationEmailBody(Notification notification)
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background-color: #0066cc; color: white; padding: 20px; text-align: center; }}
        .content {{ background-color: #f9f9f9; padding: 20px; margin-top: 20px; }}
        .footer {{ text-align: center; margin-top: 20px; font-size: 12px; color: #666; }}
        .button {{ display: inline-block; padding: 10px 20px; background-color: #0066cc; color: white; text-decoration: none; border-radius: 5px; margin-top: 15px; }}
        img {{ max-width: 100%; height: auto; }}
    </style>
</head>
<body>
    <div class=""container"">
        <div class=""header"">
            <h1>{notification.Title}</h1>
        </div>
        <div class=""content"">
            {(string.IsNullOrEmpty(notification.ImageUrl) ? "" : $"<img src=\"{notification.ImageUrl}\" alt=\"Notification image\"/>")}
            <p>{notification.Body}</p>
            {(string.IsNullOrEmpty(notification.ActionUrl) ? "" : $"<a href=\"{notification.ActionUrl}\" class=\"button\">Voir plus</a>")}
        </div>
        <div class=""footer"">
            <p>Vous recevez cet email car vous êtes abonné aux notifications MaaS.</p>
            <p><small>Type: {notification.Type} | {notification.CreatedAt:dd/MM/yyyy HH:mm}</small></p>
        </div>
    </div>
</body>
</html>";
    }

    private string ReplaceParameters(string template, Dictionary<string, string> parameters)
    {
        var result = template;
        foreach (var param in parameters)
        {
            result = result.Replace($"{{{{{param.Key}}}}}", param.Value);
        }
        return result;
    }
}

/// <summary>
/// Chargeur de templates d'emails
/// </summary>
public static class EmailTemplateLoader
{
    public static EmailTemplate? LoadTemplate(string templateName)
    {
        // Charger depuis un fichier ou une base de données
        // Pour l'instant, templates en dur
        return templateName.ToLower() switch
        {
            "welcome" => new EmailTemplate
            {
                Subject = "Bienvenue sur MaaS !",
                Body = "<h1>Bienvenue {{userName}} !</h1><p>Merci de vous être inscrit...</p>"
            },
            "booking_confirmation" => new EmailTemplate
            {
                Subject = "Confirmation de réservation",
                Body = "<h1>Réservation confirmée</h1><p>Votre réservation {{bookingId}} est confirmée...</p>"
            },
            _ => null
        };
    }
}

public class EmailTemplate
{
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}
