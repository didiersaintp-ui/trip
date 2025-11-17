using MediatR;
using NotificationService.Application.DTOs;

namespace NotificationService.Application.Queries;

/// <summary>
/// Query pour récupérer les notifications d'un utilisateur
/// </summary>
public class GetUserNotificationsQuery : IRequest<List<NotificationDto>>
{
    public Guid UserId { get; set; }
    public int Skip { get; set; } = 0;
    public int Take { get; set; } = 50;
}
