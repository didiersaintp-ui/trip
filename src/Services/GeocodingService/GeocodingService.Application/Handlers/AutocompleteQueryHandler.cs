using AutoMapper;
using GeocodingService.Application.DTOs;
using GeocodingService.Application.Queries;
using GeocodingService.Domain.Services;
using GeocodingService.Domain.ValueObjects;
using MediatR;

namespace GeocodingService.Application.Handlers;

public class AutocompleteQueryHandler : IRequestHandler<AutocompleteQuery, IEnumerable<AddressDto>>
{
    private readonly IGeocodingService _geocodingService;
    private readonly IMapper _mapper;

    public AutocompleteQueryHandler(IGeocodingService geocodingService, IMapper mapper)
    {
        _geocodingService = geocodingService;
        _mapper = mapper;
    }

    public async Task<IEnumerable<AddressDto>> Handle(AutocompleteQuery request, CancellationToken cancellationToken)
    {
        Coordinates? proximity = null;
        if (request.Proximity != null)
        {
            proximity = new Coordinates(request.Proximity.Latitude, request.Proximity.Longitude);
        }

        var addresses = await _geocodingService.AutocompleteAsync(
            request.Query,
            request.Limit,
            proximity,
            cancellationToken);

        return _mapper.Map<IEnumerable<AddressDto>>(addresses);
    }
}
