using MediatR;
using NotificationService.Application.DTOs;

namespace NotificationService.Application.Queries;

/// <summary>
/// Query pour récupérer les devices d'un utilisateur
/// </summary>
public class GetUserDevicesQuery : IRequest<List<DeviceDto>>
{
    public Guid UserId { get; set; }
}
