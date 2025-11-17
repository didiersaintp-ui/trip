using MediatR;
using NotificationService.Application.Queries;
using NotificationService.Domain.Repositories;

namespace NotificationService.Application.Handlers;

public class GetNotificationStatsQueryHandler : IRequestHandler<GetNotificationStatsQuery, NotificationStatsDto>
{
    private readonly INotificationRepository _notificationRepository;

    public GetNotificationStatsQueryHandler(INotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    public async Task<NotificationStatsDto> Handle(GetNotificationStatsQuery request, CancellationToken cancellationToken)
    {
        var notifications = await _notificationRepository.GetByUserIdAsync(request.UserId, 0, 1000, cancellationToken);

        var stats = new NotificationStatsDto
        {
            TotalNotifications = notifications.Count,
            UnreadNotifications = notifications.Count(n => n.ClickedAt == null),
            ClickedNotifications = notifications.Count(n => n.ClickedAt != null),
            NotificationsByType = notifications
                .GroupBy(n => n.Type.ToString())
                .ToDictionary(g => g.Key, g => g.Count())
        };

        if (stats.TotalNotifications > 0)
        {
            stats.ClickRate = (double)stats.ClickedNotifications / stats.TotalNotifications * 100;
        }

        return stats;
    }
}
