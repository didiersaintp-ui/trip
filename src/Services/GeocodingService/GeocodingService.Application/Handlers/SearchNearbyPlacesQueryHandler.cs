using AutoMapper;
using GeocodingService.Application.DTOs;
using GeocodingService.Application.Queries;
using GeocodingService.Domain.Services;
using GeocodingService.Domain.ValueObjects;
using MediatR;

namespace GeocodingService.Application.Handlers;

public class SearchNearbyPlacesQueryHandler : IRequestHandler<SearchNearbyPlacesQuery, IEnumerable<PlaceDto>>
{
    private readonly IGeocodingService _geocodingService;
    private readonly IMapper _mapper;

    public SearchNearbyPlacesQueryHandler(IGeocodingService geocodingService, IMapper mapper)
    {
        _geocodingService = geocodingService;
        _mapper = mapper;
    }

    public async Task<IEnumerable<PlaceDto>> Handle(SearchNearbyPlacesQuery request, CancellationToken cancellationToken)
    {
        var coordinates = new Coordinates(request.Latitude, request.Longitude);

        var places = await _geocodingService.SearchNearbyPlacesAsync(
            coordinates,
            request.RadiusMeters,
            request.Category,
            request.Limit,
            cancellationToken);

        return _mapper.Map<IEnumerable<PlaceDto>>(places);
    }
}
