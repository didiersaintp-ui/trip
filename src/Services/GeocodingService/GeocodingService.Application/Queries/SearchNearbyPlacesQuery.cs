using GeocodingService.Application.DTOs;
using MediatR;

namespace GeocodingService.Application.Queries;

public class SearchNearbyPlacesQuery : IRequest<IEnumerable<PlaceDto>>
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double RadiusMeters { get; set; } = 1000;
    public string? Category { get; set; }
    public int Limit { get; set; } = 10;
}
