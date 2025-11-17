using AutoMapper;
using MediatR;
using NotificationService.Application.DTOs;
using NotificationService.Application.Queries;
using NotificationService.Domain.Repositories;

namespace NotificationService.Application.Handlers;

public class GetNotificationQueryHandler : IRequestHandler<GetNotificationQuery, NotificationDto?>
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IMapper _mapper;

    public GetNotificationQueryHandler(
        INotificationRepository notificationRepository,
        IMapper mapper)
    {
        _notificationRepository = notificationRepository;
        _mapper = mapper;
    }

    public async Task<NotificationDto?> Handle(GetNotificationQuery request, CancellationToken cancellationToken)
    {
        var notification = await _notificationRepository.GetByIdAsync(request.NotificationId, cancellationToken);

        // Vérifier que la notification appartient à l'utilisateur
        if (notification == null || notification.UserId != request.UserId)
        {
            return null;
        }

        return _mapper.Map<NotificationDto>(notification);
    }
}
