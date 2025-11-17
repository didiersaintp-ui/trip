using GeocodingService.Application.DTOs;
using MediatR;

namespace GeocodingService.Application.Queries;

public class AutocompleteQuery : IRequest<IEnumerable<AddressDto>>
{
    public string Query { get; set; } = string.Empty;
    public int Limit { get; set; } = 5;
    public CoordinatesDto? Proximity { get; set; }
}
