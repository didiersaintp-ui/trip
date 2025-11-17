using AutoMapper;
using MediatR;
using RealtimeService.Application.DTOs;
using RealtimeService.Domain.Repositories;

namespace RealtimeService.Application.Queries.Handlers;

public class GetAlertsHandler : IRequestHandler<GetAlertsQuery, IEnumerable<AlertDto>>
{
    private readonly IRealtimeRepository _repository;
    private readonly IMapper _mapper;

    public GetAlertsHandler(IRealtimeRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<IEnumerable<AlertDto>> Handle(GetAlertsQuery request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(request.AlertId))
        {
            var alert = await _repository.GetAlertAsync(request.AlertId, cancellationToken);
            return alert != null ? new[] { _mapper.Map<AlertDto>(alert) } : Array.Empty<AlertDto>();
        }

        IEnumerable<RealtimeService.Domain.Entities.Alert> alerts;

        if (!string.IsNullOrEmpty(request.RouteId))
        {
            alerts = await _repository.GetAlertsByRouteAsync(request.RouteId, cancellationToken);
        }
        else if (!string.IsNullOrEmpty(request.StopId))
        {
            alerts = await _repository.GetAlertsByStopAsync(request.StopId, cancellationToken);
        }
        else
        {
            alerts = await _repository.GetActiveAlertsAsync(cancellationToken);
        }

        var filtered = alerts;

        if (!string.IsNullOrEmpty(request.TripId))
        {
            filtered = filtered.Where(a => a.InformedEntities.Any(e => e.TripId == request.TripId));
        }

        if (!string.IsNullOrEmpty(request.Severity))
        {
            filtered = filtered.Where(a => a.Severity == request.Severity);
        }

        if (request.OnlyActive)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            filtered = filtered.Where(a =>
                a.ActivePeriods.Count == 0 ||
                a.ActivePeriods.Any(p =>
                    (!p.Start.HasValue || p.Start.Value <= now) &&
                    (!p.End.HasValue || p.End.Value >= now)));
        }

        return _mapper.Map<IEnumerable<AlertDto>>(filtered);
    }
}

public class GetAlertByIdHandler : IRequestHandler<GetAlertByIdQuery, AlertDto?>
{
    private readonly IRealtimeRepository _repository;
    private readonly IMapper _mapper;

    public GetAlertByIdHandler(IRealtimeRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<AlertDto?> Handle(GetAlertByIdQuery request, CancellationToken cancellationToken)
    {
        var alert = await _repository.GetAlertAsync(request.AlertId, cancellationToken);
        return alert != null ? _mapper.Map<AlertDto>(alert) : null;
    }
}
