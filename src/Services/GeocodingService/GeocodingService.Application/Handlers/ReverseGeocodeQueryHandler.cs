using AutoMapper;
using GeocodingService.Application.DTOs;
using GeocodingService.Application.Queries;
using GeocodingService.Domain.Services;
using GeocodingService.Domain.ValueObjects;
using MediatR;

namespace GeocodingService.Application.Handlers;

public class ReverseGeocodeQueryHandler : IRequestHandler<ReverseGeocodeQuery, AddressDto?>
{
    private readonly IGeocodingService _geocodingService;
    private readonly IMapper _mapper;

    public ReverseGeocodeQueryHandler(IGeocodingService geocodingService, IMapper mapper)
    {
        _geocodingService = geocodingService;
        _mapper = mapper;
    }

    public async Task<AddressDto?> Handle(ReverseGeocodeQuery request, CancellationToken cancellationToken)
    {
        var coordinates = new Coordinates(request.Latitude, request.Longitude);

        var address = await _geocodingService.ReverseGeocodeAsync(coordinates, cancellationToken);

        return address != null ? _mapper.Map<AddressDto>(address) : null;
    }
}
