using AutoMapper;
using GeocodingService.Application.DTOs;
using GeocodingService.Application.Queries;
using GeocodingService.Domain.Services;
using GeocodingService.Domain.ValueObjects;
using MediatR;

namespace GeocodingService.Application.Handlers;

public class SearchPlacesQueryHandler : IRequestHandler<SearchPlacesQuery, IEnumerable<PlaceDto>>
{
    private readonly IGeocodingService _geocodingService;
    private readonly IMapper _mapper;

    public SearchPlacesQueryHandler(IGeocodingService geocodingService, IMapper mapper)
    {
        _geocodingService = geocodingService;
        _mapper = mapper;
    }

    public async Task<IEnumerable<PlaceDto>> Handle(SearchPlacesQuery request, CancellationToken cancellationToken)
    {
        BoundingBox? boundingBox = null;
        if (request.BoundingBox != null)
        {
            boundingBox = BoundingBox.FromArray(request.BoundingBox.ToArray());
        }

        var places = await _geocodingService.SearchPlacesAsync(
            request.Query,
            request.Category,
            boundingBox,
            request.Limit,
            cancellationToken);

        return _mapper.Map<IEnumerable<PlaceDto>>(places);
    }
}
