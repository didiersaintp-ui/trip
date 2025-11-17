using MediatR;
using Microsoft.Extensions.Logging;
using NotificationService.Application.Commands;
using NotificationService.Domain.Repositories;
using NotificationService.Domain.ValueObjects;

namespace NotificationService.Application.Handlers;

public class MarkNotificationClickedCommandHandler : IRequestHandler<MarkNotificationClickedCommand, MarkNotificationClickedResult>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ILogger<MarkNotificationClickedCommandHandler> _logger;

    public MarkNotificationClickedCommandHandler(
        INotificationRepository notificationRepository,
        ILogger<MarkNotificationClickedCommandHandler> logger)
    {
        _notificationRepository = notificationRepository;
        _logger = logger;
    }

    public async Task<MarkNotificationClickedResult> Handle(MarkNotificationClickedCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var notification = await _notificationRepository.GetByIdAsync(request.NotificationId, cancellationToken);
            if (notification == null)
            {
                return new MarkNotificationClickedResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Notification not found"
                };
            }

            // Vérifier que la notification appartient bien à l'utilisateur
            if (notification.UserId != request.UserId)
            {
                return new MarkNotificationClickedResult
                {
                    IsSuccess = false,
                    ErrorMessage = "Unauthorized: notification belongs to another user"
                };
            }

            // Marquer comme cliquée si pas déjà fait
            if (notification.ClickedAt == null)
            {
                notification.Status = NotificationStatus.Clicked;
                notification.ClickedAt = DateTime.UtcNow;

                await _notificationRepository.UpdateAsync(notification, cancellationToken);
                await _notificationRepository.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Notification {NotificationId} marked as clicked", request.NotificationId);
            }

            return new MarkNotificationClickedResult
            {
                IsSuccess = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error marking notification {NotificationId} as clicked", request.NotificationId);
            return new MarkNotificationClickedResult
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }
}
