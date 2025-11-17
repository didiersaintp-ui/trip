using GeocodingService.Application.DTOs;
using MediatR;

namespace GeocodingService.Application.Queries;

public class SearchAddressQuery : IRequest<IEnumerable<AddressDto>>
{
    public string Query { get; set; } = string.Empty;
    public int Limit { get; set; } = 10;
    public BoundingBoxDto? BoundingBox { get; set; }
}
