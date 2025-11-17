using AutoMapper;
using GeocodingService.Application.DTOs;
using GeocodingService.Application.Queries;
using GeocodingService.Domain.Services;
using GeocodingService.Domain.ValueObjects;
using MediatR;

namespace GeocodingService.Application.Handlers;

public class SearchAddressQueryHandler : IRequestHandler<SearchAddressQuery, IEnumerable<AddressDto>>
{
    private readonly IGeocodingService _geocodingService;
    private readonly IMapper _mapper;

    public SearchAddressQueryHandler(IGeocodingService geocodingService, IMapper mapper)
    {
        _geocodingService = geocodingService;
        _mapper = mapper;
    }

    public async Task<IEnumerable<AddressDto>> Handle(SearchAddressQuery request, CancellationToken cancellationToken)
    {
        BoundingBox? boundingBox = null;
        if (request.BoundingBox != null)
        {
            boundingBox = BoundingBox.FromArray(request.BoundingBox.ToArray());
        }

        var addresses = await _geocodingService.SearchAddressAsync(
            request.Query,
            request.Limit,
            boundingBox,
            cancellationToken);

        return _mapper.Map<IEnumerable<AddressDto>>(addresses);
    }
}
