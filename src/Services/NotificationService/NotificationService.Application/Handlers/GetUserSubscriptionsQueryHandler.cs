using AutoMapper;
using MediatR;
using NotificationService.Application.DTOs;
using NotificationService.Application.Queries;
using NotificationService.Domain.Repositories;

namespace NotificationService.Application.Handlers;

public class GetUserSubscriptionsQueryHandler : IRequestHandler<GetUserSubscriptionsQuery, List<SubscriptionDto>>
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IMapper _mapper;

    public GetUserSubscriptionsQueryHandler(
        ISubscriptionRepository subscriptionRepository,
        IMapper mapper)
    {
        _subscriptionRepository = subscriptionRepository;
        _mapper = mapper;
    }

    public async Task<List<SubscriptionDto>> Handle(GetUserSubscriptionsQuery request, CancellationToken cancellationToken)
    {
        var subscriptions = request.ActiveOnly
            ? await _subscriptionRepository.GetActiveByUserIdAsync(request.UserId, cancellationToken)
            : await _subscriptionRepository.GetByUserIdAsync(request.UserId, cancellationToken);

        return _mapper.Map<List<SubscriptionDto>>(subscriptions);
    }
}
