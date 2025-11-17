using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Logging;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Services;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Infrastructure.Push;

/// <summary>
/// Service d'envoi de notifications push via Firebase Cloud Messaging
/// </summary>
public class FcmService : IPushNotificationService
{
    private readonly ILogger<FcmService> _logger;
    private readonly FirebaseMessaging _messaging;

    public FcmService(ILogger<FcmService> logger)
    {
        _logger = logger;

        // Initialiser Firebase Admin SDK si pas déjà fait
        if (FirebaseApp.DefaultInstance == null)
        {
            var credential = GoogleCredential.FromFile("firebase-credentials.json");
            FirebaseApp.Create(new AppOptions
            {
                Credential = credential
            });
        }

        _messaging = FirebaseMessaging.DefaultInstance;
    }

    public async Task<PushNotificationResult> SendAsync(Device device, Notification notification, CancellationToken cancellationToken = default)
    {
        try
        {
            var message = BuildMessage(device, notification);
            var messageId = await _messaging.SendAsync(message, cancellationToken);

            _logger.LogInformation("FCM notification sent successfully. MessageId: {MessageId}, Device: {DeviceId}",
                messageId, device.Id);

            return new PushNotificationResult
            {
                IsSuccess = true,
                MessageId = messageId,
                SentAt = DateTime.UtcNow,
                DeviceId = device.Id,
                ShouldRetry = false
            };
        }
        catch (FirebaseMessagingException ex)
        {
            _logger.LogError(ex, "FCM error sending notification to device {DeviceId}. Error code: {ErrorCode}",
                device.Id, ex.MessagingErrorCode);

            var shouldRetry = ex.MessagingErrorCode switch
            {
                MessagingErrorCode.Unavailable => true,
                MessagingErrorCode.Internal => true,
                MessagingErrorCode.QuotaExceeded => false,
                MessagingErrorCode.Unregistered => false,
                MessagingErrorCode.InvalidArgument => false,
                _ => true
            };

            return new PushNotificationResult
            {
                IsSuccess = false,
                ErrorMessage = $"FCM error: {ex.MessagingErrorCode} - {ex.Message}",
                SentAt = DateTime.UtcNow,
                DeviceId = device.Id,
                ShouldRetry = shouldRetry
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error sending notification to device {DeviceId}", device.Id);

            return new PushNotificationResult
            {
                IsSuccess = false,
                ErrorMessage = ex.Message,
                SentAt = DateTime.UtcNow,
                DeviceId = device.Id,
                ShouldRetry = true
            };
        }
    }

    public async Task<List<PushNotificationResult>> SendBatchAsync(List<Device> devices, Notification notification, CancellationToken cancellationToken = default)
    {
        var results = new List<PushNotificationResult>();

        if (devices.Count == 1)
        {
            results.Add(await SendAsync(devices[0], notification, cancellationToken));
            return results;
        }

        try
        {
            // Utiliser multicast pour envoyer à plusieurs devices
            var messages = devices.Select(d => BuildMessage(d, notification)).ToList();

            // FCM multicast supporte jusqu'à 500 tokens à la fois
            const int batchSize = 500;
            for (int i = 0; i < devices.Count; i += batchSize)
            {
                var batch = devices.Skip(i).Take(batchSize).ToList();
                var tokens = batch.Select(d => d.Token).ToList();

                var multicastMessage = BuildMulticastMessage(tokens, notification);
                var response = await _messaging.SendEachForMulticastAsync(multicastMessage, cancellationToken);

                _logger.LogInformation("FCM batch sent. Success: {SuccessCount}, Failure: {FailureCount}",
                    response.SuccessCount, response.FailureCount);

                // Traiter les résultats
                for (int j = 0; j < response.Responses.Count; j++)
                {
                    var sendResponse = response.Responses[j];
                    var device = batch[j];

                    if (sendResponse.IsSuccess)
                    {
                        results.Add(new PushNotificationResult
                        {
                            IsSuccess = true,
                            MessageId = sendResponse.MessageId,
                            SentAt = DateTime.UtcNow,
                            DeviceId = device.Id,
                            ShouldRetry = false
                        });
                    }
                    else
                    {
                        results.Add(new PushNotificationResult
                        {
                            IsSuccess = false,
                            ErrorMessage = sendResponse.Exception?.Message ?? "Unknown error",
                            SentAt = DateTime.UtcNow,
                            DeviceId = device.Id,
                            ShouldRetry = true
                        });
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending batch notifications");

            // En cas d'erreur globale, marquer tous comme échec
            foreach (var device in devices)
            {
                results.Add(new PushNotificationResult
                {
                    IsSuccess = false,
                    ErrorMessage = ex.Message,
                    SentAt = DateTime.UtcNow,
                    DeviceId = device.Id,
                    ShouldRetry = true
                });
            }
        }

        return results;
    }

    public async Task<bool> ValidateTokenAsync(string token, DevicePlatform platform, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        try
        {
            // Tenter un envoi dry-run pour valider le token
            var message = new Message
            {
                Token = token,
                Data = new Dictionary<string, string> { { "test", "validation" } }
            };

            await _messaging.SendAsync(message, dryRun: true, cancellationToken);
            return true;
        }
        catch (FirebaseMessagingException ex) when (ex.MessagingErrorCode == MessagingErrorCode.Unregistered ||
                                                      ex.MessagingErrorCode == MessagingErrorCode.InvalidArgument)
        {
            return false;
        }
        catch
        {
            // En cas d'erreur réseau ou autre, on considère le token comme valide
            return true;
        }
    }

    private Message BuildMessage(Device device, Notification notification)
    {
        var message = new Message
        {
            Token = device.Token,
            Notification = notification.IsSilent ? null : new FirebaseAdmin.Messaging.Notification
            {
                Title = notification.Title,
                Body = notification.Body,
                ImageUrl = notification.ImageUrl
            },
            Data = string.IsNullOrEmpty(notification.Data)
                ? new Dictionary<string, string>()
                : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(notification.Data) ?? new Dictionary<string, string>()
        };

        // Ajouter les métadonnées
        message.Data["notification_id"] = notification.Id.ToString();
        message.Data["type"] = notification.Type.ToString();
        if (!string.IsNullOrEmpty(notification.ActionUrl))
            message.Data["action_url"] = notification.ActionUrl;

        // Configuration spécifique par plateforme
        if (device.Platform == DevicePlatform.Android)
        {
            message.Android = new AndroidConfig
            {
                Priority = notification.Priority == Priority.Urgent ? AndroidMessagePriority.High : AndroidMessagePriority.Normal,
                Notification = notification.IsSilent ? null : new AndroidNotification
                {
                    Sound = notification.Sound ?? "default",
                    ClickAction = notification.ActionUrl,
                    Priority = notification.Priority >= Priority.High ? NotificationPriority.High : NotificationPriority.Default
                }
            };
        }
        else if (device.Platform == DevicePlatform.iOS)
        {
            message.Apns = new ApnsConfig
            {
                Aps = new Aps
                {
                    Alert = notification.IsSilent ? null : new ApsAlert
                    {
                        Title = notification.Title,
                        Body = notification.Body
                    },
                    Badge = notification.BadgeCount,
                    Sound = notification.Sound ?? "default",
                    ContentAvailable = notification.IsSilent,
                    MutableContent = !string.IsNullOrEmpty(notification.ImageUrl)
                },
                Headers = new Dictionary<string, string>
                {
                    ["apns-priority"] = notification.Priority >= Priority.High ? "10" : "5"
                }
            };
        }
        else if (device.Platform == DevicePlatform.Web)
        {
            message.Webpush = new WebpushConfig
            {
                Notification = notification.IsSilent ? null : new WebpushNotification
                {
                    Title = notification.Title,
                    Body = notification.Body,
                    Icon = notification.ImageUrl
                },
                FcmOptions = new WebpushFcmOptions
                {
                    Link = notification.ActionUrl
                }
            };
        }

        return message;
    }

    private MulticastMessage BuildMulticastMessage(List<string> tokens, Notification notification)
    {
        var message = new MulticastMessage
        {
            Tokens = tokens,
            Notification = notification.IsSilent ? null : new FirebaseAdmin.Messaging.Notification
            {
                Title = notification.Title,
                Body = notification.Body,
                ImageUrl = notification.ImageUrl
            },
            Data = string.IsNullOrEmpty(notification.Data)
                ? new Dictionary<string, string>()
                : System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(notification.Data) ?? new Dictionary<string, string>()
        };

        message.Data["notification_id"] = notification.Id.ToString();
        message.Data["type"] = notification.Type.ToString();
        if (!string.IsNullOrEmpty(notification.ActionUrl))
            message.Data["action_url"] = notification.ActionUrl;

        return message;
    }
}
