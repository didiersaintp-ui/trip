using MediatR;

namespace NotificationService.Application.Queries;

/// <summary>
/// Query pour récupérer les statistiques de notifications
/// </summary>
public class GetNotificationStatsQuery : IRequest<NotificationStatsDto>
{
    public Guid UserId { get; set; }
}

public class NotificationStatsDto
{
    public int TotalNotifications { get; set; }
    public int UnreadNotifications { get; set; }
    public int ClickedNotifications { get; set; }
    public double ClickRate { get; set; }
    public Dictionary<string, int> NotificationsByType { get; set; } = new();
}
