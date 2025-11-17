using MediatR;
using NotificationService.Application.DTOs;

namespace NotificationService.Application.Queries;

/// <summary>
/// Query pour récupérer une notification par ID
/// </summary>
public class GetNotificationQuery : IRequest<NotificationDto?>
{
    public Guid NotificationId { get; set; }
    public Guid UserId { get; set; }
}
