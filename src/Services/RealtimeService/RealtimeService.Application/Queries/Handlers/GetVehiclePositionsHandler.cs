using AutoMapper;
using MediatR;
using RealtimeService.Application.DTOs;
using RealtimeService.Domain.Repositories;

namespace RealtimeService.Application.Queries.Handlers;

public class GetVehiclePositionsHandler : IRequestHandler<GetVehiclePositionsQuery, IEnumerable<VehiclePositionDto>>
{
    private readonly IRealtimeRepository _repository;
    private readonly IMapper _mapper;

    public GetVehiclePositionsHandler(IRealtimeRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<IEnumerable<VehiclePositionDto>> Handle(GetVehiclePositionsQuery request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(request.VehicleId))
        {
            var vehiclePosition = await _repository.GetVehiclePositionAsync(request.VehicleId, cancellationToken);
            return vehiclePosition != null ? new[] { _mapper.Map<VehiclePositionDto>(vehiclePosition) } : Array.Empty<VehiclePositionDto>();
        }

        if (request.Bounds != null)
        {
            var positions = await _repository.GetVehiclePositionsInBoundsAsync(
                request.Bounds.MinLatitude,
                request.Bounds.MinLongitude,
                request.Bounds.MaxLatitude,
                request.Bounds.MaxLongitude,
                cancellationToken);
            return _mapper.Map<IEnumerable<VehiclePositionDto>>(positions);
        }

        if (!string.IsNullOrEmpty(request.RouteId))
        {
            var positions = await _repository.GetVehiclePositionsByRouteAsync(request.RouteId, cancellationToken);
            var filtered = positions;

            if (!string.IsNullOrEmpty(request.TripId))
            {
                filtered = filtered.Where(v => v.TripId == request.TripId);
            }

            return _mapper.Map<IEnumerable<VehiclePositionDto>>(filtered);
        }

        var allPositions = await _repository.GetActiveVehiclePositionsAsync(cancellationToken);
        return _mapper.Map<IEnumerable<VehiclePositionDto>>(allPositions);
    }
}

public class GetVehiclePositionByIdHandler : IRequestHandler<GetVehiclePositionByIdQuery, VehiclePositionDto?>
{
    private readonly IRealtimeRepository _repository;
    private readonly IMapper _mapper;

    public GetVehiclePositionByIdHandler(IRealtimeRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<VehiclePositionDto?> Handle(GetVehiclePositionByIdQuery request, CancellationToken cancellationToken)
    {
        var vehiclePosition = await _repository.GetVehiclePositionAsync(request.VehicleId, cancellationToken);
        return vehiclePosition != null ? _mapper.Map<VehiclePositionDto>(vehiclePosition) : null;
    }
}
