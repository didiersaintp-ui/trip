using MediatR;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Commands;
using NotificationService.Domain.Entities;
using NotificationService.Domain.Repositories;
using NotificationService.Domain.ValueObjects;
using System.Text.Json;

namespace NotificationService.Application.Handlers;

/// <summary>
/// Handler pour envoyer des notifications en masse
/// </summary>
public class SendBulkNotificationCommandHandler : IRequestHandler<SendBulkNotificationCommand, SendBulkNotificationResult>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ILogger<SendBulkNotificationCommandHandler> _logger;

    public SendBulkNotificationCommandHandler(
        INotificationRepository notificationRepository,
        ILogger<SendBulkNotificationCommandHandler> logger)
    {
        _notificationRepository = notificationRepository;
        _logger = logger;
    }

    public async Task<SendBulkNotificationResult> Handle(SendBulkNotificationCommand request, CancellationToken cancellationToken)
    {
        var result = new SendBulkNotificationResult
        {
            TotalUsers = request.UserIds.Count
        };

        try
        {
            var notifications = new List<Notification>();

            foreach (var userId in request.UserIds)
            {
                var notification = new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Type = request.Type,
                    Priority = request.Priority,
                    Title = request.Title,
                    Body = request.Body,
                    Data = request.Data != null ? JsonSerializer.Serialize(request.Data) : null,
                    ImageUrl = request.ImageUrl,
                    ActionUrl = request.ActionUrl,
                    Language = request.Language,
                    IsSilent = request.IsSilent,
                    CampaignId = request.CampaignId,
                    Tags = request.Tags ?? new List<string>(),
                    ExpiresAt = request.ExpiresAt,
                    Status = NotificationStatus.Pending,
                    CreatedAt = DateTime.UtcNow,
                    RetryCount = 0
                };

                notifications.Add(notification);
            }

            await _notificationRepository.AddRangeAsync(notifications, cancellationToken);
            await _notificationRepository.SaveChangesAsync(cancellationToken);

            result.NotificationsCreated = notifications.Count;
            result.SuccessCount = notifications.Count;

            _logger.LogInformation("Bulk notification created for {UserCount} users, campaign {CampaignId}",
                request.UserIds.Count, request.CampaignId);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating bulk notifications for campaign {CampaignId}", request.CampaignId);
            result.Errors.Add(ex.Message);
            result.FailureCount = result.TotalUsers - result.SuccessCount;
            return result;
        }
    }
}
