using GeocodingService.Application.DTOs;
using MediatR;

namespace GeocodingService.Application.Queries;

public class SearchPlacesQuery : IRequest<IEnumerable<PlaceDto>>
{
    public string Query { get; set; } = string.Empty;
    public string? Category { get; set; }
    public BoundingBoxDto? BoundingBox { get; set; }
    public int Limit { get; set; } = 10;
}
