using AutoMapper;
using MediatR;
using Microsoft.Extensions.Logging;
using RoutingService.Application.DTOs;
using RoutingService.Application.Queries;

namespace RoutingService.Application.Handlers;

public class GetItineraryQueryHandler : IRequestHandler<GetItineraryQuery, ItineraryDto?>
{
    private readonly IItineraryRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<GetItineraryQueryHandler> _logger;

    public GetItineraryQueryHandler(
        IItineraryRepository repository,
        IMapper mapper,
        ILogger<GetItineraryQueryHandler> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ItineraryDto?> Handle(
        GetItineraryQuery request,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Retrieving itinerary {ItineraryId}", request.ItineraryId);

        var itinerary = await _repository.GetByIdAsync(request.ItineraryId, cancellationToken);

        if (itinerary == null)
        {
            _logger.LogWarning("Itinerary {ItineraryId} not found", request.ItineraryId);
            return null;
        }

        return _mapper.Map<ItineraryDto>(itinerary);
    }
}

/// <summary>
/// Interface du repository (sera implémentée dans Infrastructure)
/// </summary>
public interface IItineraryRepository
{
    Task<RoutingService.Domain.Entities.Itinerary?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<Guid> SaveAsync(
        RoutingService.Domain.Entities.Itinerary itinerary,
        CancellationToken cancellationToken = default);
}
