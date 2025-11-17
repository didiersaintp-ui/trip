using MediatR;

namespace NotificationService.Application.Commands;

/// <summary>
/// Commande pour marquer une notification comme cliquée
/// </summary>
public class MarkNotificationClickedCommand : IRequest<MarkNotificationClickedResult>
{
    public Guid NotificationId { get; set; }
    public Guid UserId { get; set; }
}

public class MarkNotificationClickedResult
{
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
}
