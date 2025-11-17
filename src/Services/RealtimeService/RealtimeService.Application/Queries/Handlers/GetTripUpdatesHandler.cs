using AutoMapper;
using MediatR;
using RealtimeService.Application.DTOs;
using RealtimeService.Domain.Repositories;

namespace RealtimeService.Application.Queries.Handlers;

public class GetTripUpdatesHandler : IRequestHandler<GetTripUpdatesQuery, IEnumerable<TripUpdateDto>>
{
    private readonly IRealtimeRepository _repository;
    private readonly IMapper _mapper;

    public GetTripUpdatesHandler(IRealtimeRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<IEnumerable<TripUpdateDto>> Handle(GetTripUpdatesQuery request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(request.TripId))
        {
            var tripUpdate = await _repository.GetTripUpdateAsync(request.TripId, cancellationToken);
            return tripUpdate != null ? new[] { _mapper.Map<TripUpdateDto>(tripUpdate) } : Array.Empty<TripUpdateDto>();
        }

        if (!string.IsNullOrEmpty(request.RouteId))
        {
            var tripUpdates = await _repository.GetTripUpdatesByRouteAsync(request.RouteId, cancellationToken);
            var filtered = tripUpdates;

            if (request.DirectionId.HasValue)
            {
                filtered = filtered.Where(t => t.DirectionId == request.DirectionId.Value);
            }

            if (request.OnlyActive)
            {
                filtered = filtered.Where(t => t.ScheduleRelationship != "CANCELED");
            }

            return _mapper.Map<IEnumerable<TripUpdateDto>>(filtered);
        }

        var allTripUpdates = await _repository.GetActiveTripUpdatesAsync(cancellationToken);
        return _mapper.Map<IEnumerable<TripUpdateDto>>(allTripUpdates);
    }
}

public class GetTripUpdateByIdHandler : IRequestHandler<GetTripUpdateByIdQuery, TripUpdateDto?>
{
    private readonly IRealtimeRepository _repository;
    private readonly IMapper _mapper;

    public GetTripUpdateByIdHandler(IRealtimeRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<TripUpdateDto?> Handle(GetTripUpdateByIdQuery request, CancellationToken cancellationToken)
    {
        var tripUpdate = await _repository.GetTripUpdateAsync(request.TripId, cancellationToken);
        return tripUpdate != null ? _mapper.Map<TripUpdateDto>(tripUpdate) : null;
    }
}
